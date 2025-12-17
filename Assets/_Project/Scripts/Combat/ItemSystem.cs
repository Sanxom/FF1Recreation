using UnityEngine;
using FF1.Character;

namespace FF1.Combat
{
    /// <summary>
    /// Base item class - abstract for all item types
    /// </summary>
    public abstract class Item : ScriptableObject
    {
        [Header("Item Identity")]
        [SerializeField] protected string _itemName;
        [SerializeField] protected string _itemId;
        [SerializeField] protected string _description;
        [SerializeField] protected Sprite _icon;

        [Header("Item Properties")]
        [SerializeField] protected int _buyPrice;
        [SerializeField] protected int _sellPrice;
        [SerializeField] protected bool _isKeyItem;

        public string ItemName => _itemName;
        public string ItemId => _itemId;
        public string Description => _description;
        public Sprite Icon => _icon;
        public int BuyPrice => _buyPrice;
        public int SellPrice => _sellPrice;
        public bool IsKeyItem => _isKeyItem;

        protected virtual void OnValidate()
        {
            if (string.IsNullOrEmpty(_itemId))
            {
                _itemId = _itemName.ToLower().Replace(" ", "_");
            }

            // Sell price is typically 50% of buy price
            if (_sellPrice == 0)
            {
                _sellPrice = _buyPrice / 2;
            }
        }
    }

    /// <summary>
    /// Consumable item - can be used in battle or field
    /// </summary>
    [CreateAssetMenu(fileName = "New Consumable", menuName = "FF1/Items/Consumable")]
    public class ConsumableItem : Item
    {
        [Header("Consumable Properties")]
        [SerializeField] private ItemEffectType _effectType;
        [SerializeField] private ItemTargetType _targetType;
        [SerializeField] private bool _usableInBattle = true;
        [SerializeField] private bool _usableInField = true;

        [Header("Effect Values")]
        [SerializeField] private int _healAmount;
        [SerializeField] private int _mpRestoreAmount;
        [SerializeField] private float _reviveHPPercent = 0.25f;
        [SerializeField] private StatusEffectType _statusToCure;
        [SerializeField] private bool _cureAllStatuses;

        [Header("Visual/Audio")]
        [SerializeField] private GameObject _useFXPrefab;
        [SerializeField] private AudioClip _useSFX;

        public ItemEffectType EffectType => _effectType;
        public ItemTargetType TargetType => _targetType;
        public bool UsableInBattle => _usableInBattle;
        public bool UsableInField => _usableInField;

        public int HealAmount => _healAmount;
        public int MPRestoreAmount => _mpRestoreAmount;
        public float ReviveHPPercent => _reviveHPPercent;
        public StatusEffectType StatusToCure => _statusToCure;
        public bool CureAllStatuses => _cureAllStatuses;

        public GameObject UseFXPrefab => _useFXPrefab;
        public AudioClip UseSFX => _useSFX;

        /// <summary>
        /// Can this item be used on the target?
        /// </summary>
        public bool CanUseOn(BattleEntity target)
        {
            switch (_effectType)
            {
                case ItemEffectType.RestoreHP:
                    return target.IsAlive && target.CurrentHP < target.MaxHP;

                case ItemEffectType.RestoreMP:
                    return target.IsAlive && target.CurrentMP < target.MaxMP;

                case ItemEffectType.CureStatus:
                    return target.IsAlive && target.HasStatusEffect(_statusToCure);

                case ItemEffectType.CureAllStatuses:
                    return target.IsAlive && target.ActiveStatusEffects.Count > 0;

                case ItemEffectType.Revive:
                    return target.IsDefeated;

                case ItemEffectType.FullRestore:
                    return target.IsAlive && (target.CurrentHP < target.MaxHP || target.CurrentMP < target.MaxMP);

                default:
                    return true;
            }
        }

        /// <summary>
        /// Get description of item's effect
        /// </summary>
        public string GetEffectDescription()
        {
            return _effectType switch
            {
                ItemEffectType.RestoreHP => $"Restores {_healAmount} HP",
                ItemEffectType.RestoreMP => $"Restores {_mpRestoreAmount} MP",
                ItemEffectType.CureStatus => $"Cures {_statusToCure}",
                ItemEffectType.CureAllStatuses => "Cures all status effects",
                ItemEffectType.Revive => $"Revives with {_reviveHPPercent * 100}% HP",
                ItemEffectType.FullRestore => "Fully restores HP and MP",
                _ => _description
            };
        }
    }

    /// <summary>
    /// Equipment item base class
    /// </summary>
    public abstract class Equipment : Item
    {
        [Header("Equipment Properties")]
        [SerializeField] protected EquipmentSlotType _slotType;
        [SerializeField] protected ClassRestriction[] _allowedClasses;

        [Header("Stat Modifiers")]
        [SerializeField] protected int _attackBonus;
        [SerializeField] protected int _defenseBonus;
        [SerializeField] protected int _magicAttackBonus;
        [SerializeField] protected int _magicDefenseBonus;
        [SerializeField] protected int _agilityBonus;
        [SerializeField] protected int _luckBonus;

