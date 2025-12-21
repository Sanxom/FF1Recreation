using UnityEngine;
using UnityEngine.InputSystem;

namespace FF1.World
{
    /// <summary>
    /// Player movement states for state machine
    /// </summary>
    public enum PlayerState
    {
        Idle,
        Walking,
        Interacting,
        InMenu,
        Locked
    }

    /// <summary>
    /// Handles grid-based player movement with 4-directional input and collision detection
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float _baseMovementSpeed = 4f;
        [SerializeField] private float _gridSize = 1f;
        [SerializeField] private LayerMask _collisionLayer;

        [Header("Input")]
        [SerializeField] private InputActionAsset _inputActions;

        [Header("Animation")]
        [SerializeField] private Animator _animator;

        // State
        private PlayerState _currentState = PlayerState.Idle;
        private Vector2Int _currentGridPosition;
        private Vector2Int _targetGridPosition;
        private Vector3 _targetWorldPosition;
        private bool _isMoving = false;
        private float _moveProgress = 0f;

        // Direction tracking
        private Vector2Int _lastMoveDirection = Vector2Int.down;
        private Vector2Int _facingDirection = Vector2Int.down;

        // Input actions
        private InputAction _moveAction;
        private InputAction _interactAction;
        private InputAction _menuAction;

        // Components
        private SpriteRenderer _spriteRenderer;
        private TransportManager _transportManager;

        // Step counter for encounters
        private int _stepCount = 0;

        // Animation parameter hashes (for performance)
        private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        // Events
        public event System.Action<Vector2Int> OnMoveComplete;
        public event System.Action<int> OnStepTaken;
        public event System.Action OnInteractPressed;

        #region Properties
        public PlayerState CurrentState => _currentState;
        public Vector2Int GridPosition => _currentGridPosition;
        public Vector2Int FacingDirection => _facingDirection;
        public int StepCount => _stepCount;
        public bool IsMoving => _isMoving;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();

            // Get TransportManager if available
            _transportManager = GetComponent<TransportManager>();

