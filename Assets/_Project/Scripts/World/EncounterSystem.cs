using FF1.Character;
using FF1.Combat;
using FF1.Core;
using FF1.Data;
using System.Collections.Generic;
using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Manages random encounters based on step counter and terrain type
    /// FIXED VERSION - Compatible with MonoBehaviour BattleEntity
    /// </summary>
    public class EncounterSystem : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private EncounterTable[] _encounterTables;
        [SerializeField] private WorldMap _worldMap;

        [Header("Encounter Settings")]
        [Tooltip("Base steps until encounter (FF1 uses 15 ±10)")]
        [SerializeField] private int _baseStepsUntilEncounter = 15;
        [SerializeField] private int _encounterVariance = 10;
        [SerializeField] private int _minSteps = 5;
        [SerializeField] private int _maxSteps = 25;

        [Header("Encounter Modifiers")]
        [SerializeField] private bool _encountersEnabled = true;
        [SerializeField] private float _globalEncounterRateModifier = 1f;

        // State
        private int _stepsUntilEncounter;
        private int _currentStepCount = 0;
        private bool _inEncounter = false;

        // Components
        private PlayerController _playerController;

        // Events
        public event System.Action<EnemyDefinition[]> OnEncounterTriggered;

        #region Properties
        public bool EncountersEnabled
        {
            get => _encountersEnabled;
            set => _encountersEnabled = value;
        }

        public float GlobalEncounterRate
        {
            get => _globalEncounterRateModifier;
            set => _globalEncounterRateModifier = Mathf.Max(0f, value);
        }

        public int StepsUntilEncounter => _stepsUntilEncounter;
        public int CurrentStepCount => _currentStepCount;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _playerController = FindFirstObjectByType<PlayerController>();

            if (_playerController == null)
            {
                Debug.LogError("PlayerController not found! EncounterSystem requires PlayerController.");
                enabled = false;
                return;
            }

            if (_worldMap == null)
            {
                _worldMap = FindFirstObjectByType<WorldMap>();
            }

            RollNextEncounter();
        }

        private void OnEnable()
        {
            if (_playerController != null)
            {
                _playerController.OnStepTaken += HandleStepTaken;
            }

            GameEvents.OnBattleEnded += HandleBattleEnd;
        }

        private void OnDisable()
        {
            if (_playerController != null)
            {
                _playerController.OnStepTaken -= HandleStepTaken;
            }

            GameEvents.OnBattleEnded -= HandleBattleEnd;
        }
        #endregion

        #region Step Processing
        private void HandleStepTaken(int totalSteps)
        {
            if (!_encountersEnabled || _inEncounter)
                return;

            _currentStepCount++;

            if (_currentStepCount >= _stepsUntilEncounter)
            {
                AttemptEncounter();
            }
        }

        private void AttemptEncounter()
        {
            if (_worldMap != null && !_worldMap.AreEncountersEnabledAt(_playerController.transform.position))
            {
                Debug.Log("Encounters disabled at current location");
                ResetStepCounter();
                return;
            }

            float terrainModifier = 1f;
            if (_worldMap != null)
            {
                terrainModifier = _worldMap.GetEncounterRateAt(_playerController.transform.position);
            }

            float encounterChance = terrainModifier * _globalEncounterRateModifier;
            if (Random.value > encounterChance)
            {
                Debug.Log($"Encounter avoided (chance was {encounterChance:P0})");
                ResetStepCounter();
                return;
            }

            TriggerEncounter();
        }
        #endregion

        #region Encounter Generation
        private void TriggerEncounter()
        {
            _inEncounter = true;

            TerrainType terrain = TerrainType.Plains;
            if (_worldMap != null)
            {
                terrain = _worldMap.GetTerrainAtWorld(_playerController.transform.position);
            }

            EnemyDefinition[] enemies = GenerateEnemyGroup(terrain);

            if (enemies == null || enemies.Length == 0)
            {
                Debug.LogWarning($"No enemies generated for terrain {terrain}");
                _inEncounter = false;
                ResetStepCounter();
                return;
            }

            Debug.Log($"Encounter triggered! {enemies.Length} enemies on {terrain} terrain");

            _playerController.LockMovement();

            OnEncounterTriggered?.Invoke(enemies);
            GameEvents.TriggerEncounter(enemies);

            TransitionToBattle(enemies);
        }

        private EnemyDefinition[] GenerateEnemyGroup(TerrainType terrain)
        {
            EncounterTable table = GetEncounterTableForTerrain(terrain);

            if (table == null)
            {
                Debug.LogWarning($"No encounter table found for terrain: {terrain}");
                return null;
            }

            EncounterGroup group = SelectWeightedEncounterGroup(table);

            if (group == null || group.enemies == null || group.enemies.Length == 0)
            {
                Debug.LogWarning("Selected encounter group has no enemies");
                return null;
            }

            int enemyCount = Random.Range(table.minEnemies, table.maxEnemies + 1);
            enemyCount = Mathf.Min(enemyCount, group.enemies.Length);

            List<EnemyDefinition> selectedEnemies = new List<EnemyDefinition>();
            for (int i = 0; i < enemyCount; i++)
            {
                EnemyDefinition enemy = group.enemies[Random.Range(0, group.enemies.Length)];
                selectedEnemies.Add(enemy);
            }

            return selectedEnemies.ToArray();
        }

        private EncounterTable GetEncounterTableForTerrain(TerrainType terrain)
        {
            if (_encounterTables == null || _encounterTables.Length == 0)
                return null;

            foreach (EncounterTable table in _encounterTables)
            {
                if (table.terrain == terrain)
                    return table;
            }

            foreach (EncounterTable table in _encounterTables)
            {
                if (table.terrain == TerrainType.Plains)
                    return table;
            }

            return _encounterTables[0];
        }

        private EncounterGroup SelectWeightedEncounterGroup(EncounterTable table)
        {
            if (table.possibleEncounters == null || table.possibleEncounters.Length == 0)
                return null;

            float totalWeight = 0f;
            foreach (EncounterGroup group in table.possibleEncounters)
            {
                totalWeight += group.weight;
            }

            float randomValue = Random.Range(0f, totalWeight);
            float cumulativeWeight = 0f;

            foreach (EncounterGroup group in table.possibleEncounters)
            {
                cumulativeWeight += group.weight;
                if (randomValue <= cumulativeWeight)
                {
                    return group;
                }
            }

            return table.possibleEncounters[0];
        }
        #endregion

        #region Battle Transition - FIXED VERSION
        private void TransitionToBattle(EnemyDefinition[] enemies)
        {
            // Create BattleEntities from EnemyDefinitions
            List<BattleEntity> enemyEntities = new List<BattleEntity>();
            foreach (var enemyDef in enemies)
            {
                BattleEntity entity = CreateEnemyEntity(enemyDef);
                if (entity != null)
                {
                    enemyEntities.Add(entity);
                }
            }

            // Get player party
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager == null)
            {
                Debug.LogError("PartyManager not found!");
                _inEncounter = false;
                _playerController.UnlockMovement();
                return;
            }

            List<BattleEntity> playerEntities = new List<BattleEntity>();
            foreach (var character in partyManager.Party)
            {
                BattleEntity playerEntity = character.CreateBattleEntity();
                if (playerEntity != null)
                {
                    playerEntities.Add(playerEntity);
                }
            }

            // Change to battle state
            GameStateManager gameStateManager = GameStateManager.Instance;
            if (gameStateManager != null)
            {
                gameStateManager.ChangeState(GameState.Battle);
            }

            // Trigger battle start event
            GameEvents.TriggerBattleStarted();
        }

        private BattleEntity CreateEnemyEntity(EnemyDefinition enemyDef)
        {
            // Create GameObject for the enemy BattleEntity
            GameObject enemyObj = new GameObject($"Enemy_{enemyDef.EnemyName}");
            BattleEntity entity = enemyObj.AddComponent<BattleEntity>();

            // Create EnemyData from EnemyDefinition
            EnemyData enemyData = new EnemyData
            {
                EnemyName = enemyDef.EnemyName,
                IsPlayer = false,
                Level = enemyDef.Level,
                MaxHP = enemyDef.MaxHP,
                MaxMP = enemyDef.MaxMP,
                Attack = enemyDef.Attack,
                Defense = enemyDef.Defense,
                MagicAttack = enemyDef.MagicAttack,
                MagicDefense = enemyDef.MagicDefense,
                Agility = enemyDef.Agility,
                Luck = enemyDef.Luck,
                BattleSprite = enemyDef.sprite,
                Resistances = new ResistanceProfile() // Default resistances
            };

            // Initialize the BattleEntity with enemy data
            entity.InitializeFromEnemyData(enemyData);

            // Don't destroy when loading battle scene
            DontDestroyOnLoad(enemyObj);

            return entity;
        }
        #endregion

        #region Step Counter Management
        private void RollNextEncounter()
        {
            _stepsUntilEncounter = Random.Range(_minSteps, _maxSteps + 1);
            _currentStepCount = 0;

            Debug.Log($"Next encounter in {_stepsUntilEncounter} steps");
        }

        private void ResetStepCounter()
        {
            RollNextEncounter();
        }
        #endregion

        #region Event Handlers
        private void HandleBattleEnd(bool victory)
        {
            _inEncounter = false;

            if (_playerController != null)
            {
                _playerController.UnlockMovement();
            }

            ResetStepCounter();

            Debug.Log($"Battle ended: {(victory ? "Victory" : "Defeat")}");
        }
        #endregion

        #region Encounter Control
        public void DisableEncountersTemporary(float duration)
        {
            StopAllCoroutines();
            StartCoroutine(DisableEncountersCoroutine(duration));
        }

        private System.Collections.IEnumerator DisableEncountersCoroutine(float duration)
        {
            _encountersEnabled = false;
            Debug.Log($"Encounters disabled for {duration} seconds");

            yield return new WaitForSeconds(duration);

            _encountersEnabled = true;
            Debug.Log("Encounters re-enabled");
        }

        public void ForceEncounter(TerrainType terrain)
        {
            _currentStepCount = _stepsUntilEncounter;
            TriggerEncounter();
        }

        public void Reset()
        {
            _inEncounter = false;
            RollNextEncounter();
        }
        #endregion

        #region Save/Load Support
        public EncounterSaveData GetSaveData()
        {
            return new EncounterSaveData
            {
                stepsUntilEncounter = _stepsUntilEncounter,
                currentStepCount = _currentStepCount,
                encountersEnabled = _encountersEnabled
            };
        }

        public void LoadSaveData(EncounterSaveData data)
        {
            _stepsUntilEncounter = data.stepsUntilEncounter;
            _currentStepCount = data.currentStepCount;
            _encountersEnabled = data.encountersEnabled;
        }
        #endregion
    }

    #region Data Structures
    [System.Serializable]
    public class EncounterTable
    {
        [Header("Terrain")]
        public TerrainType terrain;

        [Header("Enemy Groups")]
        public EncounterGroup[] possibleEncounters;

        [Header("Group Size")]
        [Range(1, 9)]
        public int minEnemies = 1;
        [Range(1, 9)]
        public int maxEnemies = 4;
    }

    [System.Serializable]
    public class EncounterGroup
    {
        [Tooltip("Enemies that can appear in this group")]
        public EnemyDefinition[] enemies;

        [Tooltip("Probability weight for this group (higher = more common)")]
        [Range(0.1f, 10f)]
        public float weight = 1.0f;
    }

    [System.Serializable]
    public struct EncounterSaveData
    {
        public int stepsUntilEncounter;
        public int currentStepCount;
        public bool encountersEnabled;
    }
    #endregion
}