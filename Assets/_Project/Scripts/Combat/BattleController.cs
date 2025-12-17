using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FF1.Core;

namespace FF1.Combat
{
    /// <summary>
    /// Battle Controller - Manages turn-based combat flow using State Machine pattern
    /// Coordinates all battle systems and entities
    /// </summary>
    public class BattleController : MonoBehaviour
    {
        [Header("Battle Configuration")]
        [SerializeField] private bool _isBossBattle;
        [SerializeField] private bool _canFlee = true;

        [Header("References")]
        [SerializeField] private BattleAnimationController _animationController;
        [SerializeField] private BattleUI _battleUI;

        // Battle participants
        private List<BattleEntity> _playerParty = new List<BattleEntity>();
        private List<BattleEntity> _enemyGroup = new List<BattleEntity>();
        private List<BattleEntity> _allCombatants = new List<BattleEntity>();

        // Turn order queue
        private Queue<BattleEntity> _turnQueue = new Queue<BattleEntity>();
        private Dictionary<BattleEntity, IBattleAction> _queuedActions = new Dictionary<BattleEntity, IBattleAction>();

        // Battle state
        private BattleState _currentState;
        private BattleContext _context;
        private BattleResult _battleResult = BattleResult.InProgress;

        // State instances (public for state transitions)
        public BattleInitializeState _initializeState;
        public TurnOrderCalculationState _turnOrderState;
        public PlayerInputState _playerInputState;
        public EnemyAIState _enemyAIState;
        public ActionExecutionState _actionExecutionState;
        public ResultEvaluationState _resultEvaluationState;
        public BattleEndState _battleEndState;

        #region Initialization

        private void Awake()
        {
            InitializeStates();
            InitializeContext();
        }

        private void InitializeStates()
        {
            _initializeState = new BattleInitializeState(this);
            _turnOrderState = new TurnOrderCalculationState(this);
            _playerInputState = new PlayerInputState(this);
            _enemyAIState = new EnemyAIState(this);
            _actionExecutionState = new ActionExecutionState(this);
            _resultEvaluationState = new ResultEvaluationState(this);
            _battleEndState = new BattleEndState(this);
        }

        private void InitializeContext()
        {
            _context = new BattleContext
            {
                AnimationController = _animationController,
                Inventory = ServiceLocator.Instance.Get<InventorySystem>(), // Will be implemented
                IsBossBattle = _isBossBattle,
                BattleResult = _battleResult
            };
        }

        /// <summary>
        /// Start battle with specified parties
        /// </summary>
        public void StartBattle(List<BattleEntity> playerParty, List<BattleEntity> enemyGroup)
        {
            _playerParty = playerParty;
            _enemyGroup = enemyGroup;
            _allCombatants = new List<BattleEntity>();
            _allCombatants.AddRange(_playerParty);
            _allCombatants.AddRange(_enemyGroup);

            _battleResult = BattleResult.InProgress;
            _context.BattleResult = _battleResult;

            Debug.Log($"[BattleController] Battle started! {_playerParty.Count} heroes vs {_enemyGroup.Count} enemies");

            // Start with initialization state
            ChangeState(_initializeState);
        }

        #endregion

        #region State Management

        /// <summary>
        /// Change battle state
        /// </summary>
        public void ChangeState(BattleState newState)
        {
            _currentState?.Exit();
            _currentState = newState;
            _currentState?.Enter();
        }

        /// <summary>
        /// Update current battle state
        /// </summary>
        private void Update()
        {
            _currentState?.Execute();
        }

        #endregion

        #region Turn Order Management

        /// <summary>
        /// Calculate turn order based on agility
        /// </summary>
        public void CalculateTurnOrder()
        {
            _turnQueue.Clear();
            _queuedActions.Clear();

            // Sort by agility (descending)
            var sortedCombatants = _allCombatants
                .Where(c => c.IsAlive)
                .OrderByDescending(c => c.Agility)
                .ToList();

            // Add randomness to prevent exact order every turn
            sortedCombatants = sortedCombatants
                .OrderByDescending(c => c.Agility + Random.Range(-2, 3))
                .ToList();

            foreach (var combatant in sortedCombatants)
            {
                _turnQueue.Enqueue(combatant);
            }

            Debug.Log($"[BattleController] Turn order calculated: {_turnQueue.Count} combatants");
        }

        /// <summary>
        /// Get next entity in turn order
        /// </summary>
        public BattleEntity GetNextInTurnOrder()
        {
            if (_turnQueue.Count == 0)
                return null;

            return _turnQueue.Dequeue();
        }

        /// <summary>
        /// Queue an action for an entity
        /// </summary>
        public void QueueAction(BattleEntity entity, IBattleAction action)
        {
            _queuedActions[entity] = action;
            Debug.Log($"[BattleController] Action queued: {action.GetActionDescription()}");
        }

