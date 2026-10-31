using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Built at runtime so the authored scene and its Inspector references stay intact.
public class DungeonJourney : MonoBehaviour
{
    RiddleUI ui;
    Transform root;
    GameObject firstDoor;
    readonly List<GameObject> doors = new List<GameObject>();
    readonly List<Material> materials = new List<Material>();
    readonly List<Renderer> dressing = new List<Renderer>();
    Transform clue;
    Vector3 clueStart;
    Quaternion clueRotation;
    Vector3 spawnStart;
    Quaternion spawnRotation;
    Camera view;
    Vector3 cameraPosition;
    Quaternion cameraRotation;
    Image fade;
    Material stone, metal, cloth;
    JourneyArt art;
    GameObject oldOutcomeFloor;
    bool oldFloorActive;
    readonly List<GameObject> trapFloors = new List<GameObject>();
    int lastDeath = -1;
    int lastClue = -1;
    int lastTheme = -1;
    public int Room { get; private set; }
    public float DoorZ => firstDoor.transform.position.z - Room * 22f;
    public bool AtTrap => ui.playerMovement.transform.position.z < DoorZ - 4f;
    public bool AtExit => ui.playerMovement.transform.position.z < DoorZ - 10f;
    public bool AtNextRoom => ui.playerMovement.transform.position.z < DoorZ - 13f;
    public bool NearDoor => Vector3.Distance(Flat(ui.playerMovement.transform.position), Flat(ui.decisionDoor.transform.position)) <= ui.doorPromptDistance;
    Vector3 Flat(Vector3 p) { p.y = 0; return p; }

