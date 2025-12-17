using UnityEngine;
using FF1.Combat;

namespace FF1.Character
{
    /// <summary>
    /// Experience System - Calculates experience rewards and level progression
    /// Uses Final Fantasy 1 formulas for authentic progression
    /// </summary>
    public static class ExperienceSystem
    {
        #region Experience Calculation

        /// <summary>
        /// Calculate experience reward from an enemy
        /// </summary>
        public static int CalculateEnemyExperience(int enemyLevel, int baseExperience)
        {
            // FF1 uses base experience modified by level
            return baseExperience + (enemyLevel * 10);
        }

        /// <summary>
        /// Calculate experience needed for a specific level
        /// Uses exponential curve
        /// </summary>
        public static int CalculateExperienceForLevel(int level)
        {
            if (level <= 1)
                return 0;

            // FF1-style exponential experience curve
            // Level 2: ~100 XP
            // Level 10: ~1,000 XP
            // Level 20: ~4,000 XP
            // Level 50: ~35,000 XP
            return Mathf.RoundToInt(100 * Mathf.Pow(level, 1.5f));
        }

        /// <summary>
        /// Calculate total experience from level 1 to target level
        /// </summary>
        public static int CalculateTotalExperienceForLevel(int targetLevel)
        {
            int totalExperience = 0;

            for (int level = 2; level <= targetLevel; level++)
            {
                totalExperience += CalculateExperienceForLevel(level);
            }

            return totalExperience;
        }

        /// <summary>
        /// Calculate experience reward for defeating a group of enemies
        /// </summary>
        public static int CalculateBattleExperience(BattleEntity[] defeatedEnemies)
        {
            int totalExperience = 0;

            foreach (BattleEntity enemy in defeatedEnemies)
            {
                // Base experience from enemy level
                int baseExp = enemy.Level * 50;
                totalExperience += baseExp;
            }

            return totalExperience;
        }

        #endregion

        #region Gold Calculation

        /// <summary>
        /// Calculate gold reward from an enemy
        /// </summary>
        public static int CalculateEnemyGold(int enemyLevel, int baseGold)
        {
            // FF1 uses base gold modified by level
            return baseGold + (enemyLevel * 5);
        }

        /// <summary>
        /// Calculate gold reward for defeating a group of enemies
        /// </summary>
        public static int CalculateBattleGold(BattleEntity[] defeatedEnemies)
        {
            int totalGold = 0;

            foreach (BattleEntity enemy in defeatedEnemies)
            {
                // Base gold from enemy level
                int baseGold = enemy.Level * 20;
                totalGold += baseGold;
            }

            // Add randomness (±25%)
            float variance = Random.Range(-0.25f, 0.25f);
            totalGold = Mathf.RoundToInt(totalGold * (1f + variance));

            return Mathf.Max(1, totalGold);
        }

        #endregion

        #region Level Progression

        /// <summary>
        /// Get level from total experience
        /// </summary>
        public static int GetLevelFromExperience(int experience)
        {
            int level = 1;

            while (experience >= CalculateTotalExperienceForLevel(level + 1))
            {
                level++;

                if (level >= 99) // Cap at level 99
                    break;
            }

            return level;
        }

        /// <summary>
        /// Calculate progress percentage to next level
        /// </summary>
        public static float GetLevelProgressPercentage(int currentExperience, int level)
        {
            int experienceForCurrentLevel = CalculateTotalExperienceForLevel(level);
            int experienceForNextLevel = CalculateTotalExperienceForLevel(level + 1);

            int experienceIntoLevel = currentExperience - experienceForCurrentLevel;
            int experienceNeededForLevel = experienceForNextLevel - experienceForCurrentLevel;

            return (float)experienceIntoLevel / experienceNeededForLevel;
        }

        #endregion

        #region Stat Growth Helpers

        /// <summary>
        /// Calculate stat increase from base stat and growth
        /// </summary>
        public static int CalculateStatIncrease(int baseStat, float growthRate, int level)
        {
            // Growth rate: 0.0 (no growth) to 1.0 (maximum growth)
            float levelMultiplier = (level - 1) * growthRate;
            return Mathf.RoundToInt(baseStat * levelMultiplier);
        }

        /// <summary>
        /// Calculate HP increase per level
        /// </summary>
        public static int CalculateHPIncreaseForLevel(int baseHP, int vitality, int level)
        {
            // HP increases based on Vitality stat
            float vitalityBonus = vitality * 0.1f;
            int hpPerLevel = Mathf.RoundToInt(baseHP * 0.05f + vitalityBonus);

            return hpPerLevel * (level - 1);
        }

