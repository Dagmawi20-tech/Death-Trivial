using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Built at runtime so the authored scene and its Inspector references stay intact.
public class DungeonJourney : MonoBehaviour
{
    RiddleUI ui;
    Transform root;
    GameObject firstDoor;
    GameObject escapeDoor;
    bool escapeUnlocked;
    float escapeDoorZ;
    public bool InsideEscapeRoom => escapeUnlocked && SmoothDungeonDoor.For(escapeDoor).IsOpen && ui.playerMovement.transform.position.z < escapeDoorZ - 1.5f && ui.playerMovement.transform.position.z > escapeDoorZ - 9.5f && Mathf.Abs(ui.playerMovement.transform.position.x) < 4.8f;
    GameObject deceptiveDoor; // Right-hand door of Riddle 3.
    TextMeshProUGUI deceptionNotice;
    readonly List<GameObject> doors = new List<GameObject>();
    readonly List<Material> materials = new List<Material>();
    readonly List<Renderer> dressing = new List<Renderer>();
    Transform clue;
    GameObject importedBoard;
    Collider originalClueCollider;
    bool originalClueActive;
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
    // One-way entrances and golden end-of-hallway portals, one per riddle.
    readonly List<GameObject> oneWayGates = new List<GameObject>();
    readonly List<Vector3> gateClosedPositions = new List<Vector3>();
    readonly List<Coroutine> gateAnimations = new List<Coroutine>();
    readonly List<bool> gateClosed = new List<bool>();
    readonly List<AudioSource> gateAudio = new List<AudioSource>();
    AudioClip gateRumbleClip;
    AudioClip gateImpactClip;
    // Independent death sound channel. Optional WAV assets in
    // Assets/Resources/DeathTrivial/DeathSounds override the generated sounds.
    AudioSource deathAudio;
    readonly AudioClip[] generatedDeathClips = new AudioClip[4];
    static readonly string[] DeathClipNames = {"CrushingWalls", "FallingBlade", "OathEater", "SpikePit"};
    // Only Riddle 3 has two separated doorways (all dimensions in Unity units).
    const float TwinDoorX = 2.45f;
    const float TwinDoorWidth = 1.55f;
    const float TwinHallWidth = 8.6f;
    const float GateLiftHeight = 3.5f;
    const float GateDropDuration = 1.35f;
    readonly List<Light> portalLights = new List<Light>();
    readonly List<float> portalBoost = new List<float>();
    readonly List<ParticleSystem> portalParticles = new List<ParticleSystem>();
    readonly HashSet<int> activatedPortals = new HashSet<int>();
    readonly List<Material> portalMaterials = new List<Material>();
    bool journeyReady;
    int lastDeath = -1;
    int lastClue = -1;
    int lastTheme = -1;
    public int Room { get; private set; }

    public float DoorZ => firstDoor.transform.position.z - Room * 22f;
    public bool AtTrap => ui.playerMovement.transform.position.z < DoorZ - 4f;
    public bool AtExit => ui.playerMovement.transform.position.z < DoorZ - 10f;
    public bool AtNextRoom => ui.playerMovement.transform.position.z < DoorZ - 13f;
    public bool NearDoor => DistanceToDoor(ui.decisionDoor) <= ui.doorPromptDistance || (Room == 2 && DistanceToDoor(deceptiveDoor) <= ui.doorPromptDistance);
    float DistanceToDoor(GameObject door)
    {
        if (door == null || !door.activeInHierarchy || ui == null || ui.playerMovement == null)
            return float.PositiveInfinity;
        return Vector3.Distance(Flat(ui.playerMovement.transform.position), Flat(door.transform.position));
    }

    // Both doors use the same question panel. The closest active door determines
    // which penalty a wrong answer will receive.
    public bool UsingDeceptiveDoor => Room == 2 && deceptiveDoor != null && DistanceToDoor(deceptiveDoor) < DistanceToDoor(ui.decisionDoor);
    public void OpenAnsweredDoors()
    {
        SmoothDungeonDoor.For(ui.decisionDoor).Open();
        if (Room == 2 && deceptiveDoor != null)
            SmoothDungeonDoor.For(deceptiveDoor).Open();
    }

    public void ReopenCurrentDoors()
    {
        SmoothDungeonDoor.For(ui.decisionDoor).Close();
        if (Room == 2 && deceptiveDoor != null)
            SmoothDungeonDoor.For(deceptiveDoor).Close();
    }

    Vector3 Flat(Vector3 p)
    {
        p.y = 0;
        return p;
    }

