using UnityEngine;

namespace FF1.Combat
{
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
}