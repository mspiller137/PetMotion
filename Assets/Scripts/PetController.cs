
using UnityEngine;
using UnityEngine.Events;

public class PetController : MonoBehaviour
{
    public enum PetState
    {
        Following,
        Idle,
        Sleeping,
        Grooming,
        Relaxing
    }

    [Header("References")]
    [SerializeField] private FaceDetectionManager faceDetector;
    [SerializeField] private Camera sceneCamera;
    [SerializeField] private Animator animator;

    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float trackingSmoothness = 8f;
    [SerializeField] private float cameraDistance = 10f;

    [SerializeField] private bool followVertical = false;

    [SerializeField, Range(0f, 1f)]
    private float minScreenX = 0.1f;

    [SerializeField, Range(0f, 1f)]
    private float maxScreenX = 0.9f;

    [SerializeField, Range(0f, 1f)]
    private float fixedScreenY = 0.2f;

    [SerializeField, Range(0f, 1f)]
    private float minScreenY = 0.1f;

    [SerializeField, Range(0f, 1f)]
    private float maxScreenY = 0.9f;

    [Header("Idle Settings")]
    [SerializeField] private float idleDelay = 10f;

    [SerializeField, Range(0.001f, 0.2f)]
    private float stationaryThreshold = 0.05f;

    [SerializeField] private float idleBehaviourDuration = 8f;

    [Header("Current Behaviour")]
    [SerializeField] private PetState currentState = PetState.Idle;
    [SerializeField] private float stationaryTimer;
    [SerializeField] private float behaviourTimer;

    [Header("Behaviour Events")]
    public UnityEvent onFollowing;
    public UnityEvent onIdle;
    public UnityEvent onSleeping;
    public UnityEvent onGrooming;
    public UnityEvent onRelaxing;

    [Header("Floor Settings")]
    [SerializeField] private Transform floor;
    [SerializeField] private float groundOffset = 0.5f;

    private Vector2 smoothedFacePosition;
    private Vector2 stationaryReferencePosition;

    private bool hadFace;

    public PetState CurrentState => currentState;

    private void Start()
    {
        if (sceneCamera == null)
            sceneCamera = Camera.main;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (faceDetector == null || sceneCamera == null)
        {
            Debug.LogError("PetController is missing references.");
            enabled = false;
        }
    }

    private void Update()
    {
        if (!faceDetector.FaceDetected)
        {
            HandleMissingFace();
            return;
        }

        Vector2 facePosition = faceDetector.FacePosition;

        if (!hadFace)
        {
            smoothedFacePosition = facePosition;
            stationaryReferencePosition = facePosition;

            stationaryTimer = 0f;
            hadFace = true;

            ChangeState(PetState.Following);
        }

        // Smooth out small fluctuations in face detection.
        smoothedFacePosition = Vector2.Lerp(
            smoothedFacePosition,
            facePosition,
            1f - Mathf.Exp(
                -trackingSmoothness * Time.deltaTime
            )
        );

        CheckFaceMovement();

        switch (currentState)
        {
            case PetState.Following:
                FollowFace();
                break;

            case PetState.Sleeping:
            case PetState.Grooming:
            case PetState.Relaxing:
                UpdateIdleBehaviour();
                break;

            case PetState.Idle:
                break;
        }
    }


    private void FollowFace()
    {
        float screenX = Mathf.Lerp(
            minScreenX,
            maxScreenX,
            Mathf.Clamp01(smoothedFacePosition.x)
        );

        Vector3 viewportPosition = new Vector3(
            screenX,
            fixedScreenY,
            cameraDistance
        );

        Vector3 targetPosition =
            sceneCamera.ViewportToWorldPoint(viewportPosition);

        // Calculate the correct height above the floor.
        float floorHeight = floor != null
            ? floor.position.y
            : 0f;

        targetPosition.y = floorHeight + groundOffset;

        // Keep the pet at its current depth.
        targetPosition.z = transform.position.z;

        // Smoothly move towards the target.
        Vector3 newPosition = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        // Ensure the pet always remains on the floor.
        newPosition.y = floorHeight + groundOffset;

        transform.position = newPosition;
    }


    private void CheckFaceMovement()
    {
        float movement = Vector2.Distance(
            smoothedFacePosition,
            stationaryReferencePosition
        );

        if (movement > stationaryThreshold)
        {
            // The face has moved significantly.
            stationaryTimer = 0f;

            stationaryReferencePosition =
                smoothedFacePosition;

            ChangeState(PetState.Following);
        }
        else
        {
            // The face remains within the stationary area.
            stationaryTimer += Time.deltaTime;

            if (stationaryTimer >= idleDelay &&
                currentState == PetState.Following)
            {
                ChooseIdleBehaviour();
            }
        }
    }

    private void ChooseIdleBehaviour()
    {
        int behaviour = Random.Range(0, 3);

        behaviourTimer = 0f;

        switch (behaviour)
        {
            case 0:
                ChangeState(PetState.Sleeping);
                break;

            case 1:
                ChangeState(PetState.Grooming);
                break;

            case 2:
                ChangeState(PetState.Relaxing);
                break;
        }
    }

    private void UpdateIdleBehaviour()
    {
        // Sleeping continues until the face moves.
        if (currentState == PetState.Sleeping)
            return;

        behaviourTimer += Time.deltaTime;

        if (behaviourTimer >= idleBehaviourDuration)
        {
            ChooseIdleBehaviour();
        }
    }

    private void HandleMissingFace()
    {
        hadFace = false;

        stationaryTimer = 0f;
        behaviourTimer = 0f;

        ChangeState(PetState.Idle);
    }

    private void ChangeState(PetState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        behaviourTimer = 0f;

        Debug.Log("Pet state changed to: " + newState);

        if (animator != null)
        {
            animator.SetInteger(
                "PetState",
                (int)newState
            );
        }

        switch (newState)
        {
            case PetState.Following:
                onFollowing?.Invoke();
                break;

            case PetState.Idle:
                onIdle?.Invoke();
                break;

            case PetState.Sleeping:
                onSleeping?.Invoke();
                break;

            case PetState.Grooming:
                onGrooming?.Invoke();
                break;

            case PetState.Relaxing:
                onRelaxing?.Invoke();
                break;
        }
    }
}