        /// <summary>
        /// Get queued action for entity
        /// </summary>
        public IBattleAction GetQueuedAction(BattleEntity entity)
        {
            return _queuedActions.ContainsKey(entity) ? _queuedActions[entity] : null;
        }

        #endregion

        #region Battle Result Evaluation

        /// <summary>
        /// Check if battle has ended
        /// </summary>
        public bool IsBattleOver()
        {
            // Check for player defeat
            bool allPlayersDead = _playerParty.All(p => p.IsDefeated);
            if (allPlayersDead)
            {
                _battleResult = BattleResult.Defeat;
                _context.BattleResult = _battleResult;
                return true;
            }

            // Check for enemy defeat
            bool allEnemiesDead = _enemyGroup.All(e => e.IsDefeated);
            if (allEnemiesDead)
            {
                _battleResult = BattleResult.Victory;
                _context.BattleResult = _battleResult;
                return true;
            }

            // Check for flee
            if (_battleResult == BattleResult.Fled)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// End battle and distribute rewards
        /// </summary>
        public void EndBattle()
        {
            Debug.Log($"[BattleController] Battle ended with result: {_battleResult}");

            switch (_battleResult)
            {
                case BattleResult.Victory:
                    HandleVictory();
                    break;

                case BattleResult.Defeat:
                    HandleDefeat();
                    break;

                case BattleResult.Fled:
                    HandleFlee();
                    break;
            }

            // Transition back to appropriate game state
            GameStateManager.Instance.ReturnToPreviousState();
        }

        private void HandleVictory()
        {
            Debug.Log("[BattleController] Victory!");

            // Calculate rewards
            int totalExperience = Character.ExperienceSystem.CalculateBattleExperience(_enemyGroup.ToArray());
            int totalGold = Character.ExperienceSystem.CalculateBattleGold(_enemyGroup.ToArray());

            // Get party manager
            var partyManager = ServiceLocator.Instance.Get<Character.PartyManager>();

            if (partyManager != null)
            {
                // Distribute experience to alive party members
                partyManager.DistributeExperience(totalExperience);

                // Add gold
                partyManager.AddGold(totalGold);

                Debug.Log($"[BattleController] Rewards: {totalExperience} EXP, {totalGold} Gold");
            }

            // Check for item drops
            var partyLuck = partyManager != null ? partyManager.GetAliveMembers().Average(c => c.CurrentStats.Luck) : 10;

            foreach (var enemy in _enemyGroup)
            {
                // Roll for drops based on enemy data (to be expanded with EnemyDefinition integration)
                if (Character.ExperienceSystem.RollForItemDrop(enemy.Level, (int)partyLuck))
                {
                    Debug.Log($"[BattleController] Item dropped from {enemy.EntityName}!");
                    // TODO: Add item to inventory when inventory system is implemented
                }
            }

            // Play victory fanfare
            // TODO: Integrate with AudioManager when implemented

            GameEvents.TriggerBattleVictory(_enemyGroup);
        }

        private void HandleDefeat()
        {
            Debug.Log("[BattleController] Defeat!");

            // Lose half of gold
            var partyManager = ServiceLocator.Instance.Get<Character.PartyManager>();
            if (partyManager != null)
            {
                int goldLost = partyManager.Gold / 2;
                partyManager.RemoveGold(goldLost);
                Debug.Log($"[BattleController] Lost {goldLost} gold!");
            }

            // Transition to game over state
            GameStateManager.Instance.ChangeState(Core.GameState.GameOver);

            GameEvents.TriggerBattleDefeat();
        }

        private void HandleFlee()
        {
            Debug.Log("[BattleController] Fled from battle!");
        }

        #endregion

        #region Public Accessors

        public List<BattleEntity> PlayerParty => _playerParty;
        public List<BattleEntity> EnemyGroup => _enemyGroup;
        public List<BattleEntity> AllCombatants => _allCombatants;
        public BattleContext Context => _context;
        public BattleUI BattleUI => _battleUI;
        public bool CanFlee => _canFlee && !_isBossBattle;
        public BattleResult BattleResult => _battleResult;

        #endregion
    }

    #region Battle State Implementations

    /// <summary>
    /// Base battle state interface
    /// </summary>
    public interface IBattleState
    {
        void Enter();
        void Execute();
        void Exit();
    }

    /// <summary>
    /// Base battle state class
    /// </summary>
    public abstract class BattleState : IBattleState
    {
        protected BattleController controller;

        public BattleState(BattleController controller)
        {
            this.controller = controller;
        }

        public abstract void Enter();
        public abstract void Execute();
        public abstract void Exit();
    }

