using FF1.Combat;
using FF1.Character;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FF1.Core
{
    /// <summary>
    /// Event Bus for decoupled event-driven communication between systems
    /// Eliminates tight coupling while maintaining clean architecture
    /// </summary>
    public static class GameEvents
    {
        // Event subscription storage
        private static readonly Dictionary<Type, Delegate> _eventDictionary = new();

        #region Combat Events

        public static event Action<BattleEntity, int> OnDamageDealt;
        public static event Action<BattleEntity, int> OnHealingReceived;
        public static event Action<BattleEntity> OnCharacterDefeated;
        public static event Action<BattleEntity> OnCharacterRevived;
        public static event Action<List<BattleEntity>> OnBattleVictory;
        public static event Action OnBattleDefeat;
        public static event Action OnBattleStarted;
        public static event Action OnBattleEnded;

        #endregion

        #region Character Events

        public static event Action<CharacterData> OnLevelUp;
        public static event Action<CharacterData, Spell> OnSpellLearned;
        public static event Action<CharacterData, Equipment> OnEquipmentChanged;
        public static event Action<CharacterData, StatusEffect> OnStatusEffectApplied;
        public static event Action<CharacterData, StatusEffect> OnStatusEffectRemoved;
        public static event Action<CharacterData, int> OnExperienceGained;

        #endregion

        #region World Events

        public static event Action<Location> OnLocationEntered;
        public static event Action<Location> OnLocationExited;
        public static event Action<string> OnQuestAdvanced;
        public static event Action<string> OnQuestCompleted;
        public static event Action<Item, int> OnItemAcquired;
        public static event Action<Item, int> OnItemRemoved;
        public static event Action<int> OnGoldChanged;

        #endregion

        #region System Events

        public static event Action<int> OnGameSaved;
        public static event Action<int> OnGameLoaded;
        public static event Action<GameState> OnGameStateChanged;
        public static event Action OnGamePaused;
        public static event Action OnGameResumed;

        #endregion

        #region Trigger Methods

        // Combat Triggers
        public static void TriggerDamageDealt(BattleEntity entity, int damage)
        {
            OnDamageDealt?.Invoke(entity, damage);
        }

        public static void TriggerHealingReceived(BattleEntity entity, int healing)
        {
            OnHealingReceived?.Invoke(entity, healing);
        }

        public static void TriggerCharacterDefeated(BattleEntity entity)
        {
            OnCharacterDefeated?.Invoke(entity);
        }

        public static void TriggerCharacterRevived(BattleEntity entity)
        {
            OnCharacterRevived?.Invoke(entity);
        }

        public static void TriggerBattleVictory(List<BattleEntity> defeatedEnemies)
        {
            OnBattleVictory?.Invoke(defeatedEnemies);
        }

        public static void TriggerBattleDefeat()
        {
            OnBattleDefeat?.Invoke();
        }

        public static void TriggerBattleStarted()
        {
            OnBattleStarted?.Invoke();
        }

        public static void TriggerBattleEnded()
        {
            OnBattleEnded?.Invoke();
        }

        // Character Triggers
        public static void TriggerLevelUp(CharacterData character)
        {
            OnLevelUp?.Invoke(character);
        }

        public static void TriggerSpellLearned(CharacterData character, Spell spell)
        {
            OnSpellLearned?.Invoke(character, spell);
        }

        public static void TriggerEquipmentChanged(CharacterData character, Equipment equipment)
        {
            OnEquipmentChanged?.Invoke(character, equipment);
        }

        public static void TriggerStatusEffectApplied(CharacterData character, StatusEffect status)
        {
            OnStatusEffectApplied?.Invoke(character, status);
        }

        public static void TriggerStatusEffectRemoved(CharacterData character, StatusEffect status)
        {
            OnStatusEffectRemoved?.Invoke(character, status);
        }

        public static void TriggerExperienceGained(CharacterData character, int experience)
        {
            OnExperienceGained?.Invoke(character, experience);
        }

        // World Triggers
        public static void TriggerLocationEntered(Location location)
        {
            OnLocationEntered?.Invoke(location);
        }

        public static void TriggerLocationExited(Location location)
        {
            OnLocationExited?.Invoke(location);
        }

        public static void TriggerQuestAdvanced(string questId)
        {
            OnQuestAdvanced?.Invoke(questId);
        }

        public static void TriggerQuestCompleted(string questId)
        {
            OnQuestCompleted?.Invoke(questId);
        }

        public static void TriggerItemAcquired(Item item, int quantity)
        {
            OnItemAcquired?.Invoke(item, quantity);
        }

        public static void TriggerItemRemoved(Item item, int quantity)
        {
            OnItemRemoved?.Invoke(item, quantity);
        }

        public static void TriggerGoldChanged(int newAmount)
        {
            OnGoldChanged?.Invoke(newAmount);
        }

        // System Triggers
        public static void TriggerGameSaved(int slotIndex)
        {
            OnGameSaved?.Invoke(slotIndex);
        }

        public static void TriggerGameLoaded(int slotIndex)
        {
            OnGameLoaded?.Invoke(slotIndex);
        }

        public static void TriggerGameStateChanged(GameState newState)
        {
            OnGameStateChanged?.Invoke(newState);
        }

        public static void TriggerGamePaused()
        {
            OnGamePaused?.Invoke();
        }

        public static void TriggerGameResumed()
        {
            OnGameResumed?.Invoke();
        }

        #endregion

        /// <summary>
        /// Clear all event subscriptions (useful for scene transitions)
        /// </summary>
        public static void ClearAllEvents()
        {
            OnDamageDealt = null;
            OnHealingReceived = null;
            OnCharacterDefeated = null;
            OnCharacterRevived = null;
            OnBattleVictory = null;
            OnBattleDefeat = null;
            OnBattleStarted = null;
            OnBattleEnded = null;

            OnLevelUp = null;
            OnSpellLearned = null;
            OnEquipmentChanged = null;
            OnStatusEffectApplied = null;
            OnStatusEffectRemoved = null;
            OnExperienceGained = null;

            OnLocationEntered = null;
            OnLocationExited = null;
            OnQuestAdvanced = null;
            OnQuestCompleted = null;
            OnItemAcquired = null;
            OnItemRemoved = null;
            OnGoldChanged = null;

            OnGameSaved = null;
            OnGameLoaded = null;
            OnGameStateChanged = null;
            OnGamePaused = null;
            OnGameResumed = null;

            Debug.Log("All game events cleared");
        }
    }

    #region Placeholder Types (to be implemented)

    public class Location { public string LocationName; }

    #endregion
}