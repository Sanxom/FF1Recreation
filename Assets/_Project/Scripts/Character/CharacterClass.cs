using UnityEngine;
using FF1.Combat;

namespace FF1.Character
{
    /// <summary>
    /// Character Class ScriptableObject - Defines class properties and progression
    /// Designer-friendly class creation following Open/Closed Principle
    /// </summary>
    [CreateAssetMenu(fileName = "New Character Class", menuName = "FF1/Character/Character Class")]
    public class CharacterClass : ScriptableObject
    {
        [Header("Class Identity")]
        [SerializeField] private string _className;
        [SerializeField] private string _classId;
        [SerializeField] private string _description;
        [SerializeField] private Sprite _classIcon;
        [SerializeField] private Sprite _battleSprite;
        [SerializeField] private Sprite _overworldSprite;

        [Header("Base Stats (Level 1)")]
        [SerializeField] private StatBlock _baseStats;

        [Header("Stat Growth")]
        [SerializeField] private StatGrowthCurve _growthCurve;

        [Header("Equipment Restrictions")]
        [SerializeField] private EquipmentRestrictions _equipmentRestrictions;

        [Header("Magic Progression")]
        [SerializeField] private bool _canUseMagic;
        [SerializeField] private SpellProgression _whiteMagicProgression;
        [SerializeField] private SpellProgression _blackMagicProgression;

        [Header("Class Promotion")]
        [SerializeField] private CharacterClass _promotedClass;
        [SerializeField] private int _promotionLevel = 0; // 0 = no promotion available

        #region Properties

        public string ClassName => _className;
        public string ClassId => _classId;
        public string Description => _description;
        public Sprite ClassIcon => _classIcon;
        public Sprite BattleSprite => _battleSprite;
        public Sprite OverworldSprite => _overworldSprite;

        public StatBlock BaseStats => _baseStats;
        public StatGrowthCurve GrowthCurve => _growthCurve;
        public EquipmentRestrictions EquipmentRestrictions => _equipmentRestrictions;

        public bool CanUseMagic => _canUseMagic;
        public SpellProgression WhiteMagicProgression => _whiteMagicProgression;
        public SpellProgression BlackMagicProgression => _blackMagicProgression;

        public CharacterClass PromotedClass => _promotedClass;
        public int PromotionLevel => _promotionLevel;
        public bool CanPromote => _promotedClass != null && _promotionLevel > 0;

        #endregion

        /// <summary>
        /// Calculate stats at a specific level
        /// </summary>
        public StatBlock CalculateStatsAtLevel(int level)
        {
            return _growthCurve.CalculateStatsAtLevel(level, _baseStats);
        }