    public void Initialize(RiddleUI owner)
    {
        ui = owner;
        firstDoor = ui.decisionDoor;
        spawnStart = ui.respawnPoint.position;
        spawnRotation = ui.respawnPoint.rotation;
        view = ui.mouseLook.GetComponent<Camera>();
        if (view == null)
            view = Camera.main;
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
        foreach (string surfaceName in new[]{"Floor", "Ceiling", "BackWall", "RightWall", "LeftWall", "FrontWallLeft", "FrontWallRight"})
        {
            GameObject surface = GameObject.Find(surfaceName);
            if (surface != null)
                ImportedGameArt.Surface(surface);
        }

        gateRumbleClip = MakeGateSound(false);
        gateImpactClip = MakeGateSound(true);
        InitializeDeathAudio();
        stone = MakeMaterial(new Color(.14f, .16f, .19f));
        metal = MakeMaterial(new Color(.28f, .22f, .12f));
        cloth = MakeMaterial(new Color(.26f, .07f, .1f));
        doors.Add(firstDoor);
        int count = Mathf.Max(1, ui.riddles.Count);
        for (int n = 0; n < count; n++)
        {
            float z = firstDoor.transform.position.z - n * 22;
            // Riddle 3 has TWO far-apart doors. Its hall must be wide enough
            // for both doorways to lead somewhere, not into a side wall.
            bool twinHall = n == 2 && count >= 3;
            float hallWidth = twinHall ? TwinHallWidth : 3f;
            float wallX = hallWidth * .5f + .1f;
            Box("Hall entry floor", new Vector3(0, -.25f, z - 1.5f), new Vector3(hallWidth, .5f, 3), stone);
            trapFloors.Add(Box("Hinged trap floor", new Vector3(0, -.25f, z - 5), new Vector3(hallWidth, .5f, 4), stone));
            Box("Hall exit floor", new Vector3(0, -.25f, z - 9.5f), new Vector3(hallWidth, .5f, 5), stone);
            Box("Hall ceiling", new Vector3(0, 3.2f, z - 6), new Vector3(hallWidth, .4f, 12), stone);
            Box("Hall left", new Vector3(-wallX, 1.5f, z - 6), new Vector3(.3f, 3, 12), stone);
            Box("Hall right", new Vector3(wallX, 1.5f, z - 6), new Vector3(.3f, 3, 12), stone);
            art.HangingLamp(root, new Vector3(0, 2.1f, z - 2));
            art.HangingLamp(root, new Vector3(0, 2.1f, z - 9));
            // The light is ALWAYS visible, whether the answer was right or wrong.
            // The existing wrong-answer death happens earlier at AtTrap (z - 4).
            // Keep portal BEFORE AtExit (z - 10) so players can see/reach it.
            CreateGoldenPortal(z - 8.8f, n);
            CreateOneWayGate(z - 1.8f, n, hallWidth);
            if (n == count - 1)
            {
                BuildEscapeRoom(z - 12);
                continue;
            }

            float center = -(n + 1) * 22f;
            Box("Chamber floor", new Vector3(0, -.25f, center), new Vector3(10, .5f, 10), stone);
            Box("Chamber roof", new Vector3(0, 4.1f, center), new Vector3(10, .3f, 10), stone);
            Box("West wall", new Vector3(-5, 2, center), new Vector3(.3f, 4, 10), stone);
            Box("East wall", new Vector3(5, 2, center), new Vector3(.3f, 4, 10), stone);
            bool isThirdChamber = n == 1 && count >= 3;
            foreach (float end in new float[]{-5, 5})
            {
                if (isThirdChamber && end < 0)
                {
                    // Two genuinely independent 1.90m openings:
                    // [-3.40,-1.50] and [1.50,3.40].
                    // A solid 3m central wall clearly divides the two doors.
                    Box("Riddle 3 - left outer wall", new Vector3(-4.2f, 2f, center + end), new Vector3(1.6f, 4f, .3f), stone);
                    Box("Riddle 3 - central dividing wall", new Vector3(0, 2f, center + end), new Vector3(3f, 4f, .3f), stone);
                    Box("Riddle 3 - right outer wall", new Vector3(4.2f, 2f, center + end), new Vector3(1.6f, 4f, .3f), stone);
                    foreach (float x in new float[]{-TwinDoorX, TwinDoorX})
                        Box("Riddle 3 - door lintel", new Vector3(x, 3.5f, center + end), new Vector3(1.9f, 1f, .3f), stone);
                }
                else
                {
                    foreach (float side in new float[]{-3, 3})
                        Box("Door wall", new Vector3(side, 2, center + end), new Vector3(4, 4, .3f), stone);
                    Box("Door lintel", new Vector3(0, 3.5f, center + end), new Vector3(2, 1, .3f), stone);
                }
            }

            GameObject door;
            if (isThirdChamber)
            {
                door = Box("Riddle 3 - LEFT door", new Vector3(-TwinDoorX, 1.5f, center - 5), new Vector3(TwinDoorWidth, 3, .2f), metal);
                deceptiveDoor = Box("Riddle 3 - RIGHT door", new Vector3(TwinDoorX, 1.5f, center - 5), new Vector3(TwinDoorWidth, 3, .2f), metal);
                // Draw the SAME gothic frame and ornamentation around BOTH
                // doors, instead of the old single centered arch.
                art.Room(root, center, door, true);
                art.DecorateDoor(root, deceptiveDoor);
            }
            else
            {
                door = Box("Question door " + (n + 2), new Vector3(0, 1.5f, center - 5), new Vector3(1.9f, 3, .2f), metal);
                art.Room(root, center, door);
            }

            doors.Add(door);
            Lamp(new Vector3(0, 3.2f, center), new Color(.8f, .64f, .43f), 1.2f, 9);
        }

        GameObject canvas = new GameObject("Death fade", typeof(Canvas), typeof(CanvasScaler));
        canvas.transform.SetParent(root);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 1000;
        GameObject image = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        image.transform.SetParent(canvas.transform, false);
        fade = image.GetComponent<Image>();
        fade.raycastTarget = false;
        RectTransform rect = image.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        // This text appears only after the false-success portal has been reached.
        GameObject warning = new GameObject("The light lied - title", typeof(RectTransform), typeof(TextMeshProUGUI));
        warning.transform.SetParent(canvas.transform, false);
        deceptionNotice = warning.GetComponent<TextMeshProUGUI>();
        deceptionNotice.text = ui.deceptionMessage;
        deceptionNotice.fontSize = 39;
        deceptionNotice.alignment = TextAlignmentOptions.Center;
        deceptionNotice.color = new Color(1f, .79f, .47f);
        deceptionNotice.raycastTarget = false;
        RectTransform noticeRect = warning.GetComponent<RectTransform>();
        noticeRect.anchorMin = new Vector2(.07f, .34f);
        noticeRect.anchorMax = new Vector2(.93f, .66f);
        noticeRect.offsetMin = noticeRect.offsetMax = Vector2.zero;
        warning.SetActive(false);
        SetFade(0);
        EnterRoom(0);
        journeyReady = true;
        Debug.Log($"[Angelic Alley V2] Built {count} golden portals and one-way gates. Press Play and expand Connected Chambers (runtime).");
    }

