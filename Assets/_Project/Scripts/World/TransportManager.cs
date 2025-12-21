using UnityEngine;
using FF1.Core;

namespace FF1.World
{
    /// <summary>
    /// Manages player transport modes and terrain accessibility
    /// </summary>
    public class TransportManager : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private TerrainConfiguration _terrainConfig;

        [Header("Transport Settings")]
        [SerializeField] private MovementMode _currentMode = MovementMode.OnFoot;
        [SerializeField] private bool _canoeUnlocked = false;
        [SerializeField] private bool _shipUnlocked = false;
        [SerializeField] private bool _airshipUnlocked = false;

        [Header("Speed Modifiers")]
        [SerializeField] private float _onFootSpeed = 1f;
        [SerializeField] private float _canoeSpeed = 1.2f;
        [SerializeField] private float _shipSpeed = 1.5f;
        [SerializeField] private float _airshipSpeed = 2f;

        [Header("Visual Settings")]
        [SerializeField] private Sprite _onFootSprite;
        [SerializeField] private Sprite _canoeSprite;
        [SerializeField] private Sprite _shipSprite;
        [SerializeField] private Sprite _airshipSprite;

        // Components
        private SpriteRenderer _spriteRenderer;
        private PlayerController _playerController;

        // Events
        public event System.Action<MovementMode, MovementMode> OnTransportModeChanged;

        #region Properties
        public MovementMode CurrentMode => _currentMode;
        public bool CanoeUnlocked => _canoeUnlocked;
        public bool ShipUnlocked => _shipUnlocked;
        public bool AirshipUnlocked => _airshipUnlocked;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            _playerController = GetComponent<PlayerController>();

            if (_terrainConfig == null)
            {
                Debug.LogError("TerrainConfiguration not assigned on TransportManager!");
            }

