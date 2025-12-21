using FF1.Character;
using FF1.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FF1.World
{
    /// <summary>
    /// Types of locations in the world
    /// </summary>
    public enum LocationType
    {
        Town,
        Castle,
        Dungeon,
        Cave,
        Shrine,
        Tower
    }

    /// <summary>
    /// Base class for all locations (towns, dungeons, etc.)
    /// </summary>
    public abstract class Location : MonoBehaviour
    {
        [Header("Location Properties")]
        [SerializeField] protected string _locationName = "Unknown Location";
        [SerializeField] protected LocationType _locationType;
        [SerializeField] protected string _locationDescription;

        [Header("Entry/Exit")]
        [SerializeField] protected Vector2Int _entryPoint;
        [SerializeField] protected Vector2Int _exitPoint;
        [SerializeField] protected bool _useSceneTransition = true;
        [SerializeField] protected string _sceneName;

        [Header("Requirements")]
        [SerializeField] protected bool _requiresKey = false;
        [SerializeField] protected string _requiredKeyId;
        [SerializeField] protected bool _locked = false;

        // State
        protected bool _isInside = false;
        protected bool _hasBeenDiscovered = false;

        // Events
        public event System.Action<Location> OnLocationEntered;
        public event System.Action<Location> OnLocationExited;
        public event System.Action<Location> OnLocationDiscovered;

        #region Properties
        public string LocationName => _locationName;
        public LocationType LocationType => _locationType;
        public string Description => _locationDescription;
        public Vector2Int EntryPoint => _entryPoint;
        public Vector2Int ExitPoint => _exitPoint;
        public bool IsInside => _isInside;
        public bool IsLocked => _locked;
        public bool HasBeenDiscovered => _hasBeenDiscovered;
        #endregion

        #region Unity Lifecycle
        protected virtual void Start()
        {
            // Register with world map if exists
            WorldMap worldMap = FindFirstObjectByType<WorldMap>();
            if (worldMap != null)
            {
                // WorldMap will automatically discover this location
            }
        }
        #endregion

        #region Entry/Exit
        /// <summary>
        /// Attempts to enter the location
        /// </summary>
        public virtual bool TryEnter(PlayerController player)
        {
            if (_locked)
            {
                if (_requiresKey && !HasRequiredKey())
                {
                    OnEntryDenied();
                    return false;
                }
            }

            Enter(player);
            return true;
        }

        /// <summary>
        /// Enters the location
        /// </summary>
        protected virtual void Enter(PlayerController player)
        {
            _isInside = true;

            // Mark as discovered
            if (!_hasBeenDiscovered)
            {
                _hasBeenDiscovered = true;
                OnLocationDiscovered?.Invoke(this);
                GameEvents.TriggerLocationDiscovered(_locationName);
            }

            // Lock player during transition
            player.LockMovement();

            OnEnter();
            OnLocationEntered?.Invoke(this);
            GameEvents.TriggerLocationEntered(_locationName);

            // Handle scene transition
            if (_useSceneTransition && !string.IsNullOrEmpty(_sceneName))
            {
                LoadLocationScene();
            }
            else
            {
                // Teleport player to entry point
                player.TeleportToGrid(_entryPoint);
                player.UnlockMovement();
            }
        }

        /// <summary>
        /// Exits the location
        /// </summary>
        public virtual void Exit(PlayerController player)
        {
            _isInside = false;

            player.LockMovement();

            OnExit();
            OnLocationExited?.Invoke(this);
            GameEvents.TriggerLocationExited(_locationName);

            // Teleport to exit point
            player.TeleportToGrid(_exitPoint);
            player.UnlockMovement();
        }

        protected virtual void OnEntryDenied()
        {
            Debug.Log($"Cannot enter {_locationName}: Door is locked!");
            // TODO: Show UI message
        }

        protected abstract void OnEnter();
        protected abstract void OnExit();
        #endregion

        #region Scene Management
        protected virtual void LoadLocationScene()
        {
            if (string.IsNullOrEmpty(_sceneName))
            {
                Debug.LogError($"Scene name not set for location: {_locationName}");
                return;
            }

            // Save player position before transition
            SavePlayerPosition();

            // Load scene additively or as single scene
            SceneManager.LoadScene(_sceneName, LoadSceneMode.Single);
        }

        protected virtual void SavePlayerPosition()
        {
            // TODO: Save current world position to SaveSystem
            // SaveManager will handle restoring position on return
        }
        #endregion

        #region Key/Lock System
        protected virtual bool HasRequiredKey()
        {
            if (string.IsNullOrEmpty(_requiredKeyId))
                return true;

            // TODO: Check player inventory for required key
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager != null)
            {
                // partyManager.HasItem(_requiredKeyId);
                return true; // Placeholder
            }

            return false;
        }

        public virtual void Unlock()
        {
            _locked = false;
            Debug.Log($"{_locationName} unlocked!");
        }

        public virtual void Lock()
        {
            _locked = true;
            Debug.Log($"{_locationName} locked!");
        }
        #endregion

        #region Utilities
        /// <summary>
        /// Gets the world position of the entry point
        /// </summary>
        public Vector3 GetEntryWorldPosition()
        {
            WorldMap worldMap = FindFirstObjectByType<WorldMap>();
            if (worldMap != null)
                return worldMap.GridToWorld(_entryPoint);

            return new Vector3(_entryPoint.x, _entryPoint.y, 0f);
        }

        /// <summary>
        /// Gets the world position of the exit point
        /// </summary>
        public Vector3 GetExitWorldPosition()
        {
            WorldMap worldMap = FindFirstObjectByType<WorldMap>();
            if (worldMap != null)
                return worldMap.GridToWorld(_exitPoint);

            return new Vector3(_exitPoint.x, _exitPoint.y, 0f);
        }
        #endregion

        #region Debug
        protected virtual void OnDrawGizmosSelected()
        {
            // Draw entry point
            Gizmos.color = Color.green;
            Vector3 entryPos = new Vector3(_entryPoint.x, _entryPoint.y, 0f);
            Gizmos.DrawWireSphere(entryPos, 0.5f);
            Gizmos.DrawLine(entryPos, entryPos + Vector3.up);

            // Draw exit point
            Gizmos.color = Color.red;
            Vector3 exitPos = new Vector3(_exitPoint.x, _exitPoint.y, 0f);
            Gizmos.DrawWireSphere(exitPos, 0.5f);
            Gizmos.DrawLine(exitPos, exitPos + Vector3.down);

            // Draw connection
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(entryPos, exitPos);
        }
        #endregion
    }
}