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

    private DungeonJourney journey;
    private bool hallwayPassed;
    private bool resolvingDeath;

    private bool answerLocked;
    private bool answerResolved;
    public Light roomLight;

    private Color startingLightColor;
    private float startingLightIntensity;
    public TMP_Text livesText;
    private int lives = 3;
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
        livesText.text = "Lives: " + lives;
        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);
        DisplayCurrentRiddle();
        journey = gameObject.AddComponent<DungeonJourney>();
        journey.Initialize(this);
    }


    void Update()
    {
        UpdateDoorPrompt();
        if (journey != null && answerLocked && !isRespawning && !resolvingDeath)
        {
            if (!answerResolved && journey.AtTrap) ResolveHallwayAnswer();
            if (hallwayPassed && (journey.AtNextRoom ||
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
            if (isOpen || journey.NearDoor) SetPanelOpen(!isOpen);
        }
    }

    void UpdateDoorPrompt()
    {
        if (doorPrompt == null ||
            decisionDoor == null ||
            playerMovement == null)
            return;

        // Calculate horizontal distance to the door.
        Vector3 playerPos = playerMovement.transform.position;
        Vector3 doorPos = decisionDoor.transform.position;

        playerPos.y = 0f;
        doorPos.y = 0f;

        float distance = Vector3.Distance(playerPos, doorPos);

        bool canShow =
            distance <= doorPromptDistance &&
            decisionDoor.activeInHierarchy &&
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
        else StartCoroutine(DieInHallway());
    }

    private IEnumerator DieInHallway()
    {
        resolvingDeath = true;
        isRespawning = true;
        playerMovement.enabled = false;
        mouseLook.enabled = false;
        roomLight.color = Color.red;
        lives--;
        livesText.text = "Lives: " + lives;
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
        selectedAnswer = -1;
        answerLocked = false;
        answerResolved = false;
        confirmButton.interactable = false;
        foreach (Button button in answerButtons) button.image.color = Color.white;
        DisplayCurrentRiddle();
    }

    public void RestartGame()
    {
        StopAllCoroutines();
        resolvingDeath = false;
        journey.RestartJourney();

        gameOverPanel.SetActive(false);
        victoryPanel.SetActive(false);

        // Restart from Level 1.
        currentRiddleIndex = 0;
        DisplayCurrentRiddle();

        // Restore all three lives.
        lives = 3;
        livesText.text = "Lives: " + lives;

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
