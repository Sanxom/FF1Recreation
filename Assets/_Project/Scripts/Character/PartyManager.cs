using FF1.Combat;
using FF1.Core;
using FF1.Data;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FF1.Character
{
    /// <summary>
    /// Party Manager - Manages the player's party of up to 4 characters
    /// Handles party composition, gold, inventory integration
    /// </summary>
    public class PartyManager : MonoBehaviour
    {
        private static PartyManager _instance;

        [Header("Party Configuration")]
        [SerializeField] private const int MAX_PARTY_SIZE = 4;

        [Header("Current Party")]
        [SerializeField] private List<CharacterData> _party = new List<CharacterData>();

        [Header("Resources")]
        [SerializeField] private int _gold = 0;

        public static PartyManager Instance => _instance;

        public List<CharacterData> Party => _party;
        public int PartySize => _party.Count;
        public int Gold => _gold;

        #region Initialization

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            ServiceLocator.Instance.Register(this);
        }

        #endregion

        private void Start()
        {
            CharacterClass warrior = GameDatabase.Instance.GetCharacterClass("warrior");
            CharacterData hero = new CharacterData("Fighter", warrior);
            AddCharacter(hero);
        }

        #region Party Management

        /// <summary>
        /// Add a character to the party
        /// </summary>
        public bool AddCharacter(CharacterData character)
        {
            if (_party.Count >= MAX_PARTY_SIZE)
            {
                Debug.LogWarning("Party is full! Cannot add more characters.");
                return false;
            }

            _party.Add(character);
            Debug.Log($"{character.Name} joined the party!");

            return true;
        }

        /// <summary>
        /// Remove a character from the party
        /// </summary>
        public bool RemoveCharacter(CharacterData character)
        {
            if (_party.Remove(character))
            {
                Debug.Log($"{character.Name} left the party!");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Get character by index
        /// </summary>
        public CharacterData GetCharacter(int index)
        {
            if (index < 0 || index >= _party.Count)
                return null;

            return _party[index];
        }

        /// <summary>
        /// Get character by name
        /// </summary>
        public CharacterData GetCharacterByName(string name)
        {
            return _party.FirstOrDefault(c => c.Name.Equals(name, System.StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Check if party is full
        /// </summary>
        public bool IsPartyFull()
        {
            return _party.Count >= MAX_PARTY_SIZE;
        }

        /// <summary>
        /// Check if party has any alive members
        /// </summary>
        public bool HasAliveMembers()
        {
            return _party.Any(c => c.IsAlive);
        }

        /// <summary>
        /// Get all alive party members
        /// </summary>
        public List<CharacterData> GetAliveMembers()
        {
            return _party.Where(c => c.IsAlive).ToList();
        }

        /// <summary>
        /// Get all defeated party members
        /// </summary>
        public List<CharacterData> GetDefeatedMembers()
        {
            return _party.Where(c => c.IsKO).ToList();
        }

        /// <summary>
        /// Check if entire party is defeated
        /// </summary>
        public bool IsPartyDefeated()
        {
            return _party.All(c => c.IsKO);
        }

        #endregion

        #region Party Actions

        /// <summary>
        /// Distribute experience to all alive party members
        /// </summary>
        public void DistributeExperience(int totalExperience)
        {
            List<CharacterData> aliveMembers = GetAliveMembers();

            if (aliveMembers.Count == 0)
                return;

            int experiencePerMember = totalExperience / aliveMembers.Count;

            Debug.Log($"Distributing {totalExperience} experience ({experiencePerMember} per member)");

            foreach (CharacterData character in aliveMembers)
            {
                character.AddExperience(experiencePerMember);
            }
        }

        /// <summary>
        /// Full restore entire party (inn, tent, etc.)
        /// </summary>
        public void FullRestoreParty()
        {
            Debug.Log("Party fully restored!");

            foreach (CharacterData character in _party)
            {
                character.FullRestore();
            }
        }

        /// <summary>
        /// Revive all defeated party members
        /// </summary>
        public void ReviveParty(float hpPercent = 0.25f)
        {
            foreach (CharacterData character in _party)
            {
                if (character.IsKO)
                {
                    character.Revive(hpPercent);
                }
            }
        }

        #endregion

        #region Gold Management

        /// <summary>
        /// Add gold to party
        /// </summary>
        public void AddGold(int amount)
        {
            _gold += amount;
            Debug.Log($"Gained {amount} gold! Total: {_gold}");
            GameEvents.TriggerGoldChanged(_gold);
        }

        /// <summary>
        /// Remove gold from party (purchases, etc.)
        /// </summary>
        public bool RemoveGold(int amount)
        {
            if (_gold < amount)
            {
                Debug.LogWarning($"Not enough gold! Need {amount}, have {_gold}");
                return false;
            }

            _gold -= amount;
            Debug.Log($"Spent {amount} gold! Remaining: {_gold}");
            GameEvents.TriggerGoldChanged(_gold);

            return true;
        }

        /// <summary>
        /// Check if party has enough gold
        /// </summary>
        public bool HasGold(int amount)
        {
            return _gold >= amount;
        }

        #endregion

        #region Save/Load Integration

        /// <summary>
        /// Get party data for saving
        /// </summary>
        public CharacterSaveData[] GetPartySaveData()
        {
            CharacterSaveData[] saveData = new CharacterSaveData[_party.Count];

            for (int i = 0; i < _party.Count; i++)
            {
                saveData[i] = CreateCharacterSaveData(_party[i]);
            }

            return saveData;
        }

        /// <summary>
        /// Load party from save data
        /// </summary>
        public void LoadPartyFromSaveData(CharacterSaveData[] saveData)
        {
            _party.Clear();

            foreach (CharacterSaveData data in saveData)
            {
                CharacterData character = CreateCharacterFromSaveData(data);
                if (character != null)
                {
                    _party.Add(character);
                }
            }

            Debug.Log($"Loaded party with {_party.Count} members");
        }

        /// <summary>
        /// Create save data from character
        /// </summary>
        private CharacterSaveData CreateCharacterSaveData(CharacterData character)
        {
            CharacterSaveData saveData = new CharacterSaveData
            {
                name = character.Name,
                classType = character.CharacterClass.ClassId,
                level = character.Level,
                currentHP = character.CurrentHP,
                maxHP = character.MaxHP,
                currentMP = character.CurrentMP,
                maxMP = character.MaxMP,
                experience = character.Experience
            };

            // Save equipment
            saveData.equipment = new EquipmentSaveData
            {
                weaponId = character.Equipment.Weapon?.ItemId,
                armorId = character.Equipment.Armor?.ItemId,
                shieldId = character.Equipment.Shield?.ItemId,
                helmetId = character.Equipment.Helmet?.ItemId,
                gauntletId = character.Equipment.Gauntlet?.ItemId
            };

            // Save known spells
            List<string> spellIds = new List<string>();

            if (character.WhiteMagicKnowledge != null)
            {
                foreach (Spell spell in character.WhiteMagicKnowledge.KnownSpells)
                {
                    spellIds.Add(spell.SpellId);
                }
            }

            if (character.BlackMagicKnowledge != null)
            {
                foreach (Spell spell in character.BlackMagicKnowledge.KnownSpells)
                {
                    spellIds.Add(spell.SpellId);
                }
            }

            saveData.knownSpells = spellIds.ToArray();

            return saveData;
        }

        /// <summary>
        /// Create character from save data
        /// </summary>
        private CharacterData CreateCharacterFromSaveData(CharacterSaveData saveData)
        {
            // Load CharacterClass from database by classType
            CharacterClass characterClass = Data.GameDatabase.Instance.GetCharacterClass(saveData.classType);

            if (characterClass == null)
            {
                Debug.LogError($"[PartyManager] Could not find character class: {saveData.classType}");
                return null;
            }

            // Create character
            CharacterData character = new CharacterData(saveData.name, characterClass);

            // Restore level and experience
            // We need to add experience to reach the saved level
            int targetExperience = ExperienceSystem.CalculateTotalExperienceForLevel(saveData.level);
            character.AddExperience(targetExperience - character.Experience);

            // Restore HP/MP
            character.CurrentHP = saveData.currentHP;
            character.CurrentMP = saveData.currentMP;

            // Restore equipment
            if (saveData.equipment != null)
            {
                if (!string.IsNullOrEmpty(saveData.equipment.weaponId))
                {
                    var weapon = Data.GameDatabase.Instance.GetEquipment(saveData.equipment.weaponId) as Weapon;
                    if (weapon != null) character.EquipItem(weapon);
                }

                if (!string.IsNullOrEmpty(saveData.equipment.armorId))
                {
                    var armor = Data.GameDatabase.Instance.GetEquipment(saveData.equipment.armorId) as Armor;
                    if (armor != null) character.EquipItem(armor);
                }

                if (!string.IsNullOrEmpty(saveData.equipment.shieldId))
                {
                    var shield = Data.GameDatabase.Instance.GetEquipment(saveData.equipment.shieldId) as Shield;
                    if (shield != null) character.EquipItem(shield);
                }

                if (!string.IsNullOrEmpty(saveData.equipment.helmetId))
                {
                    var helmet = Data.GameDatabase.Instance.GetEquipment(saveData.equipment.helmetId) as Helmet;
                    if (helmet != null) character.EquipItem(helmet);
                }

                if (!string.IsNullOrEmpty(saveData.equipment.gauntletId))
                {
                    var gauntlet = Data.GameDatabase.Instance.GetEquipment(saveData.equipment.gauntletId) as Gauntlet;
                    if (gauntlet != null) character.EquipItem(gauntlet);
                }
            }

            // Note: Spell knowledge is automatically restored through leveling
            // The CharacterData.AddExperience() method triggers level ups which learn spells

            Debug.Log($"[PartyManager] Loaded character: {saveData.name} - Level {saveData.level} {characterClass.ClassName}");

            return character;
        }

        #endregion

        #region Party Statistics

        /// <summary>
        /// Get average party level
        /// </summary>
        public int GetAverageLevel()
        {
            if (_party.Count == 0)
                return 1;

            return Mathf.RoundToInt((float)_party.Average(c => c.Level));
        }

        /// <summary>
        /// Get total party HP
        /// </summary>
        public int GetTotalHP()
        {
            return _party.Sum(c => c.CurrentHP);
        }

        /// <summary>
        /// Get total party MP
        /// </summary>
        public int GetTotalMP()
        {
            return _party.Sum(c => c.CurrentMP);
        }

        /// <summary>
        /// Get party's highest level
        /// </summary>
        public int GetHighestLevel()
        {
            if (_party.Count == 0)
                return 1;

            return _party.Max(c => c.Level);
        }

        /// <summary>
        /// Get party composition summary
        /// </summary>
        public string GetPartyComposition()
        {
            if (_party.Count == 0)
                return "No party members";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();

            for (int i = 0; i < _party.Count; i++)
            {
                CharacterData character = _party[i];
                sb.AppendLine($"{i + 1}. {character.Name} - Lv{character.Level} {character.CharacterClass.ClassName}");
            }

            return sb.ToString();
        }

        #endregion

        private void OnDestroy()
        {
            if (_instance == this)
            {
                ServiceLocator.Instance.Unregister<PartyManager>();
            }
        }
    }
}