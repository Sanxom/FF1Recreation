using UnityEngine;

namespace FF1.Combat
{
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
}