    // A raised gate drops behind the player once they're safely inside the hall.
    // When the player retries the riddle, the current hallway gate lifts again.
    void Update()
    {
        if (!journeyReady || ui == null || ui.playerMovement == null || Room < 0 || Room >= oneWayGates.Count)
            return;
        float playerZ = ui.playerMovement.transform.position.z;
        if (playerZ < DoorZ - 2.8f)
        {
            SmoothDungeonDoor.For(ui.decisionDoor).Close();
            if (Room == 2 && deceptiveDoor != null)
                SmoothDungeonDoor.For(deceptiveDoor).Close();
        }

        if (escapeUnlocked && playerZ < escapeDoorZ + 3f)
            SmoothDungeonDoor.For(escapeDoor).Open();
        if (playerZ > DoorZ - 0.5f)
        {
            // Respawn/reset in the riddle room: reopen the current gate.
            if (gateClosed[Room] || gateAnimations[Room] != null)
                SetGateState(Room, false);
            activatedPortals.Remove(Room);
        }
        else if (playerZ < DoorZ - 3.2f && !gateClosed[Room] && gateAnimations[Room] == null)
        {
            // The gate is behind the player, not on top of the controller.
            int gateIndex = Room;
            gateAnimations[gateIndex] = StartCoroutine(DropGate(gateIndex));
        }

        // Wrong answers are resolved at the existing z - 4 checkpoint.
        // Correct-answer players can reach the portal farther down the hall.
        if (playerZ < DoorZ - 7.8f && !activatedPortals.Contains(Room))
        {
            activatedPortals.Add(Room);
            Debug.Log($"[Angelic Alley V2] Player reached the golden light in hallway {Room + 1}");
            StartCoroutine(PlayAngelicBurst(Room));
        }

        // Soft continuous pulse so the distant light feels alive.
        for (int i = 0; i < portalLights.Count; i++)
        {
            if (portalLights[i] != null)
                portalLights[i].intensity = 6f + portalBoost[i] + Mathf.Sin(Time.time * 2.2f + i) * 0.55f;
        }
    }