        [Header("Resistances")]
        [SerializeField] protected ElementalResistance[] _elementalResistances;
        [SerializeField] protected StatusEffectType[] _statusImmunities;

        public EquipmentSlotType SlotType => _slotType;
        public ClassRestriction[] AllowedClasses => _allowedClasses;

        public int AttackBonus => _attackBonus;
        public int DefenseBonus => _defenseBonus;
        public int MagicAttackBonus => _magicAttackBonus;
        public int MagicDefenseBonus => _magicDefenseBonus;
        public int AgilityBonus => _agilityBonus;
        public int LuckBonus => _luckBonus;

        public ElementalResistance[] ElementalResistances => _elementalResistances;
        public StatusEffectType[] StatusImmunities => _statusImmunities;

        /// <summary>
        /// Check if a character class can equip this item
        /// </summary>
        public bool CanEquip(CharacterClass characterClass)
        {
            if (_allowedClasses == null || _allowedClasses.Length == 0)
                return true; // No restrictions

            foreach (ClassRestriction restriction in _allowedClasses)
            {
                if (restriction.ClassType == characterClass)
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Weapon item
    /// </summary>
    [CreateAssetMenu(fileName = "New Weapon", menuName = "FF1/Items/Weapon")]
    public class Weapon : Equipment
    {
        [Header("Weapon Specific")]
        [SerializeField] private WeaponType _weaponType;
        [SerializeField] private int _hitCount = 1;
        [SerializeField] private float _criticalBonus = 0f;
        [SerializeField] private ElementType _weaponElement = ElementType.None;

        public WeaponType WeaponType => _weaponType;
        public int HitCount => _hitCount;
        public float CriticalBonus => _criticalBonus;
        public ElementType WeaponElement => _weaponElement;

        private void Awake()
        {
            _slotType = EquipmentSlotType.Weapon;
        }
    }

    /// <summary>
    /// Armor item (body armor)
    /// </summary>
    [CreateAssetMenu(fileName = "New Armor", menuName = "FF1/Items/Armor")]
    public class Armor : Equipment
    {
        [Header("Armor Specific")]
        [SerializeField] private ArmorType _armorType;
        [SerializeField] private float _evasionBonus = 0f;

        public ArmorType ArmorType => _armorType;
        public float EvasionBonus => _evasionBonus;

        private void Awake()
        {
            _slotType = EquipmentSlotType.Armor;
        }
    }

    /// <summary>
    /// Shield item
    /// </summary>
    [CreateAssetMenu(fileName = "New Shield", menuName = "FF1/Items/Shield")]
    public class Shield : Equipment
    {
        [Header("Shield Specific")]
        [SerializeField] private float _blockChance = 0.1f;

        public float BlockChance => _blockChance;

        private void Awake()
        {
            _slotType = EquipmentSlotType.Shield;
        }
    }

    /// <summary>
    /// Helmet item
    /// </summary>
    [CreateAssetMenu(fileName = "New Helmet", menuName = "FF1/Items/Helmet")]
    public class Helmet : Equipment
    {
        private void Awake()
        {
            _slotType = EquipmentSlotType.Helmet;
        }
    }

    /// <summary>
    /// Gauntlet item
    /// </summary>
    [CreateAssetMenu(fileName = "New Gauntlet", menuName = "FF1/Items/Gauntlet")]
    public class Gauntlet : Equipment
    {
        [Header("Gauntlet Specific")]
        [SerializeField] private float _accuracyBonus = 0f;

        public float AccuracyBonus => _accuracyBonus;

        private void Awake()
        {
            _slotType = EquipmentSlotType.Gauntlet;
        }
    }

    #region Item Enumerations and Supporting Types

    /// <summary>
    /// Item effect types
    /// </summary>
    public enum ItemEffectType
    {
        RestoreHP,
        RestoreMP,
        CureStatus,
        CureAllStatuses,
        Revive,
        FullRestore,
        Buff,
        TentHeal // Full heal but only usable on overworld
    }

    /// <summary>
    /// Item target types
    /// </summary>
    public enum ItemTargetType
    {
        SingleAlly,
        AllAllies,
        Self
    }

    /// <summary>
    /// Equipment slot types
    /// </summary>
    public enum EquipmentSlotType
    {
        Weapon,
        Armor,
        Shield,
        Helmet,
        Gauntlet
    }

    /// <summary>
    /// Weapon types
    /// </summary>
    public enum WeaponType
    {
        Sword,
        Axe,
        Hammer,
        Knife,
        Staff,
        Nunchaku,
        Unarmed
    }

    /// <summary>
    /// Armor types
    /// </summary>
    public enum ArmorType
    {
        Cloth,
        Leather,
        Chain,
        Plate,
        Robe
    }

    /// <summary>
    /// Class restriction for equipment
    /// </summary>
    [System.Serializable]
    public class ClassRestriction
    {
        public CharacterClass ClassType;
    }

    /// <summary>
    /// Elemental resistance modifier
    /// </summary>
    [System.Serializable]
    public class ElementalResistance
    {
        public ElementType Element;
        [Range(0f, 2f)]
        public float ResistanceModifier = 1.0f; // <1 = resist, >1 = weak, 0 = immune
    }
    #endregion
}