using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Attach to the SAME GameObject as RiddleUI (GameManager).
// Creates a runtime menu. BETA VERSION is the only playable mode.
// The "lobby" is the existing first dungeon chamber, not a second scene.
[DefaultExecutionOrder(1000)]
public class DeathTrivialMainMenu : MonoBehaviour
{
    [Header("Startup")]
    [Tooltip("Disable to launch straight into the game, as it worked before.")]
    public bool showMenuOnStart = true;

    [Header("Editable Menu Labels")]
    public string gameTitle = "DEATH TRIVIAL";
    public string subtitle = "EVERY ANSWER HAS A CONSEQUENCE";
    public string betaLabel = "BETA VERSION";
    public string offlineLabel = "OFFLINE";
    public string onlineLabel = "ONLINE";
    public string multiplayerLabel = "MULTIPLAYER";

    [Header("Dream Awakening")]
    [Range(1f, 8f)] public float wakeUpDuration = 3.6f;
    [Range(0.1f, 2f)] public float menuFadeToBlackTime = 0.6f;
    [Range(0f, 2f)] public float dreamBlackHold = 0.4f;
    [Range(0.1f, 1.4f)] public float initialCameraDrop = 0.85f;
    [Range(0f, 35f)] public float initialHeadTilt = 18f;
    public AudioClip optionalWakeUpSound;

    [Header("Dream Wake-Up Blur (URP)")]
    [Tooltip("Temporarily blur the dungeon while the character wakes up. Automatically clears before movement returns.")]
    public bool enableDreamBlur = true;
    [Tooltip("How strongly blurred the first glimpse of the chamber looks.")]
    [Range(0f, 1f)] public float dreamBlurStrength = 1f;
    [Tooltip("Fraction of the wake-up animation by which vision is fully clear. 0.85 means 85% through.")]
    [Range(0.2f, 1f)] public float dreamBlurClearBy = 0.85f;
    [Tooltip("Higher focal length gives a stronger, dreamier near-focus blur.")]
    [Range(20f, 120f)] public float dreamBlurFocalLength = 85f;
    [Tooltip("Lower f-stop = more blur. 1.2 is intentionally dreamlike.")]
    [Range(1f, 8f)] public float dreamBlurAperture = 1.2f;

    [Header("Beta Entrance - Flashbang")]
    [Tooltip("One brief white burst, not a repeated strobe.")]
    [Range(0.05f, 0.5f)] public float whiteFlashHold = 0.16f;
    [Tooltip("Uses Menu Fade To Black Time above for the white-to-black transition.")]
    public bool playFlashSound = true;
    [Range(0f, 0.5f)] public float flashSoundVolume = 0.22f;
    [Tooltip("Optional real sound asset. If empty, a quiet generated effect is used.")]
    public AudioClip optionalFlashSound;

    [Header("Oath Keeper - Welcome To Beta")]
    [Tooltip("Assign the INTRO voice saying the laugh and WELCOME, BOY! Not the deception dialogue.")]
    public AudioClip oathKeeperWelcomeVoice;
    [Range(0f, 1f)] public float oathKeeperVolume = 0.90f;
    [Tooltip("Delay after the wake-up camera starts, in seconds.")]
    [Range(0f, 2f)] public float voiceStartIntoWake = 0.45f;
    [Range(0f, 2f)] public float holdAfterVoice = 0.25f;

    [Header("Menu Appearance")]
    public Color backgroundColor = new Color(0.055f, 0.045f, 0.06f, 1f);
    public Color accentColor = new Color(0.84f, 0.66f, 0.38f, 1f);

    enum MenuState { Menu, Waking, Playing }
    MenuState state = MenuState.Menu;

    RiddleUI riddleUI;
    PlayerMovement playerMovement;
    MouseLook mouseLook;
    ClueInspection clueInspection;
    Transform cameraTransform;

    GameObject menuCanvasObject;
    GameObject menuPage;
    Image blackFade;
    Button betaButton;
    AudioSource wakeAudio;
    AudioSource welcomeAudio;
    AudioClip generatedFlashClip;
    Vector3 initialViewPosition;
    Quaternion initialViewRotation;
    bool cameraPoseAdjusted;

