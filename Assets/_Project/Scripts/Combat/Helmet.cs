using UnityEngine;

namespace FF1.Combat
{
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
}