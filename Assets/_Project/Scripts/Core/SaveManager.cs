using UnityEngine;
using FF1.World;

namespace FF1.Core
{
    /// <summary>
    /// Save Manager - High-level interface for saving/loading game state
    /// Uses Command Pattern for save/load operations
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private static SaveManager _instance;
        private ISaveSystem _saveSystem;

        public static SaveManager Instance => _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Initialize save system
            _saveSystem = new JsonSaveSystem();

            ServiceLocator.Instance.Register(this);
        }

        /// <summary>
        /// Save current game state to specified slot
        /// </summary>
        public void SaveGame(int slotIndex)
        {
            FF1SaveData saveData = BuildSaveData();
            _saveSystem.Save(saveData, slotIndex);
        }

        /// <summary>
        /// Load game from specified slot
        /// </summary>
        public void LoadGame(int slotIndex)
        {
            FF1SaveData saveData = _saveSystem.Load(slotIndex);

            if (saveData != null)
            {
                ApplySaveData(saveData);
            }
        }

        /// <summary>
        /// Check if save exists in slot
        /// </summary>
        public bool SaveExists(int slotIndex)
        {
            return _saveSystem.SaveExists(slotIndex);
        }

        /// <summary>
        /// Delete save in specified slot
        /// </summary>
        public void DeleteSave(int slotIndex)
        {
            _saveSystem.DeleteSave(slotIndex);
        }

        /// <summary>
        /// Get metadata for all save slots
        /// </summary>
        public SaveSlotMetadata[] GetAllSaveSlotMetadata()
        {
            SaveSlotMetadata[] metadata = new SaveSlotMetadata[3];

            for (int i = 0; i < 3; i++)
            {
                metadata[i] = _saveSystem.GetSlotMetadata(i);
            }

            return metadata;
        }

        /// <summary>
        /// Build save data from current game state
        /// </summary>
        private FF1SaveData BuildSaveData()
        {
            FF1SaveData saveData = new FF1SaveData();

            // Get party manager
            var partyManager = ServiceLocator.Instance.Get<Character.PartyManager>();
            if (partyManager != null)
            {
                saveData.party = partyManager.GetPartySaveData();
                saveData.gold = partyManager.Gold;
            }
            else
            {
                Debug.LogWarning("[SaveManager] PartyManager not found, saving empty party data");
                saveData.party = new CharacterSaveData[0];
                saveData.gold = 0;
            }

            // Get game state manager for location info
            var gameStateManager = ServiceLocator.Instance.Get<GameStateManager>();
            if (gameStateManager != null)
            {
                saveData.currentLocationName = gameStateManager.CurrentStateType.ToString();
            }

            // World state - to be expanded when world system is implemented
            saveData.playerPosition = Vector2Int.zero;
            saveData.transportMode = MovementMode.OnFoot;
            saveData.unlockedLocations = new bool[0];

            // Quest progression - to be expanded when quest system is implemented
            saveData.questFlags = new string[0];
            saveData.defeatedBosses = new bool[0];

            // Metadata
            saveData.playtime = Time.time; // Will be replaced with proper playtime tracking
            saveData.saveDate = System.DateTime.Now;

            Debug.Log("[SaveManager] Built save data from current game state");

            return saveData;
        }

        /// <summary>
        /// Apply loaded save data to game state
        /// </summary>
        private void ApplySaveData(FF1SaveData saveData)
        {
            Debug.Log("[SaveManager] Applying save data to game state");

            // Apply party data
            var partyManager = ServiceLocator.Instance.Get<Character.PartyManager>();
            if (partyManager != null)
            {
                partyManager.LoadPartyFromSaveData(saveData.party);

                // Set gold
                int goldDifference = saveData.gold - partyManager.Gold;
                if (goldDifference > 0)
                {
                    partyManager.AddGold(goldDifference);
                }
                else if (goldDifference < 0)
                {
                    partyManager.RemoveGold(-goldDifference);
                }
            }
            else
            {
                Debug.LogWarning("[SaveManager] PartyManager not found, cannot apply party data");
            }

            // Apply world state - to be expanded when world system is implemented
            // playerPosition, transportMode, unlockedLocations will be applied here

            // Apply quest progression - to be expanded when quest system is implemented
            // questFlags, defeatedBosses will be applied here

            Debug.Log($"[SaveManager] Loaded save: {saveData.party.Length} characters, {saveData.gold} gold");
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                ServiceLocator.Instance.Unregister<SaveManager>();
            }
        }
    }
}