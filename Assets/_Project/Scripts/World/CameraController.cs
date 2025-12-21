using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Smooth camera controller that follows the player with optional boundaries and zoom
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [Header("Target Settings")]
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f);

        [Header("Follow Settings")]
        [SerializeField] private bool _smoothFollow = true;
        [SerializeField] private float _followSpeed = 5f;
        [Tooltip("Minimum distance before camera starts following")]
        [SerializeField] private float _followThreshold = 0.1f;

        [Header("Boundary Settings")]
        [SerializeField] private bool _useBoundaries = false;
        [SerializeField] private Bounds _cameraBounds;

        [Header("Zoom Settings")]
        [SerializeField] private bool _allowZoom = false;
        [SerializeField] private float _minZoom = 3f;
        [SerializeField] private float _maxZoom = 10f;
        [SerializeField] private float _zoomSpeed = 2f;

        // Components
        private Camera _camera;

        // State
        private float _currentZoom;
        private Vector3 _velocity = Vector3.zero;

        #region Properties
        public Transform Target
        {
            get => _target;
            set => _target = value;
        }

        public Bounds CameraBounds
        {
            get => _cameraBounds;
            set
            {
                _cameraBounds = value;
                _useBoundaries = true;
            }
        }

        public float CurrentZoom => _currentZoom;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _currentZoom = _camera.orthographicSize;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            UpdateCameraPosition();

            if (_allowZoom)
                UpdateCameraZoom();
        }
        #endregion

        #region Camera Position
        private void UpdateCameraPosition()
        {
            Vector3 targetPosition = _target.position + _offset;

            // Apply boundaries if enabled
            if (_useBoundaries)
            {
                targetPosition = ClampToBounds(targetPosition);
            }

            // Smooth or instant follow
            if (_smoothFollow)
            {
                float distance = Vector3.Distance(transform.position, targetPosition);

                // Only follow if beyond threshold
                if (distance > _followThreshold)
                {
                    transform.position = Vector3.SmoothDamp(
                        transform.position,
                        targetPosition,
                        ref _velocity,
                        1f / _followSpeed
                    );
                }
            }
            else
            {
                transform.position = targetPosition;
            }
        }

        private Vector3 ClampToBounds(Vector3 position)
        {
            // Calculate camera viewport size in world units
            float vertExtent = _camera.orthographicSize;
            float horizExtent = vertExtent * _camera.aspect;

            // Clamp position to keep camera within bounds
            float minX = _cameraBounds.min.x + horizExtent;
            float maxX = _cameraBounds.max.x - horizExtent;
            float minY = _cameraBounds.min.y + vertExtent;
            float maxY = _cameraBounds.max.y - vertExtent;

            position.x = Mathf.Clamp(position.x, minX, maxX);
            position.y = Mathf.Clamp(position.y, minY, maxY);

            return position;
        }
        #endregion

        #region Camera Zoom
        private void UpdateCameraZoom()
        {
            // Smoothly interpolate to target zoom
            _camera.orthographicSize = Mathf.Lerp(
                _camera.orthographicSize,
                _currentZoom,
                Time.deltaTime * _zoomSpeed
            );
        }

        /// <summary>
        /// Sets the camera zoom level
        /// </summary>
        public void SetZoom(float zoom)
        {
            _currentZoom = Mathf.Clamp(zoom, _minZoom, _maxZoom);
        }

        /// <summary>
        /// Adjusts zoom by a delta amount
        /// </summary>
        public void AdjustZoom(float delta)
        {
            SetZoom(_currentZoom + delta);
        }

        /// <summary>
        /// Resets zoom to default
        /// </summary>
        public void ResetZoom()
        {
            _currentZoom = (_minZoom + _maxZoom) / 2f;
        }
        #endregion

        #region Camera Effects
        /// <summary>
        /// Instantly snaps camera to target position
        /// </summary>
        public void SnapToTarget()
        {
            if (_target == null) return;

            Vector3 targetPosition = _target.position + _offset;

            if (_useBoundaries)
            {
                targetPosition = ClampToBounds(targetPosition);
            }

            transform.position = targetPosition;
            _velocity = Vector3.zero;
        }

        /// <summary>
        /// Instantly moves camera to a specific position
        /// </summary>
        public void SnapToPosition(Vector3 position)
        {
            Vector3 targetPosition = position + _offset;

            if (_useBoundaries)
            {
                targetPosition = ClampToBounds(targetPosition);
            }

            transform.position = targetPosition;
            _velocity = Vector3.zero;
        }

        /// <summary>
        /// Shakes the camera for a duration
        /// </summary>
        public void Shake(float intensity, float duration)
        {
            // TODO: Implement camera shake coroutine
            // For Phase 4, camera shake can be implemented in Phase 6 (Polish)
            Debug.Log($"Camera shake requested: intensity={intensity}, duration={duration}");
        }
        #endregion

        #region Utility Methods
        /// <summary>
        /// Sets camera boundaries based on world map size
        /// </summary>
        public void SetBoundsFromWorldMap(Vector2 worldSize)
        {
            _cameraBounds = new Bounds(
                new Vector3(worldSize.x / 2f, worldSize.y / 2f, 0f),
                new Vector3(worldSize.x, worldSize.y, 1f)
            );
            _useBoundaries = true;
        }

        /// <summary>
        /// Enables or disables camera boundaries
        /// </summary>
        public void SetBoundariesEnabled(bool enabled)
        {
            _useBoundaries = enabled;
        }

        /// <summary>
        /// Updates follow speed
        /// </summary>
        public void SetFollowSpeed(float speed)
        {
            _followSpeed = Mathf.Max(0.1f, speed);
        }

        /// <summary>
        /// Converts world position to screen point
        /// </summary>
        public Vector3 WorldToScreenPoint(Vector3 worldPosition)
        {
            return _camera.WorldToScreenPoint(worldPosition);
        }

        /// <summary>
        /// Converts screen point to world position
        /// </summary>
        public Vector3 ScreenToWorldPoint(Vector3 screenPosition)
        {
            return _camera.ScreenToWorldPoint(screenPosition);
        }

        /// <summary>
        /// Checks if a world position is visible to the camera
        /// </summary>
        public bool IsPositionVisible(Vector3 worldPosition)
        {
            Vector3 viewportPoint = _camera.WorldToViewportPoint(worldPosition);
            return viewportPoint.x >= 0 && viewportPoint.x <= 1 &&
                   viewportPoint.y >= 0 && viewportPoint.y <= 1 &&
                   viewportPoint.z > 0;
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            if (_useBoundaries)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(_cameraBounds.center, _cameraBounds.size);
            }

            // Draw camera viewport
            if (_camera != null)
            {
                Gizmos.color = Color.yellow;
                float vertExtent = _camera.orthographicSize;
                float horizExtent = vertExtent * _camera.aspect;
                Vector3 size = new Vector3(horizExtent * 2f, vertExtent * 2f, 0.1f);
                Gizmos.DrawWireCube(transform.position, size);
            }

            // Draw line to target
            if (_target != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(transform.position, _target.position);
            }
        }
        #endregion
    }
}