using UnityEngine;

namespace FF1.Data
{
    /// <summary>
    /// Enemy Definition ScriptableObject - Defines enemy properties
    /// Used by EncounterSystem and BattleSystem
    /// </summary>
    [CreateAssetMenu(fileName = "New Enemy", menuName = "FF1/Combat/Enemy Definition")]
    public class EnemyDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string _enemyName = "Enemy";
        [SerializeField] private string _enemyId;

        [Header("Visual")]
        [SerializeField] private Sprite _sprite;
        [SerializeField] private RuntimeAnimatorController _animator;

        [Header("Base Stats")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _maxHP = 100;
        [SerializeField] private int _maxMP = 0;
        [SerializeField] private int _attack = 10;
        [SerializeField] private int _defense = 5;
        [SerializeField] private int _magicAttack = 5;
        [SerializeField] private int _magicDefense = 5;
        [SerializeField] private int _agility = 10;
        [SerializeField] private int _luck = 10;

        [Header("Rewards")]
        [SerializeField] private int _goldReward = 0;
        [SerializeField] private int _experienceReward = 0;

        [Header("Resistances")]
        [SerializeField] private Combat.ElementalResistance[] _elementalResistances;
        [SerializeField] private Combat.StatusEffectType[] _statusImmunities;

        [Header("AI Behavior")]
        [SerializeField] private EnemyAIType _aiType = EnemyAIType.Aggressive;

        // Properties
        public string EnemyName => _enemyName;
        public string EnemyId => _enemyId;
        public Sprite sprite => _sprite;
        public RuntimeAnimatorController Animator => _animator;

        public int Level => _level;
        public int MaxHP => _maxHP;
        public int MaxMP => _maxMP;
        public int Attack => _attack;
        public int Defense => _defense;
        public int MagicAttack => _magicAttack;
        public int MagicDefense => _magicDefense;
        public int Agility => _agility;
        public int Luck => _luck;

        public int GoldReward => _goldReward;
        public int ExperienceReward => _experienceReward;

        public Combat.ElementalResistance[] ElementalResistances => _elementalResistances;
        public Combat.StatusEffectType[] StatusImmunities => _statusImmunities;

        public EnemyAIType AIType => _aiType;

        // Aliases for compatibility
        public string enemyName => _enemyName;
        public int maxHP => _maxHP;
        public int attack => _attack;
        public int defense => _defense;
        public int agility => _agility;
        public int goldReward => _goldReward;
        public int experienceReward => _experienceReward;

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_enemyId))
            {
                _enemyId = _enemyName.ToLower().Replace(" ", "_");
            }

            _goldReward = Mathf.Max(0, _goldReward);
            _experienceReward = Mathf.Max(0, _experienceReward);
        }
    }

    public enum EnemyAIType
    {
        Aggressive,  // Always attacks
        Defensive,   // Uses defend often
        Balanced,    // Mix of attacks and abilities
        Magical      // Prefers spells
    }
}