    // Temporary URP volume: only exists during the Beta wake-up.
    GameObject dreamBlurObject;
    Volume dreamBlurVolume;
    VolumeProfile dreamBlurProfile;
    UniversalAdditionalCameraData dreamCameraData;
    bool previousPostProcessing;
    LayerMask previousVolumeLayerMask;
    bool cameraSettingsChanged;

    // Readable by other scripts if we later decide to add more menu states.
    public bool IsBlockingGameplay => showMenuOnStart && state != MenuState.Playing;

    void Awake()
    {
        if (!showMenuOnStart)
        {
            state = MenuState.Playing;
            return;
        }

        riddleUI = GetComponent<RiddleUI>();
        if (riddleUI == null)
        {
            Debug.LogError("[Death Trivial Menu] Attach this script to GameManager with RiddleUI.");
            enabled = false;
            return;
        }

        playerMovement = riddleUI.playerMovement;
        mouseLook = riddleUI.mouseLook;
        clueInspection = riddleUI.clueInspection;
        if (mouseLook != null)
            cameraTransform = mouseLook.transform;

        BuildMainMenu();
    }

    // Runs after RiddleUI.Start, so the original first room has been generated.
    void Start()
    {
        if (!showMenuOnStart || riddleUI == null)
            return;

        FreezeGameplay();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // The existing riddle UI and clue script should not accept Q/I
        // while the player is looking at the main menu.
        riddleUI.enabled = false;
        if (clueInspection != null) clueInspection.enabled = false;
    }

