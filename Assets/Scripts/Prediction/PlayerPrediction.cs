using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AdaptivePerformance;
using UnityEngine.InputSystem;

public class PlayerPrediction : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _rotateAction;
    private const int BUFFER_SIZE = 256;
    private const float POSITION_ERROR_THRESHOLD = 0.03f;
    private PlayerControllerNetwork _controller;
    private NetworkPlayerInput[] _playerInputBuffer = new NetworkPlayerInput[BUFFER_SIZE];
    private NetworkPlayerState[] _playerStateBuffer = new NetworkPlayerState[BUFFER_SIZE];
    private NetworkPlayerState _lastPlayerStateFromServer;
    private Vector2 _moveInput;
    private Vector2 _mousePos;
    private Camera _camera;

    public event Action<NetworkPlayerInput> OnInputCreated;

    private void Awake()
    {
        CacheComponents();
    }
    
    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        BindNetworkManagerEvents();
        InitOwnerPlayer();
        InitPlayerState();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        UnbindNetworkManagerEvents();
        ReleaseOwnerPlayer();
    }

    private void HandleTick()
    {
        int currentTick = NetworkManager.Singleton.NetworkTickSystem.LocalTime.Tick;
        NetworkPlayerInput currentPlayerInput =
            new NetworkPlayerInput(
                currentTick, 
                _moveInput,
                GetMouseWorldPosition()
                );

        _playerInputBuffer[currentTick % BUFFER_SIZE] = currentPlayerInput;

        NetworkPlayerState currentPlayerState =
            _controller.Simulate(_playerStateBuffer[(currentTick - 1) % BUFFER_SIZE], currentPlayerInput);

        // _playerStateBuffer[(currentTick - 1) % BUFFER_SIZE].Print();
        // currentPlayerState.Print();

        _playerStateBuffer[currentTick % BUFFER_SIZE] = currentPlayerState;

        _controller.HandleMovement(currentPlayerState);

        OnInputCreated?.Invoke(currentPlayerInput);
    }

    private Vector3 GetMouseWorldPosition()
    {
        Vector3 cameraForward = _camera.transform.forward.normalized;
        Vector3 mouseWorldPosition = _camera.ScreenToWorldPoint(new Vector3(
            _mousePos.x,
            _mousePos.y,
            _camera.transform.position.y / Vector3.Dot(cameraForward, Vector3.down)
            ));

        return mouseWorldPosition;
    }

    public void ReceiveServerState(NetworkPlayerState playerState)
    {
        _lastPlayerStateFromServer = playerState;
        Reconcile();
    }

    private void Reconcile()
    {
        NetworkPlayerState predictedState = _playerStateBuffer[_lastPlayerStateFromServer.Tick % BUFFER_SIZE];

        float error = Vector3.Distance(
                predictedState.Position,
                _lastPlayerStateFromServer.Position
                );

        if (error < POSITION_ERROR_THRESHOLD)
            return;
        else
        {
            Debug.Log($"Prediction Error: {error}, Tick: {predictedState.Tick}");
        }

        _playerStateBuffer[_lastPlayerStateFromServer.Tick % BUFFER_SIZE] = _lastPlayerStateFromServer;
        Replay(_lastPlayerStateFromServer.Tick);
    }

    private void Replay(int startTick)
    {
        int currentTick = (int)NetworkManager.Singleton.NetworkTickSystem.LocalTime.Tick;

        NetworkPlayerState previousPlayerState = _playerStateBuffer[startTick % BUFFER_SIZE];

        for (int tick = startTick + 1; tick <= currentTick; tick++)
        {
            NetworkPlayerInput playerInput = _playerInputBuffer[tick % BUFFER_SIZE];
            NetworkPlayerState currentPlayerState = _controller.Simulate(previousPlayerState, playerInput);
            _playerStateBuffer[tick % BUFFER_SIZE] = currentPlayerState;
            previousPlayerState = currentPlayerState;
        }
        _controller.HandleMovement(previousPlayerState);
    }

    private void InitPlayerState()
    {
        AddCurrentPlayerState();
    }

    private void AddCurrentPlayerState()
    {
        int currentTick = NetworkManager.Singleton.NetworkTickSystem.LocalTime.Tick;

        NetworkPlayerState currentPlayerState = new(currentTick, transform.position, transform.rotation);
        _playerStateBuffer[currentTick % BUFFER_SIZE] = currentPlayerState;
    }

    private void CacheComponents()
    {
        _controller = GetComponent<PlayerControllerNetwork>();
        _camera = Camera.main;
    }

    private void BindNetworkManagerEvents()
    {
        NetworkManager.Singleton.NetworkTickSystem.Tick += HandleTick;
    }

    private void UnbindNetworkManagerEvents()
    {
        NetworkManager.Singleton.NetworkTickSystem.Tick -= HandleTick;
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

    private void InitOwnerPlayer()
    {
        if (!IsOwner) return;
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
