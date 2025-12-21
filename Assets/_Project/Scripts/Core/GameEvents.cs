using System;
using System.Collections.Generic;
using UnityEngine;
using FF1.Combat;
using FF1.Character;
using FF1.World;
using FF1.Data;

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
        public static event Action<bool> OnBattleEnded;
        public static event Action<EnemyDefinition> OnBossEncounter;
        public static event Action<string> OnBossDefeated;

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

        public static event Action<string> OnLocationEntered;
        public static event Action<string> OnLocationExited;
        public static event Action<string> OnLocationDiscovered;
        public static event Action<string> OnQuestAdvanced;
        public static event Action<string> OnQuestCompleted;
        public static event Action<Item, int> OnItemAcquired;
        public static event Action<Item, int> OnItemRemoved;
        public static event Action<string, int, int> OnItemPurchased; // itemId, quantity, cost
        public static event Action<string, int, int> OnItemSold; // itemId, quantity, price
        public static event Action<int> OnGoldChanged;
        public static event Action OnPartyRestored;

        public static event Action<EnemyDefinition[]> OnEncounter;
        public static event Action<int> OnFloorChanged;
        public static event Action<MovementMode, MovementMode> OnTransportModeChanged;
        public static event Action<MovementMode> OnTransportUnlocked;
        public static event Action<string> OnNPCInteraction;
        public static event Action<string> OnDialogueStart;
        public static event Action OnDialogueEnd;
        public static event Action<string> OnShopOpened;
        public static event Action OnShopClosed;
        public static event Action<string> OnInnOpened;
        public static event Action OnInnClosed;
        public static event Action<int> OnInnRest;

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
        public static void TriggerDamageDealt(BattleEntity entity, int damage) => OnDamageDealt?.Invoke(entity, damage);

        public static void TriggerHealingReceived(BattleEntity entity, int healing) => OnHealingReceived?.Invoke(entity, healing);

        public static void TriggerCharacterDefeated(BattleEntity entity) => OnCharacterDefeated?.Invoke(entity);

        public static void TriggerCharacterRevived(BattleEntity entity) => OnCharacterRevived?.Invoke(entity);

        public static void TriggerBattleVictory(List<BattleEntity> defeatedEnemies) => OnBattleVictory?.Invoke(defeatedEnemies);

        public static void TriggerBattleDefeat() => OnBattleDefeat?.Invoke();

        public static void TriggerBattleStarted() => OnBattleStarted?.Invoke();

        public static void TriggerBattleEnded(bool isVictory) => OnBattleEnded?.Invoke(isVictory);

        public static void TriggerBossEncounter(EnemyDefinition bossEnemy) => OnBossEncounter?.Invoke(bossEnemy);

        public static void TriggerBossDefeated(string bossName) => OnBossDefeated?.Invoke(bossName);

        // Character Triggers
        public static void TriggerLevelUp(CharacterData character) => OnLevelUp?.Invoke(character);

        public static void TriggerSpellLearned(CharacterData character, Spell spell) => OnSpellLearned?.Invoke(character, spell);

        public static void TriggerEquipmentChanged(CharacterData character, Equipment equipment) => OnEquipmentChanged?.Invoke(character, equipment);

        public static void TriggerStatusEffectApplied(CharacterData character, StatusEffect status) => OnStatusEffectApplied?.Invoke(character, status);

        public static void TriggerStatusEffectRemoved(CharacterData character, StatusEffect status) => OnStatusEffectRemoved?.Invoke(character, status);

        public static void TriggerExperienceGained(CharacterData character, int experience) => OnExperienceGained?.Invoke(character, experience);

        // World Triggers
        public static void TriggerEncounter(EnemyDefinition[] enemies) => OnEncounter?.Invoke(enemies);

        public static void TriggerLocationEntered(string locationName) => OnLocationEntered?.Invoke(locationName);

        public static void TriggerLocationExited(string location) => OnLocationExited?.Invoke(location);

        public static void TriggerLocationDiscovered(string locationName) => OnLocationDiscovered?.Invoke(locationName);

        public static void TriggerQuestAdvanced(string questId) => OnQuestAdvanced?.Invoke(questId);

        public static void TriggerQuestCompleted(string questId) => OnQuestCompleted?.Invoke(questId);

        public static void TriggerItemAcquired(Item item, int quantity) => OnItemAcquired?.Invoke(item, quantity);

        public static void TriggerItemRemoved(Item item, int quantity) => OnItemRemoved?.Invoke(item, quantity);

        public static void TriggerItemPurchased(string itemId, int quantity, int cost) => OnItemPurchased?.Invoke(itemId, quantity, cost);

        public static void TriggerItemSold(string itemId, int quantity, int price) => OnItemSold?.Invoke(itemId, quantity, price);

        public static void TriggerGoldChanged(int newAmount) => OnGoldChanged?.Invoke(newAmount);

        public static void TriggerPartyRestored() => OnPartyRestored?.Invoke();

        public static void TriggerInnRest(int cost) => OnInnRest?.Invoke(cost);

        public static void TriggerShopClosed() => OnShopClosed?.Invoke();

        public static void TriggerTransportModeChanged(MovementMode oldMode, MovementMode newMode) => OnTransportModeChanged?.Invoke(oldMode, newMode);

        public static void TriggerTransportUnlocked(MovementMode mode) => OnTransportUnlocked?.Invoke(mode);

        // System Triggers
        public static void TriggerGameSaved(int slotIndex) => OnGameSaved?.Invoke(slotIndex);

        public static void TriggerGameLoaded(int slotIndex) => OnGameLoaded?.Invoke(slotIndex);

        public static void TriggerGameStateChanged(GameState newState) => OnGameStateChanged?.Invoke(newState);

        public static void TriggerGamePaused() => OnGamePaused?.Invoke();

        public static void TriggerGameResumed() => OnGameResumed?.Invoke();

        public static void TriggerNPCInteraction(string npcName) => OnNPCInteraction?.Invoke(npcName);

        public static void TriggerDialogueStart(string dialogue) => OnDialogueStart?.Invoke(dialogue);

        public static void TriggerDialogueEnd() => OnDialogueEnd?.Invoke();

        public static void TriggerInnOpened(string innName) => OnInnOpened?.Invoke(innName);

        public static void TriggerInnClosed() => OnInnClosed?.Invoke();

        public static void TriggerShopOpened(string shopName) => OnShopOpened?.Invoke(shopName);

        public static void TriggerFloorChanged(int currentFloor) => OnFloorChanged?.Invoke(currentFloor);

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
            OnDialogueStart = null;
            OnDialogueEnd = null;
            OnInnOpened = null;
            OnInnClosed = null;
            OnShopOpened = null;
            OnInnRest = null;

            OnGameSaved = null;
            OnGameLoaded = null;
            OnGameStateChanged = null;
            OnGamePaused = null;
            OnGameResumed = null;

            Debug.Log("All game events cleared");
        }
    }
}