using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class RiddleUI : MonoBehaviour
{

    [Header("Five Level Riddle System")]
    public List<RiddleData> riddles = new List<RiddleData>();

    public TMP_Text questionText;
    public TMP_Text clueText;

    private int currentRiddleIndex = 0;

    public GameObject riddlePanel;
    public PlayerMovement playerMovement;
    public MouseLook mouseLook;

    private bool isOpen;
    public Button confirmButton;
    public Button[] answerButtons;

    private int selectedAnswer = -1;
    public GameObject decisionDoor;

    [Header("Door Interaction Prompt")]
    public GameObject doorPrompt;
    public float doorPromptDistance = 3f;

    [Header("Outcome Audio")]
    public AudioSource outcomeAudio;
    public AudioClip correctAnswerSound;

    [Header("Oath Keeper - Deception Cutscene")]
    [Tooltip("Attach DeceptionCutscene to this same GameObject, or assign it here.")]
    public DeceptionCutscene deceptionCutscene;


    [Header("Riddle 3 Deception Settings")]
    [TextArea(2, 5)]
    public string deceptionMessage =
        "THE ANGELS HAVE FORSAKEN YOU.\nRETURN TO YOUR FIRST SIN, BOY!";

    private DungeonJourney journey;
    private bool hallwayPassed;
    private bool resolvingDeath;
    private bool selectedDeceptiveDoor;
    private bool deceptiveSuccessPending;

    private bool answerLocked;
    private bool answerResolved;
    public Light roomLight;

    private Color startingLightColor;
    private float startingLightIntensity;
    public TMP_Text livesText;
    private int lives = 3;
    private HeartLivesUI heartLivesUI;
    public Transform respawnPoint;
    private bool isRespawning;
    public GameObject gameOverPanel;
    public GameObject victoryPanel;


    public ClueInspection clueInspection;

    public bool CanInspectClue =>
        !isOpen &&
        !answerLocked &&
        !isRespawning &&
        !gameOverPanel.activeSelf &&
        !victoryPanel.activeSelf;

    private IEnumerator RespawnPlayer(bool waitBeforeRespawn = true)
    {
        isRespawning = true;
        playerMovement.enabled = false;
        mouseLook.enabled = false;

        // Give the player time to see the red lighting.
        if (waitBeforeRespawn)
        {
            yield return new WaitForSeconds(2f);
        }

        CharacterController controller =
            playerMovement.GetComponent<CharacterController>();

        // Disable collision handling while repositioning the player.
        controller.enabled = false;

        playerMovement.transform.SetPositionAndRotation(
            respawnPoint.position,
            respawnPoint.rotation
        );

        controller.enabled = true;

        // Restore the room and clear the previous answer.
        roomLight.color = startingLightColor;
        roomLight.intensity = startingLightIntensity;
        decisionDoor.SetActive(true);
        journey.ReopenCurrentDoors();

        selectedDeceptiveDoor = false;
        deceptiveSuccessPending = false;
        selectedAnswer = -1;
        answerLocked = false;
        answerResolved = false;
        hallwayPassed = false;
        confirmButton.interactable = false;

        foreach (var button in answerButtons)
        {
            button.image.color = Color.white;
        }

        isRespawning = false;
        SetPanelOpen(false);
        journey.ClearFade();
    }

    public void SelectAnswer(int answerIndex)
    {
        if (answerLocked) return;
        selectedAnswer = answerIndex;
        confirmButton.interactable = true;

        // The selected button turns gold; the others return to white.
        for (int i = 0; i < answerButtons.Length; i++)
        {
            answerButtons[i].image.color = i == selectedAnswer
                ? new Color(1f, 0.75f, 0.25f)
                : Color.white;
        }
    }

    void Start()
    {
        startingLightColor = roomLight.color;
        startingLightIntensity = roomLight.intensity;
        SetPanelOpen(false);
        // Keep the integer "lives" for gameplay, but show animated hearts.
        // Disable only the old text component; no Inspector changes are needed.
        if (livesText != null) livesText.enabled = false;
        heartLivesUI = GetComponent<HeartLivesUI>();
        if (heartLivesUI == null)
            heartLivesUI = gameObject.AddComponent<HeartLivesUI>();
        heartLivesUI.SetLives(lives, false);
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
        DisplayCurrentRiddle();
        journey = gameObject.AddComponent<DungeonJourney>();
        journey.Initialize(this);
        if (deceptionCutscene == null)
            deceptionCutscene = GetComponent<DeceptionCutscene>();
    }


    void Update()
    {
        UpdateDoorPrompt();
        if (journey != null && answerLocked && !isRespawning && !resolvingDeath)
        {
            if (!answerResolved && journey.AtTrap) ResolveHallwayAnswer();
            if (hallwayPassed && (journey.AtNextRoom ||
                (deceptiveSuccessPending && journey.AtExit) ||
                (currentRiddleIndex == riddles.Count - 1 && journey.AtExit))) ReachNextChamber();
        }

        if (answerLocked || isRespawning ||
            gameOverPanel.activeSelf || victoryPanel.activeSelf)
            return;

        if (clueInspection != null && clueInspection.IsInspecting)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            if (isOpen || (journey != null && journey.NearDoor))
            {
                if (!isOpen)
                    selectedDeceptiveDoor = currentRiddleIndex == 2 &&
                        journey.UsingDeceptiveDoor;
                SetPanelOpen(!isOpen);
            }
        }
    }

    void UpdateDoorPrompt()
    {
        if (doorPrompt == null ||
            decisionDoor == null ||
            playerMovement == null)
            return;

        // The third chamber has two physical doors for the same riddle.
        bool nearDoor = journey != null && journey.NearDoor;

        bool canShow =
            nearDoor &&
            !isOpen &&
            !answerLocked &&
            !isRespawning &&
            !gameOverPanel.activeSelf &&
            !victoryPanel.activeSelf && 
            (clueInspection == null || !clueInspection.IsInspecting);

        doorPrompt.SetActive(canShow);
    }


    void SetPanelOpen(bool open)
    {
        isOpen = open;
        riddlePanel.SetActive(open);

        playerMovement.enabled = !open;
        mouseLook.enabled = !open;

        Cursor.lockState = open
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = open;
    }
    public void ConfirmAnswer()
    {
        if (selectedAnswer == -1 || answerLocked)
            return;

        answerLocked = true;
        confirmButton.interactable = false;

        SetPanelOpen(false);
        decisionDoor.SetActive(false);
        journey.OpenAnsweredDoors();
    }

    // Kept for the existing doorway trigger. Resolution now happens inside the hall.
    public void ResolveAnswer() { }

    private void ResolveHallwayAnswer()
    {
        if (!answerLocked || answerResolved || riddles.Count == 0) return;
        answerResolved = true;
        if (selectedAnswer == riddles[currentRiddleIndex].correctAnswerIndex)
        {
            hallwayPassed = true;
            if (outcomeAudio != null && correctAnswerSound != null)
                outcomeAudio.PlayOneShot(correctAnswerSound);

        }
        else if (currentRiddleIndex == 2 && selectedDeceptiveDoor)
        {
            // The right-hand door LIES. It plays the usual success audio and
            // permits the walk toward the light, then resets to riddle one.
            hallwayPassed = true;
            deceptiveSuccessPending = true;
            if (outcomeAudio != null && correctAnswerSound != null)
                outcomeAudio.PlayOneShot(correctAnswerSound);
            Debug.Log("[False Hope] Wrong answer accepted by deceptive door.");
        }
        else
            StartCoroutine(DieInHallway());
    }

    private IEnumerator DieInHallway()
    {
        resolvingDeath = true;
        isRespawning = true;
        playerMovement.enabled = false;
        mouseLook.enabled = false;
        roomLight.color = Color.red;
        lives--;
        // Only an actual death removes a heart; the deception does not.
        if (heartLivesUI != null)
            heartLivesUI.SetLives(lives, true);
        yield return journey.PlayDeath();
        if (lives > 0)
        {
            journey.DressRoom();
            yield return RespawnPlayer(false);
        }
        else
        {
            journey.ClearFade();
            gameOverPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        resolvingDeath = false;
    }

    private void ReachNextChamber()
    {
        hallwayPassed = false;
        if (deceptiveSuccessPending)
        {
            StartCoroutine(ReturnToFirstRiddle());
            return;
        }
        if (currentRiddleIndex == riddles.Count - 1)
        {
            playerMovement.enabled = false;
            mouseLook.enabled = false;
            victoryPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        currentRiddleIndex++;
        journey.EnterRoom(currentRiddleIndex);
        selectedDeceptiveDoor = false;
        deceptiveSuccessPending = false;
        selectedAnswer = -1;
        answerLocked = false;
        answerResolved = false;
        confirmButton.interactable = false;
        foreach (Button button in answerButtons) button.image.color = Color.white;
        DisplayCurrentRiddle();
    }

    private IEnumerator ReturnToFirstRiddle()
    {
        // The golden portal and familiar sound have already fooled the player.
        // Hide the world before changing the room, so there is no visible snap.
        isRespawning = true;
        playerMovement.enabled = false;
        mouseLook.enabled = false;
        yield return journey.FadeForDeception(0f, 1f, .8f);

        if (deceptionCutscene == null)
            deceptionCutscene = GetComponent<DeceptionCutscene>();

        if (deceptionCutscene != null && deceptionCutscene.CanPlay)
        {
            // Voice + typewriter subtitles + giant rising "BOY!".
            yield return deceptionCutscene.PlaySequence();
        }
        else
        {
            // Keep the previous deception message if the cutscene has not
            // been connected in the Inspector yet.
            journey.ShowDeceptionNotice(true);
            yield return new WaitForSeconds(1.7f);
        }

        journey.RestartJourney(true); // Reset all gates, but keep screen black.
        currentRiddleIndex = 0;
        selectedAnswer = -1;
        selectedDeceptiveDoor = false;
        deceptiveSuccessPending = false;
        answerLocked = false;
        answerResolved = false;
        hallwayPassed = false;
        confirmButton.interactable = false;
        foreach (Button button in answerButtons)
            button.image.color = Color.white;

        CharacterController controller = playerMovement.GetComponent<CharacterController>();
        controller.enabled = false;
        playerMovement.transform.SetPositionAndRotation(
            respawnPoint.position, respawnPoint.rotation);
        controller.enabled = true;
        roomLight.color = startingLightColor;
        roomLight.intensity = startingLightIntensity;
        DisplayCurrentRiddle();

        journey.ShowDeceptionNotice(false);
        yield return journey.FadeForDeception(1f, 0f, .7f);
        isRespawning = false;
        SetPanelOpen(false);
        Debug.Log("[False Hope] Returned to riddle one without losing a life.");
    }

    public void RestartGame()
    {
        if (deceptionCutscene != null)
            deceptionCutscene.StopAndHide();
        StopAllCoroutines();
        selectedDeceptiveDoor = false;
        deceptiveSuccessPending = false;
        resolvingDeath = false;
        journey.RestartJourney();

        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);

        // Restart from Level 1.
        currentRiddleIndex = 0;
        DisplayCurrentRiddle();

        // Restore all three lives.
        lives = 3;
        if (heartLivesUI != null)
            heartLivesUI.SetLives(lives, false);

        // Reset the room immediately.
        StartCoroutine(RespawnPlayer(false));
    }




    void DisplayCurrentRiddle()
    {
        if (riddles == null || riddles.Count == 0)
        {
            Debug.LogWarning("No riddles have been added!");
            return;
        }

        RiddleData currentRiddle = riddles[currentRiddleIndex];

        // Update the current question.
        questionText.text = currentRiddle.question;

        // Automatically update the clue for this level.
        if (clueText != null)
        {
            clueText.text = currentRiddle.clue;
        }
        else
        {
            Debug.LogWarning("Clue Text is not connected!");
        }

        // Update the four answer buttons.
        for (int i = 0; i < answerButtons.Length; i++)
        {
            TMP_Text buttonText =
                answerButtons[i].GetComponentInChildren<TMP_Text>();

            if (buttonText != null &&
                i < currentRiddle.answers.Length)
            {
                buttonText.text = currentRiddle.answers[i];
            }
        }

        Debug.Log("Loaded Level " + (currentRiddleIndex + 1));
    }

}
