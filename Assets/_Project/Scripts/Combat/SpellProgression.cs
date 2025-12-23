using UnityEngine;

namespace FF1.Combat
{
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
}