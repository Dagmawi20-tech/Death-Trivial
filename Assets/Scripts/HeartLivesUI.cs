using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Animated replacement for the old "Lives: 3" label.
// Add to the same GameObject as RiddleUI (RiddleUI will add it automatically).
// Uses generated heart sprites by default, so no asset import is required.
// Later you can assign your own Sprite on this component in the Inspector.
public class HeartLivesUI : MonoBehaviour
{
    [Header("HUD Visibility")]
    [Tooltip("Turn on to display the three animated hearts. Turn off to use the original Lives counter.")]
    public bool showHearts = false;

    [Tooltip("Show the original Lives: 3 text when hearts are hidden.")]
    public bool showLivesTextWhenHidden = true;

    [Header("Optional - replace with a heart asset later")]
    public Sprite heartSprite;

    [Header("Appearance")]
    public Color heartColor = new Color(0.95f, 0.12f, 0.22f, 1f);
    public Color emptyHeartColor = new Color(0.25f, 0.10f, 0.14f, 0.32f);
    [Range(0f, 1f)] public float heartbeatStrength = 0.10f;
    [Range(0.2f, 1.5f)] public float heartbeatSpeed = 0.85f;

    const int MaxHearts = 3;
    readonly Image[] filled = new Image[MaxHearts];
    readonly Coroutine[] lossAnimations = new Coroutine[MaxHearts];
    readonly bool[] vanishing = new bool[MaxHearts];
    readonly Vector2[] homePositions = new Vector2[MaxHearts];

    Sprite generatedSprite;
    Texture2D generatedTexture;
    int currentLives = MaxHearts;
    Canvas hudCanvas;
    RiddleUI riddleUI;

    void Awake()
    {
        riddleUI = GetComponent<RiddleUI>();
        BuildHUD();
        SetLives(MaxHearts, false);
    }

    // This keeps the runtime Canvas and original lives label in sync.
    // It works even if RiddleUI automatically added this component.
    void RefreshHUDVisibility()
    {
        if (hudCanvas != null)
            hudCanvas.enabled = showHearts;

        if (riddleUI != null && riddleUI.livesText != null)
        {
            bool showOldCounter = !showHearts && showLivesTextWhenHidden;
            riddleUI.livesText.enabled = showOldCounter;
            if (showOldCounter)
                riddleUI.livesText.text = "Lives: " + currentLives;
        }
    }

    // Called from RiddleUI whenever lives change.
    public void SetLives(int newLives, bool animateLoss)
    {
        newLives = Mathf.Clamp(newLives, 0, MaxHearts);
        int previousLives = currentLives;
        currentLives = newLives;

        for (int i = 0; i < MaxHearts; i++)
        {
            if (filled[i] == null) continue;

            if (lossAnimations[i] != null)
            {
                StopCoroutine(lossAnimations[i]);
                lossAnimations[i] = null;
            }

            vanishing[i] = false;
            filled[i].rectTransform.anchoredPosition = homePositions[i];
            filled[i].rectTransform.localScale = Vector3.one;
            filled[i].color = heartColor;

            if (i < newLives)
            {
                filled[i].enabled = true;
            }
            else if (animateLoss && i >= newLives && i < previousLives)
            {
                filled[i].enabled = true;
                vanishing[i] = true;
                lossAnimations[i] = StartCoroutine(AnimateLostHeart(i));
            }
            else
            {
                filled[i].enabled = false;
            }
        }

        RefreshHUDVisibility();
    }

    // A soft double heartbeat when the player still owns the heart.
    void Update()
    {
        // Live Inspector changes update the HUD during Play mode.
        RefreshHUDVisibility();
        if (!showHearts) return;

        for (int i = 0; i < MaxHearts; i++)
        {
            if (filled[i] == null || !filled[i].enabled || vanishing[i])
                continue;

            float cycle = Mathf.Repeat(
                Time.unscaledTime * heartbeatSpeed + i * 0.025f, 1f);

            float firstBeat = Mathf.Exp(
                -Mathf.Pow((cycle - 0.12f) * 22f, 2f));
            float secondBeat = Mathf.Exp(
                -Mathf.Pow((cycle - 0.31f) * 25f, 2f));

            float scale = 1f + heartbeatStrength *
                (firstBeat + 0.65f * secondBeat);

            filled[i].rectTransform.localScale = Vector3.one * scale;
        }
    }