    /// <summary>
    /// Battle Initialize State - Set up battle scene
    /// </summary>
    public class BattleInitializeState : BattleState
    {
        public BattleInitializeState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            Debug.Log("[BattleInitializeState] Initializing battle...");

            // Position entities on screen
            // Player party on the left (positions 0-3)
            for (int i = 0; i < controller.PlayerParty.Count; i++)
            {
                var entity = controller.PlayerParty[i];
                Vector3 position = new Vector3(-3f, 1.5f - (i * 1f), 0f);
                entity.transform.position = position;
            }

            // Enemy group on the right (positions 0-N)
            for (int i = 0; i < controller.EnemyGroup.Count; i++)
            {
                var entity = controller.EnemyGroup[i];
                Vector3 position = new Vector3(3f, 1.5f - (i * 1f), 0f);
                entity.transform.position = position;
            }

            // Initialize UI
            if (controller.BattleUI != null)
            {
                // TODO: Full UI initialization when BattleUI is implemented
            }

            // Play battle start animation
            // TODO: Camera shake, screen transition effect

            // Start battle music
            // TODO: Integrate with AudioManager when implemented

            Debug.Log($"[BattleInitializeState] Battle ready: {controller.PlayerParty.Count} vs {controller.EnemyGroup.Count}");

            // Move to turn order calculation
            controller.ChangeState(controller._turnOrderState);
        }

        public override void Execute() { }

        public override void Exit()
        {
            Debug.Log("[BattleInitializeState] Initialization complete");
        }
    }

    /// <summary>
    /// Turn Order Calculation State
    /// </summary>
    public class TurnOrderCalculationState : BattleState
    {
        public TurnOrderCalculationState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            Debug.Log("[TurnOrderCalculationState] Calculating turn order...");

            controller.CalculateTurnOrder();

            // Process per-turn effects (poison, regen, etc.)
            foreach (var entity in controller.AllCombatants)
            {
                if (entity.IsAlive)
                {
                    entity.ProcessPerTurnEffects();
                }
            }

            // Move to input/AI state for first entity
            ProcessNextTurn();
        }

        public override void Execute() { }

        public override void Exit() { }

