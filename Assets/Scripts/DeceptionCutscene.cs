using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Screen-space Oath Keeper subtitles.
// The existing 3 TMP objects and panel can remain in the scene, but this script
// draws a guaranteed-visible overlay above DungeonJourney's sorting-order-1000 fade.
// Attach to the GameManager alongside RiddleUI, just as before.
public class DeceptionCutscene : MonoBehaviour
{
    [Header("Existing UI (optional - safe to leave connected)")]
    public GameObject cutscenePanel;
    public TMP_Text subtitleLine1;
    public TMP_Text subtitleLine2;
    public TMP_Text subtitleBoy;

    [Header("Oath Keeper voice - keep your FIRST preview")]
    public AudioClip oathKeeperVoice;
    [Range(0f, 1f)] public float voiceVolume = 0.9f;

    [Header("Editable dialogue")]
    [TextArea(1, 3)] public string firstLine = "THE ANGELS HAVE FORSAKEN YOU...";
    [TextArea(1, 3)] public string secondLine = "RETURN TO YOUR FIRST SIN,";
    public string finalWord = "BOY!";

    [Header("Subtitle timing (seconds from beginning of WAV)")]
    [Min(0f)] public float line1Start = 0.35f;
    [Min(0.1f)] public float line1TypingTime = 4.4f;
    [Min(0f)] public float line2Start = 5.35f;
    [Min(0.1f)] public float line2TypingTime = 3.1f;
    [Min(0f)] public float boyStart = 9.35f;
    [Min(0f)] public float extraHoldAfterVoice = 0.5f;

    [Header("Final BOY! effect")]
    [Min(0.1f)] public float riseDuration = 0.55f;
    [Min(0f)] public float riseDistance = 85f;
    [Min(1f)] public float largeScale = 1.5f;
    [Range(0f, 24f)] public float shakePixels = 10f;
    public Color subtitleColor = new Color(1f, 0.92f, 0.82f, 1f);
    public Color boyColor = new Color(1f, 0.18f, 0.15f, 1f);
    public bool playRisingSting = true;

    AudioSource voiceSource;
    AudioClip generatedSting;
    GameObject subtitleOverlay;
    TextMeshProUGUI visibleLine1;
    TextMeshProUGUI visibleLine2;
    TextMeshProUGUI visibleBoy;
    Vector2 boyPosition;
    Vector3 boyBaseScale;
    bool isPlaying;

    // The UI is now generated automatically. Only the voice is required.
    // Existing RiddleUI calls CanPlay and PlaySequence without any changes.
    public bool CanPlay => oathKeeperVoice != null;

    void Awake()
    {
        voiceSource = gameObject.AddComponent<AudioSource>();
        voiceSource.playOnAwake = false;
        voiceSource.loop = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.volume = voiceVolume;

        // Hide the old panel so it cannot conflict with the new overlay.
        // Leave it and its serialized references in the scene; no re-wiring.
        if (cutscenePanel != null && cutscenePanel != gameObject)
            cutscenePanel.SetActive(false);

        BuildSubtitleOverlay();
    }

