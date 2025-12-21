using UnityEngine;
using System.Collections.Generic;
using FF1.Core;

namespace FF1.World
{
    /// <summary>
    /// Town implementation - safe zones with NPCs, shops, and inns
    /// </summary>
    public class Town : Location
    {
        [Header("Town Specific")]
        [SerializeField] private NPC[] _npcs;
        [SerializeField] private Shop[] _shops;
        [SerializeField] private Inn _inn;

        [Header("Music")]
        [SerializeField] private AudioClip _townMusic;

        // State
        private EncounterSystem _encounterSystem;
        private bool _encountersWereEnabled;

        #region Unity Lifecycle
        protected override void Start()
        {
            base.Start();

            _encounterSystem = FindFirstObjectByType<EncounterSystem>();

            // Initialize NPCs
            InitializeNPCs();

            // Initialize shops
            InitializeShops();

            // Initialize inn
            InitializeInn();
        }
        #endregion

        #region Initialization
        private void InitializeNPCs()
        {
            if (_npcs == null || _npcs.Length == 0)
            {
                // Find NPCs as children
                _npcs = GetComponentsInChildren<NPC>();
            }

            Debug.Log($"{_locationName} initialized with {_npcs.Length} NPCs");
        }

        private void InitializeShops()
        {
            if (_shops == null || _shops.Length == 0)
            {
                // Find shops as children
                _shops = GetComponentsInChildren<Shop>();
            }

            Debug.Log($"{_locationName} initialized with {_shops.Length} shops");
        }

        private void InitializeInn()
        {
            if (_inn == null)
            {
                _inn = GetComponentInChildren<Inn>();
            }

            if (_inn != null)
            {
                Debug.Log($"{_locationName} has an inn");
            }
        }
        #endregion

        #region Location Overrides
        protected override void OnEnter()
        {
            Debug.Log($"Entering town: {_locationName}");

            // Disable random encounters in towns
            if (_encounterSystem != null)
            {
                _encountersWereEnabled = _encounterSystem.EncountersEnabled;
                _encounterSystem.EncountersEnabled = false;
            }

            // Play town music
            PlayTownMusic();

            // Activate NPCs
            ActivateNPCs(true);
        }

        protected override void OnExit()
        {
            Debug.Log($"Exiting town: {_locationName}");

            // Re-enable encounters
            if (_encounterSystem != null)
            {
                _encounterSystem.EncountersEnabled = _encountersWereEnabled;
            }

            // Deactivate NPCs
            ActivateNPCs(false);

            // Stop town music
            StopTownMusic();
        }
        #endregion

        #region NPC Management
        private void ActivateNPCs(bool active)
        {
            if (_npcs == null) return;

            foreach (NPC npc in _npcs)
            {
                if (npc != null)
                    npc.gameObject.SetActive(active);
            }
        }

        /// <summary>
        /// Gets all NPCs in the town
        /// </summary>
        public NPC[] GetNPCs()
        {
            return _npcs;
        }

        /// <summary>
        /// Gets an NPC by name
        /// </summary>
        public NPC GetNPC(string npcName)
        {
            if (_npcs == null) return null;

            foreach (NPC npc in _npcs)
            {
                if (npc != null && npc.NPCName == npcName)
                    return npc;
            }

            return null;
        }
        #endregion

        #region Shop Management
        /// <summary>
        /// Gets all shops in the town
        /// </summary>
        public Shop[] GetShops()
        {
            return _shops;
        }

        /// <summary>
        /// Gets a shop by type
        /// </summary>
        public Shop GetShop(ShopType shopType)
        {
            if (_shops == null) return null;

            foreach (Shop shop in _shops)
            {
                if (shop != null && shop.Type == shopType)
                    return shop;
            }

            return null;
        }
        #endregion

        #region Inn Access
        /// <summary>
        /// Gets the town's inn
        /// </summary>
        public Inn GetInn()
        {
            return _inn;
        }

        /// <summary>
        /// Checks if the town has an inn
        /// </summary>
        public bool HasInn()
        {
            return _inn != null;
        }
        #endregion

        #region Audio
        private void PlayTownMusic()
        {
            if (_townMusic == null) return;

            // TODO: Integrate with AudioManager when implemented in Phase 6
            Debug.Log($"Playing town music for {_locationName}");
        }

        private void StopTownMusic()
        {
            // TODO: Integrate with AudioManager
            Debug.Log($"Stopping town music for {_locationName}");
        }
        #endregion

        #region Save/Load Support
        public TownSaveData GetSaveData()
        {
            return new TownSaveData
            {
                locationName = _locationName,
                hasBeenDiscovered = _hasBeenDiscovered,
                isLocked = _locked
            };
        }

        public void LoadSaveData(TownSaveData data)
        {
            _hasBeenDiscovered = data.hasBeenDiscovered;
            _locked = data.isLocked;
        }
        #endregion
    }

    /// <summary>
    /// Save data for town state
    /// </summary>
    [System.Serializable]
    public struct TownSaveData
    {
        public string locationName;
        public bool hasBeenDiscovered;
        public bool isLocked;
    }
}