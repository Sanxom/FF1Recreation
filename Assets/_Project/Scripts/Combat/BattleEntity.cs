using System.Collections.Generic;
using UnityEngine;
using FF1.Core;

namespace FF1.Combat
{
    /// <summary>
    /// Represents any entity that can participate in battle (player characters or enemies)
    /// Single Responsibility: Manage combat-relevant state and statistics
    /// </summary>
    public class BattleEntity : MonoBehaviour
    {
        [Header("Entity Identity")]
        [SerializeField] private string _entityName;
        [SerializeField] private bool _isPlayerControlled;
        [SerializeField] private Sprite _battleSprite;

        [Header("Core Stats")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _maxHP = 100;
        [SerializeField] private int _currentHP = 100;
        [SerializeField] private int _maxMP = 50;
        [SerializeField] private int _currentMP = 50;

        [Header("Combat Stats")]
        [SerializeField] private int _attack = 10;
        [SerializeField] private int _defense = 5;
        [SerializeField] private int _magicAttack = 10;
        [SerializeField] private int _magicDefense = 5;
        [SerializeField] private int _agility = 10;
        [SerializeField] private int _luck = 10;

        [Header("Combat Mechanics")]
        [SerializeField] private float _accuracy = 0.8f;
        [SerializeField] private float _evasion = 0.1f;
        [SerializeField] private float _criticalChance = 0.05f;
        [SerializeField] private int _hitCount = 1;

        // Status effects
        private List<StatusEffect> _activeStatusEffects = new List<StatusEffect>();

        // Resistance profile
        private ResistanceProfile _resistances;

        #region Properties

        public string EntityName => _entityName;
        public bool IsPlayerControlled => _isPlayerControlled;
        public Sprite BattleSprite => _battleSprite;

        public int Level => _level;
        public int MaxHP => _maxHP;
        public int CurrentHP => _currentHP;
        public int MaxMP => _maxMP;
        public int CurrentMP => _currentMP;

        public int Attack => _attack;
        public int Defense => _defense;
        public int MagicAttack => _magicAttack;
        public int MagicDefense => _magicDefense;
        public int Agility => _agility;
        public int Luck => _luck;

        public float Accuracy => _accuracy;
        public float Evasion => _evasion;
        public float CriticalChance => _criticalChance;
        public int HitCount => _hitCount;

        public bool IsAlive => _currentHP > 0;
        public bool IsDefeated => _currentHP <= 0;

        public IReadOnlyList<StatusEffect> ActiveStatusEffects => _activeStatusEffects.AsReadOnly();

        #endregion

        private void Awake()
        {
            _resistances = new ResistanceProfile();
        }

        #region HP/MP Management

        /// <summary>
        /// Apply damage to this entity
        /// </summary>
        public void TakeDamage(int damage)
        {
            // Apply damage reduction from defending status
            if (HasStatusEffect(StatusEffectType.Defending))
            {
                StatusEffect defendStatus = GetStatusEffect(StatusEffectType.Defending);
                damage = Mathf.RoundToInt(damage * (1f - defendStatus.DamageReductionPercent));
            }

            int previousHP = _currentHP;
            _currentHP = Mathf.Max(0, _currentHP - damage);

            Debug.Log($"{_entityName} takes {damage} damage! HP: {previousHP} -> {_currentHP}");

            // Trigger damage event
            GameEvents.TriggerDamageDealt(this, damage);

            // Check for defeat
            if (_currentHP <= 0 && previousHP > 0)
            {
                OnDefeated();
            }
        }

        /// <summary>
        /// Heal this entity
        /// </summary>
        public void Heal(int amount)
        {
            if (_currentHP <= 0)
                return; // Can't heal defeated entities

            int previousHP = _currentHP;
            _currentHP = Mathf.Min(_maxHP, _currentHP + amount);

            Debug.Log($"{_entityName} heals {amount} HP! HP: {previousHP} -> {_currentHP}");

            GameEvents.TriggerHealingReceived(this, amount);
        }

        /// <summary>
        /// Consume MP for spell casting
        /// </summary>
        public void ConsumeMP(int amount)
        {
            _currentMP = Mathf.Max(0, _currentMP - amount);
            Debug.Log($"{_entityName} consumes {amount} MP. MP: {_currentMP}/{_maxMP}");
        }

        /// <summary>
        /// Restore MP
        /// </summary>
        public void RestoreMP(int amount)
        {
            int previousMP = _currentMP;
            _currentMP = Mathf.Min(_maxMP, _currentMP + amount);
            Debug.Log($"{_entityName} restores {amount} MP! MP: {previousMP} -> {_currentMP}");
        }

        /// <summary>
        /// Revive a defeated entity
        /// </summary>
        public void Revive(float hpPercent = 0.5f)
        {
            if (_currentHP > 0)
                return; // Already alive

            _currentHP = Mathf.RoundToInt(_maxHP * hpPercent);

            // Remove death status effects
            RemoveStatusEffect(StatusEffectType.Dead);

            Debug.Log($"{_entityName} is revived with {_currentHP} HP!");

            GameEvents.TriggerCharacterRevived(this);
        }

        /// <summary>
        /// Fully restore HP and MP
        /// </summary>
        public void FullRestore()
        {
            _currentHP = _maxHP;
            _currentMP = _maxMP;
            _activeStatusEffects.Clear();

            Debug.Log($"{_entityName} fully restored!");
        }

        #endregion

        #region Status Effects

        /// <summary>
        /// Apply a status effect to this entity
        /// </summary>
        public void ApplyStatusEffect(StatusEffect effect)
        {
            // Check immunity
            if (_resistances.IsImmuneTo(effect.Type))
            {
                Debug.Log($"{_entityName} is immune to {effect.Type}!");
                return;
            }

            // Check if effect already exists
            StatusEffect existing = GetStatusEffect(effect.Type);
            if (existing != null)
            {
                // Refresh duration
                existing.Duration = effect.Duration;
                Debug.Log($"{_entityName}'s {effect.Type} status refreshed!");
                return;
            }

            _activeStatusEffects.Add(effect);
            Debug.Log($"{_entityName} is now {effect.Type}!");

            GameEvents.TriggerStatusEffectApplied(null, effect); // TODO: Pass CharacterData
        }

        /// <summary>
        /// Remove a status effect
        /// </summary>
        public void RemoveStatusEffect(StatusEffectType type)
        {
            StatusEffect effect = GetStatusEffect(type);
            if (effect != null)
            {
                _activeStatusEffects.Remove(effect);
                Debug.Log($"{_entityName}'s {type} status removed!");

                GameEvents.TriggerStatusEffectRemoved(null, effect); // TODO: Pass CharacterData
            }
        }

        /// <summary>
        /// Check if entity has a specific status effect
        /// </summary>
        public bool HasStatusEffect(StatusEffectType type)
        {
            return GetStatusEffect(type) != null;
        }

        /// <summary>
        /// Get a specific status effect
        /// </summary>
        public StatusEffect GetStatusEffect(StatusEffectType type)
        {
            return _activeStatusEffects.Find(e => e.Type == type);
        }

        /// <summary>
        /// Update status effect durations (called at end of turn)
        /// </summary>
        public void UpdateStatusEffects()
        {
            for (int i = _activeStatusEffects.Count - 1; i >= 0; i--)
            {
                StatusEffect effect = _activeStatusEffects[i];
                effect.Duration--;

                if (effect.Duration <= 0)
                {
                    _activeStatusEffects.RemoveAt(i);
                    Debug.Log($"{_entityName}'s {effect.Type} status wore off!");
                }
            }
        }

        /// <summary>
        /// Apply regeneration/poison effects at start of turn
        /// </summary>
        public void ProcessPerTurnEffects()
        {
            foreach (StatusEffect effect in _activeStatusEffects)
            {
                switch (effect.Type)
                {
                    case StatusEffectType.Poison:
                        int poisonDamage = Mathf.RoundToInt(_maxHP * 0.1f);
                        TakeDamage(poisonDamage);
                        Debug.Log($"{_entityName} takes {poisonDamage} poison damage!");
                        break;

                    case StatusEffectType.Regeneration:
                        int regenAmount = Mathf.RoundToInt(_maxHP * 0.05f);
                        Heal(regenAmount);
                        Debug.Log($"{_entityName} regenerates {regenAmount} HP!");
                        break;
                }
            }
        }

        #endregion

        #region Resistance System

        /// <summary>
        /// Get damage modifier for an element
        /// </summary>
        public float GetElementalModifier(ElementType element)
        {
            return _resistances.CalculateModifier(element);
        }

        /// <summary>
        /// Set resistance to a specific element
        /// </summary>
        public void SetElementalResistance(ElementType element, float resistance)
        {
            _resistances.SetResistance(element, resistance);
        }

        /// <summary>
        /// Add status effect immunity
        /// </summary>
        public void AddStatusImmunity(StatusEffectType type)
        {
            _resistances.AddImmunity(type);
        }

        #endregion

        #region Combat Utility

        /// <summary>
        /// Check if this entity is an ally of another entity
        /// </summary>
        public bool IsAlly(BattleEntity other)
        {
            return _isPlayerControlled == other._isPlayerControlled;
        }

        /// <summary>
        /// Check if this entity is an enemy of another entity
        /// </summary>
        public bool IsEnemy(BattleEntity other)
        {
            return !IsAlly(other);
        }

        /// <summary>
        /// Calculate effective attack stat with modifiers
        /// </summary>
        public int GetEffectiveAttack()
        {
            int effectiveAttack = _attack;

            // Apply status effect modifiers
            if (HasStatusEffect(StatusEffectType.Strengthen))
                effectiveAttack = Mathf.RoundToInt(effectiveAttack * 1.5f);

            if (HasStatusEffect(StatusEffectType.Weaken))
                effectiveAttack = Mathf.RoundToInt(effectiveAttack * 0.5f);

            return effectiveAttack;
        }

        /// <summary>
        /// Calculate effective defense stat with modifiers
        /// </summary>
        public int GetEffectiveDefense()
        {
            int effectiveDefense = _defense;

            // Apply status effect modifiers
            if (HasStatusEffect(StatusEffectType.Protect))
                effectiveDefense = Mathf.RoundToInt(effectiveDefense * 1.5f);

            return effectiveDefense;
        }

        /// <summary>
        /// Calculate effective magic attack with modifiers
        /// </summary>
        public int GetEffectiveMagicAttack()
        {
            int effectiveMagic = _magicAttack;

            // Apply status effect modifiers
            if (HasStatusEffect(StatusEffectType.Focus))
                effectiveMagic = Mathf.RoundToInt(effectiveMagic * 1.5f);

            return effectiveMagic;
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Called when entity is defeated
        /// </summary>
        private void OnDefeated()
        {
            _currentHP = 0;

            // Apply dead status
            ApplyStatusEffect(new StatusEffect
            {
                Type = StatusEffectType.Dead,
                Duration = -1 // Permanent until revived
            });

            Debug.Log($"{_entityName} has been defeated!");

            GameEvents.TriggerCharacterDefeated(this);
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initialize from character data (for player characters)
        /// </summary>
        public void InitializeFromCharacterData(Character.CharacterData data)
        {
            _entityName = data.Name;
            _isPlayerControlled = true;

            // Copy stats from character
            _level = data.Level;
            _maxHP = data.CurrentStats.MaxHP;
            _currentHP = data.CurrentHP;
            _maxMP = data.CurrentStats.MaxMP;
            _currentMP = data.CurrentMP;

            _attack = data.CurrentStats.Attack;
            _defense = data.CurrentStats.Defense;
            _magicAttack = data.CurrentStats.MagicAttack;
            _magicDefense = data.CurrentStats.MagicDefense;
            _agility = data.CurrentStats.Agility;
            _luck = data.CurrentStats.Luck;

            _accuracy = data.CurrentStats.Accuracy;
            _evasion = data.CurrentStats.Evasion;
            _criticalChance = data.CurrentStats.CriticalChance;
            _hitCount = data.CurrentStats.HitCount;

            _battleSprite = data.CharacterClass.BattleSprite;

            // Copy resistances from equipment
            _resistances = new ResistanceProfile();
            foreach (var equipment in data.Equipment.GetAllEquipment())
            {
                if (equipment.ElementalResistances != null)
                {
                    foreach (var resistance in equipment.ElementalResistances)
                    {
                        _resistances.SetResistance(resistance.Element, resistance.ResistanceModifier);
                    }
                }

                if (equipment.StatusImmunities != null)
                {
                    foreach (var immunity in equipment.StatusImmunities)
                    {
                        _resistances.AddImmunity(immunity);
                    }
                }
            }

            Debug.Log($"[BattleEntity] Initialized {_entityName} from CharacterData - Level {_level}, HP: {_currentHP}/{_maxHP}");
        }

        /// <summary>
        /// Initialize from enemy data (for enemies)
        /// </summary>
        public void InitializeFromEnemyData(EnemyData data)
        {
            _entityName = data.EnemyName;
            _isPlayerControlled = false;

            _level = data.Level;
            _maxHP = data.MaxHP;
            _currentHP = data.MaxHP;
            _maxMP = data.MaxMP;
            _currentMP = data.MaxMP;

            _attack = data.Attack;
            _defense = data.Defense;
            _magicAttack = data.MagicAttack;
            _magicDefense = data.MagicDefense;
            _agility = data.Agility;
            _luck = data.Luck;

            _battleSprite = data.BattleSprite;

            // Copy resistances
            _resistances = new ResistanceProfile(data.Resistances);
        }

        #endregion
    }

    #region Supporting Types

    /// <summary>
    /// Status effect data structure
    /// </summary>
    [System.Serializable]
    public class StatusEffect
    {
        public StatusEffectType Type;
        public int Duration; // -1 for permanent
        public float DamageReductionPercent;
        public float DamageIncreasePercent;
    }

    /// <summary>
    /// Status effect types
    /// </summary>
    public enum StatusEffectType
    {
        None,
        Poison,
        Paralyzed,
        Sleep,
        Silence,
        Blind,
        Confused,
        Petrified,
        Dead,
        Defending,
        Regeneration,
        Strengthen,
        Weaken,
        Protect,
        Shell,
        Focus,
        Haste,
        Slow
    }

    /// <summary>
    /// Element types for damage calculation
    /// </summary>
    public enum ElementType
    {
        None,
        Fire,
        Ice,
        Lightning,
        Poison,
        Earth,
        Holy,
        Time,
        Death
    }

    /// <summary>
    /// Resistance profile for elemental and status resistances
    /// </summary>
    public class ResistanceProfile
    {
        private Dictionary<ElementType, float> _elementalResistances = new Dictionary<ElementType, float>();
        private HashSet<StatusEffectType> _statusImmunities = new HashSet<StatusEffectType>();

        public ResistanceProfile()
        {
            InitializeDefaults();
        }

        public ResistanceProfile(ResistanceProfile other)
        {
            _elementalResistances = new Dictionary<ElementType, float>(other._elementalResistances);
            _statusImmunities = new HashSet<StatusEffectType>(other._statusImmunities);
        }

        private void InitializeDefaults()
        {
            // Default 1.0 (normal damage) for all elements
            foreach (ElementType element in System.Enum.GetValues(typeof(ElementType)))
            {
                _elementalResistances[element] = 1.0f;
            }
        }

        public float CalculateModifier(ElementType element)
        {
            if (_elementalResistances.TryGetValue(element, out float modifier))
                return modifier;

            return 1.0f; // Normal damage
        }

        public void SetResistance(ElementType element, float modifier)
        {
            _elementalResistances[element] = modifier;
        }

        public void AddImmunity(StatusEffectType type)
        {
            _statusImmunities.Add(type);
        }

        public bool IsImmuneTo(StatusEffectType type)
        {
            return _statusImmunities.Contains(type);
        }
    }

    public class EnemyData
    {
        public string EnemyName;
        public bool IsPlayer;
        public int Level;
        public int MaxHP;
        public int MaxMP;
        public int Attack;
        public int Defense;
        public int MagicAttack;
        public int MagicDefense;
        public int Agility;
        public int Luck;
        public Sprite BattleSprite;
        public ResistanceProfile Resistances;
    }

    #endregion
}