    void BuildSubtitleOverlay()
    {
        if (subtitleOverlay != null) return;

        // This is an independent ROOT Canvas, not a child of the old UI Canvas.
        // DungeonJourney's fade is on sorting order 1000.
        subtitleOverlay = new GameObject(
            "Oath Keeper Subtitles (runtime)",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        Canvas canvas = subtitleOverlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = subtitleOverlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Opaque darkness makes the white and red subtitles unmistakable.
        GameObject backdrop = new GameObject(
            "Black cutscene background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        backdrop.transform.SetParent(subtitleOverlay.transform, false);
        RectTransform backgroundRect = backdrop.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;
        Image backgroundImage = backdrop.GetComponent<Image>();
        backgroundImage.color = new Color(0.012f, 0.008f, 0.018f, 1f);
        backgroundImage.raycastTarget = false;

        // Reuse the font asset already chosen in the Inspector if possible.
        TMP_FontAsset font = null;
        if (subtitleLine1 != null) font = subtitleLine1.font;
        if (font == null && subtitleLine2 != null) font = subtitleLine2.font;
        if (font == null && subtitleBoy != null) font = subtitleBoy.font;
        if (font == null) font = TMP_Settings.defaultFontAsset;

        visibleLine1 = MakeSubtitle("Line 1 - visible",
            font, new Vector2(0f, 135f), new Vector2(1700f, 140f), 58f, false);
        visibleLine2 = MakeSubtitle("Line 2 - visible",
            font, new Vector2(0f, 20f), new Vector2(1700f, 140f), 62f, false);
        visibleBoy = MakeSubtitle("BOY - visible",
            font, new Vector2(0f, -130f), new Vector2(1500f, 250f), 145f, true);

        boyPosition = visibleBoy.rectTransform.anchoredPosition;
        boyBaseScale = visibleBoy.rectTransform.localScale;

        subtitleOverlay.SetActive(false);
        Debug.Log("[Oath Keeper] Created subtitle overlay on Canvas order 2000 (above dungeon fade).");
    }

    TextMeshProUGUI MakeSubtitle(string name, TMP_FontAsset font,
        Vector2 position, Vector2 size, float fontSize, bool bold)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(subtitleOverlay.transform, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = fontSize;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        label.raycastTarget = false;
        label.color = bold ? boyColor : subtitleColor;
        label.text = "";
        return label;
    }

    public IEnumerator PlaySequence()
    {
        if (!CanPlay)
        {
            Debug.LogWarning("[Oath Keeper] Assign the first voice preview to Oath Keeper Voice on GameManager.");
            yield break;
        }

        if (isPlaying) yield break;
        if (subtitleOverlay == null) BuildSubtitleOverlay();

        isPlaying = true;
        if (cutscenePanel != null && cutscenePanel != gameObject)
            cutscenePanel.SetActive(false);

        subtitleOverlay.SetActive(true);
        // Use direct text updates; they work even when TextMeshPro hasn't
        // generated a character mesh before the first rendered frame.
        visibleLine1.text = "";
        visibleLine2.text = "";
        visibleBoy.text = "";
        visibleLine1.color = subtitleColor;
        visibleLine2.color = subtitleColor;
        visibleBoy.color = boyColor;
        visibleBoy.alpha = 0f;

        RectTransform boyRect = visibleBoy.rectTransform;
        boyRect.anchoredPosition = boyPosition;
        boyRect.localScale = boyBaseScale;

        voiceSource.Stop();
        voiceSource.volume = voiceVolume;
        voiceSource.clip = oathKeeperVoice;
        voiceSource.Play();

        bool stingPlayed = false;
        float elapsed = 0f;
        float finishAt = Mathf.Max(
            oathKeeperVoice.length + extraHoldAfterVoice,
            boyStart + Mathf.Max(0.1f, riseDuration) + 0.65f);

        Debug.Log("[Oath Keeper] Voice AND visible subtitles started.");
        while (elapsed < finishAt)
        {
            elapsed += Time.unscaledDeltaTime;

            RevealText(visibleLine1, firstLine, elapsed, line1Start, line1TypingTime);
            RevealText(visibleLine2, secondLine, elapsed, line2Start, line2TypingTime);

            if (elapsed >= boyStart)
            {
                if (!stingPlayed)
                {
                    stingPlayed = true;
                    visibleBoy.text = finalWord;
                    if (playRisingSting)
                    {
                        if (generatedSting == null) generatedSting = MakeRisingSting();
                        voiceSource.PlayOneShot(generatedSting, 0.26f);
                    }
                }
                AnimateBoyFrame(boyRect, elapsed - boyStart);
            }

            yield return null;
        }

        StopAndHide();
    }

    static void RevealText(TMP_Text label, string fullText, float elapsed,
        float start, float duration)
    {
        if (fullText == null) fullText = "";
        if (elapsed < start)
        {
            if (label.text.Length != 0) label.text = "";
            return;
        }
        int count = Mathf.Clamp(
            Mathf.CeilToInt(fullText.Length *
                Mathf.Clamp01((elapsed - start) / Mathf.Max(0.1f, duration))),
            0, fullText.Length);
        // Simpler and safer than maxVisibleCharacters with a stale TMP mesh.
        if (label.text.Length != count)
            label.text = fullText.Substring(0, count);
    }

    void AnimateBoyFrame(RectTransform rect, float seconds)
    {
        float t = Mathf.Clamp01(seconds / Mathf.Max(0.1f, riseDuration));
        float ease = 1f - Mathf.Pow(1f - t, 3f);
        float pop = t < 0.65f
            ? Mathf.Lerp(0.35f, largeScale * 1.18f,
                1f - Mathf.Pow(1f - t / 0.65f, 3f))
            : Mathf.Lerp(largeScale * 1.18f, largeScale,
                (t - 0.65f) / 0.35f);

        rect.localScale = boyBaseScale * pop;
        float shake = shakePixels * (1f - ease);
        rect.anchoredPosition = boyPosition +
            Vector2.down * (riseDistance * (1f - ease)) +
            new Vector2(Mathf.Sin(seconds * 88f) * shake,
                        Mathf.Cos(seconds * 73f) * shake * 0.55f);

        visibleBoy.alpha = Mathf.Clamp01(t * 5f);
        visibleBoy.color = Color.Lerp(subtitleColor, boyColor, ease);
    }

    // Allows a quick test without replaying three riddles:
    // Enter Play mode, click GameManager, then in the DeceptionCutscene
    // component's context menu choose "TEST - Play Oath Keeper Subtitles".
    [ContextMenu("TEST - Play Oath Keeper Subtitles")]
    public void TestSubtitles()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[Oath Keeper] Enter Play mode before using the TEST action.");
            return;
        }
        if (!isPlaying) StartCoroutine(PlaySequence());
    }

    public void StopAndHide()
    {
        isPlaying = false;
        if (voiceSource != null) voiceSource.Stop();
        if (subtitleOverlay != null) subtitleOverlay.SetActive(false);
        if (cutscenePanel != null && cutscenePanel != gameObject)
            cutscenePanel.SetActive(false);

        if (visibleBoy != null)
        {
            visibleBoy.rectTransform.anchoredPosition = boyPosition;
            visibleBoy.rectTransform.localScale = boyBaseScale;
            visibleBoy.alpha = 0f;
        }
    }

    AudioClip MakeRisingSting()
    {
        const int sampleRate = 22050;
        const float seconds = 0.85f;
        int count = Mathf.CeilToInt(seconds * sampleRate);
        float[] samples = new float[count];
        System.Random random = new System.Random(4137);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / sampleRate;
            float u = t / seconds;
            float noise = (float)random.NextDouble() * 2f - 1f;
            float sweep = Mathf.Sin(2f * Mathf.PI * (45f * t + 120f * t * t));
            float envelope = Mathf.Sin(u * Mathf.PI) * (0.35f + 0.65f * u);
            samples[i] = Mathf.Clamp(
                envelope * (0.3f * sweep + 0.16f * noise), -0.6f, 0.6f);
        }
        AudioClip clip = AudioClip.Create(
            "Oath Keeper - rising sting", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void OnDestroy()
    {
        if (generatedSting != null) Destroy(generatedSting);
        if (subtitleOverlay != null) Destroy(subtitleOverlay);
    }
}
