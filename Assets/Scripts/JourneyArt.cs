using System.Collections.Generic;
using UnityEngine;

// Original low-poly architecture and creature, assembled from reusable shapes.
public class JourneyArt : MonoBehaviour
{
    readonly List<Material> owned = new List<Material>();
    Material basalt, brass, iron, bone, eyes, glow;
    Mesh spike;
    // Each lantern keeps its own flicker timing; no gameplay RNG is touched.
    sealed class LanternFlicker
    {
        public Light light;
        public Renderer ember;
        public MaterialPropertyBlock emberProperties;
        public System.Random random;
        public float seed;
        public float normalIntensity;
        public float nextStutter;
        public float stutterUntil;
    }

    readonly List<LanternFlicker> flickeringLanterns = new List<LanternFlicker>();
    [Header("Haunted Lanterns (generated at runtime)")]
    [Range(0f, 1f)]
    public float flickerStrength = 1f; // 0 = steady, 1 = full spooky flicker
    [Min(1f)]
    public float stutterMinInterval = 6f;
    [Min(1f)]
    public float stutterMaxInterval = 15f;
    // Animate the existing lantern Lights and their glowing embers.
    // This never changes the angelic portals, room lights, or trap lighting.
    void Update()
    {
        float now = Time.time;
        for (int i = 0; i < flickeringLanterns.Count; i++)
        {
            LanternFlicker lamp = flickeringLanterns[i];
            if (lamp.light == null)
                continue;
            // Smooth irregular changes, with a faster shimmer layered over them.
            float slow = Mathf.PerlinNoise(lamp.seed, now * 2.8f);
            float fast = Mathf.PerlinNoise(lamp.seed + 37.7f, now * 12f);
            float brightness = Mathf.Lerp(0.68f, 1.32f, slow * 0.7f + fast * 0.3f);
            // Occasionally a lantern struggles for a fraction of a second.
            if (now >= lamp.nextStutter)
            {
                lamp.stutterUntil = now + 0.15f + (float)lamp.random.NextDouble() * 0.25f;
                float minimum = Mathf.Max(1f, stutterMinInterval);
                float maximum = Mathf.Max(minimum, stutterMaxInterval);
                lamp.nextStutter = now + minimum + (float)lamp.random.NextDouble() * (maximum - minimum);
            }

            if (now < lamp.stutterUntil)
            {
                // Uneven, quick dark pulses before the light recovers.
                brightness *= Mathf.Sin(now * 77f + lamp.seed) > 0.1f ? 0.22f : 0.57f;
            }

            brightness = Mathf.Lerp(1f, brightness, flickerStrength);
            lamp.light.intensity = lamp.normalIntensity * brightness;
            // Individual material property blocks keep each ember independent
            // without changing the shared golden material for every lantern.
            if (lamp.ember != null)
            {
                lamp.emberProperties.SetColor("_EmissionColor", new Color(.65f, .29f, .07f) * (1.5f * brightness));
                lamp.ember.SetPropertyBlock(lamp.emberProperties);
            }
        }
    }

