using System.Collections.Generic;
using UnityEngine;
using FF1.Combat;
using FF1.Core;

namespace FF1.Character
{
    /// <summary>
    /// Character Data - Runtime instance of a character
    /// Manages level, experience, stats, equipment, and spells
    /// </summary>
    [System.Serializable]
    public class CharacterData
    {
        [Header("Identity")]
        [SerializeField] private string _name;
        [SerializeField] private CharacterClass _characterClass;
        [SerializeField] private bool _isPromoted;

        [Header("Level & Experience")]
        [SerializeField] private int _level = 1;
        [SerializeField] private int _experience = 0;
        [SerializeField] private int _experienceToNextLevel = 100;

        [Header("Current Stats")]
        [SerializeField] private int _currentHP;
        [SerializeField] private int _currentMP;
        [SerializeField] private StatBlock _currentStats;

        [Header("Equipment")]
        [SerializeField] private CharacterEquipment _equipment;

        [Header("Magic")]
        [SerializeField] private SpellKnowledge _whiteMagicKnowledge;
        [SerializeField] private SpellKnowledge _blackMagicKnowledge;

        [Header("Status")]
        [SerializeField] private List<StatusEffect> _permanentStatusEffects = new List<StatusEffect>();

        #region Properties

        public string Name
        {
            get => _name;
            set => _name = value;
        }

        public CharacterClass CharacterClass => _characterClass;
        public bool IsPromoted => _isPromoted;

        public int Level => _level;
        public int Experience => _experience;
        public int ExperienceToNextLevel => _experienceToNextLevel;

        public int CurrentHP
        {
            get => _currentHP;
            set => _currentHP = Mathf.Clamp(value, 0, _currentStats.MaxHP);
        }

        public int MaxHP => _currentStats.MaxHP;

        public int CurrentMP
        {
            get => _currentMP;
            set => _currentMP = Mathf.Clamp(value, 0, _currentStats.MaxMP);
        }

        public int MaxMP => _currentStats.MaxMP;

        public StatBlock CurrentStats => _currentStats;
        public CharacterEquipment Equipment => _equipment;

        public SpellKnowledge WhiteMagicKnowledge => _whiteMagicKnowledge;
        public SpellKnowledge BlackMagicKnowledge => _blackMagicKnowledge;

        public bool IsAlive => _currentHP > 0;
        public bool IsKO => _currentHP <= 0;

        #endregion

        #region Initialization

        /// <summary>
        /// Create a new character
        /// </summary>
        public CharacterData(string name, CharacterClass characterClass)
        {
            _name = name;
            _characterClass = characterClass;
            _level = 1;
            _experience = 0;
            _isPromoted = false;

            // Initialize stats
            _currentStats = characterClass.CalculateStatsAtLevel(1);
            _currentHP = _currentStats.MaxHP;
            _currentMP = _currentStats.MaxMP;

            // Initialize equipment
            _equipment = new CharacterEquipment();

            // Initialize spell knowledge
            if (characterClass.CanUseMagic)
            {
                if (characterClass.WhiteMagicProgression != null)
                {
                    _whiteMagicKnowledge = new SpellKnowledge(characterClass.WhiteMagicProgression, 1);
                }

                if (characterClass.BlackMagicProgression != null)
                {
                    _blackMagicKnowledge = new SpellKnowledge(characterClass.BlackMagicProgression, 1);
                }
            }

            CalculateExperienceToNextLevel();
        }

        #endregion

        #region Experience & Leveling

        /// <summary>
        /// Add experience and check for level up
        /// </summary>
        public void AddExperience(int amount)
        {
            _experience += amount;

            Debug.Log($"{_name} gained {amount} experience! Total: {_experience}");
            GameEvents.TriggerExperienceGained(this, amount);

            // Check for level up
            while (_experience >= _experienceToNextLevel)
            {
                LevelUp();
            }
        }

        /// <summary>
        /// Level up the character
        /// </summary>
        private void LevelUp()
        {
            _level++;

            // Store previous stats for comparison
            StatBlock previousStats = _currentStats.Clone();

            // Calculate new stats
            StatBlock baseStats = _characterClass.CalculateStatsAtLevel(_level);
            StatBlock equipmentStats = _equipment.GetTotalStatModifiers();

            _currentStats = baseStats.Clone();
            _currentStats.Add(equipmentStats);

            // Restore HP/MP based on increase
            int hpIncrease = _currentStats.MaxHP - previousStats.MaxHP;
            int mpIncrease = _currentStats.MaxMP - previousStats.MaxMP;

            _currentHP = Mathf.Min(_currentStats.MaxHP, _currentHP + hpIncrease);
            _currentMP = Mathf.Min(_currentStats.MaxMP, _currentMP + mpIncrease);

            Debug.Log($"{_name} reached level {_level}!");
            GameEvents.TriggerLevelUp(this);

            // Learn new spells
            LearnNewSpells();

            // Check for class promotion eligibility
            if (_characterClass.CanPromote && _level >= _characterClass.PromotionLevel && !_isPromoted)
            {
                Debug.Log($"{_name} can now be promoted to {_characterClass.PromotedClass.ClassName}!");
            }

            CalculateExperienceToNextLevel();
        }