            UpdateVisuals();
        }

        private void Update()
        {
            // Auto-switch transport mode based on terrain (if applicable)
            CheckAutoSwitchTransport();
        }
        #endregion

        #region Transport Mode Management
        /// <summary>
        /// Attempts to switch to a new transport mode
        /// </summary>
        public bool TrySetMode(MovementMode newMode)
        {
            // Check if mode is unlocked
            if (!IsModeUnlocked(newMode))
            {
                Debug.Log($"Cannot switch to {newMode} - not unlocked yet");
                return false;
            }

            // Check if current terrain allows the new mode
            TerrainType currentTerrain = GetCurrentTerrain();
            if (!CanAccessTerrainWithMode(currentTerrain, newMode))
            {
                Debug.Log($"Cannot switch to {newMode} on {currentTerrain} terrain");
                return false;
            }

            SetMode(newMode);
            return true;
        }

        /// <summary>
        /// Forces a mode change (used for scripted events)
        /// </summary>
        public void SetMode(MovementMode newMode)
        {
            if (_currentMode == newMode) return;

            MovementMode oldMode = _currentMode;
            _currentMode = newMode;

            UpdateVisuals();
            OnTransportModeChanged?.Invoke(oldMode, newMode);

            // Trigger event
            GameEvents.TriggerTransportModeChanged(oldMode, newMode);

            Debug.Log($"Transport mode changed: {oldMode} → {newMode}");
        }

        /// <summary>
        /// Unlocks a transport mode
        /// </summary>
        public void UnlockMode(MovementMode mode)
        {
            switch (mode)
            {
                case MovementMode.Canoe:
                    _canoeUnlocked = true;
                    Debug.Log("Canoe unlocked!");
                    break;
                case MovementMode.Ship:
                    _shipUnlocked = true;
                    Debug.Log("Ship unlocked!");
                    break;
                case MovementMode.Airship:
                    _airshipUnlocked = true;
                    Debug.Log("Airship unlocked!");
                    break;
            }

            GameEvents.TriggerTransportUnlocked(mode);
        }

        private bool IsModeUnlocked(MovementMode mode)
        {
            return mode switch
            {
                MovementMode.OnFoot => true, // Always available
                MovementMode.Canoe => _canoeUnlocked,
                MovementMode.Ship => _shipUnlocked,
                MovementMode.Airship => _airshipUnlocked,
                _ => false
            };
        }
        #endregion

        #region Terrain Accessibility
        /// <summary>
        /// Checks if current mode can access a specific terrain type
        /// </summary>
        public bool CanAccessTerrain(TerrainType terrain)
        {
            return CanAccessTerrainWithMode(terrain, _currentMode);
        }

        /// <summary>
        /// Checks if a specific mode can access a terrain type
        /// </summary>
        public bool CanAccessTerrainWithMode(TerrainType terrain, MovementMode mode)
        {
            if (_terrainConfig == null)
            {
                Debug.LogWarning("TerrainConfiguration not set, allowing all movement");
                return true;
            }

            return _terrainConfig.IsAccessible(terrain, mode);
        }

        /// <summary>
        /// Gets the movement speed modifier for current mode
        /// </summary>
        public float GetSpeedModifier()
        {
            float baseSpeed = _currentMode switch
            {
                MovementMode.OnFoot => _onFootSpeed,
                MovementMode.Canoe => _canoeSpeed,
                MovementMode.Ship => _shipSpeed,
                MovementMode.Airship => _airshipSpeed,
                _ => 1f
            };

            // Apply terrain speed modifier
            TerrainType terrain = GetCurrentTerrain();
            if (_terrainConfig != null)
            {
                float terrainModifier = _terrainConfig.GetSpeedModifier(terrain);
                return baseSpeed * terrainModifier;
            }

            return baseSpeed;
        }

        private TerrainType GetCurrentTerrain()
        {
            // TODO: Query WorldMap for terrain type at current position
            // For now, return Plains as default
            if (_playerController != null)
            {
                // Would query WorldMap with _playerController.GridPosition
                return TerrainType.Plains;
            }

            return TerrainType.Plains;
        }
        #endregion

        #region Auto-Switching
        private void CheckAutoSwitchTransport()
        {
            // Auto-switch rules (FF1 mechanics):
            // - Entering water on foot with canoe unlocked -> switch to canoe
            // - Exiting water with canoe -> switch back to on foot
            // - Entering deep water with ship unlocked -> switch to ship
            // - Airship never auto-switches (must be manually activated)

            if (_currentMode == MovementMode.Airship)
                return; // Airship never auto-switches

            TerrainType terrain = GetCurrentTerrain();

            // Check if we need to switch from on foot to canoe
            if (_currentMode == MovementMode.OnFoot &&
                terrain == TerrainType.Water &&
                _canoeUnlocked)
            {
                // Check if there's a canoe available at this position
                // For now, just auto-switch if water is detected
                TrySetMode(MovementMode.Canoe);
            }

            // Check if we need to switch from canoe back to on foot
            if (_currentMode == MovementMode.Canoe &&
                terrain != TerrainType.Water)
            {
                SetMode(MovementMode.OnFoot);
            }
        }
        #endregion

        #region Visuals
        private void UpdateVisuals()
        {
            if (_spriteRenderer == null) return;

            Sprite newSprite = _currentMode switch
            {
                MovementMode.OnFoot => _onFootSprite,
                MovementMode.Canoe => _canoeSprite,
                MovementMode.Ship => _shipSprite,
                MovementMode.Airship => _airshipSprite,
                _ => _onFootSprite
            };

            if (newSprite != null)
                _spriteRenderer.sprite = newSprite;
        }
        #endregion

        #region Save/Load Support
        /// <summary>
        /// Gets the save data for transport state
        /// </summary>
        public TransportSaveData GetSaveData()
        {
            return new TransportSaveData
            {
                currentMode = _currentMode,
                canoeUnlocked = _canoeUnlocked,
                shipUnlocked = _shipUnlocked,
                airshipUnlocked = _airshipUnlocked
            };
        }

        /// <summary>
        /// Loads transport state from save data
        /// </summary>
        public void LoadSaveData(TransportSaveData data)
        {
            _canoeUnlocked = data.canoeUnlocked;
            _shipUnlocked = data.shipUnlocked;
            _airshipUnlocked = data.airshipUnlocked;

            SetMode(data.currentMode);
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            // Display current mode info
            if (_playerController != null)
            {
                Vector3 position = transform.position + Vector3.up * 2f;
                UnityEditor.Handles.Label(position,
                    $"Mode: {_currentMode}\n" +
                    $"Speed: {GetSpeedModifier():F2}x");
            }
        }
        #endregion
    }

    /// <summary>
    /// Serializable data for transport state saving
    /// </summary>
    [System.Serializable]
    public struct TransportSaveData
    {
        public MovementMode currentMode;
        public bool canoeUnlocked;
        public bool shipUnlocked;
        public bool airshipUnlocked;
    }
}