    IEnumerator AnimateLostHeart(int index)
    {
        Image image = filled[index];
        RectTransform rect = image.rectTransform;

        const float duration = 0.60f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // First an alarming pop, then the heart falls away and vanishes.
            float scale = t < 0.24f
                ? Mathf.Lerp(1f, 1.46f, t / 0.24f)
                : Mathf.Lerp(1.46f, 0.07f, (t - 0.24f) / 0.76f);

            rect.localScale = Vector3.one * scale;
            rect.anchoredPosition = homePositions[index] +
                Vector2.up * Mathf.SmoothStep(0f, 30f, t);

            Color tint = heartColor;
            tint.a *= 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01((t - 0.22f) / 0.78f));
            image.color = tint;

            yield return null;
        }

        image.enabled = false;
        rect.anchoredPosition = homePositions[index];
        rect.localScale = Vector3.one;
        image.color = heartColor;
        vanishing[index] = false;
        lossAnimations[index] = null;
    }

    void BuildHUD()
    {
        GameObject canvasObject = new GameObject(
            "Animated Hearts HUD (runtime)",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        hudCanvas = canvas;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250; // Above normal HUD, below death fade.

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GameObject group = new GameObject("Heart row", typeof(RectTransform));
        RectTransform row = group.GetComponent<RectTransform>();
        row.SetParent(canvasObject.transform, false);
        row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
        row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(56f, -42f);
        row.sizeDelta = new Vector2(290f, 90f);

        Sprite sprite = heartSprite;
        if (sprite == null)
        {
            generatedSprite = CreateHeartSprite();
            sprite = generatedSprite;
        }

        for (int i = 0; i < MaxHearts; i++)
        {
            Vector2 position = new Vector2(40f + 86f * i, -43f);
            homePositions[i] = position;

            Image empty = MakeImage("Heart " + (i + 1) + " (empty)",
                row, sprite, position, 75f);
            empty.color = emptyHeartColor;

            filled[i] = MakeImage("Heart " + (i + 1) + " (full)",
                row, sprite, position, 71f);
            filled[i].color = heartColor;
        }
    }

    static Image MakeImage(string name, RectTransform parent, Sprite sprite,
        Vector2 position, float size)
    {
        GameObject item = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));

        RectTransform rect = item.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = position;

        Image image = item.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // Create a clean, antialiased heart silhouette without external assets.
    static bool IsInsideHeart(float x, float y)
    {
        float a = x * x + y * y - 1f;
        return (a * a * a - x * x * y * y * y) <= 0f;
    }

    Sprite CreateHeartSprite()
    {
        const int size = 96;
        const int samplesPerAxis = 3;
        const int totalSamples = samplesPerAxis * samplesPerAxis;

        generatedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        generatedTexture.name = "Generated UI Heart";
        generatedTexture.wrapMode = TextureWrapMode.Clamp;
        generatedTexture.filterMode = FilterMode.Bilinear;

        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int covered = 0;

            for (int sy = 0; sy < samplesPerAxis; sy++)
            for (int sx = 0; sx < samplesPerAxis; sx++)
            {
                float u = (x + (sx + 0.5f) / samplesPerAxis) / size;
                float v = (y + (sy + 0.5f) / samplesPerAxis) / size;
                float heartX = (u - 0.5f) * 2.9f;
                float heartY = (v - 0.5f) * 2.9f;

                if (IsInsideHeart(heartX, heartY))
                    covered++;
            }

            byte alpha = (byte)Mathf.RoundToInt(
                255f * covered / totalSamples);
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }

        generatedTexture.SetPixels32(pixels);
        generatedTexture.Apply();

        return Sprite.Create(generatedTexture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f), 100f);
    }

    void OnDestroy()
    {
        if (generatedSprite != null) Destroy(generatedSprite);
        if (generatedTexture != null) Destroy(generatedTexture);
    }
}
