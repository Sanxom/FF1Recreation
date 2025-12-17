using UnityEngine;

namespace FF1.Combat
{
    /// <summary>
    /// Interface for damage calculation formulas
    /// Allows for different damage types (physical, magical, fixed, etc.)
    /// </summary>
    public interface IDamageFormula
    {
        int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context);
    }

    /// <summary>
    /// Physical damage formula based on Final Fantasy 1
    /// Formula: (Attack + Weapon) - (Defense + Armor/2) * HitCount
    /// </summary>
    public class PhysicalDamageFormula : IDamageFormula
    {
        private readonly int _weaponPower;
        private readonly float _variancePercent = 0.125f; // ±12.5% variance

        public PhysicalDamageFormula(int weaponPower = 0)
        {
            _weaponPower = weaponPower;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            // Get effective stats
            int effectiveAttack = attacker.GetEffectiveAttack();
            int effectiveDefense = defender.GetEffectiveDefense();

            // Base damage calculation
            int baseDamage = (effectiveAttack + _weaponPower) - (effectiveDefense / 2);
            baseDamage = Mathf.Max(1, baseDamage); // Minimum 1 damage

            // Apply hit count multiplier
            int totalDamage = baseDamage * Mathf.Max(1, context.hitCount);

            // Apply variance
            totalDamage = ApplyVariance(totalDamage);

            // Apply critical multiplier
            if (context.isCritical)
            {
                totalDamage *= 2;
                Debug.Log("Critical Hit!");
            }

            // Apply elemental modifier if applicable
            if (context.element != ElementType.None)
            {
                float elementalModifier = defender.GetElementalModifier(context.element);
                totalDamage = Mathf.RoundToInt(totalDamage * elementalModifier);

                if (elementalModifier > 1.0f)
                    Debug.Log("It's super effective!");
                else if (elementalModifier < 1.0f)
                    Debug.Log("It's not very effective...");
            }

            return Mathf.Max(1, totalDamage);
        }

        private int ApplyVariance(int damage)
        {
            float variance = Random.Range(-_variancePercent, _variancePercent);
            return Mathf.RoundToInt(damage * (1f + variance));
        }
    }

    /// <summary>
    /// Magical damage formula
    /// Formula: SpellPower + (Attacker.MagicAttack * Multiplier) - Defender.MagicDefense
    /// </summary>
    public class MagicalDamageFormula : IDamageFormula
    {
        private readonly int _spellPower;
        private readonly float _magicMultiplier;
        private readonly ElementType _element;

        public MagicalDamageFormula(int spellPower, float magicMultiplier = 1.0f, ElementType element = ElementType.None)
        {
            _spellPower = spellPower;
            _magicMultiplier = magicMultiplier;
            _element = element;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            // Get effective magic stats
            int effectiveMagicAttack = attacker.GetEffectiveMagicAttack();
            int effectiveMagicDefense = defender.MagicDefense;

            // Calculate base magic damage
            int baseDamage = _spellPower + Mathf.RoundToInt(effectiveMagicAttack * _magicMultiplier);
            baseDamage -= effectiveMagicDefense;
            baseDamage = Mathf.Max(1, baseDamage);

            // Apply elemental modifier
            float elementalModifier = defender.GetElementalModifier(_element);
            int finalDamage = Mathf.RoundToInt(baseDamage * elementalModifier);

            if (elementalModifier > 1.5f)
                Debug.Log("Weakness exploited!");
            else if (elementalModifier < 0.5f)
                Debug.Log("Resisted!");

            return Mathf.Max(1, finalDamage);
        }
    }

    /// <summary>
    /// Healing formula
    /// Formula: BasePower + (Caster.MagicAttack * Multiplier)
    /// </summary>
    public class HealingFormula : IDamageFormula
    {
        private readonly int _healPower;
        private readonly float _magicMultiplier;

        public HealingFormula(int healPower, float magicMultiplier = 1.0f)
        {
            _healPower = healPower;
            _magicMultiplier = magicMultiplier;
        }

        public int Calculate(BattleEntity caster, BattleEntity target, ActionContext context)
        {
            int effectiveMagicAttack = caster.GetEffectiveMagicAttack();
            int healingAmount = _healPower + Mathf.RoundToInt(effectiveMagicAttack * _magicMultiplier);

            // Add some variance
            float variance = Random.Range(-0.1f, 0.1f);
            healingAmount = Mathf.RoundToInt(healingAmount * (1f + variance));

            return Mathf.Max(1, healingAmount);
        }
    }

    /// <summary>
    /// Fixed damage formula (ignores defense)
    /// Used for spells like Gravity, Flare, etc.
    /// </summary>
    public class FixedDamageFormula : IDamageFormula
    {
        private readonly int _fixedAmount;
        private readonly bool _percentageBased;

        public FixedDamageFormula(int fixedAmount, bool percentageBased = false)
        {
            _fixedAmount = fixedAmount;
            _percentageBased = percentageBased;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            if (_percentageBased)
            {
                // Percentage of target's max HP
                return Mathf.RoundToInt(defender.MaxHP * (_fixedAmount / 100f));
            }
            else
            {
                // Fixed damage amount
                return _fixedAmount;
            }
        }
    }

    /// <summary>
    /// Level-based damage formula
    /// Damage scales with attacker's level
    /// </summary>
    public class LevelBasedDamageFormula : IDamageFormula
    {
        private readonly int _baseMultiplier;

        public LevelBasedDamageFormula(int baseMultiplier = 10)
        {
            _baseMultiplier = baseMultiplier;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            int damage = attacker.Level * _baseMultiplier;

            // Add some variance
            float variance = Random.Range(-0.2f, 0.2f);
            damage = Mathf.RoundToInt(damage * (1f + variance));

            return Mathf.Max(1, damage);
        }
    }

    /// <summary>
    /// Drain formula (damages enemy and heals caster)
    /// Returns damage amount (healing is handled separately)
    /// </summary>
    public class DrainDamageFormula : IDamageFormula
    {
        private readonly int _basePower;
        private readonly float _drainPercent;

        public DrainDamageFormula(int basePower, float drainPercent = 1.0f)
        {
            _basePower = basePower;
            _drainPercent = drainPercent;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            int effectiveMagicAttack = attacker.GetEffectiveMagicAttack();
            int damage = _basePower + effectiveMagicAttack;

            // Target's magic defense reduces damage
            damage -= defender.MagicDefense / 2;
            damage = Mathf.Max(1, damage);

            // Note: The actual healing is (_drainPercent * damage) and is applied by the action
            return damage;
        }

        public int GetDrainAmount(int damageDealt)
        {
            return Mathf.RoundToInt(damageDealt * _drainPercent);
        }
    }

    /// <summary>
    /// Multi-hit damage formula
    /// Calculates damage for attacks that hit multiple times with individual variance
    /// </summary>
    public class MultiHitDamageFormula : IDamageFormula
    {
        private readonly int _basePower;
        private readonly int _numberOfHits;
        private readonly float _variancePerHit;

        public MultiHitDamageFormula(int basePower, int numberOfHits, float variancePerHit = 0.2f)
        {
            _basePower = basePower;
            _numberOfHits = numberOfHits;
            _variancePerHit = variancePerHit;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            int totalDamage = 0;
            int effectiveAttack = attacker.GetEffectiveAttack();
            int effectiveDefense = defender.GetEffectiveDefense();

            for (int i = 0; i < _numberOfHits; i++)
            {
                // Calculate individual hit
                int hitDamage = (effectiveAttack + _basePower) - (effectiveDefense / 2);
                hitDamage = Mathf.Max(1, hitDamage);

                // Apply variance to each hit
                float variance = Random.Range(-_variancePerHit, _variancePerHit);
                hitDamage = Mathf.RoundToInt(hitDamage * (1f + variance));

                totalDamage += hitDamage;
            }

            return Mathf.Max(_numberOfHits, totalDamage); // At least 1 damage per hit
        }
    }

    /// <summary>
    /// Status-inflicting damage formula
    /// Deals damage and has a chance to inflict status effect
    /// </summary>
    public class StatusInflictingDamageFormula : IDamageFormula
    {
        private readonly IDamageFormula _baseDamageFormula;
        private readonly StatusEffectType _statusType;
        private readonly float _inflictChance;

        public StatusInflictingDamageFormula(IDamageFormula baseDamageFormula,
                                            StatusEffectType statusType,
                                            float inflictChance)
        {
            _baseDamageFormula = baseDamageFormula;
            _statusType = statusType;
            _inflictChance = inflictChance;
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            // Calculate base damage
            int damage = _baseDamageFormula.Calculate(attacker, defender, context);

            // Attempt to inflict status (handled by caller)
            context.attemptStatusInflict = Random.value < _inflictChance;
            context.statusToInflict = _statusType;

            return damage;
        }
    }

    /// <summary>
    /// Defense-piercing formula
    /// Ignores a percentage of defender's defense
    /// </summary>
    public class DefensePiercingFormula : IDamageFormula
    {
        private readonly int _basePower;
        private readonly float _defensePiercePercent;

        public DefensePiercingFormula(int basePower, float defensePiercePercent = 0.5f)
        {
            _basePower = basePower;
            _defensePiercePercent = Mathf.Clamp01(defensePiercePercent);
        }

        public int Calculate(BattleEntity attacker, BattleEntity defender, ActionContext context)
        {
            int effectiveAttack = attacker.GetEffectiveAttack();
            int effectiveDefense = defender.GetEffectiveDefense();

            // Reduce effectiveness of defense
            int piercedDefense = Mathf.RoundToInt(effectiveDefense * (1f - _defensePiercePercent));

            int damage = (effectiveAttack + _basePower) - (piercedDefense / 2);
            damage = Mathf.Max(1, damage);

            // Apply variance
            float variance = Random.Range(-0.125f, 0.125f);
            damage = Mathf.RoundToInt(damage * (1f + variance));

            return damage;
        }
    }



    /// <summary>
    /// Factory for creating common damage formulas
    /// Simplifies formula creation throughout the game
    /// </summary>
    public static class DamageFormulaFactory
    {
        // Physical attack formulas
        public static IDamageFormula CreateWeaponFormula(int weaponPower)
        {
            return new PhysicalDamageFormula(weaponPower);
        }

        // Magic spell formulas
        public static IDamageFormula CreateFireSpell(int level)
        {
            int power = 10 + (level * 5);
            return new MagicalDamageFormula(power, 1.0f, ElementType.Fire);
        }

        public static IDamageFormula CreateIceSpell(int level)
        {
            int power = 10 + (level * 5);
            return new MagicalDamageFormula(power, 1.0f, ElementType.Ice);
        }

        public static IDamageFormula CreateLightningSpell(int level)
        {
            int power = 10 + (level * 5);
            return new MagicalDamageFormula(power, 1.0f, ElementType.Lightning);
        }

        // Healing formulas
        public static IDamageFormula CreateCureSpell(int level)
        {
            int power = 20 + (level * 10);
            return new HealingFormula(power, 0.5f);
        }

        public static IDamageFormula CreateFullHeal()
        {
            return new HealingFormula(9999, 0f); // Effectively max HP
        }

        // Special formulas
        public static IDamageFormula CreateGravitySpell()
        {
            return new FixedDamageFormula(50, percentageBased: true); // 50% of current HP
        }

        public static IDamageFormula CreateInstantDeath()
        {
            return new FixedDamageFormula(9999, percentageBased: false); // Guaranteed kill
        }

        // Status-inflicting formulas
        public static IDamageFormula CreatePoisonAttack(int weaponPower)
        {
            var baseFormula = new PhysicalDamageFormula(weaponPower);
            return new StatusInflictingDamageFormula(baseFormula, StatusEffectType.Poison, 0.3f);
        }

        public static IDamageFormula CreateStunAttack(int weaponPower)
        {
            var baseFormula = new PhysicalDamageFormula(weaponPower);
            return new StatusInflictingDamageFormula(baseFormula, StatusEffectType.Paralyzed, 0.2f);
        }

        // Enemy-specific formulas
        public static IDamageFormula CreateBossAttack(int power)
        {
            return new DefensePiercingFormula(power, defensePiercePercent: 0.5f);
        }

        public static IDamageFormula CreateMultiHitAttack(int power, int hits)
        {
            return new MultiHitDamageFormula(power, hits, variancePerHit: 0.15f);
        }

        public static IDamageFormula CreateDrainAttack(int power, float drainPercent = 0.5f)
        {
            return new DrainDamageFormula(power, drainPercent);
        }
    }
}