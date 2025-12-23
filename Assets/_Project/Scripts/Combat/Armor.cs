using UnityEngine;

namespace FF1.Combat
{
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
}