    void LateUpdate()
    {
        if (!IsBlockingGameplay)
            return;

        // RiddleUI or another component may try to re-enable movement.
        // The menu remains in control until the awakening is complete.
        FreezeGameplay();

        if (state == MenuState.Menu)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void FreezeGameplay()
    {
        if (playerMovement != null) playerMovement.enabled = false;
        if (mouseLook != null) mouseLook.enabled = false;
    }

    void ReleaseGameplay()
    {
        if (riddleUI != null) riddleUI.enabled = true;
        if (clueInspection != null) clueInspection.enabled = true;
        if (playerMovement != null) playerMovement.enabled = true;
        if (mouseLook != null) mouseLook.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void BuildMainMenu()
    {
        menuCanvasObject = new GameObject("DEATH TRIVIAL - Main Menu (runtime)",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        menuCanvasObject.transform.SetParent(transform, false);

        Canvas canvas = menuCanvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2500; // Higher than the death fade (1000).

        CanvasScaler scaler = menuCanvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // Usually the existing riddle UI already has an EventSystem.
        // Create one only when the scene has none, so buttons still work.
        if (EventSystem.current == null &&
            FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventObject = new GameObject(
                "Main Menu EventSystem (runtime)",
                typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(menuCanvasObject.transform, false);
        }

        menuPage = MakePanel("Menu Page", menuCanvasObject.transform,
            backgroundColor, true);

        // A restrained gothic look using only built-in UI shapes.
        MakeRect("Top gold hairline", menuPage.transform,
            new Vector2(0f, 455f), new Vector2(680f, 2f),
            new Color(accentColor.r, accentColor.g, accentColor.b, 0.68f));
        MakeRect("Bottom gold hairline", menuPage.transform,
            new Vector2(0f, -428f), new Vector2(680f, 2f),
            new Color(accentColor.r, accentColor.g, accentColor.b, 0.3f));

        MakeText("Game Title", menuPage.transform, gameTitle,
            new Vector2(0f, 325f), new Vector2(1400f, 155f),
            111, accentColor, FontStyles.Bold);
        MakeText("Tagline", menuPage.transform, subtitle,
            new Vector2(0f, 216f), new Vector2(1300f, 65f),
            27, new Color(0.78f, 0.76f, 0.70f), FontStyles.Normal);
        MakeText("Choose", menuPage.transform, "CHOOSE YOUR FATE",
            new Vector2(0f, 128f), new Vector2(620f, 65f),
            31, new Color(0.92f, 0.88f, 0.81f), FontStyles.Bold);

        betaButton = MakeOptionButton(betaLabel, 18f, true);
        betaButton.onClick.AddListener(OnBetaClicked);
        MakeOptionButton(offlineLabel + "   -   LOCKED", -92f, false);
        MakeOptionButton(onlineLabel + "   -   LOCKED", -202f, false);
        MakeOptionButton(multiplayerLabel + "   -   LOCKED", -312f, false);

        MakeText("Coming Soon Note", menuPage.transform,
            "OTHER MODES COMING SOON   |   BETA BUILD",
            new Vector2(0f, -467f), new Vector2(1100f, 48f),
            21, new Color(0.61f, 0.56f, 0.53f), FontStyles.Normal);

        // Drawn LAST, above the whole menu. Used for the dream transition.
        GameObject fadeObject = MakePanel("Dream Fade", menuCanvasObject.transform,
            new Color(0.015f, 0.009f, 0.015f, 0f), true);
        blackFade = fadeObject.GetComponent<Image>();
        fadeObject.SetActive(false);

        wakeAudio = gameObject.AddComponent<AudioSource>();
        wakeAudio.playOnAwake = false;
        wakeAudio.loop = false;
        wakeAudio.spatialBlend = 0f;

        // Separate channel: flash/wake sounds never interrupt the Oath Keeper.
        welcomeAudio = gameObject.AddComponent<AudioSource>();
        welcomeAudio.playOnAwake = false;
        welcomeAudio.loop = false;
        welcomeAudio.spatialBlend = 0f;
        welcomeAudio.volume = oathKeeperVolume;

        // Prepare the fallback flash sound BEFORE the button is clicked,
        // so generating its samples cannot delay the transition.
        if (playFlashSound && optionalFlashSound == null)
            generatedFlashClip = MakeQuietFlashSound();
    }

    GameObject MakePanel(string name, Transform parent, Color color, bool stretch)
    {
        GameObject obj = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        if (stretch)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return obj;
    }

    GameObject MakeRect(string name, Transform parent,
        Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return obj;
    }

    TextMeshProUGUI MakeText(string name, Transform parent, string value,
        Vector2 position, Vector2 size, float fontSize, Color color,
        FontStyles style)
    {
        GameObject obj = new GameObject(name,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = value;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.enableWordWrapping = false;
        tmp.raycastTarget = false;
        return tmp;
    }

    Button MakeOptionButton(string title, float y, bool available)
    {
        Color face = available
            ? new Color(0.30f, 0.22f, 0.17f, 1f)
            : new Color(0.11f, 0.105f, 0.12f, 1f);
        Color textColor = available
            ? new Color(1f, 0.91f, 0.75f, 1f)
            : new Color(0.54f, 0.52f, 0.54f, 1f);

        GameObject obj = MakeRect(title + " Button", menuPage.transform,
            new Vector2(0f, y), new Vector2(560f, 84f), face);

        Image image = obj.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.interactable = available;

        ColorBlock block = button.colors;
        block.normalColor = Color.white;
        block.highlightedColor = new Color(1.18f, 1.11f, 0.95f);
        block.pressedColor = new Color(0.75f, 0.7f, 0.65f);
        block.selectedColor = Color.white;
        block.disabledColor = Color.white;
        block.colorMultiplier = 1f;
        button.colors = block;

        MakeText("Label", obj.transform, title,
            Vector2.zero, new Vector2(550f, 75f),
            available ? 37 : 29, textColor,
            available ? FontStyles.Bold : FontStyles.Normal);
        return button;
    }

    public void OnBetaClicked()
    {
        if (state != MenuState.Menu || !showMenuOnStart)
            return;

        // This executes DIRECTLY in the UI Button's click callback.
        // Do not wait for a coroutine, fade, or animation before the flash.
        state = MenuState.Waking;
        if (betaButton != null) betaButton.interactable = false;
        FreezeGameplay();

        // Visual and sound begin together on the click, before any yield.
        blackFade.gameObject.SetActive(true);
        blackFade.transform.SetAsLastSibling(); // In front of the menu.
        SetTransitionColor(Color.white, 1f);

        if (playFlashSound && wakeAudio != null)
        {
            AudioClip clip = optionalFlashSound != null
                ? optionalFlashSound : generatedFlashClip;
            if (clip != null)
                wakeAudio.PlayOneShot(clip, flashSoundVolume);
        }

        // Layout is ready for the next render; no initial fade or delay.
        Canvas.ForceUpdateCanvases();
        StartCoroutine(PlayDreamAwakening());
    }

    IEnumerator PlayDreamAwakening()
    {
        // Step 1: the flash and sound ALREADY started in OnBetaClicked().
        // Hold the white screen briefly so the player can see it.
        yield return new WaitForSecondsRealtime(whiteFlashHold);
        menuPage.SetActive(false); // The old menu cannot show through the transition.

        // Step 2: white rapidly drains into black before the nightmare begins.
        float elapsed = 0f;
        Color nightmareBlack = new Color(0.012f, 0.009f, 0.016f, 1f);
        float fadeTime = Mathf.Max(0.05f, menuFadeToBlackTime);
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeTime));
            SetTransitionColor(Color.Lerp(Color.white, nightmareBlack, t), 1f);
            yield return null;
        }
        SetTransitionColor(Color.black, 1f);

        // The existing chamber is our Beta lobby. Position the player safely.
        if (playerMovement != null && riddleUI.respawnPoint != null)
        {
            Transform player = playerMovement.transform;
            CharacterController controller =
                playerMovement.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.SetPositionAndRotation(
                riddleUI.respawnPoint.position, riddleUI.respawnPoint.rotation);
            if (controller != null) controller.enabled = true;
        }

        Vector3 normalCameraPosition = Vector3.zero;
        Quaternion normalCameraRotation = Quaternion.identity;
        if (cameraTransform != null)
        {
            normalCameraPosition = cameraTransform.localPosition;
            normalCameraRotation = cameraTransform.localRotation;
            initialViewPosition = normalCameraPosition;
            initialViewRotation = normalCameraRotation;
            cameraPoseAdjusted = true;

            cameraTransform.localPosition =
                normalCameraPosition + Vector3.down * initialCameraDrop;
            cameraTransform.localRotation =
                normalCameraRotation * Quaternion.Euler(12f, 0f, initialHeadTilt);
        }

        // Turn on genuine URP camera blur while the screen is still black,
        // so the first visible glimpse of the room is already out of focus.
        CreateDreamBlur();

        if (optionalWakeUpSound != null && wakeAudio != null)
            wakeAudio.PlayOneShot(optionalWakeUpSound, 0.8f);

        if (dreamBlackHold > 0f)
            yield return new WaitForSecondsRealtime(dreamBlackHold);

        // Step 3: wake up while the Oath Keeper laughs and greets the player.
        // Gameplay remains frozen until BOTH the camera AND the voice finish.
        bool voiceStarted = false;
        elapsed = 0f;
        float duration = Mathf.Max(0.1f, wakeUpDuration);
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            if (!voiceStarted && elapsed >= voiceStartIntoWake)
            {
                voiceStarted = true;
                StartWelcomeVoice();
            }

            if (cameraTransform != null)
            {
                float sway = (1f - eased) * 0.013f;
                cameraTransform.localPosition = Vector3.Lerp(
                    normalCameraPosition + Vector3.down * initialCameraDrop,
                    normalCameraPosition, eased)
                    + Vector3.right * Mathf.Sin(elapsed * 8f) * sway;

                cameraTransform.localRotation = Quaternion.Slerp(
                    normalCameraRotation * Quaternion.Euler(12f, 0f, initialHeadTilt),
                    normalCameraRotation, eased);
            }

            // Gradually return the camera's focus as the player wakes up.
            if (dreamBlurVolume != null)
            {
                float clearProgress = Mathf.Clamp01(
                    t / Mathf.Max(0.01f, dreamBlurClearBy));
                float clearEase = Mathf.SmoothStep(0f, 1f, clearProgress);
                dreamBlurVolume.weight =
                    dreamBlurStrength * (1f - clearEase);
            }

            // Eyes open, blink once, and stay open; no strobe.
            float openAmount = Mathf.SmoothStep(0f, 1f,
                Mathf.Clamp01(t / 0.60f));
            float blink = 0.83f * Mathf.Exp(
                -Mathf.Pow((t - 0.72f) * 42f, 2f));
            SetBlackAlpha(Mathf.Clamp01(1f - openAmount + blink));
            yield return null;
        }

        if (!voiceStarted)
            StartWelcomeVoice();

        if (cameraTransform != null)
        {
            cameraTransform.localPosition = normalCameraPosition;
            cameraTransform.localRotation = normalCameraRotation;
        }
        cameraPoseAdjusted = false;
        SetBlackAlpha(0f);
        RemoveDreamBlur(); // No blurry vision once the wake-up is finished.

        // Step 4: the Oath Keeper must finish saying WELCOME, BOY!
        // before the player can walk, look around, or interact with riddles.
        if (welcomeAudio != null && welcomeAudio.isPlaying)
        {
            while (welcomeAudio.isPlaying)
                yield return null;

            if (holdAfterVoice > 0f)
                yield return new WaitForSecondsRealtime(holdAfterVoice);
        }

        state = MenuState.Playing;
        ReleaseGameplay();
        Destroy(menuCanvasObject);
        Debug.Log("[Death Trivial Menu] Flashbang, dream wake-up and Oath Keeper welcome complete. Beta controls unlocked.");
    }

    void CreateDreamBlur()
    {
        if (!enableDreamBlur || dreamBlurStrength <= 0f)
            return;

        // The post-processing classes below are built into the Universal
        // Render Pipeline (URP), which this Unity 6 project already uses.
        if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
        {
            Debug.LogWarning(
                "[Death Trivial Menu] Dream blur requires URP. " +
                "The flash, voice and wake-up still work without it.");
            return;
        }

        Camera playerCamera = null;
        if (cameraTransform != null)
        {
            playerCamera = cameraTransform.GetComponent<Camera>();
            if (playerCamera == null)
                playerCamera = cameraTransform.GetComponentInChildren<Camera>();
        }
        if (playerCamera == null)
        {
            Debug.LogWarning("[Death Trivial Menu] Dream blur: player camera not found.");
            return;
        }

        dreamCameraData = playerCamera.GetComponent<UniversalAdditionalCameraData>();
        if (dreamCameraData == null)
        {
            Debug.LogWarning(
                "[Death Trivial Menu] Dream blur: camera has no URP Additional Camera Data. " +
                "Enable Post Processing on the Player camera to use the blur.");
            return;
        }

        // Save camera settings so this intro does not change normal gameplay.
        previousPostProcessing = dreamCameraData.renderPostProcessing;
        previousVolumeLayerMask = dreamCameraData.volumeLayerMask;
        cameraSettingsChanged = true;

        dreamCameraData.renderPostProcessing = true;

        dreamBlurObject = new GameObject("Beta Dream Blur - temporary URP volume");
        dreamBlurObject.transform.SetParent(transform, false);
        dreamBlurObject.layer = 0; // Unity's Default layer.
        dreamBlurVolume = dreamBlurObject.AddComponent<Volume>();
        dreamBlurVolume.isGlobal = true;
        dreamBlurVolume.priority = 1000f;
        dreamBlurVolume.weight = dreamBlurStrength;

        // Make sure the camera can see our temporary volume, without
        // removing any of its existing Volume Layer Mask choices.
        dreamCameraData.volumeLayerMask =
            previousVolumeLayerMask.value | (1 << dreamBlurObject.layer);

        dreamBlurProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        dreamBlurProfile.name = "Beta Dream Blur (runtime only)";
        dreamBlurVolume.sharedProfile = dreamBlurProfile;

        // Bokeh DOF blurs the room naturally while focusing very close
        // to the camera, like eyes struggling to focus after a dream.
        DepthOfField dof = dreamBlurProfile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Bokeh);
        dof.focusDistance.Override(0.15f);
        dof.focalLength.Override(dreamBlurFocalLength);
        dof.aperture.Override(dreamBlurAperture);
    }

