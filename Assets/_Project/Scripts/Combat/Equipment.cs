using UnityEngine;
using FF1.Character;

namespace FF1.Combat
{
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
}