using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 4f;
    private CharacterController controller;
    private float verticalSpeed;
    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Vector2 input = Vector2.zero;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed)
                input.y += 1;
            if (keyboard.sKey.isPressed)
                input.y -= 1;
            if (keyboard.dKey.isPressed)
                input.x += 1;
            if (keyboard.aKey.isPressed)
                input.x -= 1;
        }

        // Prevent moving faster when holding two directions.
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 movement = transform.right * input.x + transform.forward * input.y;
        movement *= moveSpeed;
        // Keep the player grounded, or apply gravity while falling.
        if (controller.isGrounded && verticalSpeed < 0)
        {
            verticalSpeed = -2f;
        }

        verticalSpeed += -9.81f * Time.deltaTime;
        movement.y = verticalSpeed;
        controller.Move(movement * Time.deltaTime);
    }
}