    public void Initialize(RiddleUI owner)
    {
        ui = owner;
        firstDoor = ui.decisionDoor;
        spawnStart = ui.respawnPoint.position;
        spawnRotation = ui.respawnPoint.rotation;
        view = ui.mouseLook.GetComponent<Camera>();
        if (view == null) view = Camera.main;
        cameraPosition = view.transform.localPosition;
        cameraRotation = view.transform.localRotation;
        if (ui.clueInspection != null && ui.clueInspection.clueCollider != null)
        {
            clue = ui.clueInspection.clueCollider.transform;
            clueStart = clue.position;
            clueRotation = clue.rotation;
        }
        root = new GameObject("Connected Chambers (runtime)").transform;
        // The old prototype platform overlaps the new trap opening in room one.
        oldOutcomeFloor = GameObject.Find("OutcomeFloor");
        if (oldOutcomeFloor != null)
        {
            oldFloorActive = oldOutcomeFloor.activeSelf;
            oldOutcomeFloor.SetActive(false);
        }
        art = gameObject.AddComponent<JourneyArt>();
        art.Initialize();
        stone = MakeMaterial(new Color(.14f,.16f,.19f));
        metal = MakeMaterial(new Color(.28f,.22f,.12f));
        cloth = MakeMaterial(new Color(.26f,.07f,.1f));
        doors.Add(firstDoor);
        int count = Mathf.Max(1, ui.riddles.Count);
        for (int n = 0; n < count; n++)
        {
            float z = firstDoor.transform.position.z - n * 22;
            // Twelve metres between the exit of one chamber and the next entrance.
            Box("Hall entry floor", new Vector3(0,-.25f,z-1.5f), new Vector3(3,.5f,3), stone);
            trapFloors.Add(Box("Hinged trap floor", new Vector3(0,-.25f,z-5), new Vector3(3,.5f,4), stone));
            Box("Hall exit floor", new Vector3(0,-.25f,z-9.5f), new Vector3(3,.5f,5), stone);
            Box("Hall ceiling", new Vector3(0,3.2f,z-6), new Vector3(3,.4f,12), stone);
            Box("Hall left", new Vector3(-1.6f,1.5f,z-6), new Vector3(.3f,3,12), stone);
            Box("Hall right", new Vector3(1.6f,1.5f,z-6), new Vector3(.3f,3,12), stone);
            art.HangingLamp(root,new Vector3(0,2.1f,z-2));
            art.HangingLamp(root,new Vector3(0,2.1f,z-9));
            if (n == count-1)
            {
                Box("Final sealed gate", new Vector3(0,1.5f,z-12), new Vector3(3,3,.4f), metal);
                continue;
            }
            float center = -(n+1)*22f;
            Box("Chamber floor", new Vector3(0,-.25f,center), new Vector3(10,.5f,10), stone);
            Box("Chamber roof", new Vector3(0,4.1f,center), new Vector3(10,.3f,10), stone);
            Box("West wall", new Vector3(-5,2,center), new Vector3(.3f,4,10), stone);
            Box("East wall", new Vector3(5,2,center), new Vector3(.3f,4,10), stone);
            foreach (float end in new float[]{-5,5})
            {
                foreach (float side in new float[]{-3,3})
                    Box("Door wall", new Vector3(side,2,center+end), new Vector3(4,4,.3f), stone);
                Box("Door lintel", new Vector3(0,3.5f,center+end), new Vector3(2,1,.3f), stone);
            }
            GameObject door = Box("Question door " + (n+2), new Vector3(0,1.5f,center-5), new Vector3(1.9f,3,.2f), metal);
            doors.Add(door);
            art.Room(root,center,door);
            Lamp(new Vector3(0,3.2f,center), new Color(.8f,.64f,.43f), 1.2f, 9);
        }
        GameObject canvas = new GameObject("Death fade", typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(root);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 1000;
        GameObject image = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        image.transform.SetParent(canvas.transform, false);
        fade = image.GetComponent<Image>(); fade.raycastTarget = false;
        RectTransform rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        SetFade(0);
        EnterRoom(0);
    }

    Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader); mat.color = color;
        materials.Add(mat); return mat;
    }
    GameObject Box(string name, Vector3 position, Vector3 size, Material mat, bool solid = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(root);
        go.transform.position = position; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) go.GetComponent<Collider>().enabled = false;
        return go;
    }
    void Lamp(Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject("Dim chamber lamp"); go.transform.SetParent(root);
        go.transform.position = position;
        Light light = go.AddComponent<Light>(); light.type = LightType.Point;
        light.color = color; light.intensity = intensity; light.range = range;
        light.shadows = LightShadows.None;
    }
    public void EnterRoom(int index)
    {
        Room = index;
        ui.decisionDoor = doors[index];
        ui.decisionDoor.SetActive(true);
        ui.respawnPoint.SetPositionAndRotation(spawnStart + Vector3.back * index * 22, spawnRotation);
        ui.roomLight.transform.position = new Vector3(0,3,-22*index);
        DressRoom();
    }
    int Different(int count, int previous)
    {
        if (previous < 0) return Random.Range(0,count);
        int value = Random.Range(0,count-1);
        return value >= previous && previous >= 0 ? value+1 : value;
    }
    public void DressRoom()
    {
        foreach (Renderer item in dressing) if (item != null) Destroy(item.gameObject);
        dressing.Clear();
        lastTheme = Different(3,lastTheme);
        Color[] colors = {new Color(.25f,.08f,.1f),new Color(.07f,.19f,.18f),new Color(.15f,.1f,.24f)};
        cloth.color = colors[lastTheme];
        float center = -22*Room;
        // Keep the central walking route clear; props create search pockets along the walls.
        for (int side = -1; side <= 1; side += 2)
        for (int j = 0; j < 3; j++)
        {
            float z = center - 3 + j*3;
            float height = Random.Range(.65f,1.25f);
            dressing.Add(Box("Search plinth",new Vector3(side*3.5f,height/2,z),new Vector3(1,height,.85f),stone).GetComponent<Renderer>());
            dressing.Add(Box("Hanging cloth",new Vector3(side*4.78f,2.7f,z),new Vector3(.08f,1.5f,Random.Range(.65f,1.2f)),cloth,false).GetComponent<Renderer>());
            for (int k=0;k<Random.Range(2,5);k++)
                dressing.Add(Box("Dusty book",new Vector3(side*3.5f + k*.12f-.2f,height+.13f,z+.2f),new Vector3(.09f,.26f,.2f),metal,false).GetComponent<Renderer>());
        }
        if (clue != null)
        {
            lastClue = Different(6,lastClue);
            int side = lastClue < 3 ? -1 : 1;
            float z = center-3+(lastClue%3)*3;
            // A dedicated low ledge keeps the original collider unobstructed and within reach.
            Vector3 spot = new Vector3(side*4.35f,.85f,z-.8f);
            dressing.Add(Box("Clue ledge",spot+Vector3.down*.1f,new Vector3(.7f,.14f,.65f),stone).GetComponent<Renderer>());
            clue.SetPositionAndRotation(spot,clueRotation);
        }
    }
    public void RestartJourney()
    {
        foreach (GameObject door in doors) door.SetActive(true);
        SetFade(0);
        view.transform.localPosition = cameraPosition;
        view.transform.localRotation = cameraRotation;
        EnterRoom(0);
    }
    void SetFade(float alpha) { fade.color = new Color(0,0,0,alpha); }
    public IEnumerator PlayDeath()
    {
        lastDeath = Different(4,lastDeath);
        Vector3 start = view.transform.localPosition;
        Quaternion rotation = view.transform.localRotation;
        Quaternion deathFacing = Quaternion.Inverse(view.transform.parent.rotation) * Quaternion.LookRotation(Vector3.back);
        Vector3 p = ui.playerMovement.transform.position;
        var traps = new List<GameObject>();
        if (lastDeath == 0)
        {
            traps.Add(Box("Crushing wall left",p+new Vector3(-1.5f,1.3f,-.7f),new Vector3(.35f,2.7f,2.5f),stone,false));
            traps.Add(Box("Crushing wall right",p+new Vector3(1.5f,1.3f,-.7f),new Vector3(.35f,2.7f,2.5f),stone,false));
        }
        else if (lastDeath == 1)
            traps.Add(Box("Falling blade",p+new Vector3(0,3,-.8f),new Vector3(2.7f,.15f,1),metal,false));
        else if (lastDeath == 2)
            traps.Add(art.Monster(root,p+new Vector3(0,0,-3)));
        else
        {
            trapFloors[Room].SetActive(false);
            traps.Add(art.Pit(root,DoorZ-5));
        }
        CharacterController controller = ui.playerMovement.GetComponent<CharacterController>();
        bool wasEnabled = controller.enabled;
        if (lastDeath == 3) controller.enabled = false;
        float time = 0;
        while (time < 2.2f)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time/2.2f);
            if (lastDeath == 0)
            {
                traps[0].transform.position = p + new Vector3(Mathf.Lerp(-1.5f,-.18f,t),1.3f,-.7f);
                traps[1].transform.position = p + new Vector3(Mathf.Lerp(1.5f,.18f,t),1.3f,-.7f);
            }
            else if (lastDeath == 1)
                traps[0].transform.position = p+new Vector3(0,Mathf.Lerp(3,.1f,t*t),-.8f);
            else if (lastDeath == 2)
            {
                traps[0].transform.position = p+new Vector3(Mathf.Sin(t*16)*.08f,0,Mathf.Lerp(-3,-.55f,t*t));
                foreach (Transform child in traps[0].transform)
                    if (child.name.Contains("claw arm")) child.localRotation = Quaternion.Euler(-t*95,0,Mathf.Sin(t*20)*12);
            }
            else if (lastDeath == 3)
                ui.playerMovement.transform.position = p + Vector3.down * (4.2f*t*t);
            float impact = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1,t));
            view.transform.localPosition = start + Vector3.down * impact*.7f + Vector3.right*Mathf.Sin(time*35)*.025f*impact;
            view.transform.localRotation = deathFacing * Quaternion.Euler(lastDeath==3 ? Mathf.Lerp(30,80,t) : impact*25,0,impact*(lastDeath==1?45:-25));
            SetFade(Mathf.InverseLerp(.7f,1,t));
            yield return null;
        }
        if (lastDeath == 3)
        {
            ui.playerMovement.transform.position = p;
            controller.enabled = wasEnabled;
            trapFloors[Room].SetActive(true);
        }
        foreach(GameObject trap in traps) Destroy(trap);
        view.transform.localPosition = start;
        view.transform.localRotation = rotation;
    }
    public void ClearFade() { SetFade(0); }
    void OnDestroy()
    {
        if(oldOutcomeFloor != null) oldOutcomeFloor.SetActive(oldFloorActive);
        if(art != null) Destroy(art);
        if(clue != null) clue.SetPositionAndRotation(clueStart,clueRotation);
        foreach(Material mat in materials) if(mat != null) Destroy(mat);
        if(root != null) Destroy(root.gameObject);
    }
}
