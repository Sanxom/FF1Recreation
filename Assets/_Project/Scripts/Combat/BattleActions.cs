using System.Collections;
using UnityEngine;

namespace FF1.Combat
{
    /// <summary>
    /// Interface for all battle actions using Command Pattern
    /// Allows for action queuing, replay, and validation
    /// </summary>
    public interface IBattleAction
    {
        BattleEntity Actor { get; }
        BattleEntity[] Targets { get; }
        int Priority { get; }
        bool CanExecute(BattleContext context);
        IEnumerator Execute(BattleContext context);
        string GetActionDescription();
    }

    /// <summary>
    /// Base abstract class for battle actions
    /// Provides common functionality for all actions
    /// </summary>
    public abstract class BattleAction : IBattleAction
    {
        protected BattleEntity _actor;
        protected BattleEntity[] _targets;
        protected int _priority;

        public BattleEntity Actor => _actor;
        public BattleEntity[] Targets => _targets;
        public virtual int Priority => _priority;

        protected BattleAction(BattleEntity actor, BattleEntity[] targets, int priority = 0)
        {
            _actor = actor;
            _targets = targets;
            _priority = priority;
        }

        public abstract bool CanExecute(BattleContext context);
        public abstract IEnumerator Execute(BattleContext context);
        public abstract string GetActionDescription();
    }

    /// <summary>
    /// Physical attack action
    /// </summary>
    public class PhysicalAttackAction : BattleAction
    {
        private readonly IDamageFormula _damageFormula;

        public PhysicalAttackAction(BattleEntity actor, BattleEntity[] targets, IDamageFormula damageFormula)
            : base(actor, targets, priority: 0)
        {
            _damageFormula = damageFormula;
        }

        public override bool CanExecute(BattleContext context)
        {
            // Check if actor is alive and able to act
            if (_actor.CurrentHP <= 0)
                return false;

            // Check for status effects that prevent action (paralysis, sleep, etc.)
            if (_actor.HasStatusEffect(StatusEffectType.Paralyzed) ||
                _actor.HasStatusEffect(StatusEffectType.Sleep))
                return false;

            // Check if at least one target is valid
            foreach (var target in _targets)
            {
                if (target.CurrentHP > 0)
                    return true;
            }

            return false;
        }

        public override IEnumerator Execute(BattleContext context)
        {
            Debug.Log($"{_actor.EntityName} performs Physical Attack!");

            foreach (var target in _targets)
            {
                if (target.CurrentHP <= 0)
                    continue;

                // Calculate damage
                ActionContext actionContext = new ActionContext
                {
                    isCritical = Random.value < _actor.CriticalChance,
                    hitCount = CalculateHitCount()
                };

                int damage = _damageFormula.Calculate(_actor, target, actionContext);

                // Apply damage
                yield return context.AnimationController.PlayAttackSequence(_actor, target, damage);

                target.TakeDamage(damage);

                // Check if target is defeated
                if (target.CurrentHP <= 0)
                {
                    yield return context.AnimationController.PlayDefeatedAnimation(target);
                }
            }
        }

        public override string GetActionDescription()
        {
            return $"{_actor.EntityName} attacks {_targets[0].EntityName}";
        }

        private int CalculateHitCount()
        {
            // FF1 uses hit count based on accuracy
            int hitCount = 0;
            int maxHits = _actor.HitCount;

            for (int i = 0; i < maxHits; i++)
            {
                if (Random.value < _actor.Accuracy)
                    hitCount++;
            }

            return Mathf.Max(1, hitCount); // At least 1 hit
        }
    }

    /// <summary>
    /// Magic casting action
    /// </summary>
    public class MagicCastAction : BattleAction
    {
        private readonly Spell _spell;

        public MagicCastAction(BattleEntity actor, BattleEntity[] targets, Spell spell)
            : base(actor, targets, priority: 10) // Magic has higher priority
        {
            _spell = spell;
        }