        private void ProcessNextTurn()
        {
            BattleEntity nextEntity = controller.GetNextInTurnOrder();

            if (nextEntity == null)
            {
                // All turns processed, move to action execution
                controller.ChangeState(controller._actionExecutionState);
                return;
            }

            if (nextEntity.IsPlayerControlled)
            {
                controller.ChangeState(controller._playerInputState);
            }
            else
            {
                controller.ChangeState(controller._enemyAIState);
            }
        }
    }

    /// <summary>
    /// Player Input State - Wait for player command
    /// </summary>
    public class PlayerInputState : BattleState
    {
        private BattleEntity _currentPlayer;

        public PlayerInputState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            _currentPlayer = controller.GetNextInTurnOrder();

            if (_currentPlayer == null)
            {
                Debug.LogWarning("[PlayerInputState] No player entity found!");
                controller.ChangeState(controller._actionExecutionState);
                return;
            }

            Debug.Log($"[PlayerInputState] Awaiting input for {_currentPlayer.EntityName}");

            // Show command menu in UI
            if (controller.BattleUI != null)
            {
                controller.BattleUI.ShowCommandMenu(_currentPlayer);
            }
            else
            {
                // If no UI is available, auto-select basic attack for testing
                Debug.LogWarning("[PlayerInputState] No BattleUI found, auto-selecting attack");
                AutoSelectAttack();
            }
        }

        /// <summary>
        /// Auto-select attack action for testing when UI is not available
        /// </summary>
        private void AutoSelectAttack()
        {
            var aliveEnemies = controller.EnemyGroup.Where(e => e.IsAlive).ToList();
            if (aliveEnemies.Count == 0)
            {
                OnActionSelected(null);
                return;
            }

            var target = aliveEnemies[Random.Range(0, aliveEnemies.Count)];
            var formula = new PhysicalDamageFormula(_currentPlayer.Attack);
            var action = new PhysicalAttackAction(_currentPlayer, new[] { target }, formula);

            OnActionSelected(action);
        }

        public override void Execute()
        {
            // Input is handled by UI callbacks
            // This state waits for action to be queued
        }

        public override void Exit() { }

        public void OnActionSelected(IBattleAction action)
        {
            controller.QueueAction(_currentPlayer, action);

            // Move to next turn or action execution
            BattleEntity nextEntity = controller.GetNextInTurnOrder();
            if (nextEntity != null)
            {
                if (nextEntity.IsPlayerControlled)
                {
                    controller.ChangeState(controller._playerInputState);
                }
                else
                {
                    controller.ChangeState(controller._enemyAIState);
                }
            }
            else
            {
                // All inputs gathered, execute actions
                controller.ChangeState(controller._actionExecutionState);
            }
        }
    }

    /// <summary>
    /// Enemy AI State - AI determines action
    /// </summary>
    public class EnemyAIState : BattleState
    {
        private BattleEntity _currentEnemy;

        public EnemyAIState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            _currentEnemy = controller.GetNextInTurnOrder();

            if (_currentEnemy == null)
            {
                Debug.LogWarning("[EnemyAIState] No enemy entity found!");
                controller.ChangeState(controller._actionExecutionState);
                return;
            }

            Debug.Log($"[EnemyAIState] AI deciding action for {_currentEnemy.EntityName}");

            // Execute AI behavior tree
            IBattleAction action = DecideAction();

            if (action != null)
            {
                controller.QueueAction(_currentEnemy, action);
            }
            else
            {
                Debug.LogWarning($"[EnemyAIState] No valid action for {_currentEnemy.EntityName}");
            }

            // Immediately move to next turn
            BattleEntity nextEntity = controller.GetNextInTurnOrder();
            if (nextEntity != null)
            {
                if (nextEntity.IsPlayerControlled)
                {
                    controller.ChangeState(controller._playerInputState);
                }
                else
                {
                    controller.ChangeState(controller._enemyAIState);
                }
            }
            else
            {
                // All AI decisions made, execute actions
                controller.ChangeState(controller._actionExecutionState);
            }
        }

        public override void Execute() { }

        public override void Exit() { }

        private IBattleAction DecideAction()
        {
            // Get alive player targets
            var alivePlayerEntities = controller.PlayerParty.Where(p => p.IsAlive).ToList();
            if (alivePlayerEntities.Count == 0)
                return null;

            // Basic AI decision tree
            // TODO: Replace with full behavior tree system when AI module is implemented

            // Check if low HP (< 25%) and should defend or heal
            float hpPercent = (float)_currentEnemy.CurrentHP / _currentEnemy.MaxHP;

            if (hpPercent < 0.25f)
            {
                // Low HP: Defend
                return new DefendAction(_currentEnemy);
            }

            // Check if has MP and should cast magic
            if (_currentEnemy.CurrentMP > 0 && Random.value < 0.3f)
            {
                // 30% chance to use magic if available
                // For now, just basic attack - magic AI will be implemented with spell system integration
                // TODO: Implement spell selection AI when enemy spell lists are added
            }

            // Default: Physical attack on random target
            BattleEntity target = alivePlayerEntities[Random.Range(0, alivePlayerEntities.Count)];

            // Determine attack power based on enemy stats
            int weaponPower = _currentEnemy.Attack;
            IDamageFormula formula = new PhysicalDamageFormula(weaponPower);

            return new PhysicalAttackAction(_currentEnemy, new[] { target }, formula);
        }
    }

    /// <summary>
    /// Action Execution State - Execute queued actions in priority order
    /// </summary>
    public class ActionExecutionState : BattleState
    {
        public ActionExecutionState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            Debug.Log("[ActionExecutionState] Executing actions...");
            controller.StartCoroutine(ExecuteAllActions());
        }

        public override void Execute() { }

        public override void Exit() { }

        private IEnumerator ExecuteAllActions()
        {
            // Sort actions by priority
            var sortedActions = controller.AllCombatants
                .Where(e => controller.GetQueuedAction(e) != null)
                .Select(e => controller.GetQueuedAction(e))
                .OrderByDescending(a => a.Priority)
                .ToList();

            foreach (var action in sortedActions)
            {
                if (action.CanExecute(controller.Context))
                {
                    yield return action.Execute(controller.Context);
                }
            }

            // Move to result evaluation
            controller.ChangeState(controller._resultEvaluationState);
        }
    }

    /// <summary>
    /// Result Evaluation State - Check win/loss conditions
    /// </summary>
    public class ResultEvaluationState : BattleState
    {
        public ResultEvaluationState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            Debug.Log("[ResultEvaluationState] Evaluating battle result...");

            if (controller.IsBattleOver())
            {
                controller.ChangeState(controller._battleEndState);
            }
            else
            {
                // Battle continues, start new turn
                controller.ChangeState(controller._turnOrderState);
            }
        }

        public override void Execute() { }

        public override void Exit() { }
    }

    /// <summary>
    /// Battle End State - Cleanup and rewards
    /// </summary>
    public class BattleEndState : BattleState
    {
        public BattleEndState(BattleController controller) : base(controller) { }

        public override void Enter()
        {
            Debug.Log("[BattleEndState] Battle ending...");
            controller.EndBattle();
        }

        public override void Execute() { }

        public override void Exit() { }
    }

    #endregion

    // Placeholder for BattleUI
    public class BattleUI : MonoBehaviour
    {
        public void ShowCommandMenu(BattleEntity entity) { }
    }
}