using UnityEngine.InputSystem;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Scripting.APIUpdating;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // ---------- Player Movement Inspector Values ----------

    [Header("Movement")]

    public float walkSpeed = 20f;
    public float sprintSpeed = 40f;
    public float jumpHeight = 15f;
    public float gravity = -30f;

    // ---------- Player Look Inspector Values ----------

    [Header("Look")]

    public Transform cameraTransform;
    public float mouseSensitivity = 0.1f;
    [Range(0f, 90f)] public float maxLookAngle = 85f;

    CharacterController controller;
    InputAction moveAction;
    InputAction lookAction;
    InputAction jumpAction;
    InputAction sprintAction;

    float verticalVelocity;
    float cameraPitch; 

    // ---------- Player Controller Functions ----------

    void Look()
    {
        Vector2 look = lookAction.ReadValue<Vector2>() * mouseSensitivity;

        // Turn the whole player when looking right/left
        transform.Rotate(0f, look.x, 0f);

        // Only turn the camera when looking up/down
        cameraPitch = Mathf.Clamp(cameraPitch - look.y, -maxLookAngle, maxLookAngle);
        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    void Move()
    {
        // Horizontal movement, relative to where the player is facing
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector3 direction = transform.right * input.x + transform.forward * input.y;
        float speed = sprintAction.IsPressed() ? sprintSpeed : walkSpeed;

        // When grounded, reset the velocity so it doesn't stack every frame
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -5f;
        }

        if (jumpAction.WasPressedThisFrame() && controller.isGrounded)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -5f * gravity);
        }

        // Increase the vertical velocity each frame, so the player accelerates when falling
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = direction * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);
    }

    // ---------- Unity Message Functions ----------

    void Awake()
    {
        controller = GetComponent<CharacterController>();

        moveAction = InputSystem.actions.FindAction("Move");
        lookAction = InputSystem.actions.FindAction("Look");
        jumpAction = InputSystem.actions.FindAction("Jump");
        sprintAction = InputSystem.actions.FindAction("Sprint");
    }

    // Asks for a rebuild when the component is enabled (scene load, Play, recompile)
    void OnEnable()
    {
        // Hide the mouse cursor and keep it in the game window
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

     // Update is called once per frame
    void Update()
    {
        Look();
        Move();   
    }

    // Unlocks the cursor and make it visible again when the session is over
    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
