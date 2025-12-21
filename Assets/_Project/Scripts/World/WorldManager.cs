using FF1.Character;
using FF1.Core;
using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Central manager for all world exploration systems
    /// Coordinates PlayerController, EncounterSystem, WorldMap, etc.
    /// </summary>
    public class WorldManager : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private WorldMap _worldMap;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private CameraController _cameraController;
        [SerializeField] private EncounterSystem _encounterSystem;
        [SerializeField] private TransportManager _transportManager;
        [SerializeField] private DialogueManager _dialogueManager;

        [Header("Configuration")]
        [SerializeField] private TerrainConfiguration _terrainConfig;
        [SerializeField] private LocationData[] _locations;

        [Header("Starting Position")]
        [SerializeField] private Vector2Int _startingPosition = new Vector2Int(128, 128);
        [SerializeField] private MovementMode _startingTransportMode = MovementMode.OnFoot;

        // Singleton instance
        private static WorldManager _instance;
        public static WorldManager Instance => _instance;

        #region Properties
        public WorldMap WorldMap => _worldMap;
        public PlayerController Player => _playerController;
        public CameraController Camera => _cameraController;
        public EncounterSystem Encounters => _encounterSystem;
        public TransportManager Transport => _transportManager;
        public DialogueManager Dialogue => _dialogueManager;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            // Singleton setup
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            // Find systems if not assigned
            AutoDiscoverSystems();

            // Initialize
            Initialize();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
        #endregion

        #region Initialization
        private void AutoDiscoverSystems()
        {
            if (_worldMap == null)
                _worldMap = FindFirstObjectByType<WorldMap>();

            if (_playerController == null)
                _playerController = FindFirstObjectByType<PlayerController>();

            if (_cameraController == null)
                _cameraController = FindFirstObjectByType<CameraController>();

            if (_encounterSystem == null)
                _encounterSystem = FindFirstObjectByType<EncounterSystem>();

            if (_transportManager == null)
                _transportManager = FindFirstObjectByType<TransportManager>();

            if (_dialogueManager == null)
                _dialogueManager = FindFirstObjectByType<DialogueManager>();

            // Log warnings for missing systems
            if (_worldMap == null)
                Debug.LogWarning("WorldMap not found! World exploration will not work properly.");

            if (_playerController == null)
                Debug.LogError("PlayerController not found! This is critical!");

            if (_encounterSystem == null)
                Debug.LogWarning("EncounterSystem not found! No random encounters will occur.");
        }

        private void Initialize()
        {
            Debug.Log("WorldManager initializing...");

            // Setup camera to follow player
            if (_cameraController != null && _playerController != null)
            {
                _cameraController.Target = _playerController.transform;

                if (_worldMap != null)
                {
                    _cameraController.SetBoundsFromWorldMap(_worldMap.MapSize);
                }
            }

            // Initialize locations
            InitializeLocations();

            Debug.Log("WorldManager initialized successfully!");
        }

        private void InitializeLocations()
        {
            if (_locations == null || _locations.Length == 0)
            {
                Debug.LogWarning("No location data assigned to WorldManager");
                return;
            }

            Debug.Log($"Initializing {_locations.Length} locations...");

            foreach (LocationData locationData in _locations)
            {
                if (locationData != null)
                {
                    // Locations are typically placed in the scene manually
                    // This just validates they exist
                    Debug.Log($"- {locationData.LocationName} ({locationData.LocationType})");
                }
            }
        }
        #endregion

        #region Game Control
        /// <summary>
        /// Starts a new game at the default starting position
        /// </summary>
        public void StartNewGame()
        {
            Debug.Log("Starting new game...");

            // Teleport player to starting position
            if (_playerController != null)
            {
                _playerController.TeleportToGrid(_startingPosition);
                _playerController.ResetStepCounter();
            }

            // Set starting transport mode
            if (_transportManager != null)
            {
                _transportManager.SetMode(_startingTransportMode);
            }

            // Reset encounter system
            if (_encounterSystem != null)
            {
                _encounterSystem.Reset();
                _encounterSystem.EncountersEnabled = true;
            }

            // Snap camera to player
            if (_cameraController != null)
            {
                _cameraController.SnapToTarget();
            }

            // Initialize party if not already done
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager != null && partyManager.Party.Count == 0)
            {
                Debug.LogWarning("Party is empty! Make sure to initialize party before starting game.");
            }

            Debug.Log("New game started!");
        }

        /// <summary>
        /// Loads a saved game
        /// </summary>
        public void LoadGame(WorldSaveData saveData)
        {
            Debug.Log("Loading game...");

            // Restore player position
            if (_playerController != null && saveData.playerPosition != Vector2Int.zero)
            {
                _playerController.TeleportToGrid(saveData.playerPosition);
            }

            // Restore transport mode
            if (_transportManager != null)
            {
                _transportManager.LoadSaveData(saveData.transportData);
            }

            // Restore encounter state
            if (_encounterSystem != null)
            {
                _encounterSystem.LoadSaveData(saveData.encounterData);
            }

            // Snap camera to player
            if (_cameraController != null)
            {
                _cameraController.SnapToTarget();
            }

            Debug.Log("Game loaded!");
        }

        /// <summary>
        /// Gets current world save data
        /// </summary>
        public WorldSaveData GetSaveData()
        {
            WorldSaveData data = new WorldSaveData
            {
                playerPosition = _playerController != null ? _playerController.GridPosition : Vector2Int.zero
            };

            if (_transportManager != null)
                data.transportData = _transportManager.GetSaveData();

            if (_encounterSystem != null)
                data.encounterData = _encounterSystem.GetSaveData();

            // TODO: Add location discovery states
            // TODO: Add treasure chest states
            // TODO: Add NPC interaction states

            return data;
        }
        #endregion

        #region World Queries
        /// <summary>
        /// Gets the terrain type at the player's current position
        /// </summary>
        public TerrainType GetPlayerTerrain()
        {
            if (_worldMap == null || _playerController == null)
                return TerrainType.Plains;

            return _worldMap.GetTerrainAtWorld(_playerController.transform.position);
        }

        /// <summary>
        /// Gets the location at the player's current position
        /// </summary>
        public Location GetPlayerLocation()
        {
            if (_worldMap == null || _playerController == null)
                return null;

            return _worldMap.GetLocationAtWorld(_playerController.transform.position);
        }

        /// <summary>
        /// Checks if player can access a terrain type with current transport
        /// </summary>
        public bool CanPlayerAccessTerrain(TerrainType terrain)
        {
            if (_transportManager == null)
                return true;

            return _transportManager.CanAccessTerrain(terrain);
        }
        #endregion

        #region World Events
        /// <summary>
        /// Triggers a scripted encounter
        /// </summary>
        public void TriggerScriptedEncounter(Data.EnemyDefinition[] enemies)
        {
            if (_encounterSystem == null)
            {
                Debug.LogError("EncounterSystem not available!");
                return;
            }

            // TODO: Implement scripted encounter trigger
            Debug.Log("Scripted encounter triggered!");
        }

        /// <summary>
        /// Teleports player to a specific location
        /// </summary>
        public void TeleportToLocation(string locationId)
        {
            if (_locations == null || _playerController == null)
            {
                Debug.LogError("Cannot teleport - missing systems!");
                return;
            }

            foreach (LocationData locationData in _locations)
            {
                if (locationData != null && locationData.LocationId == locationId)
                {
                    _playerController.TeleportToGrid(locationData.EntryPoint);
                    Debug.Log($"Teleported to {locationData.LocationName}");
                    return;
                }
            }

            Debug.LogWarning($"Location not found: {locationId}");
        }

        /// <summary>
        /// Unlocks a transport mode
        /// </summary>
        public void UnlockTransport(MovementMode mode)
        {
            if (_transportManager != null)
            {
                _transportManager.UnlockMode(mode);
            }
        }
        #endregion

        #region Debug Methods
        [ContextMenu("Teleport to Starting Position")]
        private void DebugTeleportToStart()
        {
            if (_playerController != null)
            {
                _playerController.TeleportToGrid(_startingPosition);
                Debug.Log($"Teleported to starting position: {_startingPosition}");
            }
        }

        [ContextMenu("Force Random Encounter")]
        private void DebugForceEncounter()
        {
            if (_encounterSystem != null)
            {
                TerrainType terrain = GetPlayerTerrain();
                _encounterSystem.ForceEncounter(terrain);
            }
        }

        [ContextMenu("Unlock All Transport")]
        private void DebugUnlockAllTransport()
        {
            if (_transportManager != null)
            {
                _transportManager.UnlockMode(MovementMode.Canoe);
                _transportManager.UnlockMode(MovementMode.Ship);
                _transportManager.UnlockMode(MovementMode.Airship);
                Debug.Log("All transport modes unlocked!");
            }
        }

        [ContextMenu("Log Current State")]
        private void DebugLogState()
        {
            Debug.Log("=== World Manager State ===");
            if (_playerController != null)
                Debug.Log($"Player Position: {_playerController.GridPosition}");
            if (_transportManager != null)
                Debug.Log($"Transport Mode: {_transportManager.CurrentMode}");
            if (_encounterSystem != null)
                Debug.Log($"Steps Until Encounter: {_encounterSystem.StepsUntilEncounter}");

            Debug.Log($"Player Terrain: {GetPlayerTerrain()}");

            Location location = GetPlayerLocation();
            if (location != null)
                Debug.Log($"Player Location: {location.LocationName}");
        }
        #endregion
    }

    #region Save Data
    /// <summary>
    /// Complete world save data
    /// </summary>
    [System.Serializable]
    public struct WorldSaveData
    {
        public Vector2Int playerPosition;
        public TransportSaveData transportData;
        public EncounterSaveData encounterData;
        // Future: location states, treasure states, NPC states
    }
    #endregion
}