        /// <summary>
        /// Learn new spells when leveling up
        /// </summary>
        private void LearnNewSpells()
        {
            if (!_characterClass.CanUseMagic)
                return;

            // Check white magic
            if (_whiteMagicKnowledge != null && _characterClass.WhiteMagicProgression != null)
            {
                Spell[] previousSpells = _whiteMagicKnowledge.KnownSpells;
                _whiteMagicKnowledge.UpdateSpellsForLevel(_characterClass.WhiteMagicProgression, _level);
                Spell[] newSpells = _whiteMagicKnowledge.KnownSpells;

                // Find newly learned spells
                foreach (Spell spell in newSpells)
                {
                    if (System.Array.IndexOf(previousSpells, spell) == -1)
                    {
                        Debug.Log($"{_name} learned {spell.SpellName}!");
                        GameEvents.TriggerSpellLearned(this, spell);
                    }
                }
            }

            // Check black magic
            if (_blackMagicKnowledge != null && _characterClass.BlackMagicProgression != null)
            {
                Spell[] previousSpells = _blackMagicKnowledge.KnownSpells;
                _blackMagicKnowledge.UpdateSpellsForLevel(_characterClass.BlackMagicProgression, _level);
                Spell[] newSpells = _blackMagicKnowledge.KnownSpells;

                // Find newly learned spells
                foreach (Spell spell in newSpells)
                {
                    if (System.Array.IndexOf(previousSpells, spell) == -1)
                    {
                        Debug.Log($"{_name} learned {spell.SpellName}!");
                        GameEvents.TriggerSpellLearned(this, spell);
                    }
                }
            }
        }

        /// <summary>
        /// Calculate experience required for next level (exponential curve)
        /// </summary>
        private void CalculateExperienceToNextLevel()
        {
            // FF1-style exponential experience curve
            _experienceToNextLevel = Mathf.RoundToInt(100 * Mathf.Pow(_level, 1.5f));
        }

        #endregion

        #region Class Promotion

        /// <summary>
        /// Promote character to advanced class
        /// </summary>
        public bool PromoteClass()
        {
            if (!_characterClass.CanPromote || _isPromoted)
            {
                Debug.LogWarning($"{_name} cannot be promoted!");
                return false;
            }

            if (_level < _characterClass.PromotionLevel)
            {
                Debug.LogWarning($"{_name} must be level {_characterClass.PromotionLevel} to promote!");
                return false;
            }

            Debug.Log($"{_name} promoted from {_characterClass.ClassName} to {_characterClass.PromotedClass.ClassName}!");

            _characterClass = _characterClass.PromotedClass;
            _isPromoted = true;

            // Recalculate stats with new class
            RecalculateStats();

            return true;
        }

        #endregion

        #region Equipment Management

        /// <summary>
        /// Equip an item
        /// </summary>
        public bool EquipItem(Equipment item)
        {
            if (!CanEquip(item))
            {
                Debug.LogWarning($"{_name} cannot equip {item.ItemName}!");
                return false;
            }

            Equipment previousItem = _equipment.GetEquipmentInSlot(item.SlotType);
            _equipment.Equip(item);

            Debug.Log($"{_name} equipped {item.ItemName}");
            GameEvents.TriggerEquipmentChanged(this, item);

            // Recalculate stats
            RecalculateStats();

            return true;
        }

        /// <summary>
        /// Unequip item from slot
        /// </summary>
        public Equipment UnequipSlot(EquipmentSlotType slotType)
        {
            Equipment item = _equipment.Unequip(slotType);

            if (item != null)
            {
                Debug.Log($"{_name} unequipped {item.ItemName}");
                RecalculateStats();
            }

            return item;
        }

        /// <summary>
        /// Check if character can equip an item
        /// </summary>
        public bool CanEquip(Equipment item)
        {
            // Check if item matches an equipment slot
            if (item == null)
                return false;

            // Check class restrictions
            if (!item.CanEquip(_characterClass))
                return false;

            // Check weapon type restrictions
            if (item is Weapon weapon)
            {
                return _characterClass.EquipmentRestrictions.CanEquipWeaponType(weapon.WeaponType);
            }

            // Check armor type restrictions
            if (item is Armor armor)
            {
                return _characterClass.EquipmentRestrictions.CanEquipArmorType(armor.ArmorType);
            }

            // Shields, helmets, gauntlets check
            if (item is Shield && !_characterClass.EquipmentRestrictions.CanEquipShields)
                return false;

            if (item is Helmet && !_characterClass.EquipmentRestrictions.CanEquipHelmets)
                return false;

            if (item is Gauntlet && !_characterClass.EquipmentRestrictions.CanEquipGauntlets)
                return false;

            return true;
        }

