using System;
using System.IO;
using UnityEngine;

namespace FF1.Core
{
    /// <summary>
    /// Interface for save system implementations
    /// Follows Interface Segregation Principle
    /// </summary>
    public interface ISaveSystem
    {
        void Save(FF1SaveData data, int slotIndex);
        FF1SaveData Load(int slotIndex);
        bool SaveExists(int slotIndex);
        void DeleteSave(int slotIndex);
        SaveSlotMetadata GetSlotMetadata(int slotIndex);
    }

    /// <summary>
    /// JSON-based save system implementation
    /// </summary>
    public class JsonSaveSystem : ISaveSystem
    {
        private const int MAX_SAVE_SLOTS = 3;
        private readonly string _savePath;

        public JsonSaveSystem()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "Saves");

            // Ensure save directory exists
            if (!Directory.Exists(_savePath))
            {
                Directory.CreateDirectory(_savePath);
                Debug.Log($"[JsonSaveSystem] Created save directory at: {_savePath}");
            }
        }

        public void Save(FF1SaveData data, int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                Debug.LogError($"[JsonSaveSystem] Invalid slot index: {slotIndex}");
                return;
            }

            try
            {
                // Update metadata
                data.saveDate = DateTime.Now;

                string filePath = GetSaveFilePath(slotIndex);
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(filePath, json);

                Debug.Log($"[JsonSaveSystem] Game saved to slot {slotIndex} at {filePath}");
                GameEvents.TriggerGameSaved(slotIndex);
            }
            catch (Exception e)
            {
                Debug.LogError($"[JsonSaveSystem] Failed to save game: {e.Message}");
            }
        }

        public FF1SaveData Load(int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                Debug.LogError($"[JsonSaveSystem] Invalid slot index: {slotIndex}");
                return null;
            }

            try
            {
                string filePath = GetSaveFilePath(slotIndex);

                if (!File.Exists(filePath))
                {
                    Debug.LogWarning($"[JsonSaveSystem] No save file found at slot {slotIndex}");
                    return null;
                }

                string json = File.ReadAllText(filePath);
                FF1SaveData data = JsonUtility.FromJson<FF1SaveData>(json);

                Debug.Log($"[JsonSaveSystem] Game loaded from slot {slotIndex}");
                GameEvents.TriggerGameLoaded(slotIndex);

                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[JsonSaveSystem] Failed to load game: {e.Message}");
                return null;
            }
        }

        public bool SaveExists(int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
                return false;

            return File.Exists(GetSaveFilePath(slotIndex));
        }

        public void DeleteSave(int slotIndex)
        {
            if (!IsValidSlotIndex(slotIndex))
            {
                Debug.LogError($"[JsonSaveSystem] Invalid slot index: {slotIndex}");
                return;
            }

            try
            {
                string filePath = GetSaveFilePath(slotIndex);

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    Debug.Log($"[JsonSaveSystem] Deleted save at slot {slotIndex}");
                }
                else
                {
                    Debug.LogWarning($"[JsonSaveSystem] No save file to delete at slot {slotIndex}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[JsonSaveSystem] Failed to delete save: {e.Message}");
            }
        }

        public SaveSlotMetadata GetSlotMetadata(int slotIndex)
        {
            if (!SaveExists(slotIndex))
                return null;

            try
            {
                // For quick metadata display, we could store a separate metadata file
                // For now, we'll load the full save (can be optimized later)
                FF1SaveData data = Load(slotIndex);

                if (data == null)
                    return null;

                return new SaveSlotMetadata
                {
                    slotIndex = slotIndex,
                    partyLeaderName = data.party.Length > 0 ? data.party[0].name : "Unknown",
                    averageLevel = CalculateAverageLevel(data.party),
                    playtime = data.playtime,
                    saveDate = data.saveDate,
                    location = data.currentLocationName
                };
            }
            catch (Exception e)
            {
                Debug.LogError($"[JsonSaveSystem] Failed to get metadata: {e.Message}");
                return null;
            }
        }

        private bool IsValidSlotIndex(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < MAX_SAVE_SLOTS;
        }

        private string GetSaveFilePath(int slotIndex)
        {
            return Path.Combine(_savePath, $"save_slot_{slotIndex}.json");
        }

        private int CalculateAverageLevel(CharacterSaveData[] party)
        {
            if (party == null || party.Length == 0)
                return 1;

            int totalLevel = 0;
            foreach (var character in party)
            {
                totalLevel += character.level;
            }
            return totalLevel / party.Length;
        }
    }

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

    #region Save Data Structures

    /// <summary>
    /// Complete save file data structure
    /// </summary>
    [Serializable]
    public class FF1SaveData
    {
        // Party composition
        public CharacterSaveData[] party = new CharacterSaveData[4];

        // Inventory
        public InventoryData inventory;
        public int gold;

        // World state
        public Vector2Int playerPosition;
        public string currentLocationName;
        public MovementMode transportMode;
        public bool[] unlockedLocations;

        // Quest progression
        public string[] questFlags;
        public bool[] defeatedBosses;

        // Metadata
        public float playtime;
        public DateTime saveDate;
    }

    /// <summary>
    /// Individual character save data
    /// </summary>
    [Serializable]
    public class CharacterSaveData
    {
        public string name;
        public string classType;
        public int level;
        public int currentHP;
        public int maxHP;
        public int currentMP;
        public int maxMP;
        public int experience;

        public EquipmentSaveData equipment;
        public string[] knownSpells;
        public string[] activeStatuses;
    }

    /// <summary>
    /// Equipment save data
    /// </summary>
    [Serializable]
    public class EquipmentSaveData
    {
        public string weaponId;
        public string armorId;
        public string shieldId;
        public string helmetId;
        public string gauntletId;
    }

    /// <summary>
    /// Inventory save data
    /// </summary>
    [Serializable]
    public class InventoryData
    {
        public ItemStackData[] items;
    }

    /// <summary>
    /// Item stack data (item + quantity)
    /// </summary>
    [Serializable]
    public class ItemStackData
    {
        public string itemId;
        public int quantity;
    }

    /// <summary>
    /// Save slot metadata for quick display
    /// </summary>
    [Serializable]
    public class SaveSlotMetadata
    {
        public int slotIndex;
        public string partyLeaderName;
        public int averageLevel;
        public float playtime;
        public DateTime saveDate;
        public string location;
    }

    /// <summary>
    /// Movement modes for world navigation
    /// </summary>
    public enum MovementMode
    {
        OnFoot,
        Canoe,
        Ship,
        Airship
    }

    #endregion
}