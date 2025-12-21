using FF1.Core;
using FF1.Data;
using System.Collections.Generic;
using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Dungeon implementation - multi-floor locations with encounters and treasure
    /// </summary>
    public class Dungeon : Location
    {
        [Header("Dungeon Specific")]
        [SerializeField] private int _currentFloor = 1;
        [SerializeField] private int _totalFloors = 1;
        [SerializeField] private DungeonFloor[] _floors;

        [Header("Encounters")]
        [SerializeField] private bool _hasEncounters = true;
        [SerializeField] private float _encounterRateModifier = 1.5f;
        [SerializeField] private EncounterTable _encounterTable;

        [Header("Boss")]
        [SerializeField] private bool _hasBoss = false;
        [SerializeField] private int _bossFloor = 1;
        [SerializeField] private Vector2Int _bossPosition;
        [SerializeField] private EnemyDefinition _bossEnemy;

        [Header("Treasure")]
        [SerializeField] private TreasureChest[] _treasureChests;

        [Header("Music")]
        [SerializeField] private AudioClip _dungeonMusic;

        // State
        private EncounterSystem _encounterSystem;
        private float _originalEncounterRate;
        private bool _bossDefeated = false;

        #region Properties
        public int CurrentFloor => _currentFloor;
        public int TotalFloors => _totalFloors;
        public bool BossDefeated => _bossDefeated;
        #endregion

        #region Unity Lifecycle
        protected override void Start()
        {
            base.Start();

            _encounterSystem = FindFirstObjectByType<EncounterSystem>();

            InitializeFloors();
            InitializeTreasure();
        }
        #endregion

        #region Initialization
        private void InitializeFloors()
        {
            if (_floors == null || _floors.Length == 0)
            {
                Debug.LogWarning($"Dungeon {_locationName} has no floors configured");
                return;
            }

            _totalFloors = _floors.Length;
            Debug.Log($"{_locationName} initialized with {_totalFloors} floors");

            // Activate first floor, deactivate others
            for (int i = 0; i < _floors.Length; i++)
            {
                if (_floors[i] != null)
                {
                    _floors[i].gameObject.SetActive(i == 0);
                }
            }
        }

        private void InitializeTreasure()
        {
            if (_treasureChests == null || _treasureChests.Length == 0)
            {
                _treasureChests = GetComponentsInChildren<TreasureChest>(true);
            }

            Debug.Log($"{_locationName} has {_treasureChests.Length} treasure chests");
        }
        #endregion

        #region Location Overrides
        protected override void OnEnter()
        {
            Debug.Log($"Entering dungeon: {_locationName}");

            // Modify encounter rate for dungeons
            if (_encounterSystem != null && _hasEncounters)
            {
                _originalEncounterRate = _encounterSystem.GlobalEncounterRate;
                _encounterSystem.GlobalEncounterRate = _encounterRateModifier;
            }

            // Play dungeon music
            PlayDungeonMusic();

            // Set to first floor
            SetFloor(1);
        }

        protected override void OnExit()
        {
            Debug.Log($"Exiting dungeon: {_locationName}");

            // Restore encounter rate
            if (_encounterSystem != null)
            {
                _encounterSystem.GlobalEncounterRate = _originalEncounterRate;
            }

            // Stop dungeon music
            StopDungeonMusic();
        }
        #endregion

        #region Floor Management
        /// <summary>
        /// Changes to a specific floor
        /// </summary>
        public void SetFloor(int floorNumber)
        {
            if (floorNumber < 1 || floorNumber > _totalFloors)
            {
                Debug.LogWarning($"Invalid floor number: {floorNumber}");
                return;
            }

            _currentFloor = floorNumber;

            // Activate the target floor, deactivate others
            for (int i = 0; i < _floors.Length; i++)
            {
                if (_floors[i] != null)
                {
                    _floors[i].gameObject.SetActive(i == _currentFloor - 1);
                }
            }

            GameEvents.TriggerFloorChanged(_currentFloor);
            Debug.Log($"Changed to floor {_currentFloor}");

            // Check for boss encounter
            CheckBossEncounter();
        }

        /// <summary>
        /// Goes up one floor
        /// </summary>
        public void GoUpFloor()
        {
            if (_currentFloor > 1)
            {
                SetFloor(_currentFloor - 1);
            }
            else
            {
                Debug.Log("Already on first floor");
            }
        }

        /// <summary>
        /// Goes down one floor
        /// </summary>
        public void GoDownFloor()
        {
            if (_currentFloor < _totalFloors)
            {
                SetFloor(_currentFloor + 1);
            }
            else
            {
                Debug.Log("Already on last floor");
            }
        }

        /// <summary>
        /// Gets the current floor data
        /// </summary>
        public DungeonFloor GetCurrentFloor()
        {
            if (_currentFloor < 1 || _currentFloor > _floors.Length)
                return null;

            return _floors[_currentFloor - 1];
        }
        #endregion

        #region Boss Management
        private void CheckBossEncounter()
        {
            if (!_hasBoss || _bossDefeated)
                return;

            if (_currentFloor != _bossFloor)
                return;

            // Check if player is near boss position
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                float distance = Vector2Int.Distance(player.GridPosition, _bossPosition);
                if (distance < 2f)
                {
                    TriggerBossEncounter();
                }
            }
        }

        private void TriggerBossEncounter()
        {
            if (_bossEnemy == null)
            {
                Debug.LogError("Boss enemy not set!");
                return;
            }

            Debug.Log($"Boss encounter triggered: {_bossEnemy.EnemyName}");

            // Lock encounters during boss fight
            if (_encounterSystem != null)
            {
                _encounterSystem.EncountersEnabled = false;
            }

            // Trigger boss battle event
            GameEvents.TriggerBossEncounter(_bossEnemy);

            // Subscribe to battle end
            GameEvents.OnBattleEnded += HandleBossDefeat;
        }

        private void HandleBossDefeat(bool victory)
        {
            GameEvents.OnBattleEnded -= HandleBossDefeat;

            if (victory)
            {
                _bossDefeated = true;
                Debug.Log($"Boss defeated in {_locationName}!");
                GameEvents.TriggerBossDefeated(_bossEnemy.EnemyName);
            }

            // Re-enable encounters
            if (_encounterSystem != null)
            {
                _encounterSystem.EncountersEnabled = true;
            }
        }

        /// <summary>
        /// Gets the boss position on the map
        /// </summary>
        public Vector2Int GetBossPosition()
        {
            return _bossPosition;
        }
        #endregion

        #region Treasure Management
        /// <summary>
        /// Gets all treasure chests in the dungeon
        /// </summary>
        public TreasureChest[] GetTreasureChests()
        {
            return _treasureChests;
        }

        /// <summary>
        /// Gets treasure chests on a specific floor
        /// </summary>
        public TreasureChest[] GetTreasureChestsOnFloor(int floor)
        {
            List<TreasureChest> chestsOnFloor = new List<TreasureChest>();

            if (_treasureChests != null)
            {
                foreach (TreasureChest chest in _treasureChests)
                {
                    if (chest != null && chest.Floor == floor)
                    {
                        chestsOnFloor.Add(chest);
                    }
                }
            }

            return chestsOnFloor.ToArray();
        }
        #endregion

        #region Audio
        private void PlayDungeonMusic()
        {
            if (_dungeonMusic == null) return;

            // TODO: Integrate with AudioManager when implemented in Phase 6
            Debug.Log($"Playing dungeon music for {_locationName}");
        }

        private void StopDungeonMusic()
        {
            // TODO: Integrate with AudioManager
            Debug.Log($"Stopping dungeon music for {_locationName}");
        }
        #endregion

        #region Save/Load Support
        public DungeonSaveData GetSaveData()
        {
            List<bool> chestStates = new List<bool>();
            if (_treasureChests != null)
            {
                foreach (TreasureChest chest in _treasureChests)
                {
                    chestStates.Add(chest != null && chest.IsOpened);
                }
            }

            return new DungeonSaveData
            {
                locationName = _locationName,
                currentFloor = _currentFloor,
                hasBeenDiscovered = _hasBeenDiscovered,
                isLocked = _locked,
                bossDefeated = _bossDefeated,
                openedChests = chestStates.ToArray()
            };
        }

        public void LoadSaveData(DungeonSaveData data)
        {
            _hasBeenDiscovered = data.hasBeenDiscovered;
            _locked = data.isLocked;
            _currentFloor = data.currentFloor;
            _bossDefeated = data.bossDefeated;

            // Restore chest states
            if (data.openedChests != null && _treasureChests != null)
            {
                int count = Mathf.Min(data.openedChests.Length, _treasureChests.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_treasureChests[i] != null && data.openedChests[i])
                    {
                        _treasureChests[i].Open();
                    }
                }
            }

            SetFloor(_currentFloor);
        }
        #endregion

        #region Debug
        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();

            // Draw boss position if applicable
            if (_hasBoss)
            {
                Gizmos.color = Color.red;
                Vector3 bossPos = new Vector3(_bossPosition.x, _bossPosition.y, 0f);
                Gizmos.DrawWireCube(bossPos, Vector3.one * 2f);
                Gizmos.DrawLine(bossPos, bossPos + Vector3.up * 3f);
            }
        }
        #endregion
    }

    #region Supporting Classes
    /// <summary>
    /// Represents a single floor in a dungeon
    /// </summary>
    [System.Serializable]
    public class DungeonFloor
    {
        public GameObject gameObject;
        public int floorNumber;
        public Vector2Int stairsUpPosition;
        public Vector2Int stairsDownPosition;
    }

    /// <summary>
    /// Treasure chest component
    /// </summary>
    public class TreasureChest : MonoBehaviour
    {
        [SerializeField] private int _floor = 1;
        [SerializeField] private bool _isOpened = false;
        [SerializeField] private string _itemId;
        [SerializeField] private int _goldAmount;

        public int Floor => _floor;
        public bool IsOpened => _isOpened;

        public void Open()
        {
            if (_isOpened) return;

            _isOpened = true;
            Debug.Log($"Opened treasure chest: {_itemId} (Gold: {_goldAmount})");

            // TODO: Add item to inventory
            // TODO: Play open animation
        }
    }

    /// <summary>
    /// Save data for dungeon state
    /// </summary>
    [System.Serializable]
    public struct DungeonSaveData
    {
        public string locationName;
        public int currentFloor;
        public bool hasBeenDiscovered;
        public bool isLocked;
        public bool bossDefeated;
        public bool[] openedChests;
    }
    #endregion
}