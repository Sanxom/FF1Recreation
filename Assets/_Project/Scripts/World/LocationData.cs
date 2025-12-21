using UnityEngine;
using UnityEngine.SceneManagement;

namespace FF1.World
{
    /// <summary>
    /// ScriptableObject defining a location's properties and data
    /// </summary>
    [CreateAssetMenu(fileName = "New Location", menuName = "FF1/World/Location Data")]
    public class LocationData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _locationName = "New Location";
        [SerializeField] private LocationType _locationType;
        [SerializeField] private string _locationId; // Unique identifier

        [Header("Description")]
        [TextArea(3, 5)]
        [SerializeField] private string _description;

        [Header("World Position")]
        [SerializeField] private Vector2Int _worldPosition;
        [SerializeField] private bool _visibleOnMap = true;

        [Header("Entry/Exit")]
        [SerializeField] private Vector2Int _entryPoint;
        [SerializeField] private Vector2Int _exitPoint;

        [Header("Scene")]
        [SerializeField] private bool _useSceneTransition = true;
        [SerializeField] private string _sceneName;

        [Header("Requirements")]
        [SerializeField] private bool _isLocked = false;
        [SerializeField] private string _requiredKeyId;
        [SerializeField] private int _minimumLevel = 1;

        [Header("Encounters (Dungeons Only)")]
        [SerializeField] private bool _hasEncounters = false;
        [SerializeField] private EncounterTable _encounterTable;
        [SerializeField] private float _encounterRateModifier = 1.5f;

        [Header("NPCs (Towns Only)")]
        [SerializeField] private NPCData[] _npcs;

        [Header("Shops (Towns Only)")]
        [SerializeField] private ShopData[] _shops;

        [Header("Inn (Towns Only)")]
        [SerializeField] private bool _hasInn = false;
        [SerializeField] private int _innBaseCost = 50;

        [Header("Treasure (Dungeons Only)")]
        [SerializeField] private TreasureData[] _treasures;

        [Header("Boss (Dungeons Only)")]
        [SerializeField] private bool _hasBoss = false;
        [SerializeField] private int _bossFloor = 1;
        [SerializeField] private Vector2Int _bossPosition;
        [SerializeField] private Data.EnemyDefinition _bossEnemy;

        [Header("Audio")]
        [SerializeField] private AudioClip _locationMusic;

        #region Properties
        public string LocationName => _locationName;
        public LocationType LocationType => _locationType;
        public string LocationId => _locationId;
        public string Description => _description;
        public Vector2Int WorldPosition => _worldPosition;
        public Vector2Int EntryPoint => _entryPoint;
        public Vector2Int ExitPoint => _exitPoint;
        public bool UseSceneTransition => _useSceneTransition;
        public string SceneName => _sceneName;
        public bool IsLocked => _isLocked;
        public string RequiredKeyId => _requiredKeyId;
        public bool HasEncounters => _hasEncounters;
        public EncounterTable EncounterTable => _encounterTable;
        public NPCData[] NPCs => _npcs;
        public ShopData[] Shops => _shops;
        public bool HasInn => _hasInn;
        public TreasureData[] Treasures => _treasures;
        public bool HasBoss => _hasBoss;
        public AudioClip LocationMusic => _locationMusic;
        #endregion

        #region Validation
        private void OnValidate()
        {
            // Ensure location ID is set
            if (string.IsNullOrEmpty(_locationId))
            {
                _locationId = _locationName.ToLower().Replace(" ", "_");
            }

            // Validate scene name if using scene transition
            if (_useSceneTransition && string.IsNullOrEmpty(_sceneName))
            {
                Debug.LogWarning($"Location {_locationName} uses scene transition but has no scene name!");
            }
        }
        #endregion
    }

    #region Supporting Data Structures
    /// <summary>
    /// NPC data for spawning in locations
    /// </summary>
    [System.Serializable]
    public class NPCData
    {
        public string npcId;
        public string npcName;
        public NPCType npcType;
        public Vector2Int spawnPosition;
        public Sprite sprite;
        public DialogueTree dialogue;
    }

    /// <summary>
    /// Shop data for towns
    /// </summary>
    [System.Serializable]
    public class ShopData
    {
        public string shopId;
        public string shopName;
        public ShopType shopType;
        public Vector2Int shopPosition;
        public ShopItem[] inventory;
    }

    /// <summary>
    /// Treasure chest data
    /// </summary>
    [System.Serializable]
    public class TreasureData
    {
        public string treasureId;
        public Vector2Int position;
        public int floor; // For multi-floor dungeons
        public TreasureContents contents;
    }

    /// <summary>
    /// Contents of a treasure chest
    /// </summary>
    [System.Serializable]
    public class TreasureContents
    {
        public int gold;
        public string[] itemIds;
        public string equipmentId;
    }
    #endregion
}