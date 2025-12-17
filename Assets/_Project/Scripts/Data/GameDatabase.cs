using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FF1.Combat;

namespace FF1.Data
{
    /// <summary>
    /// Game Database - Centralized ScriptableObject for all game data
    /// Provides easy access to classes, spells, items, enemies, and locations
    /// Singleton pattern for global access
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "FF1/Core/Game Database")]
    public class GameDatabase : ScriptableObject
    {
        private static GameDatabase _instance;

        [Header("Character Classes")]
        [SerializeField] private Character.CharacterClass[] _characterClasses;

        [Header("Spells")]
        [SerializeField] private Spell[] _whiteMagicSpells;
        [SerializeField] private Spell[] _blackMagicSpells;

        [Header("Items")]
        [SerializeField] private ConsumableItem[] _consumables;
        [SerializeField] private Weapon[] _weapons;
        [SerializeField] private Armor[] _armors;
        [SerializeField] private Shield[] _shields;
        [SerializeField] private Helmet[] _helmets;
        [SerializeField] private Gauntlet[] _gauntlets;

        [Header("Enemies")]
        [SerializeField] private EnemyDefinition[] _enemies;

        // Cached dictionaries for fast lookup
        private Dictionary<string, Character.CharacterClass> _classLookup;
        private Dictionary<string, Spell> _spellLookup;
        private Dictionary<string, Item> _itemLookup;
        private Dictionary<string, EnemyDefinition> _enemyLookup;

        #region Singleton Access

        public static GameDatabase Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<GameDatabase>("GameDatabase");

                    if (_instance == null)
                    {
                        Debug.LogError("GameDatabase not found in Resources folder! Please create one.");
                    }
                    else
                    {
                        _instance.BuildLookupTables();
                    }
                }
                return _instance;
            }
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Build lookup tables for fast access
        /// </summary>
        private void BuildLookupTables()
        {
            // Character Classes
            _classLookup = new Dictionary<string, Character.CharacterClass>();
            foreach (var characterClass in _characterClasses)
            {
                if (characterClass != null && !string.IsNullOrEmpty(characterClass.ClassId))
                {
                    _classLookup[characterClass.ClassId] = characterClass;
                }
            }

            // Spells
            _spellLookup = new Dictionary<string, Spell>();

            foreach (var spell in _whiteMagicSpells)
            {
                if (spell != null && !string.IsNullOrEmpty(spell.SpellId))
                {
                    _spellLookup[spell.SpellId] = spell;
                }
            }

            foreach (var spell in _blackMagicSpells)
            {
                if (spell != null && !string.IsNullOrEmpty(spell.SpellId))
                {
                    _spellLookup[spell.SpellId] = spell;
                }
            }

            // Items
            _itemLookup = new Dictionary<string, Item>();

            foreach (var item in _consumables)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            foreach (var item in _weapons)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            foreach (var item in _armors)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            foreach (var item in _shields)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            foreach (var item in _helmets)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            foreach (var item in _gauntlets)
            {
                if (item != null && !string.IsNullOrEmpty(item.ItemId))
                {
                    _itemLookup[item.ItemId] = item;
                }
            }

            // Enemies
            _enemyLookup = new Dictionary<string, EnemyDefinition>();
            foreach (var enemy in _enemies)
            {
                if (enemy != null && !string.IsNullOrEmpty(enemy.EnemyId))
                {
                    _enemyLookup[enemy.EnemyId] = enemy;
                }
            }

            Debug.Log($"[GameDatabase] Loaded: {_classLookup.Count} classes, {_spellLookup.Count} spells, " +
                     $"{_itemLookup.Count} items, {_enemyLookup.Count} enemies");
        }

        private void OnEnable()
        {
            BuildLookupTables();
        }

        #endregion

        #region Character Class Access

        /// <summary>
        /// Get character class by ID
        /// </summary>
        public Character.CharacterClass GetCharacterClass(string classId)
        {
            if (_classLookup.TryGetValue(classId, out var characterClass))
            {
                return characterClass;
            }

            Debug.LogWarning($"Character class not found: {classId}");
            return null;
        }

        /// <summary>
        /// Get all base character classes (non-promoted)
        /// </summary>
        public Character.CharacterClass[] GetBaseCharacterClasses()
        {
            return _characterClasses.Where(c => !c.ClassName.Contains("Knight") &&
                                                !c.ClassName.Contains("Ninja") &&
                                                !c.ClassName.Contains("Master") &&
                                                !c.ClassName.Contains("Wizard")).ToArray();
        }

        /// <summary>
        /// Get all character classes
        /// </summary>
        public Character.CharacterClass[] GetAllCharacterClasses()
        {
            return _characterClasses;
        }

        #endregion

        #region Spell Access

        /// <summary>
        /// Get spell by ID
        /// </summary>
        public Spell GetSpell(string spellId)
        {
            if (_spellLookup.TryGetValue(spellId, out var spell))
            {
                return spell;
            }

            Debug.LogWarning($"Spell not found: {spellId}");
            return null;
        }

        /// <summary>
        /// Get all white magic spells
        /// </summary>
        public Spell[] GetWhiteMagicSpells()
        {
            return _whiteMagicSpells;
        }

        /// <summary>
        /// Get all black magic spells
        /// </summary>
        public Spell[] GetBlackMagicSpells()
        {
            return _blackMagicSpells;
        }

        /// <summary>
        /// Get spells by level
        /// </summary>
        public Spell[] GetSpellsByLevel(int level, SpellSchool school)
        {
            Spell[] spells = school == SpellSchool.WhiteMagic ? _whiteMagicSpells : _blackMagicSpells;
            return spells.Where(s => s.SpellLevel == level).ToArray();
        }

        #endregion

        #region Item Access

        /// <summary>
        /// Get item by ID
        /// </summary>
        public Item GetItem(string itemId)
        {
            if (_itemLookup.TryGetValue(itemId, out var item))
            {
                return item;
            }

            Debug.LogWarning($"Item not found: {itemId}");
            return null;
        }

        /// <summary>
        /// Get equipment by ID (with type safety)
        /// </summary>
        public Equipment GetEquipment(string itemId)
        {
            return GetItem(itemId) as Equipment;
        }

        /// <summary>
        /// Get consumable by ID
        /// </summary>
        public ConsumableItem GetConsumable(string itemId)
        {
            return GetItem(itemId) as ConsumableItem;
        }

        /// <summary>
        /// Get all weapons
        /// </summary>
        public Weapon[] GetAllWeapons()
        {
            return _weapons;
        }

        /// <summary>
        /// Get all armors
        /// </summary>
        public Armor[] GetAllArmors()
        {
            return _armors;
        }

        /// <summary>
        /// Get all shields
        /// </summary>
        public Shield[] GetAllShields()
        {
            return _shields;
        }

        /// <summary>
        /// Get all helmets
        /// </summary>
        public Helmet[] GetAllHelmets()
        {
            return _helmets;
        }

        /// <summary>
        /// Get all gauntlets
        /// </summary>
        public Gauntlet[] GetAllGauntlets()
        {
            return _gauntlets;
        }

        /// <summary>
        /// Get all consumables
        /// </summary>
        public ConsumableItem[] GetAllConsumables()
        {
            return _consumables;
        }

        /// <summary>
        /// Get equipment by slot type
        /// </summary>
        public Equipment[] GetEquipmentBySlot(EquipmentSlotType slotType)
        {
            return slotType switch
            {
                EquipmentSlotType.Weapon => _weapons.Cast<Equipment>().ToArray(),
                EquipmentSlotType.Armor => _armors.Cast<Equipment>().ToArray(),
                EquipmentSlotType.Shield => _shields.Cast<Equipment>().ToArray(),
                EquipmentSlotType.Helmet => _helmets.Cast<Equipment>().ToArray(),
                EquipmentSlotType.Gauntlet => _gauntlets.Cast<Equipment>().ToArray(),
                _ => new Equipment[0]
            };
        }

        #endregion

        #region Enemy Access

        /// <summary>
        /// Get enemy definition by ID
        /// </summary>
        public EnemyDefinition GetEnemy(string enemyId)
        {
            if (_enemyLookup.TryGetValue(enemyId, out var enemy))
            {
                return enemy;
            }

            Debug.LogWarning($"Enemy not found: {enemyId}");
            return null;
        }

        /// <summary>
        /// Get all enemies
        /// </summary>
        public EnemyDefinition[] GetAllEnemies()
        {
            return _enemies;
        }

        /// <summary>
        /// Get enemies by level range
        /// </summary>
        public EnemyDefinition[] GetEnemiesByLevelRange(int minLevel, int maxLevel)
        {
            return _enemies.Where(e => e.Level >= minLevel && e.Level <= maxLevel).ToArray();
        }

        #endregion

        #region Validation

        private void OnValidate()
        {
            // Validate that all items have unique IDs
            ValidateUniqueIds(_characterClasses, c => c.ClassId, "Character Classes");
            ValidateUniqueIds(_whiteMagicSpells, s => s.SpellId, "White Magic Spells");
            ValidateUniqueIds(_blackMagicSpells, s => s.SpellId, "Black Magic Spells");
            ValidateUniqueIds(_weapons, i => i.ItemId, "Weapons");
            ValidateUniqueIds(_armors, i => i.ItemId, "Armors");
            ValidateUniqueIds(_shields, i => i.ItemId, "Shields");
            ValidateUniqueIds(_helmets, i => i.ItemId, "Helmets");
            ValidateUniqueIds(_gauntlets, i => i.ItemId, "Gauntlets");
            ValidateUniqueIds(_consumables, i => i.ItemId, "Consumables");
            ValidateUniqueIds(_enemies, e => e.EnemyId, "Enemies");
        }

        private void ValidateUniqueIds<T>(T[] items, System.Func<T, string> getId, string category) where T : Object
        {
            if (items == null)
                return;

            var ids = new HashSet<string>();
            var duplicates = new List<string>();

            foreach (var item in items)
            {
                if (item == null)
                    continue;

                string id = getId(item);
                if (string.IsNullOrEmpty(id))
                    continue;

                if (ids.Contains(id))
                {
                    duplicates.Add(id);
                }
                else
                {
                    ids.Add(id);
                }
            }

            if (duplicates.Count > 0)
            {
                Debug.LogWarning($"[GameDatabase] Duplicate IDs in {category}: {string.Join(", ", duplicates)}");
            }
        }

        #endregion
    }

    #region Enemy Definition

    /// <summary>
    /// Enemy Definition ScriptableObject
    /// </summary>
    [CreateAssetMenu(fileName = "New Enemy", menuName = "FF1/Combat/Enemy")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _enemyName;
        [SerializeField] private string _enemyId;
        [SerializeField] private string _description;
        [SerializeField] private Sprite _battleSprite;

        [Header("Stats")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _maxHP = 50;
        [SerializeField] private int _maxMP = 0;
        [SerializeField] private int _attack = 10;
        [SerializeField] private int _defense = 5;
        [SerializeField] private int _magicAttack = 5;
        [SerializeField] private int _magicDefense = 5;
        [SerializeField] private int _agility = 10;
        [SerializeField] private int _luck = 10;

        [Header("Rewards")]
        [SerializeField] private int _experienceReward = 50;
        [SerializeField] private int _goldReward = 20;
        [SerializeField] private Item[] _possibleDrops;
        [SerializeField] private float _dropChance = 0.1f;

        [Header("Resistances")]
        [SerializeField] private Combat.ResistanceProfile _resistances;

        [Header("AI Behavior")]
        [SerializeField] private AIBehaviorType _behaviorType;

        public string EnemyName => _enemyName;
        public string EnemyId => _enemyId;
        public string Description => _description;
        public Sprite BattleSprite => _battleSprite;

        public int Level => _level;
        public int MaxHP => _maxHP;
        public int MaxMP => _maxMP;
        public int Attack => _attack;
        public int Defense => _defense;
        public int MagicAttack => _magicAttack;
        public int MagicDefense => _magicDefense;
        public int Agility => _agility;
        public int Luck => _luck;

        public int ExperienceReward => _experienceReward;
        public int GoldReward => _goldReward;
        public Item[] PossibleDrops => _possibleDrops;
        public float DropChance => _dropChance;

        public Combat.ResistanceProfile Resistances => _resistances;
        public AIBehaviorType BehaviorType => _behaviorType;

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_enemyId))
            {
                _enemyId = _enemyName.ToLower().Replace(" ", "_");
            }
        }
    }

    /// <summary>
    /// AI Behavior Types
    /// </summary>
    public enum AIBehaviorType
    {
        Aggressive,     // Always attacks
        Defensive,      // Defends when low HP
        Balanced,       // Mix of attack and defense
        Caster,         // Prefers magic
        Support,        // Buffs allies
        Berserker,      // High damage, low defense
        Cowardly        // Attempts to flee when low HP
    }

    #endregion
}