            InitializeInputActions();
            InitializeGridPosition();
        }

        private void OnEnable()
        {
            EnableInput();
        }

        private void OnDisable()
        {
            DisableInput();
        }

        private void Update()
        {
            if (_currentState == PlayerState.Locked) return;

            if (_isMoving)
            {
                ProcessMovement();
            }
            else if (_currentState == PlayerState.Idle)
            {
                ProcessInput();
            }
        }
        #endregion

        #region Initialization
        private void InitializeInputActions()
        {
            if (_inputActions == null)
            {
                Debug.LogError("InputActionAsset is not assigned on PlayerController!");
                return;
            }

            var playerActionMap = _inputActions.FindActionMap("Player");

            _moveAction = playerActionMap.FindAction("Move");
            _interactAction = playerActionMap.FindAction("Interact");
            _menuAction = playerActionMap.FindAction("Menu");

            // Setup callbacks
            if (_interactAction != null)
                _interactAction.performed += OnInteractPerformed;

            if (_menuAction != null)
                _menuAction.performed += OnMenuPerformed;
        }

        private void InitializeGridPosition()
        {
            _currentGridPosition = WorldToGrid(transform.position);
            _targetGridPosition = _currentGridPosition;
            _targetWorldPosition = GridToWorld(_currentGridPosition);
            transform.position = _targetWorldPosition;
        }

        private void EnableInput()
        {
            _moveAction?.Enable();
            _interactAction?.Enable();
            _menuAction?.Enable();
        }

        private void DisableInput()
        {
            _moveAction?.Disable();
            _interactAction?.Disable();
            _menuAction?.Disable();
        }
        #endregion

        #region Input Processing
        private void ProcessInput()
        {
            if (_moveAction == null) return;

            Vector2 input = _moveAction.ReadValue<Vector2>();

            // Convert analog input to digital 4-direction
            Vector2Int moveDirection = GetDirectionalInput(input);

            if (moveDirection != Vector2Int.zero)
            {
                TryMove(moveDirection);
            }
        }

        private Vector2Int GetDirectionalInput(Vector2 input)
        {
            // Require minimum threshold to prevent drift
            const float threshold = 0.5f;

            if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
            {
                // Horizontal movement
                if (input.x > threshold) return Vector2Int.right;
                if (input.x < -threshold) return Vector2Int.left;
            }
            else
            {
                // Vertical movement
                if (input.y > threshold) return Vector2Int.up;
                if (input.y < -threshold) return Vector2Int.down;
            }

            return Vector2Int.zero;
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_currentState == PlayerState.Idle)
            {
                OnInteractPressed?.Invoke();
            }
        }

        private void OnMenuPerformed(InputAction.CallbackContext context)
        {
            if (_currentState == PlayerState.Idle)
            {
                SetState(PlayerState.InMenu);
            }
        }
        #endregion

        #region Movement
        private void TryMove(Vector2Int direction)
        {
            Vector2Int newGridPosition = _currentGridPosition + direction;
            Vector3 newWorldPosition = GridToWorld(newGridPosition);

            // Check collision
            if (IsPositionBlocked(newWorldPosition))
            {
                // Update facing direction even if blocked
                _facingDirection = direction;
                UpdateAnimationDirection();
                return;
            }

            // Start movement
            _targetGridPosition = newGridPosition;
            _targetWorldPosition = newWorldPosition;
            _lastMoveDirection = direction;
            _facingDirection = direction;
            _isMoving = true;
            _moveProgress = 0f;

            SetState(PlayerState.Walking);
            UpdateAnimationDirection();
        }

        private void ProcessMovement()
        {
            float currentSpeed = GetMovementSpeed();
            _moveProgress += currentSpeed * Time.deltaTime;

            // Lerp to target position
            transform.position = Vector3.Lerp(
                GridToWorld(_currentGridPosition),
                _targetWorldPosition,
                _moveProgress
            );

            // Check if movement complete
            if (_moveProgress >= 1f)
            {
                CompleteMovement();
            }
        }

        private void CompleteMovement()
        {
            // Snap to exact grid position
            _currentGridPosition = _targetGridPosition;
            transform.position = _targetWorldPosition;

            _isMoving = false;
            _moveProgress = 0f;

            // Increment step counter
            _stepCount++;

            // Trigger events
            OnMoveComplete?.Invoke(_currentGridPosition);
            OnStepTaken?.Invoke(_stepCount);

            SetState(PlayerState.Idle);
        }

        private bool IsPositionBlocked(Vector3 worldPosition)
        {
            // Check collision using OverlapCircle (small radius for grid-based movement)
            Collider2D hit = Physics2D.OverlapCircle(worldPosition, 0.1f, _collisionLayer);

            if (hit != null)
                return true;

            // Check terrain accessibility if TransportManager available
            if (_transportManager != null)
            {
                TerrainType terrain = GetTerrainAtPosition(worldPosition);
                return !_transportManager.CanAccessTerrain(terrain);
            }

            return false;
        }

        private float GetMovementSpeed()
        {
            float speed = _baseMovementSpeed;

            // Apply transport speed modifier
            if (_transportManager != null)
            {
                speed *= _transportManager.GetSpeedModifier();
            }

            // Apply terrain speed modifier
            TerrainType terrain = GetTerrainAtPosition(transform.position);
            // TODO: Get terrain speed modifier from TerrainConfiguration

            return speed;
        }

        private TerrainType GetTerrainAtPosition(Vector3 worldPosition)
        {
            // TODO: Query WorldMap for terrain type at position
            // For now, return Plains as default
            return TerrainType.Plains;
        }
        #endregion

        #region Grid Conversion
        private Vector2Int WorldToGrid(Vector3 worldPosition)
        {
            return new Vector2Int(
                Mathf.RoundToInt(worldPosition.x / _gridSize),
                Mathf.RoundToInt(worldPosition.y / _gridSize)
            );
        }

        private Vector3 GridToWorld(Vector2Int gridPosition)
        {
            return new Vector3(
                gridPosition.x * _gridSize,
                gridPosition.y * _gridSize,
                0f
            );
        }
        #endregion

        #region Animation
        private void UpdateAnimationDirection()
        {
            if (_animator == null) return;

            _animator.SetFloat(AnimMoveX, _facingDirection.x);
            _animator.SetFloat(AnimMoveY, _facingDirection.y);
            _animator.SetBool(AnimIsMoving, _isMoving);
        }
        #endregion

        #region State Management
        public void SetState(PlayerState newState)
        {
            if (_currentState == newState) return;

            _currentState = newState;

            switch (newState)
            {
                case PlayerState.Idle:
                    UpdateAnimationDirection();
                    break;

                case PlayerState.Walking:
                    // Handled in ProcessMovement
                    break;

                case PlayerState.Interacting:
                case PlayerState.InMenu:
                case PlayerState.Locked:
                    _isMoving = false;
                    if (_animator != null)
                        _animator.SetBool(AnimIsMoving, false);
                    break;
            }
        }

        public void LockMovement()
        {
            SetState(PlayerState.Locked);
        }

        public void UnlockMovement()
        {
            if (_currentState == PlayerState.Locked)
                SetState(PlayerState.Idle);
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Teleports player to a specific grid position
        /// </summary>
        public void TeleportToGrid(Vector2Int gridPosition)
        {
            _currentGridPosition = gridPosition;
            _targetGridPosition = gridPosition;
            _targetWorldPosition = GridToWorld(gridPosition);
            transform.position = _targetWorldPosition;
            _isMoving = false;
            _moveProgress = 0f;
        }

        /// <summary>
        /// Teleports player to a world position (snaps to grid)
        /// </summary>
        public void TeleportToWorld(Vector3 worldPosition)
        {
            Vector2Int gridPos = WorldToGrid(worldPosition);
            TeleportToGrid(gridPos);
        }

        /// <summary>
        /// Resets step counter
        /// </summary>
        public void ResetStepCounter()
        {
            _stepCount = 0;
        }

        /// <summary>
        /// Gets the grid position the player is facing
        /// </summary>
        public Vector2Int GetFacingGridPosition()
        {
            return _currentGridPosition + _facingDirection;
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            // Draw current grid position
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(GridToWorld(_currentGridPosition), Vector3.one * _gridSize);

            // Draw target position if moving
            if (_isMoving)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(_targetWorldPosition, Vector3.one * _gridSize);
            }

            // Draw facing direction
            Gizmos.color = Color.red;
            Vector3 start = GridToWorld(_currentGridPosition);
            Vector3 end = GridToWorld(_currentGridPosition + _facingDirection);
            Gizmos.DrawLine(start, end);
        }
        #endregion
    }
}