        public override bool CanExecute(BattleContext context)
        {
            // Check if actor is alive
            if (_actor.CurrentHP <= 0)
                return false;

            // Check for silence status
            if (_actor.HasStatusEffect(StatusEffectType.Silence))
                return false;

            // Check if actor has enough MP
            if (_actor.CurrentMP < _spell.MPCost)
                return false;

            // Check if targets are valid
            foreach (var target in _targets)
            {
                if (_spell.TargetType == SpellTargetType.Enemy && target.CurrentHP > 0)
                    return true;
                if (_spell.TargetType == SpellTargetType.Ally && target.IsAlly(_actor))
                    return true;
            }

            return false;
        }

        public override IEnumerator Execute(BattleContext context)
        {
            Debug.Log($"{_actor.EntityName} casts {_spell.SpellName}!");

            // Consume MP
            _actor.ConsumeMP(_spell.MPCost);

            // Play cast animation
            yield return context.AnimationController.PlayCastAnimation(_actor, _spell);

            // Apply spell effects
            foreach (var target in _targets)
            {
                yield return ApplySpellEffect(target, context);
            }
        }

        private IEnumerator ApplySpellEffect(BattleEntity target, BattleContext context)
        {
            switch (_spell.EffectType)
            {
                case SpellEffectType.Damage:
                    int damage = _spell.Formula.Calculate(_actor, target, new ActionContext());
                    yield return context.AnimationController.PlaySpellVFX(_spell, target);
                    target.TakeDamage(damage);
                    break;

                case SpellEffectType.Healing:
                    int healing = _spell.Formula.Calculate(_actor, target, new ActionContext());
                    yield return context.AnimationController.PlaySpellVFX(_spell, target);
                    target.Heal(healing);
                    break;

                case SpellEffectType.Buff:
                    yield return context.AnimationController.PlaySpellVFX(_spell, target);
                    target.ApplyStatusEffect(_spell.StatusEffect);
                    break;

                case SpellEffectType.Debuff:
                    yield return context.AnimationController.PlaySpellVFX(_spell, target);
                    target.ApplyStatusEffect(_spell.StatusEffect);
                    break;

                case SpellEffectType.Revive:
                    if (target.CurrentHP <= 0)
                    {
                        yield return context.AnimationController.PlaySpellVFX(_spell, target);
                        target.Revive(_spell.ReviveHPPercent);
                    }
                    break;
            }
        }

        public override string GetActionDescription()
        {
            return $"{_actor.EntityName} casts {_spell.SpellName}";
        }
    }

    /// <summary>
    /// Item use action
    /// </summary>
    public class ItemUseAction : BattleAction
    {
        private readonly ConsumableItem _item;

        public ItemUseAction(BattleEntity actor, BattleEntity[] targets, ConsumableItem item)
            : base(actor, targets, priority: 5)
        {
            _item = item;
        }

        public override bool CanExecute(BattleContext context)
        {
            // Check if actor is alive
            if (_actor.CurrentHP <= 0)
                return false;

            // Check if item is available in inventory
            if (!context.Inventory.HasItem(_item))
                return false;

            return true;
        }

        public override IEnumerator Execute(BattleContext context)
        {
            Debug.Log($"{_actor.EntityName} uses {_item.ItemName}!");

            // Consume item from inventory
            context.Inventory.RemoveItem(_item, 1);

            // Apply item effects
            foreach (var target in _targets)
            {
                yield return ApplyItemEffect(target, context);
            }
        }

        private IEnumerator ApplyItemEffect(BattleEntity target, BattleContext context)
        {
            switch (_item.EffectType)
            {
                case ItemEffectType.RestoreHP:
                    int healing = _item.HealAmount;
                    target.Heal(healing);
                    yield return context.AnimationController.ShowHealingNumber(target, healing);
                    break;

                case ItemEffectType.RestoreMP:
                    int mpRestore = _item.MPRestoreAmount;
                    target.RestoreMP(mpRestore);
                    break;

                case ItemEffectType.CureStatus:
                    target.RemoveStatusEffect(_item.StatusToCure);
                    break;

                case ItemEffectType.Revive:
                    if (target.CurrentHP <= 0)
                    {
                        target.Revive(_item.ReviveHPPercent);
                    }
                    break;
            }

            yield return null;
        }

