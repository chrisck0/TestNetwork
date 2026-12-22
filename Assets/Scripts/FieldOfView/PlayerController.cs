using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _rotateAction;
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private GameObject _meshFilter;
    [SerializeField] private float _moveSpeed;
    
    private Vector2 _moveInput;
    private Vector2 _mousePos;
    private Camera _mainCamera;

    private void Awake() => CacheCamera();
    private void OnEnable()
    {
        ActivateInputActions();
        BindInputActions();
    }

    private void FixedUpdate()
    {
        Move();
    }

    private void Update()
    {
        Rotate();
    }

    private void OnDisable()
    {
        UnbindInputActions();
        DeactivateInputActions();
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
}