        /// <summary>
        /// Get spell progression for a specific school
        /// </summary>
        public SpellProgression GetSpellProgression(SpellSchool school)
        {
            return school == SpellSchool.WhiteMagic ? _whiteMagicProgression : _blackMagicProgression;
        }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(_classId))
            {
                _classId = _className.ToLower().Replace(" ", "_");
            }
        }
    }

    #region Supporting Data Structures

    /// <summary>
    /// Core stat block for characters
    /// </summary>
    [System.Serializable]
    public class StatBlock
    {
        [Header("Hit Points")]
        public int MaxHP = 100;

        [Header("Magic Points")]
        public int MaxMP = 50;

        [Header("Combat Stats")]
        public int Strength = 10;
        public int Agility = 10;
        public int Intellect = 10;
        public int Vitality = 10;
        public int Luck = 10;

        [Header("Derived Stats (Calculated)")]
        [Tooltip("Physical Attack Power")]
        public int Attack = 10;

        [Tooltip("Physical Defense")]
        public int Defense = 5;

        [Tooltip("Magic Attack Power")]
        public int MagicAttack = 10;

        [Tooltip("Magic Defense")]
        public int MagicDefense = 5;

        [Tooltip("Turn Order Priority")]
        public int Speed = 10;

        [Header("Advanced Stats")]
        [Range(0f, 1f)]
        public float Accuracy = 0.8f;

        [Range(0f, 1f)]
        public float Evasion = 0.1f;

        [Range(0f, 1f)]
        public float CriticalChance = 0.05f;

        public int HitCount = 1;

        /// <summary>
        /// Create a copy of this stat block
        /// </summary>
        public StatBlock Clone()
        {
            return new StatBlock
            {
                MaxHP = this.MaxHP,
                MaxMP = this.MaxMP,
                Strength = this.Strength,
                Agility = this.Agility,
                Intellect = this.Intellect,
                Vitality = this.Vitality,
                Luck = this.Luck,
                Attack = this.Attack,
                Defense = this.Defense,
                MagicAttack = this.MagicAttack,
                MagicDefense = this.MagicDefense,
                Speed = this.Speed,
                Accuracy = this.Accuracy,
                Evasion = this.Evasion,
                CriticalChance = this.CriticalChance,
                HitCount = this.HitCount
            };
        }

        /// <summary>
        /// Add another stat block to this one
        /// </summary>
        public void Add(StatBlock other)
        {
            MaxHP += other.MaxHP;
            MaxMP += other.MaxMP;
            Strength += other.Strength;
            Agility += other.Agility;
            Intellect += other.Intellect;
            Vitality += other.Vitality;
            Luck += other.Luck;
            Attack += other.Attack;
            Defense += other.Defense;
            MagicAttack += other.MagicAttack;
            MagicDefense += other.MagicDefense;
            Speed += other.Speed;
            Accuracy += other.Accuracy;
            Evasion += other.Evasion;
            CriticalChance += other.CriticalChance;
            HitCount += other.HitCount;
        }
    }

    /// <summary>
    /// Stat growth curves using Unity AnimationCurves for designer control
    /// </summary>
    [System.Serializable]
    public class StatGrowthCurve
    {
        [Header("HP/MP Growth")]
        [Tooltip("HP growth curve over 50 levels")]
        public AnimationCurve HPGrowth = AnimationCurve.Linear(1, 0, 50, 500);

        [Tooltip("MP growth curve over 50 levels")]
        public AnimationCurve MPGrowth = AnimationCurve.Linear(1, 0, 50, 200);

        [Header("Primary Stat Growth")]
        public AnimationCurve StrengthGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve AgilityGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve IntellectGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve VitalityGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve LuckGrowth = AnimationCurve.Linear(1, 0, 50, 40);

        [Header("Combat Stat Growth")]
        public AnimationCurve AttackGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve DefenseGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve MagicAttackGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve MagicDefenseGrowth = AnimationCurve.Linear(1, 0, 50, 40);
        public AnimationCurve SpeedGrowth = AnimationCurve.Linear(1, 0, 50, 40);

        /// <summary>
        /// Calculate stats at a specific level using animation curves
        /// </summary>
        public StatBlock CalculateStatsAtLevel(int level, StatBlock baseStats)
        {
            StatBlock stats = baseStats.Clone();

            // Add growth from curves
            stats.MaxHP += Mathf.RoundToInt(HPGrowth.Evaluate(level));
            stats.MaxMP += Mathf.RoundToInt(MPGrowth.Evaluate(level));
            stats.Strength += Mathf.RoundToInt(StrengthGrowth.Evaluate(level));
            stats.Agility += Mathf.RoundToInt(AgilityGrowth.Evaluate(level));
            stats.Intellect += Mathf.RoundToInt(IntellectGrowth.Evaluate(level));
            stats.Vitality += Mathf.RoundToInt(VitalityGrowth.Evaluate(level));
            stats.Luck += Mathf.RoundToInt(LuckGrowth.Evaluate(level));
            stats.Attack += Mathf.RoundToInt(AttackGrowth.Evaluate(level));
            stats.Defense += Mathf.RoundToInt(DefenseGrowth.Evaluate(level));
            stats.MagicAttack += Mathf.RoundToInt(MagicAttackGrowth.Evaluate(level));
            stats.MagicDefense += Mathf.RoundToInt(MagicDefenseGrowth.Evaluate(level));
            stats.Speed += Mathf.RoundToInt(SpeedGrowth.Evaluate(level));

            return stats;
        }
    }

    /// <summary>
    /// Equipment restrictions for character classes
    /// </summary>
    [System.Serializable]
    public class EquipmentRestrictions
    {
        [Header("Weapon Types")]
        public bool CanEquipSwords = true;
        public bool CanEquipAxes = true;
        public bool CanEquipHammers = true;
        public bool CanEquipKnives = true;
        public bool CanEquipStaffs = true;
        public bool CanEquipNunchaku = true;

        [Header("Armor Types")]
        public bool CanEquipCloth = true;
        public bool CanEquipLeather = true;
        public bool CanEquipChain = true;
        public bool CanEquipPlate = false;
        public bool CanEquipRobes = true;

        [Header("Other Equipment")]
        public bool CanEquipShields = true;
        public bool CanEquipHelmets = true;
        public bool CanEquipGauntlets = true;

        /// <summary>
        /// Check if a weapon type can be equipped
        /// </summary>
        public bool CanEquipWeaponType(WeaponType weaponType)
        {
            return weaponType switch
            {
                WeaponType.Sword => CanEquipSwords,
                WeaponType.Axe => CanEquipAxes,
                WeaponType.Hammer => CanEquipHammers,
                WeaponType.Knife => CanEquipKnives,
                WeaponType.Staff => CanEquipStaffs,
                WeaponType.Nunchaku => CanEquipNunchaku,
                WeaponType.Unarmed => true, // Everyone can fight unarmed
                _ => false
            };
        }

        /// <summary>
        /// Check if an armor type can be equipped
        /// </summary>
        public bool CanEquipArmorType(ArmorType armorType)
        {
            return armorType switch
            {
                ArmorType.Cloth => CanEquipCloth,
                ArmorType.Leather => CanEquipLeather,
                ArmorType.Chain => CanEquipChain,
                ArmorType.Plate => CanEquipPlate,
                ArmorType.Robe => CanEquipRobes,
                _ => false
            };
        }
    }

    #endregion
}