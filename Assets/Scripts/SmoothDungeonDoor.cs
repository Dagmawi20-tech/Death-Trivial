using UnityEngine;

// A heavy stone door eases up into its lintel and settles closed again.
public class SmoothDungeonDoor : MonoBehaviour
{
    Vector3 closed;
    float amount, target;
    Collider[] colliders;
    bool[] originallyEnabled;
    bool initialized;
    public bool IsOpen => amount > .99f;
    public bool Opening => target > .5f;
    public static SmoothDungeonDoor For(GameObject door)
    {
        var motion = door.GetComponent<SmoothDungeonDoor>();
        if (motion == null)
            motion = door.AddComponent<SmoothDungeonDoor>();
        motion.Initialize();
        return motion;
    }

    void Initialize()
    {
        if (initialized)
            return;
        initialized = true;
        closed = transform.localPosition;
        colliders = GetComponentsInChildren<Collider>();
        originallyEnabled = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
            originallyEnabled[i] = colliders[i].enabled;
    }

    public void Open()
    {
        Initialize();
        gameObject.SetActive(true);
        target = 1;
    }

    public void Close(bool instantly = false)
    {
        Initialize();
        gameObject.SetActive(true);
        target = 0;
        if (instantly)
        {
            amount = 0;
            Apply();
        }
    }

    void Update()
    {
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime / 1.25f);
        Apply();
    }

    void Apply()
    {
        float eased = amount * amount * (3 - 2 * amount);
        transform.localPosition = closed + Vector3.up * (3.3f * eased);
        // The animated slab itself retains collision until it is above head height.
        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null)
                colliders[i].enabled = originallyEnabled[i] && amount < .98f;
    }
}