        /// <summary>
        /// Recalculate stats based on class, level, and equipment
        /// </summary>
        private void RecalculateStats()
        {
            // Get base stats from class and level
            StatBlock baseStats = _characterClass.CalculateStatsAtLevel(_level);

            // Get equipment bonuses
            StatBlock equipmentStats = _equipment.GetTotalStatModifiers();

            // Combine stats
            _currentStats = baseStats.Clone();
            _currentStats.Add(equipmentStats);

            // Ensure HP/MP don't exceed new max
            _currentHP = Mathf.Min(_currentHP, _currentStats.MaxHP);
            _currentMP = Mathf.Min(_currentMP, _currentStats.MaxMP);
        }

        #endregion

        #region HP/MP Management

        /// <summary>
        /// Take damage
        /// </summary>
        public void TakeDamage(int damage)
        {
            _currentHP = Mathf.Max(0, _currentHP - damage);

            if (_currentHP <= 0)
            {
                Debug.Log($"{_name} was defeated!");
            }
        }

        /// <summary>
        /// Heal HP
        /// </summary>
        public void Heal(int amount)
        {
            _currentHP = Mathf.Min(_currentStats.MaxHP, _currentHP + amount);
        }

        /// <summary>
        /// Consume MP
        /// </summary>
        public void ConsumeMP(int amount)
        {
            _currentMP = Mathf.Max(0, _currentMP - amount);
        }

        /// <summary>
        /// Restore MP
        /// </summary>
        public void RestoreMP(int amount)
        {
            _currentMP = Mathf.Min(_currentStats.MaxMP, _currentMP + amount);
        }

        /// <summary>
        /// Full restore (inn, tent, etc.)
        /// </summary>
        public void FullRestore()
        {
            _currentHP = _currentStats.MaxHP;
            _currentMP = _currentStats.MaxMP;

            // Restore spell uses
            _whiteMagicKnowledge?.RestoreAllUses();
            _blackMagicKnowledge?.RestoreAllUses();

            Debug.Log($"{_name} fully restored!");
        }

        public void CureAllStatusEffects()
        {
            // If you have a status effects collection, clear it:
            // statusEffects.Clear();

            // For now, this is a placeholder
            Debug.Log($"{Name}'s status effects cured");
        }

        /// <summary>
        /// Revive from defeat
        /// </summary>
        public void Revive(float hpPercent = 0.25f)
        {
            if (_currentHP > 0)
                return;

            _currentHP = Mathf.RoundToInt(_currentStats.MaxHP * hpPercent);
            Debug.Log($"{_name} was revived with {_currentHP} HP!");
        }

        #endregion

        #region Battle Integration

        /// <summary>
        /// Create a BattleEntity from this character for combat
        /// </summary>
        public BattleEntity CreateBattleEntity()
        {
            // Create GameObject for the battle entity
            GameObject entityObj = new($"BattleEntity_{Name}");
            BattleEntity entity = entityObj.AddComponent<BattleEntity>();

            // Initialize from this character's data
            entity.InitializeFromCharacterData(this);

            return entity;
        }

        #endregion
    }

    /// <summary>
    /// Character equipment management
    /// </summary>
    [System.Serializable]
    public class CharacterEquipment
    {
        [SerializeField] private Weapon _weapon;
        [SerializeField] private Armor _armor;
        [SerializeField] private Shield _shield;
        [SerializeField] private Helmet _helmet;
        [SerializeField] private Gauntlet _gauntlet;

        public Weapon Weapon => _weapon;
        public Armor Armor => _armor;
        public Shield Shield => _shield;
        public Helmet Helmet => _helmet;
        public Gauntlet Gauntlet => _gauntlet;

        /// <summary>
        /// Equip an item to appropriate slot
        /// </summary>
        public void Equip(Equipment item)
        {
            switch (item.SlotType)
            {
                case EquipmentSlotType.Weapon:
                    _weapon = item as Weapon;
                    break;
                case EquipmentSlotType.Armor:
                    _armor = item as Armor;
                    break;
                case EquipmentSlotType.Shield:
                    _shield = item as Shield;
                    break;
                case EquipmentSlotType.Helmet:
                    _helmet = item as Helmet;
                    break;
                case EquipmentSlotType.Gauntlet:
                    _gauntlet = item as Gauntlet;
                    break;
            }
        }

