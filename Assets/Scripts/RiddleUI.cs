using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class RiddleUI : MonoBehaviour
{
    public GameObject riddlePanel;
    public PlayerMovement playerMovement;
    public MouseLook mouseLook;

    private bool isOpen;
    public Button confirmButton;
    public Button[] answerButtons;

    private int selectedAnswer = -1;
    public GameObject decisionDoor;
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
        confirmButton.interactable = false;

        foreach (var button in answerButtons)
        {
            button.image.color = Color.white;
        }

        isRespawning = false;
        SetPanelOpen(false);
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
    }

    void Update()
    {
        if (answerLocked || isRespawning)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            SetPanelOpen(!isOpen);
        }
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
    public void ResolveAnswer()
    {
        if (!answerLocked || answerResolved)
            return;

        answerResolved = true;

        if (selectedAnswer == 0)
        {
            roomLight.color = new Color(1f, 0.85f, 0.55f);
            roomLight.intensity = startingLightIntensity * 2f;

            Debug.Log("Correct! You survived.");
        }
        else
        {
            lives--;
            livesText.text = "Lives: " + lives;

            roomLight.color = Color.red;

            Debug.Log("Wrong answer! Lives remaining: " + lives);
        }
        if (lives > 0)
        {
            StartCoroutine(RespawnPlayer());
        }
        else
        {
            playerMovement.enabled = false;
            mouseLook.enabled = false;

            gameOverPanel.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    public void RestartGame()
    {
        StopAllCoroutines();

        gameOverPanel.SetActive(false);

        lives = 3;
        livesText.text = "Lives: " + lives;

        // Reuse the room-reset logic without the two-second delay.
        StartCoroutine(RespawnPlayer(false));
    }
}