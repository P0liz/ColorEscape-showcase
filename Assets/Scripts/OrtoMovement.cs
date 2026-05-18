using System.Collections;
using StarterAssets;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;


public class OrtoMovement : MonoBehaviour
{
    private Transform playerTransform;

    //Player movement
    private StarterAssetsInputs input;
    private Transform cameraTransform;
    private CharacterController controller;
    private float gravity = -9.81f;
    private GameManager.CameraFacing currentCF;
    private Transform moveJoystick;
    private Transform lookJoystick;

    private Animator playerAnimator;
    private float smoothedSpeed = 0.0f;

    public float playerSpeed = 5.0f;
    public float rotationSpeed = 10.0f;

    //Camera position 
    public bool backCamera = false;
    [SerializeField] private float zOffset;
    [SerializeField] private float xOffset;
    [SerializeField] private float height;

    //Sounds
    private FootstepHandler footstepHandler;
    public AudioClip[] footstepClips;
    public AudioSource stepAudioSource;
    float footstepTimer = 0f;
    float footstepInterval = 0.5f;

    //Testing
#if UNITY_EDITOR
    public bool testing = true;
#else
    public bool testing = false;
#endif
    InputAction moveAction;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerTransform = GameObject.FindWithTag("PlayerBody").GetComponent<Transform>();
        cameraTransform = GetComponentInChildren<Camera>().GetComponent<Transform>();
        playerAnimator = playerTransform.GetComponent<Animator>();
        stepAudioSource = GetComponent<AudioSource>();

        footstepHandler = gameObject.AddComponent<FootstepHandler>();
        footstepHandler.isPlayer = true;
        footstepHandler.Initialize(stepAudioSource, footstepClips);

        // Initialize input components
        input = GetComponent<StarterAssetsInputs>();
        moveJoystick = GameObject.Find("UI_Virtual_Joystick_Move").GetComponent<Transform>();
        lookJoystick = GameObject.Find("UI_Virtual_Joystick_Look").GetComponent<Transform>();