    void RemoveDreamBlur()
    {
        if (dreamBlurVolume != null)
            dreamBlurVolume.weight = 0f;

        // Restore exactly what was enabled on the player's camera beforehand.
        if (cameraSettingsChanged && dreamCameraData != null)
        {
            dreamCameraData.renderPostProcessing = previousPostProcessing;
            dreamCameraData.volumeLayerMask = previousVolumeLayerMask;
        }
        cameraSettingsChanged = false;
        dreamCameraData = null;
        dreamBlurVolume = null;

        if (dreamBlurObject != null)
            Destroy(dreamBlurObject);
        dreamBlurObject = null;

        if (dreamBlurProfile != null)
            Destroy(dreamBlurProfile);
        dreamBlurProfile = null;
    }

    void StartWelcomeVoice()
    {
        // A clip assigned in the Inspector overrides the packaged placeholder.
        AudioClip clip = oathKeeperWelcomeVoice != null
            ? oathKeeperWelcomeVoice
            : Resources.Load<AudioClip>("DeathTrivial/Intro/OathKeeperWelcome");

        if (clip == null)
        {
            Debug.LogWarning(
                "[Death Trivial Menu] Welcome voice is missing! Import " +
                "OathKeeperWelcome.wav into Assets/Resources/DeathTrivial/Intro/ " +
                "or drag a voice clip into the Inspector.");
            return;
        }

        if (welcomeAudio == null) return;
        welcomeAudio.volume = oathKeeperVolume;
        welcomeAudio.clip = clip;
        welcomeAudio.loop = false;
        welcomeAudio.Play();
    }

