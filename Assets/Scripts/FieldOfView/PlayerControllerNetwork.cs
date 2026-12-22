using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerControllerNetwork : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _rotateAction;
    [SerializeField] private PlayerVisual _visual;
    [SerializeField] private FieldOfView _fieldOfView;
    [SerializeField] private GameObject _viewVisualization;
    [SerializeField] private GameObject _detection;
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private float _moveSpeed;

    private Vector2 _moveInput;
    private Vector2 _mousePos;
    private Camera _mainCamera;

    public Vector2 MoveInput => _moveInput;
    public Vector2 MousePos => _mousePos;

    private void Awake() => CacheCamera();

    public override void OnNetworkSpawn() => InitOwnerPlayer();
    private void FixedUpdate()
    {
        Move();
    }
    private void Update()
    {
        Rotate();
    }
    public override void OnNetworkDespawn() => ReleaseOwnerPlayer();

    public NetworkPlayerState Simulate(NetworkPlayerState playerState, NetworkPlayerInput playerInput)
    {
        Vector3 position = SimulateMovement(playerState, playerInput);
        Quaternion rotation = SimulateRotation(playerInput);

        NetworkPlayerState newPlayerState = new()
        {
            Tick = playerState.Tick + 1,
            Position = position,
            Rotation = rotation,
        };

        return newPlayerState;
    }

    public void HandleMovement(NetworkPlayerState playerState)
    {
        transform.position = playerState.Position;
        transform.rotation = playerState.Rotation;
    }

    private Vector3 SimulateMovement(NetworkPlayerState playerState, NetworkPlayerInput playerInput)
    {
        float tickDelta = 1f / NetworkManager.Singleton.NetworkConfig.TickRate;
        Vector3 moveDir = playerInput.MoveInput;
        Vector3 position = playerState.Position + moveDir * _moveSpeed * tickDelta;

        return position;
    }

    private Quaternion SimulateRotation(NetworkPlayerInput playerInput)
    {
        Vector3 cameraForward = _mainCamera.transform.forward.normalized;
        Vector3 screenPoint = _mainCamera.ViewportToScreenPoint(playerInput.ViewPort);
        Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(
            screenPoint.x,
            screenPoint.y,
            _mainCamera.transform.position.y / Vector3.Dot(cameraForward, Vector3.down)
            ));

        Quaternion rotation = Quaternion.LookRotation(new Vector3(
            mouseWorldPos.x,
            transform.position.y,
            mouseWorldPos.z
            ));

        return rotation;
    }

    private void Move()
    {
        Vector3 velocity = new Vector3(
            _moveInput.x * _moveSpeed,
            _rigidbody.linearVelocity.y,
            _moveInput.y * _moveSpeed
            );
        _rigidbody.linearVelocity = velocity;
    }

    private void Rotate()
    {
        Vector3 cameraForward = _mainCamera.transform.forward.normalized;
        Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(new Vector3(
            _mousePos.x,
            _mousePos.y,
            _mainCamera.transform.position.y / Vector3.Dot(cameraForward, Vector3.down)
            ));

        transform.LookAt(new Vector3(
            mouseWorldPos.x,
            transform.position.y,
            mouseWorldPos.z
            ));
    }

    public void ShowShadow()
    {
        if (IsOwner) return;

        _visual.ShowShadow();
    }

    public void HideShadow()
    {
        if (IsOwner) return;

        _visual.HideShadow();
    }

    private void HandleMoveAction(InputAction.CallbackContext context)
    {
        _moveInput = context.ReadValue<Vector2>().normalized;
    }

    private void HandleRotateAction(InputAction.CallbackContext context)
    {
        _mousePos = context.ReadValue<Vector2>();
    }

    private void ActivateInputActions()
    {
        _moveAction.action.Enable();
        _rotateAction.action.Enable();
    }

    private void DeactivateInputActions()
    {
        _moveAction.action.Disable();
        _rotateAction.action.Disable();
    }

    private void BindInputActions()
    {
        _moveAction.action.performed += HandleMoveAction;
        _moveAction.action.canceled += HandleMoveAction;
        _rotateAction.action.performed += HandleRotateAction;
    }

    private void UnbindInputActions()
    {
        _moveAction.action.performed -= HandleMoveAction;
        _moveAction.action.canceled -= HandleMoveAction;
        _rotateAction.action.performed -= HandleRotateAction;
    }

    private void CacheCamera()
    {
        _mainCamera = Camera.main;
    }

    private void InitOwnerPlayer()
    {
        if (!IsOwner)
        {
            if (!IsServer)
            {
                _fieldOfView.enabled = false;
                _detection.gameObject.SetActive(false);
            }
            _viewVisualization.gameObject.SetActive(false);
            return;
        }
        _visual.ShowShadow();

        ActivateInputActions();
        BindInputActions();
    }

    private void ReleaseOwnerPlayer()
    {
        if (!IsOwner) return;
        UnbindInputActions();
        DeactivateInputActions();
    }
}
