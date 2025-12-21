using FF1.Character;
using FF1.Core;
using UnityEngine;

namespace FF1.World
{
    /// <summary>
    /// Inn system for resting and restoring party HP/MP
    /// </summary>
    public class Inn : MonoBehaviour
    {
        [Header("Inn Properties")]
        [SerializeField] private string _innName = "Inn";
        [SerializeField] private int _baseCost = 50;
        [SerializeField] private bool _useDynamicPricing = true;

        [Header("Restoration")]
        [SerializeField] private bool _restoresHP = true;
        [SerializeField] private bool _restoresMP = true;
        [SerializeField] private bool _curesStatus = true;
        [SerializeField] private bool _revivesKO = true;

        [Header("Audio")]
        [SerializeField] private AudioClip _restJingle;

        // State
        private bool _isOpen = false;
        private PartyManager _partyManager;

        // Events
        public event System.Action<Inn> OnInnOpened;
        public event System.Action<Inn> OnInnClosed;
        public event System.Action<int> OnRest; // cost

        #region Properties
        public string InnName => _innName;
        public int CurrentCost => CalculateCost();
        public bool IsOpen => _isOpen;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            _partyManager = ServiceLocator.Instance.Get<PartyManager>();
        }
        #endregion

        #region Inn Control
        /// <summary>
        /// Opens the inn interface
        /// </summary>
        public void Open()
        {
            if (_isOpen)
            {
                Debug.LogWarning($"Inn {_innName} is already open!");
                return;
            }

            _isOpen = true;

            // Lock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
                player.LockMovement();

            OnInnOpened?.Invoke(this);
            GameEvents.TriggerInnOpened(_innName);

            int cost = CalculateCost();
            Debug.Log($"Opened inn: {_innName} (Cost: {cost} gold)");

            // TODO: Show inn UI with cost and yes/no options
            // For now, auto-rest if can afford
            AutoRest();
        }

        /// <summary>
        /// Closes the inn interface
        /// </summary>
        public void Close()
        {
            if (!_isOpen)
                return;

            _isOpen = false;

            // Unlock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
                player.UnlockMovement();

            OnInnClosed?.Invoke(this);
            GameEvents.TriggerInnClosed();

            Debug.Log($"Closed inn: {_innName}");
        }
        #endregion

        #region Rest System
        /// <summary>
        /// Attempts to rest at the inn
        /// </summary>
        public bool Rest()
        {
            if (!_isOpen)
            {
                Debug.LogWarning("Cannot rest at closed inn!");
                return false;
            }

            if (_partyManager == null)
            {
                Debug.LogError("PartyManager not found!");
                return false;
            }

            int cost = CalculateCost();

            // Check if party has enough gold
            if (_partyManager.Gold < cost)
            {
                Debug.Log($"Not enough gold to rest! Need {cost}, have {_partyManager.Gold}");
                // TODO: Show "not enough gold" message
                return false;
            }

            // Process payment
            _partyManager.RemoveGold(cost);

            // Restore party
            RestoreParty();

            OnRest?.Invoke(cost);
            GameEvents.TriggerInnRest(cost);

            Debug.Log($"Rested at {_innName} for {cost} gold");

            // Play rest jingle
            PlayRestJingle();

            return true;
        }

        private void RestoreParty()
        {
            if (_partyManager == null) return;

            foreach (var character in _partyManager.Party)
            {
                if (character == null) continue;

                // Restore HP
                if (_restoresHP)
                {
                    character.CurrentHP = character.MaxHP;
                }

                // Restore MP
                if (_restoresMP)
                {
                    character.CurrentMP = character.MaxMP;
                }

                // Cure status effects
                if (_curesStatus)
                {
                    character.CureAllStatusEffects();
                }

                // Revive if KO
                if (_revivesKO && character.IsKO)
                {
                    character.CurrentHP = character.MaxHP;
                }

                Debug.Log($"{character.Name} fully restored!");
            }

            // Trigger full restore event
            GameEvents.TriggerPartyRestored();
        }

        private void AutoRest()
        {
            // For testing/demo - automatically rest if can afford
            // In real game, this would show a UI prompt
            if (Rest())
            {
                Debug.Log("Party rested successfully!");
                // Wait a moment then close
                Invoke(nameof(Close), 2f);
            }
            else
            {
                Close();
            }
        }
        #endregion

        #region Pricing
        /// <summary>
        /// Calculates the cost to rest based on party state
        /// </summary>
        private int CalculateCost()
        {
            if (!_useDynamicPricing)
                return _baseCost;

            if (_partyManager == null)
                return _baseCost;

            // FF1 formula: Cost based on party's max HP
            int totalMaxHP = 0;
            foreach (var character in _partyManager.Party)
            {
                if (character != null)
                {
                    totalMaxHP += character.MaxHP;
                }
            }

            // Base cost + 1 gold per 4 max HP
            int cost = _baseCost + (totalMaxHP / 4);

            return Mathf.Max(cost, _baseCost); // Minimum is base cost
        }

        /// <summary>
        /// Checks if party can afford to rest
        /// </summary>
        public bool CanAfford()
        {
            if (_partyManager == null) return false;

            int cost = CalculateCost();
            return _partyManager.Gold >= cost;
        }
        #endregion

        #region Audio
        private void PlayRestJingle()
        {
            if (_restJingle == null) return;

            // TODO: Integrate with AudioManager when implemented in Phase 6
            Debug.Log($"Playing rest jingle for {_innName}");
        }
        #endregion

        #region Utility
        /// <summary>
        /// Gets a message describing what the inn restores
        /// </summary>
        public string GetRestoreMessage()
        {
            string message = "Rest here to restore:\n";

            if (_restoresHP) message += "- HP\n";
            if (_restoresMP) message += "- MP\n";
            if (_curesStatus) message += "- Status Effects\n";
            if (_revivesKO) message += "- Revive KO'd members\n";

            message += $"\nCost: {CalculateCost()} gold";

            return message;
        }

        /// <summary>
        /// Checks if party needs to rest
        /// </summary>
        public bool PartyNeedsRest()
        {
            if (_partyManager == null) return false;

            foreach (var character in _partyManager.Party)
            {
                if (character == null) continue;

                if (character.CurrentHP < character.MaxHP) return true;
                if (character.CurrentMP < character.MaxMP) return true;
                if (character.IsKO) return true;
                // TODO: Check status effects
            }

            return false;
        }
        #endregion
    }
}