        /// <summary>
        /// Calculate MP increase per level
        /// </summary>
        public static int CalculateMPIncreaseForLevel(int baseMP, int intellect, int level)
        {
            // MP increases based on Intellect stat
            float intellectBonus = intellect * 0.1f;
            int mpPerLevel = Mathf.RoundToInt(baseMP * 0.05f + intellectBonus);

            return mpPerLevel * (level - 1);
        }

        #endregion

        #region Class-Specific Modifiers

        /// <summary>
        /// Get experience multiplier for character class
        /// Some classes level faster than others
        /// </summary>
        public static float GetClassExperienceMultiplier(CharacterClass characterClass)
        {
            // This could be expanded to have different rates per class
            // For now, all classes level at the same rate
            return 1.0f;
        }

        /// <summary>
        /// Calculate promotion bonus stats
        /// When a class is promoted, they get a stat boost
        /// </summary>
        public static StatBlock CalculatePromotionBonus(CharacterClass baseClass)
        {
            StatBlock bonus = new StatBlock
            {
                MaxHP = 20,
                MaxMP = 10,
                Strength = 5,
                Agility = 5,
                Intellect = 5,
                Vitality = 5,
                Luck = 5,
                Attack = 5,
                Defense = 5,
                MagicAttack = 5,
                MagicDefense = 5,
                Speed = 5
            };

            return bonus;
        }

        #endregion

        #region Experience Sharing

        /// <summary>
        /// Calculate experience split among party members
        /// </summary>
        public static int[] SplitExperienceAmongParty(int totalExperience, int partySize)
        {
            int[] shares = new int[partySize];
            int baseShare = totalExperience / partySize;
            int remainder = totalExperience % partySize;

            for (int i = 0; i < partySize; i++)
            {
                shares[i] = baseShare;

                // Distribute remainder
                if (i < remainder)
                {
                    shares[i]++;
                }
            }

            return shares;
        }

        /// <summary>
        /// Calculate experience bonus for fewer party members
        /// Smaller parties get more experience per member
        /// </summary>
        public static float GetPartySizeExperienceBonus(int partySize)
        {
            return partySize switch
            {
                1 => 1.5f,  // Solo gets 50% bonus
                2 => 1.25f, // Duo gets 25% bonus
                3 => 1.1f,  // Trio gets 10% bonus
                4 => 1.0f,  // Full party gets no bonus
                _ => 1.0f
            };
        }

        #endregion

        #region Display Helpers

        /// <summary>
        /// Format experience for display
        /// </summary>
        public static string FormatExperience(int experience)
        {
            if (experience >= 1000000)
                return $"{experience / 1000000f:F1}M";
            else if (experience >= 1000)
                return $"{experience / 1000f:F1}K";
            else
                return experience.ToString();
        }

        /// <summary>
        /// Format gold for display
        /// </summary>
        public static string FormatGold(int gold)
        {
            return gold.ToString("N0") + "G";
        }

        /// <summary>
        /// Get level up message
        /// </summary>
        public static string GetLevelUpMessage(CharacterData character, int previousLevel)
        {
            return $"{character.Name} reached level {character.Level}!";
        }

        #endregion

        #region Reward Tables

        /// <summary>
        /// Calculate item drop chance based on enemy level and luck
        /// </summary>
        public static bool RollForItemDrop(int enemyLevel, int partyLuck)
        {
            // Base drop rate: 10%
            float baseDropRate = 0.1f;

            // Luck increases drop rate (max +5%)
            float luckBonus = (partyLuck / 100f) * 0.05f;

            // Enemy level slightly increases drop rate
            float levelBonus = (enemyLevel / 100f) * 0.05f;

            float totalDropRate = baseDropRate + luckBonus + levelBonus;
            totalDropRate = Mathf.Clamp01(totalDropRate);

            return Random.value < totalDropRate;
        }

        /// <summary>
        /// Calculate rare item drop chance
        /// </summary>
        public static bool RollForRareItemDrop(int enemyLevel, int partyLuck)
        {
            // Base rare drop rate: 1%
            float baseRareRate = 0.01f;

            // Luck significantly increases rare drop rate
            float luckBonus = (partyLuck / 100f) * 0.02f;

            float totalRareRate = baseRareRate + luckBonus;
            totalRareRate = Mathf.Clamp01(totalRareRate);

            return Random.value < totalRareRate;
        }

        #endregion
    }
}