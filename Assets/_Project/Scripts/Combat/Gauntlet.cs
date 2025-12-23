using UnityEngine;

namespace FF1.Combat
{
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
}