        /// <summary>
        /// Unequip item from slot
        /// </summary>
        public Equipment Unequip(EquipmentSlotType slotType)
        {
            Equipment item = null;

            switch (slotType)
            {
                case EquipmentSlotType.Weapon:
                    item = _weapon;
                    _weapon = null;
                    break;
                case EquipmentSlotType.Armor:
                    item = _armor;
                    _armor = null;
                    break;
                case EquipmentSlotType.Shield:
                    item = _shield;
                    _shield = null;
                    break;
                case EquipmentSlotType.Helmet:
                    item = _helmet;
                    _helmet = null;
                    break;
                case EquipmentSlotType.Gauntlet:
                    item = _gauntlet;
                    _gauntlet = null;
                    break;
            }

            return item;
        }

        /// <summary>
        /// Get equipment in a specific slot
        /// </summary>
        public Equipment GetEquipmentInSlot(EquipmentSlotType slotType)
        {
            return slotType switch
            {
                EquipmentSlotType.Weapon => _weapon,
                EquipmentSlotType.Armor => _armor,
                EquipmentSlotType.Shield => _shield,
                EquipmentSlotType.Helmet => _helmet,
                EquipmentSlotType.Gauntlet => _gauntlet,
                _ => null
            };
        }

        /// <summary>
        /// Calculate total stat modifiers from all equipment
        /// </summary>
        public StatBlock GetTotalStatModifiers()
        {
            StatBlock totalStats = new StatBlock();

            // Weapon bonuses
            if (_weapon != null)
            {
                totalStats.Attack += _weapon.AttackBonus;
                totalStats.Defense += _weapon.DefenseBonus;
                totalStats.MagicAttack += _weapon.MagicAttackBonus;
                totalStats.MagicDefense += _weapon.MagicDefenseBonus;
                totalStats.Agility += _weapon.AgilityBonus;
                totalStats.Luck += _weapon.LuckBonus;
                totalStats.CriticalChance += _weapon.CriticalBonus;
                totalStats.HitCount += _weapon.HitCount - 1; // Base is 1
            }

            // Armor bonuses
            if (_armor != null)
            {
                totalStats.Attack += _armor.AttackBonus;
                totalStats.Defense += _armor.DefenseBonus;
                totalStats.MagicAttack += _armor.MagicAttackBonus;
                totalStats.MagicDefense += _armor.MagicDefenseBonus;
                totalStats.Agility += _armor.AgilityBonus;
                totalStats.Luck += _armor.LuckBonus;
                totalStats.Evasion += _armor.EvasionBonus;
            }

            // Shield bonuses
            if (_shield != null)
            {
                totalStats.Attack += _shield.AttackBonus;
                totalStats.Defense += _shield.DefenseBonus;
                totalStats.MagicAttack += _shield.MagicAttackBonus;
                totalStats.MagicDefense += _shield.MagicDefenseBonus;
                totalStats.Agility += _shield.AgilityBonus;
                totalStats.Luck += _shield.LuckBonus;
                // Shield block chance is handled separately
            }

            // Helmet bonuses
            if (_helmet != null)
            {
                totalStats.Attack += _helmet.AttackBonus;
                totalStats.Defense += _helmet.DefenseBonus;
                totalStats.MagicAttack += _helmet.MagicAttackBonus;
                totalStats.MagicDefense += _helmet.MagicDefenseBonus;
                totalStats.Agility += _helmet.AgilityBonus;
                totalStats.Luck += _helmet.LuckBonus;
            }

            // Gauntlet bonuses
            if (_gauntlet != null)
            {
                totalStats.Attack += _gauntlet.AttackBonus;
                totalStats.Defense += _gauntlet.DefenseBonus;
                totalStats.MagicAttack += _gauntlet.MagicAttackBonus;
                totalStats.MagicDefense += _gauntlet.MagicDefenseBonus;
                totalStats.Agility += _gauntlet.AgilityBonus;
                totalStats.Luck += _gauntlet.LuckBonus;
                totalStats.Accuracy += _gauntlet.AccuracyBonus;
            }

            return totalStats;
        }

        /// <summary>
        /// Get all equipped items
        /// </summary>
        public Equipment[] GetAllEquipment()
        {
            List<Equipment> equipment = new List<Equipment>();

            if (_weapon != null) equipment.Add(_weapon);
            if (_armor != null) equipment.Add(_armor);
            if (_shield != null) equipment.Add(_shield);
            if (_helmet != null) equipment.Add(_helmet);
            if (_gauntlet != null) equipment.Add(_gauntlet);

            return equipment.ToArray();
        }
    }
}