        moveAction = InputSystem.actions.FindAction("Move");
        if (testing) playerSpeed = 2 * playerSpeed;
    }

    /// <summary>
    /// Initializes camera orientation and joystick rotation based on the selected isometric facing.
    /// Rotates the camera and UI elements to create visual variety across levels without changing the map.
    /// </summary>
    /// <param name="currentCF">The camera facing direction for this level</param>
    public void Init(GameManager.CameraFacing currentCF)
    {
        if (backCamera)
        {
            zOffset = -4.0f;
            xOffset = 0.0f;
            height = 5.5f;
            cameraTransform.rotation = Quaternion.Euler(60, 0, 0); // Rotate camera to face the player from behind
        }
        else
        {
            height = 6.5f;
            // Change camera position and facing direction with corresponding joystick rotation
            // to give the illusion of a different map layout while only rotating the player
            if (testing) currentCF = GameManager.CameraFacing.XZ; // Always use XZ in editor

            switch (currentCF)
            {
                case GameManager.CameraFacing.XZ:
                    zOffset = -2.0f;
                    xOffset = -2.0f;
                    cameraTransform.rotation = Quaternion.Euler(60, 45, 0);
                    moveJoystick.rotation = Quaternion.Euler(0, 0, 45);
                    lookJoystick.rotation = Quaternion.Euler(0, 0, 45);
                    break;
                case GameManager.CameraFacing.XnegZ:
                    zOffset = 2.0f;
                    xOffset = -2.0f;
                    cameraTransform.rotation = Quaternion.Euler(60, 135, 0);
                    moveJoystick.rotation = Quaternion.Euler(0, 0, 135);
                    lookJoystick.rotation = Quaternion.Euler(0, 0, 135);
                    break;
                case GameManager.CameraFacing.negXnegZ:
                    zOffset = 2.0f;
                    xOffset = 2.0f;
                    cameraTransform.rotation = Quaternion.Euler(60, 225, 0);
                    moveJoystick.rotation = Quaternion.Euler(0, 0, 225);
                    lookJoystick.rotation = Quaternion.Euler(0, 0, 225);
                    break;
                case GameManager.CameraFacing.negXZ:
                    zOffset = -2.0f;
                    xOffset = 2.0f;
                    cameraTransform.rotation = Quaternion.Euler(60, 315, 0);
                    moveJoystick.rotation = Quaternion.Euler(0, 0, 315);
                    lookJoystick.rotation = Quaternion.Euler(0, 0, 315);
                    break;
            }
        }

        //UI appearence
        lookJoystick.GetChild(0).GetComponent<Transform>().rotation = Quaternion.Euler(0, 0, 0);
        moveJoystick.GetChild(0).GetComponent<Transform>().rotation = Quaternion.Euler(0, 0, 0);
    }    
    
    /// <summary>
    /// Teleports the player to a spawn position and briefly disables the CharacterController
    /// to prevent physics conflicts during repositioning.
    /// </summary>
    public void Spawn(Vector3 position)
    {
        //Debug.Log(playerTransform == null ? "playerTransform is NULL" : "playerTransform is OK");
        transform.position = position;
        playerTransform.rotation = Quaternion.Euler(0, 0, 0);
        StartCoroutine(EnableMovementAfterDelay());
    }

    private IEnumerator EnableMovementAfterDelay()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();

        // Disable CharacterController briefly to avoid position override conflicts
        controller.enabled = false;
        yield return new WaitForSeconds(0.2f);
        controller.enabled = true;
    }

    void Update()
    {
        // Read input from virtual joystick or keyboard (testing mode)
        Vector2 move;
        if (testing)
        {
            move = moveAction.ReadValue<Vector2>();
        }
        else
        {
            move = input.move;
            move.x = Mathf.Clamp(move.x, -1.1f, 1.1f);
            move.y = Mathf.Clamp(move.y, -1.1f, 1.1f);
        }

        Vector2 look = input.look;

        if (!controller.enabled) return;

        // Apply movement and gravity
        Vector3 velocity = new Vector3(move.x, 0.0f, move.y) * playerSpeed;
        velocity.y = gravity;
        controller.Move(velocity * Time.deltaTime);

        // Drive Blend Tree animation parameter with smoothed speed
        velocity.y = 0.0f;

        // Smooth animation speed to avoid abrupt stops on joystick release
        float targetSpeed = move.magnitude;
        float smoothTime = 0.25f;
        if (targetSpeed == 0.0f) smoothTime = 0.5f;
        smoothedSpeed = Mathf.MoveTowards(smoothedSpeed, targetSpeed, Time.deltaTime / smoothTime);
        playerAnimator.SetFloat("SpeedP", smoothedSpeed);


        // Rotate toward look input, or movement direction if no look input
        if (look != Vector2.zero)
        {
            Vector3 lookDirection = new Vector3(look.x, 0.0f, look.y);

            Quaternion toRotation = playerTransform.rotation;
            if (lookDirection.sqrMagnitude > 0.0001f)
            {
                toRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            }
            playerTransform.rotation = Quaternion.Slerp(playerTransform.rotation, toRotation, rotationSpeed * Time.deltaTime);
        }
        else
        {
            Vector3 moveDirection = new Vector3(move.x, 0.0f, move.y);

            Quaternion toRotation = playerTransform.rotation;
            if (moveDirection.sqrMagnitude > 0.0001f)
            {
                toRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            }
            playerTransform.rotation = Quaternion.Slerp(playerTransform.rotation, toRotation, rotationSpeed * Time.deltaTime);
        }

        // Camera follows player with fixed isometric offset
        cameraTransform.position = new Vector3(playerTransform.position.x + xOffset,
            playerTransform.position.y + height, playerTransform.position.z + zOffset);

        // Play footsteps with dynamic interval based on movement speed
        if (input.move.magnitude > 0.1f)
        {
            footstepInterval = Mathf.Lerp(1f, 0.45f, smoothedSpeed);
            footstepTimer -= Time.deltaTime;
            if (footstepTimer <= 0f)
            {
                footstepHandler.PlayFootstep();
                footstepTimer = footstepInterval;
            }
        }
        else
        {
            footstepTimer = 0.1f; // Reset slightly so the first step is almost immediate when starting
        }
    }

    /// <summary>
    /// Enables or disables player movement and resets input state.
    /// </summary>
    public void ControllerEnDis(bool v)
    {
        controller.enabled = v;
        input.move = Vector2.zero; // Reset movement input when disabling controller
        smoothedSpeed = 0.0f;
    }
}