    void SetTransitionColor(Color color, float alpha)
    {
        if (blackFade == null) return;
        color.a = Mathf.Clamp01(alpha);
        blackFade.color = color;
    }

    // Quiet, optional placeholder flash/ring; import a better audio asset later.
    AudioClip MakeQuietFlashSound()
    {
        const int sampleRate = 22050;
        const float seconds = 0.85f;
        int count = Mathf.CeilToInt(sampleRate * seconds);
        float[] samples = new float[count];
        System.Random random = new System.Random(6217);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / sampleRate;
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            float impact = Mathf.Exp(-17f * t);
            float ring = Mathf.Exp(-3.5f * t) *
                Mathf.Sin(2f * Mathf.PI * (840f * t + 85f * t * t));
            samples[i] = Mathf.Clamp(0.35f * impact * noise +
                0.12f * ring, -0.55f, 0.55f);
        }

        AudioClip clip = AudioClip.Create(
            "Beta flash - generated soft burst", count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void SetBlackAlpha(float alpha)
    {
        if (blackFade == null) return;
        Color c = blackFade.color;
        c.a = Mathf.Clamp01(alpha);
        blackFade.color = c;
    }

    void OnDisable()
    {
        if (!Application.isPlaying || !showMenuOnStart ||
            state == MenuState.Playing)
            return;

        // Prevent the player from getting stuck if this component is removed.
        if (welcomeAudio != null) welcomeAudio.Stop();
        if (wakeAudio != null) wakeAudio.Stop();
        RemoveDreamBlur();
        if (cameraPoseAdjusted && cameraTransform != null)
        {
            cameraTransform.localPosition = initialViewPosition;
            cameraTransform.localRotation = initialViewRotation;
            cameraPoseAdjusted = false;
        }

        state = MenuState.Playing;
        ReleaseGameplay();
        if (menuCanvasObject != null)
            menuCanvasObject.SetActive(false);
    }

    void OnDestroy()
    {
        RemoveDreamBlur();
        if (generatedFlashClip != null)
            Destroy(generatedFlashClip);
    }
}
