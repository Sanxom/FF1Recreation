using UnityEngine;

namespace FF1.Combat
{
    /// <summary>
    /// Spell ScriptableObject - Designer-friendly spell data
    /// Follows Open/Closed Principle - new spells don't require code changes
    /// </summary>
    [CreateAssetMenu(fileName = "New Spell", menuName = "FF1/Combat/Spell")]
    public class Spell : ScriptableObject
    {
        [Header("Spell Identity")]
        [SerializeField] private string _spellName;
        [SerializeField] private string _spellId;
        [SerializeField] private string _description;
        [SerializeField] private Sprite _icon;

        [Header("Spell Properties")]
        [SerializeField] private int _spellLevel = 1; // 1-8 in FF1
        [SerializeField] private int _mpCost = 1;
        [SerializeField] private SpellSchool _school; // White or Black magic
        [SerializeField] private SpellEffectType _effectType;
        [SerializeField] private SpellTargetType _targetType;
        [SerializeField] private ElementType _element = ElementType.None;

        [Header("Power Scaling")]
        [SerializeField] private int _basePower = 10;
        [SerializeField] private float _magicMultiplier = 1.0f;

        [Header("Status Effects")]
        [SerializeField] private StatusEffectType _statusEffect;
        [SerializeField] private int _statusDuration = 3;
        [SerializeField] private float _statusChance = 1.0f;

        [Header("Revive Properties")]
        [SerializeField] private float _reviveHPPercent = 0.5f;

        [Header("Visual Effects")]
        [SerializeField] private GameObject _vfxPrefab;
        [SerializeField] private AudioClip _sfx;
        [SerializeField] private float _castTime = 1.0f;

        // Cached formula
        private IDamageFormula _cachedFormula;

        #region Properties

        public string SpellName => _spellName;
        public string SpellId => _spellId;
        public string Description => _description;
        public Sprite Icon => _icon;

        public int SpellLevel => _spellLevel;
        public int MPCost => _mpCost;
        public SpellSchool School => _school;
        public SpellEffectType EffectType => _effectType;
        public SpellTargetType TargetType => _targetType;
        public ElementType Element => _element;

        public int BasePower => _basePower;
        public float MagicMultiplier => _magicMultiplier;

        public StatusEffect StatusEffect => new StatusEffect
        {
            Type = _statusEffect,
            Duration = _statusDuration
        };
        public float StatusChance => _statusChance;

        public float ReviveHPPercent => _reviveHPPercent;

        public GameObject VFXPrefab => _vfxPrefab;
        public AudioClip SFX => _sfx;
        public float CastTime => _castTime;

        public IDamageFormula Formula
        {
            get
            {
                if (_cachedFormula == null)
                {
                    _cachedFormula = CreateFormula();
                }
                return _cachedFormula;
            }
        }

        #endregion

        /// <summary>
        /// Create the appropriate damage formula based on spell properties
        /// </summary>
        private IDamageFormula CreateFormula()
        {
            switch (_effectType)
            {
                case SpellEffectType.Damage:
                    return new MagicalDamageFormula(_basePower, _magicMultiplier, _element);

                case SpellEffectType.Healing:
                    return new HealingFormula(_basePower, _magicMultiplier);

                case SpellEffectType.FixedDamage:
                    return new FixedDamageFormula(_basePower);

                case SpellEffectType.PercentageDamage:
                    return new FixedDamageFormula(_basePower, percentageBased: true);

                default:
                    return new MagicalDamageFormula(_basePower, _magicMultiplier, _element);
            }
        }

        /// <summary>
        /// Get display text for targeting
        /// </summary>
        public string GetTargetDescription()
        {
            return _targetType switch
            {
                SpellTargetType.SingleEnemy => "One enemy",
                SpellTargetType.AllEnemies => "All enemies",
                SpellTargetType.SingleAlly => "One ally",
                SpellTargetType.AllAllies => "All allies",
                SpellTargetType.Self => "Self",
                _ => "Unknown"
            };
        }

        /// <summary>
        /// Validate spell configuration in editor
        /// </summary>
        private void OnValidate()
        {
            // Ensure spell level is valid (1-8)
            _spellLevel = Mathf.Clamp(_spellLevel, 1, 8);

            // Ensure MP cost is positive
            _mpCost = Mathf.Max(1, _mpCost);

            // Ensure spell ID is set
            if (string.IsNullOrEmpty(_spellId))
            {
                _spellId = _spellName.ToLower().Replace(" ", "_");
            }
        }
    }

    #region Spell Enumerations

    /// <summary>
    /// Spell schools (White or Black magic)
    /// </summary>
    public enum SpellSchool
    {
        WhiteMagic,
        BlackMagic
    }

    /// <summary>
    /// Spell effect types
    /// </summary>
    public enum SpellEffectType
    {
        Damage,              // Deals damage
        Healing,             // Restores HP
        Buff,                // Positive status effect
        Debuff,              // Negative status effect
        Revive,              // Resurrect defeated ally
        FixedDamage,         // Ignores defense
        PercentageDamage,    // Based on target's max HP
        Dispel,              // Remove status effects
        Drain,               // Damage and heal caster
        InstantDeath         // Attempts to instantly defeat target
    }