        public override string GetActionDescription()
        {
            return $"{_actor.EntityName} uses {_item.ItemName}";
        }
    }

    /// <summary>
    /// Defend action (reduces incoming damage)
    /// </summary>
    public class DefendAction : BattleAction
    {
        public DefendAction(BattleEntity actor)
            : base(actor, new BattleEntity[] { actor }, priority: 100) // Defend has highest priority
        {
        }

        public override bool CanExecute(BattleContext context)
        {
            return _actor.CurrentHP > 0;
        }

        public override IEnumerator Execute(BattleContext context)
        {
            Debug.Log($"{_actor.EntityName} takes a defensive stance!");

            // Apply defend status (reduces damage taken)
            _actor.ApplyStatusEffect(new StatusEffect
            {
                Type = StatusEffectType.Defending,
                Duration = 1, // Lasts until next turn
                DamageReductionPercent = 0.5f
            });

            yield return context.AnimationController.PlayDefendAnimation(_actor);
        }

        public override string GetActionDescription()
        {
            return $"{_actor.EntityName} defends";
        }
    }

    /// <summary>
    /// Flee action (attempt to escape battle)
    /// </summary>
    public class FleeAction : BattleAction
    {
        public FleeAction(BattleEntity actor)
            : base(actor, new BattleEntity[0], priority: 200) // Flee has highest priority
        {
        }

        public override bool CanExecute(BattleContext context)
        {
            // Can't flee from boss battles
            if (context.IsBossBattle)
                return false;

            return _actor.CurrentHP > 0;
        }

        public override IEnumerator Execute(BattleContext context)
        {
            Debug.Log($"{_actor.EntityName} attempts to flee!");

            // Calculate flee chance based on party agility vs enemy agility
            float fleeChance = CalculateFleeChance(context);

            if (Random.value < fleeChance)
            {
                Debug.Log("The party escaped!");
                context.BattleResult = BattleResult.Fled;
            }
            else
            {
                Debug.Log("Couldn't escape!");
            }

            yield return new WaitForSeconds(1f);
        }

        private float CalculateFleeChance(BattleContext context)
        {
            // Base flee chance modified by agility difference
            float baseChance = 0.5f;

            // TODO: Calculate based on party agility vs enemy agility
            // For now, return base chance
            return baseChance;
        }

        public override string GetActionDescription()
        {
            return $"{_actor.EntityName} attempts to flee";
        }
    }

    #region Supporting Types

    /// <summary>
    /// Context passed to actions during execution
    /// </summary>
    public class BattleContext
    {
        public BattleAnimationController AnimationController { get; set; }
        public InventorySystem Inventory { get; set; }
        public bool IsBossBattle { get; set; }
        public BattleResult BattleResult { get; set; }
    }

    /// <summary>
    /// Action-specific context for damage calculation
    /// </summary>
    public class ActionContext
    {
        public bool isCritical;
        public int hitCount;
        public ElementType element;

        // Additional fields for advanced formulas
        public bool attemptStatusInflict;
        public StatusEffectType statusToInflict;
    }

    /// <summary>
    /// Battle result enumeration
    /// </summary>
    public enum BattleResult
    {
        InProgress,
        Victory,
        Defeat,
        Fled
    }

    // Placeholder types (to be fully implemented)
    public class BattleAnimationController : MonoBehaviour
    {
        public IEnumerator PlayAttackSequence(BattleEntity attacker, BattleEntity target, int damage) { yield return null; }
        public IEnumerator PlayDefeatedAnimation(BattleEntity entity) { yield return null; }
        public IEnumerator PlayCastAnimation(BattleEntity caster, Spell spell) { yield return null; }
        public IEnumerator PlaySpellVFX(Spell spell, BattleEntity target) { yield return null; }
        public IEnumerator ShowHealingNumber(BattleEntity target, int amount) { yield return null; }
        public IEnumerator PlayDefendAnimation(BattleEntity entity) { yield return null; }
    }

    public class InventorySystem
    {
        public bool HasItem(ConsumableItem item) { return true; }
        public void RemoveItem(ConsumableItem item, int quantity) { }
    }

    #endregion
}