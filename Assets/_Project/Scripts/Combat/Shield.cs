using UnityEngine;

namespace FF1.Combat
{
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
}