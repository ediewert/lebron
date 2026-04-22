using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class PlayerMovement : MonoBehaviour
{
    #region Movement Settings
    [Header("Ground Movement")]
    [SerializeField] [Tooltip("Horizontal speed on the ground.")] 
    private float walkSpeed = 6f;
    [SerializeField] [Tooltip("Speed when holding Shift.")] 
    private float sprintSpeed = 10f;

    [Header("Air Movement (Jump Distance)")]
    [SerializeField] [Tooltip("Horizontal speed while jumping.")] 
    private float jumpHorizontalDistance = 6f; 
    [SerializeField] [Range(0, 1)] [Tooltip("Mid-air steering control. 1 is full, 0 is none.")] 
    private float airControl = 0.5f; 

    private float currentSpeed; 
    private Vector2 moveInput;
    private bool isSprinting;
    #endregion

    #region Jumping Settings (Time Based)
    [Header("Jump Timing (In Seconds)")]
    [SerializeField] [Tooltip("How many seconds to reach the peak of the jump.")] 
    private float timeToJumpApex = 0.5f;
    
    [SerializeField] [Tooltip("How many seconds to fall from the peak to the ground.")] 
    private float timeToDescend = 0.4f;

    [SerializeField] [Tooltip("The maximum height of the jump.")] 
    private float jumpHeight = 4f;

    [SerializeField] [Tooltip("The height of the second jump.")] 
    private float secondJumpHeight = 3f;

    // These are calculated automatically based on your time settings
    private float gravityUp;
    private float gravityDown;
    private float initialJumpVelocity;
    private float secondJumpVelocity;

    private float coyoteTime = 0.15f;
    private float coyoteTimeCounter;
    private Vector3 velocity;
    private bool canDoubleJump;
    private bool hasDoubleJumped;
    private float initialJumpPos; 
    #endregion

    #region Detection Settings
    [Header("Ground Detection")]
    [SerializeField] [Tooltip("The empty object at player's feet.")] 
    private Transform groundCheck;
    [SerializeField] [Tooltip("Size of the detection sphere.")] 
    private float groundDistance = 0.3f;
    [SerializeField] [Tooltip("Set to 'Ground' layer.")] 
    private LayerMask groundMask;

    private bool isGrounded;
    private CharacterController controller;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        CalculatePhysics(); // Initialize the math
    }

    private void Update()
    {
        // Re-calculate in Update so you can change times during Play Mode
        CalculatePhysics();
        CheckGroundStatus();
        HandleMotion();
    }
    #endregion

    #region Physics Math
    private void CalculatePhysics()
    {
        // Math to convert "Time" and "Height" into Gravity and Velocity
        // Gravity = (-2 * height) / (time^2)
        gravityUp = (-2f * jumpHeight) / Mathf.Pow(timeToJumpApex, 2f);
        gravityDown = (-2f * jumpHeight) / Mathf.Pow(timeToDescend, 2f);

        // Velocity = (2 * height) / time
        initialJumpVelocity = (2f * jumpHeight) / timeToJumpApex;
        secondJumpVelocity = (2f * secondJumpHeight) / timeToJumpApex;
    }
    #endregion

    #region Input Handlers
    public void OnMove(InputValue value) => moveInput = value.Get<Vector2>();

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
        {
            if (coyoteTimeCounter > 0f)
            {
                initialJumpPos = transform.position.y;
                velocity.y = initialJumpVelocity;
                coyoteTimeCounter = 0;
                canDoubleJump = true;
                hasDoubleJumped = false;
            }
            else if (canDoubleJump && !hasDoubleJumped)
            {
                float currentHeightGain = transform.position.y - initialJumpPos;
                if (currentHeightGain >= (jumpHeight * 0.75f))
                {
                    velocity.y = secondJumpVelocity;
                    hasDoubleJumped = true;
                }
            }
        }
    }

    public void OnSprint(InputValue value) => isSprinting = value.isPressed;
    public void OnShoot(InputValue value) { if(value.isPressed) Debug.Log("Weapon Fired!"); }
    #endregion

    #region Core Logic
    private void CheckGroundStatus()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);

        if (isGrounded)
        {
            coyoteTimeCounter = coyoteTime;
            hasDoubleJumped = false;
            canDoubleJump = false;
            if (velocity.y < 0) velocity.y = -2f; 
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }
    }

    private void HandleMotion()
    {
        float targetSpeed = isGrounded ? (isSprinting ? sprintSpeed : walkSpeed) : jumpHorizontalDistance;
        if (!isGrounded) targetSpeed *= airControl;

        currentSpeed = targetSpeed;
        
        Vector3 horizontalVelocity = new Vector3(moveInput.x, 0, 0) * currentSpeed;

        // Apply different gravity depending on if we are going UP or DOWN
        float activeGravity = (velocity.y > 0) ? gravityUp : gravityDown;
        velocity.y += activeGravity * Time.deltaTime;

        controller.Move((horizontalVelocity + velocity) * Time.deltaTime);
    }
    #endregion

    #region Visuals
    private void OnDrawGizmos()
    {
        if (groundCheck != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }
    }
    #endregion

    /* ================================================================================
    DETAILED IMPLEMENTATION INSTRUCTIONS:
    ================================================================================
    1. TIME TO JUMP APEX: Set this to 0.5 for a normal jump. Smaller numbers (0.2) 
       make the jump "shoot" up instantly. Larger numbers make it slow/floaty.
    2. TIME TO DESCEND: Set this to 0.4. If you want the player to fall FASTER 
       than they went up (very common in Mario), make this number smaller 
       than the Apex time.
    3. JUMP HEIGHT: You can now set the exact height in meters.
    ================================================================================ */
}