    void CreateOneWayGate(float z, int index, float hallWidth)
    {
        GameObject gate = new GameObject("Animated one-way gothic gate " + (index + 1));
        gate.transform.SetParent(root);
        gate.transform.position = new Vector3(0, 0, z);
        // Fill the entire width of the third hallway too, so players
        // cannot bypass its one-way gate by using the second doorway.
        int barsPerSide = hallWidth > 4f ? 10 : 3;
        float spacing = hallWidth > 4f ? .42f : .42f;
        for (int bar = -barsPerSide; bar <= barsPerSide; bar++)
        {
            GameObject rod = Box("Iron bar", new Vector3(bar * spacing, 1.5f, z), new Vector3(.11f, 3f, .2f), metal);
            rod.transform.SetParent(gate.transform, true);
        }

        foreach (float y in new float[]{.3f, 2.7f})
        {
            GameObject cross = Box("Gate crossbar", new Vector3(0, y, z), new Vector3(hallWidth - .15f, .17f, .2f), metal);
            cross.transform.SetParent(gate.transform, true);
        }

        AudioSource source = gate.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0.65f; // Audible from the player's position.
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        source.minDistance = 2f;
        source.maxDistance = 18f;
        source.volume = 1f;
        oneWayGates.Add(gate);
        gateClosedPositions.Add(gate.transform.position);
        gateAnimations.Add(null);
        gateClosed.Add(false);
        gateAudio.Add(source);
        SetGateState(index, false); // Start visibly raised, not hidden.
    }

    // Stop any ongoing gate animation and snap open/closed for retry or progression.
    void SetGateState(int index, bool closed)
    {
        if (gateAnimations[index] != null)
        {
            StopCoroutine(gateAnimations[index]);
            gateAnimations[index] = null;
        }

        if (gateAudio[index] != null)
            gateAudio[index].Stop();
        GameObject gate = oneWayGates[index];
        gate.SetActive(true);
        gate.transform.position = gateClosedPositions[index] + (closed ? Vector3.zero : Vector3.up * GateLiftHeight);
        gateClosed[index] = closed;
    }

    IEnumerator DropGate(int index)
    {
        Transform gate = oneWayGates[index].transform;
        Vector3 start = gate.position;
        Vector3 end = gateClosedPositions[index];
        AudioSource source = gateAudio[index];
        if (source != null && gateRumbleClip != null)
            source.PlayOneShot(gateRumbleClip, 0.9f);
        float elapsed = 0f;
        while (elapsed < GateDropDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / GateDropDuration);
            // Gradually accelerates then settles before hitting the ground.
            float eased = t * t * (3f - 2f * t);
            gate.position = Vector3.Lerp(start, end, eased);
            yield return null;
        }

