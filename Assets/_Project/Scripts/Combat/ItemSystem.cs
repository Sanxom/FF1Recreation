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