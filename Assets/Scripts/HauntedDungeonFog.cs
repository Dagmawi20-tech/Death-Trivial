using UnityEngine;

// Simple, adjustable distance fog for the Death Trivial dungeon.
// Attach this to the existing GameManager; no dungeon scripts need editing.
public class HauntedDungeonFog : MonoBehaviour
{
    [Header("Dungeon Fog")]
    [Tooltip("Turn distance fog on or off during Play mode.")]
    public bool enableFog = true;

    [Tooltip("Dark blue-grey works well with the golden portal light.")]
    public Color fogColor = new Color(0.055f, 0.075f, 0.09f);

    [Range(0f, 15f)]
    [Tooltip("Fog starts appearing this many metres from the camera.")]
    public float fogStartDistance = 3f;

    [Range(12f, 70f)]
    [Tooltip("Fog reaches its maximum here. Lower values mean thicker-looking fog.")]
    public float fogEndDistance = 32f;

    // Remember the scene settings so this component doesn't leave them changed.
    bool previousFog;
    Color previousColor;
    FogMode previousMode;
    float previousStartDistance;
    float previousEndDistance;
    float previousDensity;
    bool settingsSaved;
    bool appliedEnabled;
    Color appliedColor;
    float appliedStartDistance;
    float appliedEndDistance;

    void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        previousFog = RenderSettings.fog;
        previousColor = RenderSettings.fogColor;
        previousMode = RenderSettings.fogMode;
        previousStartDistance = RenderSettings.fogStartDistance;
        previousEndDistance = RenderSettings.fogEndDistance;
        previousDensity = RenderSettings.fogDensity;
        settingsSaved = true;

        ApplyFog();
    }

    // Keep inspector values valid, without changing scene settings in edit mode.
    void OnValidate()
    {
        fogStartDistance = Mathf.Max(0f, fogStartDistance);
        fogEndDistance = Mathf.Max(fogStartDistance + 1f, fogEndDistance);
    }

    // Only reapply when an Inspector setting changes during Play mode.
    void Update()
    {
        if (!settingsSaved)
            return;

        if (enableFog != appliedEnabled || fogColor != appliedColor ||
            !Mathf.Approximately(fogStartDistance, appliedStartDistance) ||
            !Mathf.Approximately(fogEndDistance, appliedEndDistance))
        {
            ApplyFog();
        }
    }

    void ApplyFog()
    {
        if (!Application.isPlaying || !settingsSaved)
            return;

        RenderSettings.fog = enableFog;
        if (enableFog)
        {
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = fogStartDistance;
            RenderSettings.fogEndDistance = Mathf.Max(
                fogStartDistance + 1f, fogEndDistance);
        }

        appliedEnabled = enableFog;
        appliedColor = fogColor;
        appliedStartDistance = fogStartDistance;
        appliedEndDistance = fogEndDistance;
    }

    void OnDisable()
    {
        RestoreFog();
    }

    void OnDestroy()
    {
        RestoreFog();
    }

    void RestoreFog()
    {
        if (!settingsSaved)
            return;

        RenderSettings.fog = previousFog;
        RenderSettings.fogColor = previousColor;
        RenderSettings.fogMode = previousMode;
        RenderSettings.fogStartDistance = previousStartDistance;
        RenderSettings.fogEndDistance = previousEndDistance;
        RenderSettings.fogDensity = previousDensity;
        settingsSaved = false;
    }
}
