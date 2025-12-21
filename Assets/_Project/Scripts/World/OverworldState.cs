using UnityEngine;
using FF1.Core;

namespace FF1.World
{
    /// <summary>
    /// Game state for world exploration
    /// </summary>
    public class OverworldState : IGameState
    {
        private PlayerController _playerController;
        private EncounterSystem _encounterSystem;
        private WorldMap _worldMap;
        private CameraController _cameraController;

        public void Enter()
        {
            Debug.Log("Entering Overworld State");

            // Find or create required systems
            InitializeSystems();

            // Enable player controller
            if (_playerController != null)
            {
                _playerController.enabled = true;
                _playerController.UnlockMovement();
            }

            // Enable encounter system
            if (_encounterSystem != null)
            {
                _encounterSystem.enabled = true;
                _encounterSystem.EncountersEnabled = true;
            }

            // Enable camera
            if (_cameraController != null)
            {
                _cameraController.enabled = true;
            }

            // Play overworld music
            // TODO: AudioManager integration
            Debug.Log("Playing overworld music");

            // Trigger event
            GameEvents.TriggerGameStateChanged(GameState.WorldMap);
        }

        public void Execute()
        {
            // Handle overworld-specific input and updates
            // Most logic is in individual controllers, so this is minimal

            // Check for location entry
            CheckLocationEntry();

            // Check for menu input
            CheckMenuInput();
        }

        public void Exit()
        {
            Debug.Log("Exiting Overworld State");

            // Save player position
            SavePlayerPosition();

            // Disable player controller
            if (_playerController != null)
            {
                _playerController.LockMovement();
            }

            // Stop encounter system
            if (_encounterSystem != null)
            {
                _encounterSystem.EncountersEnabled = false;
            }

            // Stop overworld music
            Debug.Log("Stopping overworld music");
        }

        private void InitializeSystems()
        {
            _playerController = Object.FindFirstObjectByType<PlayerController>();
            _encounterSystem = Object.FindFirstObjectByType<EncounterSystem>();
            _worldMap = Object.FindFirstObjectByType<WorldMap>();
            _cameraController = Object.FindFirstObjectByType<CameraController>();

            if (_playerController == null)
                Debug.LogWarning("PlayerController not found in scene!");

            if (_encounterSystem == null)
                Debug.LogWarning("EncounterSystem not found in scene!");

            if (_worldMap == null)
                Debug.LogWarning("WorldMap not found in scene!");

            if (_cameraController == null)
                Debug.LogWarning("CameraController not found in scene!");
        }

        private void CheckLocationEntry()
        {
            if (_playerController == null || _worldMap == null)
                return;

            // Check if player is on a location
            Location location = _worldMap.GetLocationAtWorld(_playerController.transform.position);
            if (location != null)
            {
                // Try to enter location
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    location.TryEnter(_playerController);
                }
            }
        }

        private void CheckMenuInput()
        {
            // Check for menu button press
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M))
            {
                OpenMenu();
            }
        }

        private void OpenMenu()
        {
            // Transition to menu state
            GameStateManager gameStateManager = GameStateManager.Instance;
            if (gameStateManager != null)
            {
                gameStateManager.ChangeState(GameState.Menu);
            }
        }

        private void SavePlayerPosition()
        {
            if (_playerController == null)
                return;

            // TODO: Save to SaveSystem
            Vector2Int position = _playerController.GridPosition;
            Debug.Log($"Saving player position: {position}");

            // This would integrate with SaveSystem:
            // SaveManager.Instance.CurrentSaveData.playerPosition = position;
        }
    }
}