        gate.position = end;
        gateClosed[index] = true;
        gateAnimations[index] = null;
        if (source != null && gateImpactClip != null)
            source.PlayOneShot(gateImpactClip, 1f);
        Debug.Log($"[Animated Alley Gate] Gate {index + 1} slammed shut behind the player.");
    }

    // Temporary synthetic sound. Can later be replaced with a real gate audio asset.
    AudioClip MakeGateSound(bool impact)
    {
        const int sampleRate = 22050;
        float duration = impact ? 0.65f : GateDropDuration;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random noise = new System.Random(impact ? 731 : 513);
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float hiss = (float)(noise.NextDouble() * 2.0 - 1.0);
            float signal;
            if (impact)
            {
                float decay = Mathf.Exp(-9f * t);
                signal = decay * (0.45f * Mathf.Sin(t * 2f * Mathf.PI * 78f) + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 127f) + 0.35f * hiss);
            }
            else
            {
                float envelope = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((duration - t) / 0.12f);
                signal = envelope * (0.22f * Mathf.Sin(t * 2f * Mathf.PI * 55f) + 0.16f * Mathf.Sin(t * 2f * Mathf.PI * 112f) + 0.18f * hiss);
            }

            samples[i] = Mathf.Clamp(signal, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(impact ? "Gate clang (generated)" : "Gate rumble (generated)", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void CreateGoldenPortal(float z, int index)
    {
        GameObject holder = new GameObject("Angelic light " + (index + 1));
        holder.transform.SetParent(root);
        holder.transform.position = new Vector3(0, 1.5f, z);
        Light glow = holder.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, .85f, .48f);
        glow.range = 10f;
        glow.intensity = 6f;
        glow.shadows = LightShadows.None;
        portalLights.Add(glow);
        portalBoost.Add(0f);
        // A clearly visible, non-colliding golden disc marks the destination.
        // We use unlit shading so it remains visible even in a very dark hallway.
        Shader discShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (discShader == null)
            discShader = Shader.Find("Unlit/Color");
        if (discShader == null)
            discShader = Shader.Find("Universal Render Pipeline/Lit");
        if (discShader == null)
            discShader = Shader.Find("Standard");
        Material discMat = new Material(discShader);
        Color discColor = new Color(1f, 0.91f, 0.62f, 1f);
        if (discMat.HasProperty("_BaseColor"))
            discMat.SetColor("_BaseColor", discColor);
        if (discMat.HasProperty("_Color"))
            discMat.SetColor("_Color", discColor);
        materials.Add(discMat);
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        disc.name = "VISIBLE GOLDEN PORTAL (V2)";
        disc.transform.SetParent(holder.transform, false);
        disc.transform.localScale = new Vector3(1.85f, 2.75f, 0.18f);
        disc.transform.localPosition = Vector3.zero;
        disc.GetComponent<Renderer>().sharedMaterial = discMat;
        Destroy(disc.GetComponent<Collider>());
        // Two bright pillars and an arch outline (no colliders to block walking).
        Material gold = MakeMaterial(new Color(1f, .74f, .25f));
        gold.EnableKeyword("_EMISSION");
        gold.SetColor("_EmissionColor", new Color(1f, .65f, .2f) * 2f);
        foreach (float x in new float[]{-1.18f, 1.18f})
        {
            GameObject pillar = Box("Light column", new Vector3(x, 1.5f, z), new Vector3(.10f, 2.6f, .10f), gold, false);
            pillar.transform.SetParent(holder.transform, true);
        }

        GameObject arch = Box("Light arch", new Vector3(0, 2.8f, z), new Vector3(2.45f, .12f, .12f), gold, false);
        arch.transform.SetParent(holder.transform, true);
        GameObject motes = new GameObject("Floating golden motes");
        motes.transform.SetParent(holder.transform, false);
        ParticleSystem particles = motes.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.startLifetime = 1.8f;
        main.startSpeed = .25f;
        main.startSize = .09f;
        main.maxParticles = 200;
        main.startColor = new Color(1f, .86f, .44f, .9f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.rateOverTime = 22f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(2.3f, 2.4f, .6f);
        // Use URP particles when available, without affecting the authored scene.
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader != null)
        {
            Material particleMat = new Material(particleShader);
            particleMat.SetColor("_BaseColor", new Color(1f, .86f, .48f));
            portalMaterials.Add(particleMat);
            motes.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
        }

        particles.Play();
        portalParticles.Add(particles);
    }

    IEnumerator PlayAngelicBurst(int index)
    {
        if (index < 0 || index >= portalParticles.Count)
            yield break;
        ParticleSystem particles = portalParticles[index];
        if (particles != null)
            particles.Emit(65);
        // The existing RiddleUI still owns the actual room transition.
        // This coroutine is visual only: it does NOT teleport or advance twice.
        float t = 0f;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            float envelope = Mathf.Sin(Mathf.Clamp01(t / 1.5f) * Mathf.PI);
            portalBoost[index] = envelope * 3f;
            yield return null;
        }

        portalBoost[index] = 0f;
    }

    // Uses supplied audio assets when present, otherwise makes simple placeholder sounds.
    // To replace a placeholder later, add an AudioClip at one of these paths:
    // Assets/Resources/DeathTrivial/DeathSounds/CrushingWalls.wav
    // Assets/Resources/DeathTrivial/DeathSounds/FallingBlade.wav
    // Assets/Resources/DeathTrivial/DeathSounds/OathEater.wav
    // Assets/Resources/DeathTrivial/DeathSounds/SpikePit.wav
    void InitializeDeathAudio()
    {
        GameObject soundObject = new GameObject("Death sequence audio");
        soundObject.transform.SetParent(root, false);
        deathAudio = soundObject.AddComponent<AudioSource>();
        deathAudio.playOnAwake = false;
        deathAudio.loop = false;
        deathAudio.spatialBlend = 0f; // First-person sound: always audible.
        deathAudio.volume = 0.65f;
        for (int i = 0; i < generatedDeathClips.Length; i++)
            generatedDeathClips[i] = MakeDeathSound(i);
    }

    void PlayDeathSound(int deathIndex)
    {
        if (deathAudio == null || deathIndex < 0 || deathIndex >= DeathClipNames.Length)
            return;
        AudioClip sound = Resources.Load<AudioClip>("DeathTrivial/DeathSounds/" + DeathClipNames[deathIndex]);
        if (sound == null)
            sound = generatedDeathClips[deathIndex];
        deathAudio.Stop(); // Stops any previous death sound when restarting quickly.
        if (sound != null)
            deathAudio.PlayOneShot(sound);
    }

    // Lightweight synthesized placeholders: no external sound assets required.
    // The four sound profiles mirror the existing four death animation indices.
    AudioClip MakeDeathSound(int kind)
    {
        const int sampleRate = 22050;
        const float duration = 2.1f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random noise = new System.Random(1409 + kind * 977);
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float n = (float)(noise.NextDouble() * 2.0 - 1.0);
            float sound = 0f;
            if (kind == 0) // Crushing walls: stone grind and low thud.
            {
                float grind = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((1.75f - t) / .45f);
                sound = grind * (.26f * Mathf.Sin(2f * Mathf.PI * 48f * t) + .25f * n);
                if (t >= 1.18f)
                {
                    float hit = Mathf.Exp(-12f * (t - 1.18f));
                    sound += hit * (.45f * Mathf.Sin(2f * Mathf.PI * 70f * t) + .22f * n);
                }
            }
            else if (kind == 1) // Falling blade: rising metal whistle and strike.
            {
                float whoosh = Mathf.Clamp01(t / .1f) * Mathf.Clamp01((1.12f - t) / .32f);
                sound = whoosh * (.28f * Mathf.Sin(2f * Mathf.PI * (430f * t + 240f * t * t)) + .22f * n);
                if (t >= 1.05f)
                {
                    float hit = Mathf.Exp(-10f * (t - 1.05f));
                    sound += hit * (.45f * Mathf.Sin(2f * Mathf.PI * 150f * t) + .29f * n);
                }
            }
            else if (kind == 2) // Oath Eater: pulsing guttural growl.
            {
                float roar = Mathf.Clamp01(t / .22f) * Mathf.Clamp01((2.1f - t) / .5f);
                float frequency = 58f + 14f * Mathf.Sin(t * 12f);
                float tremolo = .7f + .3f * Mathf.Sin(t * 24f);
                sound = roar * tremolo * (.40f * Mathf.Sin(2f * Mathf.PI * frequency * t) + .22f * n);
            }
            else // Spike pit: rushing fall and impact.
            {
                float falling = Mathf.Clamp01(t / .25f) * Mathf.Clamp01((1.65f - t) / .35f);
                sound = falling * (.34f * n + .15f * Mathf.Sin(2f * Mathf.PI * 120f * t));
                if (t >= 1.48f)
                {
                    float hit = Mathf.Exp(-13f * (t - 1.48f));
                    sound += hit * (.53f * Mathf.Sin(2f * Mathf.PI * 82f * t) + .20f * n);
                }
            }

            samples[i] = Mathf.Clamp(sound, -0.85f, 0.85f);
        }

        AudioClip clip = AudioClip.Create("Placeholder - " + DeathClipNames[kind], sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = color;
        materials.Add(mat);
        return mat;
    }

    GameObject Box(string name, Vector3 position, Vector3 size, Material mat, bool solid = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid)
            go.GetComponent<Collider>().enabled = false;
        if (solid)
            ImportedGameArt.Surface(go);
        return go;
    }

    public void UnlockEscape()
    {
        escapeUnlocked = true;
    }

    void BuildEscapeRoom(float doorwayZ)
    {
        escapeDoorZ = doorwayZ;
        Material white = MakeMaterial(new Color(.96f, .97f, 1f));
        white.EnableKeyword("_EMISSION");
        white.SetColor("_EmissionColor", new Color(.7f, .72f, .8f));
        // Separate white architecture avoids applying dungeon skins to the sanctuary.
        WhiteBlock("Sanctuary ground", new Vector3(0, -.25f, doorwayZ - 5), new Vector3(10, .5f, 10), white);
        WhiteBlock("Sanctuary top", new Vector3(0, 4.2f, doorwayZ - 5), new Vector3(10, .3f, 10), white);
        foreach (int side in new[]{-1, 1})
        {
            WhiteBlock("Sanctuary side", new Vector3(side * 5, 2, doorwayZ - 5), new Vector3(.3f, 4, 10), white);
            WhiteBlock("Sanctuary entrance", new Vector3(side * 3.25f, 2, doorwayZ), new Vector3(3.5f, 4, .35f), white);
        }

        WhiteBlock("Sanctuary back", new Vector3(0, 2, doorwayZ - 10), new Vector3(10, 4, .3f), white);
        WhiteBlock("Sanctuary lintel", new Vector3(0, 3.6f, doorwayZ), new Vector3(3, 1.2f, .35f), white);
        escapeDoor = WhiteBlock("Final escape door", new Vector3(0, 1.5f, doorwayZ), new Vector3(2.95f, 3, .3f), metal);
        art.DecorateDoor(root, escapeDoor);
        SmoothDungeonDoor.For(escapeDoor);
        Lamp(new Vector3(0, 3.3f, doorwayZ - 4), Color.white, 3f, 12f);
    }

    GameObject WhiteBlock(string name, Vector3 position, Vector3 size, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(root);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    void Lamp(Vector3 position, Color color, float intensity, float range)
    {
        GameObject go = new GameObject("Dim chamber lamp");
        go.transform.SetParent(root);
        go.transform.position = position;
        Light light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.None;
    }

    public void EnterRoom(int index)
    {
        Room = index;
        // Every completed room stays sealed; the current room is retryable.
        for (int i = 0; i < oneWayGates.Count; i++)
            SetGateState(i, i < index);
        activatedPortals.Remove(index);
        ui.decisionDoor = doors[index];
        SmoothDungeonDoor.For(ui.decisionDoor).Close(true);
        if (deceptiveDoor != null)
            deceptiveDoor.SetActive(index == 2);
        ui.respawnPoint.SetPositionAndRotation(spawnStart + Vector3.back * index * 22, spawnRotation);
        ui.roomLight.transform.position = new Vector3(0, 3, -22 * index);
        DressRoom();
    }

    int Different(int count, int previous)
    {
        if (previous < 0)
            return Random.Range(0, count);
        int value = Random.Range(0, count - 1);
        return value >= previous && previous >= 0 ? value + 1 : value;
    }

    public void DressRoom()
    {
        foreach (Renderer item in dressing)
            if (item != null)
                Destroy(item.gameObject);
        dressing.Clear();
        lastTheme = Different(3, lastTheme);
        Color[] colors = {new Color(.25f, .08f, .1f), new Color(.07f, .19f, .18f), new Color(.15f, .1f, .24f)};
        cloth.color = colors[lastTheme];
        float center = -22 * Room;
        // Keep the central walking route clear; props create search pockets along the walls.
        for (int side = -1; side <= 1; side += 2)
            for (int j = 0; j < 3; j++)
            {
                float z = center - 3 + j * 3;
                float height = Random.Range(.65f, 1.25f);
                dressing.Add(Box("Search plinth", new Vector3(side * 3.5f, height / 2, z), new Vector3(1, height, .85f), stone).GetComponent<Renderer>());
                dressing.Add(Box("Hanging cloth", new Vector3(side * 4.78f, 2.7f, z), new Vector3(.08f, 1.5f, Random.Range(.65f, 1.2f)), cloth, false).GetComponent<Renderer>());
                for (int k = 0; k < Random.Range(2, 5); k++)
                    dressing.Add(Box("Dusty book", new Vector3(side * 3.5f + k * .12f - .2f, height + .13f, z + .2f), new Vector3(.09f, .26f, .2f), metal, false).GetComponent<Renderer>());
            }

        if (clue != null)
        {
            lastClue = Different(12, lastClue);
            int side = lastClue < 6 ? -1 : 1;
            float z = center - 3 + ((lastClue % 6) / 2) * 3;
            // Place the small board in the gaps beside the room's book plinths.
            // Both sides of each plinth are reachable from the central aisle.
            float offset = (lastClue % 2 == 0 ? -.95f : .95f);
            float boardHeight = Random.Range(1.3f, 2.05f);
            Vector3 spot = new Vector3(side * 4.25f, boardHeight, z + offset);
            ui.clueInspection.inspectDistance = 2.2f;
            if (importedBoard == null)
            {
                importedBoard = ImportedGameArt.Model("Board", root, Vector3.zero, new Vector3(.65f, .76f, .12f), Quaternion.identity);
                if (importedBoard != null)
                {
                    originalClueCollider = ui.clueInspection.clueCollider;
                    originalClueActive = clue.gameObject.activeSelf;
                    BoxCollider target = importedBoard.AddComponent<BoxCollider>();
                    Bounds bounds = ImportedGameArt.BoundsOf(importedBoard);
                    target.center = importedBoard.transform.InverseTransformPoint(bounds.center);
                    target.size = new Vector3(bounds.size.x / importedBoard.transform.lossyScale.x, bounds.size.y / importedBoard.transform.lossyScale.y, bounds.size.z / importedBoard.transform.lossyScale.z);
                    ui.clueInspection.clueCollider = target;
                    clue.gameObject.SetActive(false);
                }
            }

            if (importedBoard != null)
            {
                importedBoard.transform.position = spot;
                importedBoard.transform.rotation = Quaternion.Euler(0, side < 0 ? 90 : -90, Random.Range(-6f, 6f));
            }
            else
                clue.SetPositionAndRotation(spot, clueRotation);
        }
    }

    public void RestartJourney(bool preserveFade = false)
    {
        if (deathAudio != null)
            deathAudio.Stop();
        foreach (GameObject door in doors)
            SmoothDungeonDoor.For(door).Close(true);
        if (deceptiveDoor != null)
            SmoothDungeonDoor.For(deceptiveDoor).Close(true);
        escapeUnlocked = false;
        if (escapeDoor != null)
            SmoothDungeonDoor.For(escapeDoor).Close(true);
        for (int i = 0; i < oneWayGates.Count; i++)
            SetGateState(i, false);
        activatedPortals.Clear();
        if (!preserveFade)
            SetFade(0);
        if (deceptionNotice != null)
            deceptionNotice.gameObject.SetActive(false);
        view.transform.localPosition = cameraPosition;
        view.transform.localRotation = cameraRotation;
        EnterRoom(0);
    }

    void SetFade(float alpha)
    {
        fade.color = new Color(0, 0, 0, alpha);
    }

    public void ShowDeceptionNotice(bool show)
    {
        if (deceptionNotice != null)
            deceptionNotice.gameObject.SetActive(show);
    }

    public IEnumerator FadeForDeception(float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            SetFade(Mathf.Lerp(start, end, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetFade(end);
    }

    public IEnumerator PlayDeath()
    {
        lastDeath = Different(4, lastDeath);
        PlayDeathSound(lastDeath);
        Vector3 start = view.transform.localPosition;
        Quaternion rotation = view.transform.localRotation;
        Quaternion deathFacing = Quaternion.Inverse(view.transform.parent.rotation) * Quaternion.LookRotation(Vector3.back);
        Vector3 p = ui.playerMovement.transform.position;
        var traps = new List<GameObject>();
        if (lastDeath == 0)
        {
            traps.Add(Box("Crushing wall left", p + new Vector3(-1.5f, 1.3f, -.7f), new Vector3(.35f, 2.7f, 2.5f), stone, false));
            traps.Add(Box("Crushing wall right", p + new Vector3(1.5f, 1.3f, -.7f), new Vector3(.35f, 2.7f, 2.5f), stone, false));
        }
        else if (lastDeath == 1)
            traps.Add(Box("Falling blade", p + new Vector3(0, 3, -.8f), new Vector3(2.7f, .15f, 1), metal, false));
        else if (lastDeath == 2)
            traps.Add(art.Monster(root, p + new Vector3(0, 0, -3)));
        else
        {
            trapFloors[Room].SetActive(false);
            traps.Add(art.Pit(root, DoorZ - 5));
        }

        CharacterController controller = ui.playerMovement.GetComponent<CharacterController>();
        bool wasEnabled = controller.enabled;
        if (lastDeath == 3)
            controller.enabled = false;
        float time = 0;
        while (time < 2.2f)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / 2.2f);
            if (lastDeath == 0)
            {
                traps[0].transform.position = p + new Vector3(Mathf.Lerp(-1.5f, -.18f, t), 1.3f, -.7f);
                traps[1].transform.position = p + new Vector3(Mathf.Lerp(1.5f, .18f, t), 1.3f, -.7f);
            }
            else if (lastDeath == 1)
                traps[0].transform.position = p + new Vector3(0, Mathf.Lerp(3, .1f, t * t), -.8f);
            else if (lastDeath == 2)
            {
                traps[0].transform.position = p + new Vector3(Mathf.Sin(t * 16) * .08f, 0, Mathf.Lerp(-3, -.55f, t * t));
                foreach (Transform child in traps[0].transform)
                    if (child.name.Contains("claw arm"))
                        child.localRotation = Quaternion.Euler(-t * 95, 0, Mathf.Sin(t * 20) * 12);
            }
            else if (lastDeath == 3)
                ui.playerMovement.transform.position = p + Vector3.down * (4.2f * t * t);
            float impact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, t));
            view.transform.localPosition = start + Vector3.down * impact * .7f + Vector3.right * Mathf.Sin(time * 35) * .025f * impact;
            view.transform.localRotation = deathFacing * Quaternion.Euler(lastDeath == 3 ? Mathf.Lerp(30, 80, t) : impact * 25, 0, impact * (lastDeath == 1 ? 45 : -25));
            SetFade(Mathf.InverseLerp(.7f, 1, t));
            yield return null;
        }

        if (lastDeath == 3)
        {
            ui.playerMovement.transform.position = p;
            controller.enabled = wasEnabled;
            trapFloors[Room].SetActive(true);
        }

        foreach (GameObject trap in traps)
            Destroy(trap);
        view.transform.localPosition = start;
        view.transform.localRotation = rotation;
    }

    public void ClearFade()
    {
        SetFade(0);
    }

    void OnDestroy()
    {
        if (oldOutcomeFloor != null)
            oldOutcomeFloor.SetActive(oldFloorActive);
        if (art != null)
            Destroy(art);
        if (originalClueCollider != null)
        {
            ui.clueInspection.clueCollider = originalClueCollider;
            clue.gameObject.SetActive(originalClueActive);
        }

        if (clue != null)
            clue.SetPositionAndRotation(clueStart, clueRotation);
        if (gateRumbleClip != null)
            Destroy(gateRumbleClip);
        if (gateImpactClip != null)
            Destroy(gateImpactClip);
        foreach (AudioClip clip in generatedDeathClips)
            if (clip != null)
                Destroy(clip);
        foreach (Material mat in portalMaterials)
            if (mat != null)
                Destroy(mat);
        foreach (Material mat in materials)
            if (mat != null)
                Destroy(mat);
        if (root != null)
            Destroy(root.gameObject);
    }
}
