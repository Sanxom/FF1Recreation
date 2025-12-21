using System;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

namespace FF1.Core
{
    /// <summary>
    /// Game state enumeration
    /// </summary>
    public enum GameState
    {
        TitleScreen,
        PartyCreation,
        WorldMap,
        Town,
        Dungeon,
        Battle,
        GameOver,
        Paused,
        Menu
    }

    /// <summary>
    /// Base interface for all game states
    /// </summary>
    public interface IGameState
    {
        void Enter();
        void Execute();
        void Exit();
    }

    /// <summary>
    /// Game State Manager - Manages game flow using State Machine pattern
    /// Single source of truth for game state transitions
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        private static GameStateManager _instance;

        [Header("Current State")]
        [SerializeField] private GameState _currentStateType;

        private IGameState _currentState;
        private GameState _previousStateType;

        // State instances
        private TitleScreenState _titleScreenState;
        private PartyCreationState _partyCreationState;
        private WorldMapState _worldMapState;
        private TownState _townState;
        private DungeonState _dungeonState;
        private BattleState _battleState;
        private GameOverState _gameOverState;
        private PausedState _pausedState;
        private MenuState _menuState;

        public static GameStateManager Instance => _instance;
        public GameState CurrentStateType => _currentStateType;
        public GameState PreviousStateType => _previousStateType;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeStates();
            ServiceLocator.Instance.Register(this);
        }

        private void Start()
        {
            // Start with title screen
            ChangeState(GameState.TitleScreen);
        }

        private void Update()
        {
            _currentState?.Execute();
        }

        /// <summary>
        /// Initialize all state instances
        /// </summary>
        private void InitializeStates()
        {
            _titleScreenState = new TitleScreenState(this);
            _partyCreationState = new PartyCreationState(this);
            _worldMapState = new WorldMapState(this);
            _townState = new TownState(this);
            _dungeonState = new DungeonState(this);
            _battleState = new BattleState(this);
            _gameOverState = new GameOverState(this);
            _pausedState = new PausedState(this);
            _menuState = new MenuState(this);
        }

        /// <summary>
        /// Change to a new game state
        /// </summary>
        public void ChangeState(GameState newStateType)
        {
            // Exit current state
            _currentState?.Exit();

            // Store previous state
            _previousStateType = _currentStateType;
            _currentStateType = newStateType;

            // Get new state instance
            _currentState = GetStateInstance(newStateType);

            // Enter new state
            _currentState?.Enter();

            // Trigger event
            GameEvents.TriggerGameStateChanged(newStateType);

            Debug.Log($"[GameStateManager] State changed: {_previousStateType} -> {_currentStateType}");
        }

        /// <summary>
        /// Return to previous state
        /// </summary>
        public void ReturnToPreviousState()
        {
            ChangeState(_previousStateType);
        }

        /// <summary>
        /// Pause the game
        /// </summary>
        public void PauseGame()
        {
            if (_currentStateType != GameState.Paused)
            {
                ChangeState(GameState.Paused);
                GameEvents.TriggerGamePaused();
            }
        }

        /// <summary>
        /// Resume the game
        /// </summary>
        public void ResumeGame()
        {
            if (_currentStateType == GameState.Paused)
            {
                ReturnToPreviousState();
                GameEvents.TriggerGameResumed();
            }
        }

        /// <summary>
        /// Get state instance by type
        /// </summary>
        private IGameState GetStateInstance(GameState stateType)
        {
            return stateType switch
            {
                GameState.TitleScreen => _titleScreenState,
                GameState.PartyCreation => _partyCreationState,
                GameState.WorldMap => _worldMapState,
                GameState.Town => _townState,
                GameState.Dungeon => _dungeonState,
                GameState.Battle => _battleState,
                GameState.GameOver => _gameOverState,
                GameState.Paused => _pausedState,
                GameState.Menu => _menuState,
                _ => throw new ArgumentOutOfRangeException(nameof(stateType), $"Unhandled state type: {stateType}")
            };
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                ServiceLocator.Instance.Unregister<GameStateManager>();
            }
        }
    }

    #region State Implementations

    public class TitleScreenState : IGameState
    {
        private readonly GameStateManager _manager;

        public TitleScreenState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[TitleScreenState] Entered");
            // TODO: Load title screen UI
            // TODO: Play title screen music
        }

        public void Execute()
        {
            // TODO: Handle title screen input
        }

        public void Exit()
        {
            Debug.Log("[TitleScreenState] Exited");
            // TODO: Cleanup title screen
        }
    }

    public class PartyCreationState : IGameState
    {
        private readonly GameStateManager _manager;

        public PartyCreationState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[PartyCreationState] Entered");
            // TODO: Load party creation UI
            // TODO: Initialize character selection
        }

        public void Execute()
        {
            // TODO: Handle party creation input
        }

        public void Exit()
        {
            Debug.Log("[PartyCreationState] Exited");
            // TODO: Save party composition
            // TODO: Cleanup UI
        }
    }

    public class WorldMapState : IGameState
    {
        private readonly GameStateManager _manager;

        public WorldMapState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[WorldMapState] Entered");
            // TODO: Load world map
            // TODO: Play overworld music
            // TODO: Initialize encounter system
        }

        public void Execute()
        {
            // TODO: Handle player movement
            // TODO: Check for encounters
            // TODO: Check for location entry
        }

        public void Exit()
        {
            Debug.Log("[WorldMapState] Exited");
            // TODO: Cleanup world map
        }
    }

    public class TownState : IGameState
    {
        private readonly GameStateManager _manager;

        public TownState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[TownState] Entered");
            // TODO: Load town scene
            // TODO: Play town music
            // TODO: Initialize NPCs
        }

        public void Execute()
        {
            // TODO: Handle player movement in town
            // TODO: Handle NPC interactions
        }

        public void Exit()
        {
            Debug.Log("[TownState] Exited");
            // TODO: Cleanup town
        }
    }

    public class DungeonState : IGameState
    {
        private readonly GameStateManager _manager;

        public DungeonState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[DungeonState] Entered");
            // TODO: Load dungeon scene
            // TODO: Play dungeon music
            // TODO: Initialize encounter system
        }

        public void Execute()
        {
            // TODO: Handle player movement in dungeon
            // TODO: Check for encounters
            // TODO: Handle treasure chests
        }

        public void Exit()
        {
            Debug.Log("[DungeonState] Exited");
            // TODO: Cleanup dungeon
        }
    }

    public class BattleState : IGameState
    {
        private readonly GameStateManager _manager;

        public BattleState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[BattleState] Entered");
            GameEvents.TriggerBattleStarted();
            // TODO: Load battle scene
            // TODO: Play battle music
            // TODO: Initialize battle controller
        }

        public void Execute()
        {
            // TODO: Battle controller handles execution
        }

        public void Exit()
        {
            Debug.Log("[BattleState] Exited");
            GameEvents.TriggerBattleEnded(true);
            // TODO: Cleanup battle
        }
    }

    public class GameOverState : IGameState
    {
        private readonly GameStateManager _manager;

        public GameOverState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[GameOverState] Entered");
            // TODO: Load game over UI
            // TODO: Play game over music
        }

        public void Execute()
        {
            // TODO: Handle game over input
        }

        public void Exit()
        {
            Debug.Log("[GameOverState] Exited");
            // TODO: Cleanup game over screen
        }
    }

    public class PausedState : IGameState
    {
        private readonly GameStateManager _manager;

        public PausedState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[PausedState] Entered");
            Time.timeScale = 0f;
            // TODO: Show pause menu
        }

        public void Execute()
        {
            // TODO: Handle pause menu input
        }

        public void Exit()
        {
            Debug.Log("[PausedState] Exited");
            Time.timeScale = 1f;
            // TODO: Hide pause menu
        }
    }

    public class MenuState : IGameState
    {
        private readonly GameStateManager _manager;

        public MenuState(GameStateManager manager)
        {
            _manager = manager;
        }

        public void Enter()
        {
            Debug.Log("[MenuState] Entered");
            Time.timeScale = 0f;
            // TODO: Show menu UI
        }

        public void Execute()
        {
            // TODO: Handle menu navigation
            // Close menu with Escape key
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _manager.ReturnToPreviousState();
            }
        }

        public void Exit()
        {
            Debug.Log("[MenuState] Exited");
            Time.timeScale = 1f;
            // TODO: Hide menu UI
        }
    }

    #endregion
}