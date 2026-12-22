using UnityEngine;

// Deplacement a la premiere personne. Les commandes viennent de GameInput (clavier/souris ou tactile).
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Deplacement")]
    public float walkSpeed = 3.5f;
    public float runSpeed = 6f;
    public float gravity = -20f;

    [Header("Regard")]
    public float eyeHeight = 1.6f;
    public float maxLookAngle = 85f;

    private CharacterController controller;
    private Transform cam;
    private float pitch;
    private float verticalVelocity;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.height = 1.8f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.radius = 0.3f;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            cam = mainCam.transform;
            cam.SetParent(transform);
            cam.localPosition = new Vector3(0f, eyeHeight, 0f);
            cam.localRotation = Quaternion.identity;
            mainCam.nearClipPlane = 0.03f;   // les mains et l'objet tenu ne sont pas coupes
            mainCam.fieldOfView = 78f;       // grand angle, comme KEEP GAMBLING
        }
    }

    void Start()
    {
        if (!GameInput.TouchMode)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        HandleLook();
        HandleMove();
        HandleCursor();
    }

    void HandleLook()
    {
        if (cam == null || !GameInput.Active) return;
        Vector2 delta = GameInput.Look;
        transform.Rotate(0f, delta.x, 0f);
        pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
        cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void HandleMove()
    {
        Vector2 input = GameInput.Active ? GameInput.Move : Vector2.zero;
        float speed = GameInput.Run ? runSpeed : walkSpeed;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }

    void HandleCursor()
    {
        if (GameInput.TouchMode)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked
            && (ScratchTicket.Instance == null || !ScratchTicket.Instance.IsBusy))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