    /// <summary>
    /// Spell targeting types
    /// </summary>
    public enum SpellTargetType
    {
        SingleEnemy,
        AllEnemies,
        SingleAlly,
        AllAllies,
        Self,
        RandomEnemy,
        Enemy,      // Generic enemy targeting
        Ally        // Generic ally targeting
    }

    #endregion

    /// <summary>
    /// Spell progression data for character classes
    /// Defines when spells are learned
    /// </summary>
    [CreateAssetMenu(fileName = "New Spell Progression", menuName = "FF1/Character/Spell Progression")]
    public class SpellProgression : ScriptableObject
    {
        [System.Serializable]
        public class SpellLevel
        {
            [Tooltip("Character level required to unlock this spell level")]
            public int UnlockedAtLevel;

            [Tooltip("Number of uses per rest for this spell level")]
            public int UsesPerLevel;

            [Tooltip("Available spells at this level")]
            public Spell[] AvailableSpells;
        }

        [Header("Spell School")]
        [SerializeField] private SpellSchool _school;

        [Header("Spell Levels (1-8)")]
        [SerializeField] private SpellLevel[] _spellsByLevel = new SpellLevel[8];

        public SpellSchool School => _school;
        public SpellLevel[] SpellsByLevel => _spellsByLevel;

        /// <summary>
        /// Get spells available at a specific character level
        /// </summary>
        public Spell[] GetSpellsForCharacterLevel(int characterLevel)
        {
            System.Collections.Generic.List<Spell> availableSpells = new System.Collections.Generic.List<Spell>();

            foreach (SpellLevel spellLevel in _spellsByLevel)
            {
                if (characterLevel >= spellLevel.UnlockedAtLevel)
                {
                    availableSpells.AddRange(spellLevel.AvailableSpells);
                }
            }

            return availableSpells.ToArray();
        }

        /// <summary>
        /// Get maximum spell level accessible at character level
        /// </summary>
        public int GetMaxSpellLevelForCharacterLevel(int characterLevel)
        {
            int maxLevel = 0;

            for (int i = 0; i < _spellsByLevel.Length; i++)
            {
                if (characterLevel >= _spellsByLevel[i].UnlockedAtLevel)
                {
                    maxLevel = i + 1;
                }
            }

            return maxLevel;
        }

        /// <summary>
        /// Get uses remaining for a spell level
        /// </summary>
        public int GetUsesForSpellLevel(int spellLevel)
        {
            if (spellLevel < 1 || spellLevel > 8)
                return 0;

            return _spellsByLevel[spellLevel - 1].UsesPerLevel;
        }
    }

    /// <summary>
    /// Character's known spells and remaining uses
    /// Runtime instance attached to character
    /// </summary>
    [System.Serializable]
    public class SpellKnowledge
    {
        [SerializeField] private Spell[] _knownSpells;
        [SerializeField] private int[] _remainingUses = new int[8]; // Uses per spell level (1-8)
        [SerializeField] private int[] _maxUses = new int[8];

        public Spell[] KnownSpells => _knownSpells;

        public SpellKnowledge(SpellProgression progression, int characterLevel)
        {
            // Initialize with available spells
            _knownSpells = progression.GetSpellsForCharacterLevel(characterLevel);

            // Initialize uses
            for (int i = 0; i < 8; i++)
            {
                _maxUses[i] = progression.GetUsesForSpellLevel(i + 1);
                _remainingUses[i] = _maxUses[i];
            }
        }

        /// <summary>
        /// Check if a spell can be cast
        /// </summary>
        public bool CanCast(Spell spell)
        {
            int spellLevel = spell.SpellLevel - 1; // Convert to 0-indexed

            if (spellLevel < 0 || spellLevel >= 8)
                return false;

            return _remainingUses[spellLevel] > 0;
        }

        /// <summary>
        /// Use a spell (consume one use)
        /// </summary>
        public void UseSpell(Spell spell)
        {
            int spellLevel = spell.SpellLevel - 1;

            if (spellLevel >= 0 && spellLevel < 8)
            {
                _remainingUses[spellLevel] = Mathf.Max(0, _remainingUses[spellLevel] - 1);
            }
        }

        /// <summary>
        /// Restore all spell uses (rest at inn or use item)
        /// </summary>
        public void RestoreAllUses()
        {
            for (int i = 0; i < 8; i++)
            {
                _remainingUses[i] = _maxUses[i];
            }
        }

        /// <summary>
        /// Get remaining uses for a spell level
        /// </summary>
        public int GetRemainingUses(int spellLevel)
        {
            int index = spellLevel - 1;
            if (index >= 0 && index < 8)
                return _remainingUses[index];

            return 0;
        }

        /// <summary>
        /// Learn new spells when leveling up
        /// </summary>
        public void UpdateSpellsForLevel(SpellProgression progression, int newLevel)
        {
            _knownSpells = progression.GetSpellsForCharacterLevel(newLevel);

            // Update max uses
            for (int i = 0; i < 8; i++)
            {
                int newMax = progression.GetUsesForSpellLevel(i + 1);
                int difference = newMax - _maxUses[i];

                _maxUses[i] = newMax;
                _remainingUses[i] += difference; // Add the additional uses
            }
        }
    }
}