    public void Initialize()
    {
        basalt = Mat(new Color(.09f, .105f, .12f));
        brass = Mat(new Color(.34f, .25f, .12f));
        iron = Mat(new Color(.025f, .03f, .04f));
        bone = Mat(new Color(.57f, .53f, .43f));
        eyes = Mat(new Color(.8f, .06f, .01f), 3);
        glow = Mat(new Color(.65f, .29f, .07f), 1.5f);
        spike = new Mesh{name = "Forged four-sided spike"};
        spike.vertices = new[]{new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f), new Vector3(0, 1, 0)};
        spike.triangles = new[]{0, 4, 1, 1, 4, 2, 2, 4, 3, 3, 4, 0, 0, 1, 2, 0, 2, 3};
        spike.RecalculateNormals();
        spike.RecalculateBounds();
    }

    Material Mat(Color c, float emission = 0)
    {
        Material m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        if (emission > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }

        owned.Add(m);
        return m;
    }

    Transform Group(string name, Transform parent, Vector3 position)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    GameObject Part(string name, Transform parent, Vector3 p, Vector3 scale, Material mat, PrimitiveType shape = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = p;
        go.transform.localScale = scale;
        go.GetComponent<Collider>().enabled = false;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    void Beam(string name, Transform parent, Vector3 a, Vector3 b, float width, Material mat)
    {
        GameObject go = Part(name, parent, (a + b) / 2, new Vector3(width, Vector3.Distance(a, b), width), mat);
        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
    }

    GameObject Spike(Transform parent, Vector3 p, Vector3 scale, Material mat)
    {
        GameObject go = new GameObject("Forged spike", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = p;
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = spike;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    public void Room(Transform root, float center, GameObject door, bool twinFront = false)
    {
        Transform room = Group("Carved chamber architecture", root, new Vector3(0, 0, center));
        foreach (int side in new[]{-1, 1})
        {
            for (int j = -1; j <= 1; j++)
            {
                float z = j * 3;
                Part("Stone pilaster", room, new Vector3(side * 4.7f, 2, z), new Vector3(.35f, 4, .4f), basalt);
                Part("Brass capital", room, new Vector3(side * 4.65f, 3.55f, z), new Vector3(.46f, .15f, .55f), brass);
            }

            Part("Wall footing", room, new Vector3(side * 4.78f, .2f, 0), new Vector3(.3f, .4f, 10), basalt);
            for (int row = 0; row < 5; row++)
            {
                Part("Mortar course", room, new Vector3(side * 4.83f, .65f + row * .65f, 0), new Vector3(.025f, .035f, 9.8f), iron);
                for (int col = 0; col < 6; col++)
                    Part("Staggered mortar", room, new Vector3(side * 4.82f, .96f + row * .65f, -4.3f + col * 1.5f + (row % 2) * .45f), new Vector3(.03f, .6f, .035f), iron);
            }
        }

        foreach (float end in new[]{-4.77f, 4.77f})
        {
            // Riddle 3 has two spaced arches on the EXIT wall,
            // but retains the original single arch on the entrance wall.
            if (twinFront && end < 0)
            {
                foreach (float doorX in new[]{-2.45f, 2.45f})
                    DrawDoorArch(room, doorX, end, .92f);
            }
            else
                DrawDoorArch(room, 0, end, 1.16f);
        }

        DecorateDoor(root, door);
    }

    void DrawDoorArch(Transform room, float doorX, float z, float halfWidth)
    {
        foreach (int side in new[]{-1, 1})
        {
            float x = doorX + side * halfWidth;
            Part("Portal pillar", room, new Vector3(x, 1.5f, z), new Vector3(.27f, 3f, .35f), basalt);
            for (int k = 0; k < 5; k++)
                Part("Portal stone band", room, new Vector3(x, .3f + k * .6f, z), new Vector3(.31f, .08f, .39f), brass);
            Beam("Pointed arch", room, new Vector3(x, 3f, z), new Vector3(doorX, 3.8f, z), .18f, basalt);
        }
    }

    // Used twice for Riddle 3 so neither door looks like a blank primitive.
    public void DecorateDoor(Transform root, GameObject door)
    {
        // Parent in world space to cancel the door's non-uniform primitive scale.
        Transform trim = Group("Forged door face", root, door.transform.position + Vector3.forward * .12f);
        Part("Inset dark panel", trim, Vector3.zero, new Vector3(1.65f, 2.7f, .035f), iron);
        foreach (float x in new[]{-.76f, .76f})
            Part("Brass stile", trim, new Vector3(x, 0, .035f), new Vector3(.055f, 2.7f, .055f), brass);
        foreach (float y in new[]{-1f, 1f})
        {
            Part("Iron strap", trim, new Vector3(0, y, .06f), new Vector3(1.7f, .16f, .08f), brass);
            for (int k = -3; k <= 3; k++)
                Part("Rivet", trim, new Vector3(k * .23f, y, .12f), Vector3.one * .055f, bone, PrimitiveType.Sphere);
        }

        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.PI * 2 / 16, b = (k + 1) * Mathf.PI * 2 / 16;
            Beam("Oath ring", trim, new Vector3(Mathf.Cos(a) * .42f, Mathf.Sin(a) * .42f, .09f), new Vector3(Mathf.Cos(b) * .42f, Mathf.Sin(b) * .42f, .09f), .035f, brass);
        }

        Beam("Oath slash", trim, new Vector3(0, -.65f, .1f), new Vector3(0, .65f, .1f), .04f, bone);
        Part("Door handle", trim, new Vector3(.57f, -.2f, .16f), new Vector3(.07f, .27f, .1f), brass);
        trim.SetParent(door.transform, true);
    }

    public void HangingLamp(Transform root, Vector3 p)
    {
        Transform lamp = Group("Hanging cage lantern", root, p);
        Beam("Suspension chain", lamp, new Vector3(0, .45f, 0), new Vector3(0, 1, 0), .025f, iron);
        foreach (float y in new[]{-.2f, .3f})
            Part("Lantern cap", lamp, new Vector3(0, y, 0), new Vector3(.32f, .06f, .32f), iron);
        foreach (float x in new[]{-.14f, .14f})
            foreach (float z in new[]{-.14f, .14f})
                Beam("Cage bar", lamp, new Vector3(x, -.2f, z), new Vector3(x, .3f, z), .025f, brass);
        Renderer ember = Part("Amber ember", lamp, new Vector3(0, .02f, 0), new Vector3(.08f, .23f, .08f), glow, PrimitiveType.Sphere).GetComponent<Renderer>();
        Light light = lamp.gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1, .48f, .17f);
        light.intensity = .24f;
        light.range = 3.8f;
        light.shadows = LightShadows.None;
        // Register the existing procedural lantern for independent flickering.
        int index = flickeringLanterns.Count;
        var random = new System.Random(5831 + index * 7919);
        flickeringLanterns.Add(new LanternFlicker{light = light, ember = ember, emberProperties = new MaterialPropertyBlock(), random = random, seed = 2.13f + index * 17.71f, normalIntensity = light.intensity, nextStutter = Time.time + 4f + (float)random.NextDouble() * 10f});
    }

    public GameObject Monster(Transform root, Vector3 p)
    {
        GameObject imported = ImportedGameArt.Monster(root, p);
        if (imported != null)
            return imported;
        Transform beast = Group("The Oath Eater", root, p);
        Part("Emaciated torso", beast, new Vector3(0, 1.35f, 0), new Vector3(.55f, .95f, .3f), iron, PrimitiveType.Sphere);
        Part("Bone mask", beast, new Vector3(0, 2.05f, .14f), new Vector3(.39f, .52f, .24f), bone, PrimitiveType.Sphere);
        Part("Hollow mouth", beast, new Vector3(0, 1.94f, .255f), new Vector3(.16f, .19f, .045f), iron, PrimitiveType.Sphere);
        foreach (int side in new[]{-1, 1})
        {
            Part("Burning eye", beast, new Vector3(side * .105f, 2.14f, .255f), new Vector3(.065f, .035f, .035f), eyes, PrimitiveType.Sphere);
            Beam("Antler stem", beast, new Vector3(side * .15f, 2.25f, 0), new Vector3(side * .43f, 2.72f, -.1f), .075f, bone);
            Beam("Antler fork", beast, new Vector3(side * .32f, 2.53f, -.07f), new Vector3(side * .62f, 2.63f, 0), .04f, bone);
            Beam("Bent leg", beast, new Vector3(side * .18f, 1, 0), new Vector3(side * .32f, .43f, -.13f), .13f, iron);
            Beam("Shin", beast, new Vector3(side * .32f, .43f, -.13f), new Vector3(side * .24f, .05f, .15f), .09f, bone);
            Transform arm = Group(side < 0 ? "Left claw arm" : "Right claw arm", beast, new Vector3(side * .28f, 1.7f, 0));
            Beam("Upper arm", arm, Vector3.zero, new Vector3(side * .37f, -.45f, .1f), .12f, iron);
            Beam("Long forearm", arm, new Vector3(side * .37f, -.45f, .1f), new Vector3(side * .4f, -.95f, .4f), .075f, bone);
            for (int k = 0; k < 3; k++)
                Beam("Claw finger", arm, new Vector3(side * .4f + k * .06f, -.95f, .4f), new Vector3(side * .4f + k * .06f, -1.18f, .65f), .028f, bone);
            for (int k = 0; k < 4; k++)
                Beam("Exposed ribs", beast, new Vector3(side * .03f, 1.65f - k * .13f, .17f), new Vector3(side * (.25f - k * .025f), 1.57f - k * .13f, .15f), .035f, bone);
        }

        Light light = beast.gameObject.AddComponent<Light>();
        light.color = new Color(.8f, .12f, .05f);
        light.range = 3;
        light.intensity = .8f;
        return beast.gameObject;
    }

    public GameObject Pit(Transform root, float z)
    {
        Transform pit = Group("Spike oubliette", root, new Vector3(0, 0, z));
        Part("Pit bottom", pit, new Vector3(0, -4.5f, 0), new Vector3(3, .2f, 4), basalt);
        foreach (int side in new[]{-1, 1})
        {
            Part("Shaft side", pit, new Vector3(side * 1.5f, -2.25f, 0), new Vector3(.2f, 4.5f, 4), basalt);
            Part("Shaft end", pit, new Vector3(0, -2.25f, side * 2), new Vector3(3, 4.5f, .2f), basalt);
        }

        for (int x = 0; x < 6; x++)
            for (int k = 0; k < 8; k++)
                Spike(pit, new Vector3(-1.2f + x * .48f, -4.4f, -1.7f + k * .48f), new Vector3(.24f, .85f + ((x + k) % 3) * .15f, .24f), brass);
        Light light = pit.gameObject.AddComponent<Light>();
        light.color = new Color(.65f, .18f, .08f);
        light.range = 7;
        light.intensity = 1.2f;
        return pit.gameObject;
    }

    void OnDestroy()
    {
        foreach (Material m in owned)
            Destroy(m);
        if (spike != null)
            Destroy(spike);
    }
}
