
using UnityEngine;
using UnityEngine.InputSystem;

public class ClueInspection : MonoBehaviour
{
    public RiddleUI riddleUI;

    public bool IsInspecting => isInspecting;
    [Header("Clue Detection")]
    public Camera playerCamera;
    public Collider clueCollider;
    public float inspectDistance = 3f;

    [Header("Inspection UI")]
    public GameObject inspectPrompt;
    public GameObject cluePanel;

    [Header("Player Controls")]
    public PlayerMovement playerMovement;
    public MouseLook mouseLook;
    private bool isInspecting = false;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    void Start()
    {
        inspectPrompt.SetActive(false);
        cluePanel.SetActive(false);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool pressedI = keyboard.iKey.wasPressedThisFrame;
        bool pressedEscape = keyboard.escapeKey.wasPressedThisFrame;

        // Close an open clue.
        if (isInspecting)
        {
            if (pressedI || pressedEscape)
                CloseClue();

            return;
        }
        // Only inspect during normal exploration.
        if (riddleUI == null || !riddleUI.CanInspectClue)
        {
            inspectPrompt.SetActive(false);
            return;
        }

        bool lookingAtClue = false;

        // Check what the player is looking at.
        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (Physics.Raycast(ray, out RaycastHit hit, inspectDistance))
        {
            lookingAtClue = hit.collider == clueCollider;
        }

        inspectPrompt.SetActive(lookingAtClue);

        // Open clue using I.
        if (lookingAtClue && pressedI)
        {
            OpenClue();
        }
    }

    void OpenClue()
    {
        isInspecting = true;

        inspectPrompt.SetActive(false);
        cluePanel.SetActive(true);

        // Remember the cursor's previous state.
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        // Freeze player controls.
        playerMovement.enabled = false;
        mouseLook.enabled = false;

        // Unlock mouse.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void CloseClue()
    {
        isInspecting = false;

        cluePanel.SetActive(false);

        // Restore player controls.
        playerMovement.enabled = true;
        mouseLook.enabled = true;

        // Restore cursor.
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }
}
