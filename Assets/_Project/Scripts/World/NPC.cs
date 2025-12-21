using UnityEngine;
using FF1.Core;

namespace FF1.World
{
    /// <summary>
    /// Types of NPCs
    /// </summary>
    public enum NPCType
    {
        Info,           // Just talks
        Shopkeeper,     // Opens shop
        InnKeeper,      // Opens inn
        QuestGiver,     // Gives quests
        KeyNPC          // Story-critical character
    }

    /// <summary>
    /// NPC interaction and dialogue management
    /// </summary>
    public class NPC : MonoBehaviour
    {
        [Header("NPC Properties")]
        [SerializeField] private string _npcName = "NPC";
        [SerializeField] private NPCType _npcType = NPCType.Info;
        [SerializeField] private Sprite _npcSprite;

        [Header("Dialogue")]
        [SerializeField] private DialogueTree _dialogueTree;
        [SerializeField] private string _defaultDialogue = "...";

        [Header("Shop/Inn References")]
        [SerializeField] private Shop _shop;
        [SerializeField] private Inn _inn;

        [Header("Interaction")]
        [SerializeField] private bool _canInteract = true;
        [SerializeField] private float _interactionRange = 1.5f;
        [SerializeField] private bool _requiresFacing = true;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private GameObject _interactionPrompt;

        // State
        private bool _isInRange = false;
        private bool _isInteracting = false;
        private PlayerController _nearbyPlayer;

        // Events
        public event System.Action<NPC> OnInteractionStart;
        public event System.Action<NPC> OnInteractionEnd;

        #region Properties
        public string NPCName => _npcName;
        public NPCType Type => _npcType;
        public Sprite Sprite => _npcSprite;
        public bool CanInteract => _canInteract;
        public bool IsInteracting => _isInteracting;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_spriteRenderer == null)
                _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_spriteRenderer != null && _npcSprite != null)
                _spriteRenderer.sprite = _npcSprite;

            if (_interactionPrompt != null)
                _interactionPrompt.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to player interact event if we can find player
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                player.OnInteractPressed += HandlePlayerInteract;
            }
        }

        private void OnDisable()
        {
            if (_nearbyPlayer != null)
            {
                _nearbyPlayer.OnInteractPressed -= HandlePlayerInteract;
            }
        }

        private void Update()
        {
            CheckPlayerProximity();
        }
        #endregion

        #region Player Proximity
        private void CheckPlayerProximity()
        {
            if (!_canInteract || _isInteracting)
                return;

            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null)
                return;

            float distance = Vector3.Distance(transform.position, player.transform.position);
            bool inRange = distance <= _interactionRange;

            // Check if player is facing NPC if required
            if (inRange && _requiresFacing)
            {
                inRange = IsPlayerFacingNPC(player);
            }

            if (inRange != _isInRange)
            {
                _isInRange = inRange;

                if (_isInRange)
                {
                    OnPlayerEnterRange(player);
                }
                else
                {
                    OnPlayerExitRange();
                }
            }
        }

        private bool IsPlayerFacingNPC(PlayerController player)
        {
            Vector2Int playerPos = player.GridPosition;
            Vector2Int npcPos = new Vector2Int(
                Mathf.RoundToInt(transform.position.x),
                Mathf.RoundToInt(transform.position.y)
            );

            Vector2Int directionToNPC = npcPos - playerPos;
            return directionToNPC == player.FacingDirection;
        }

        private void OnPlayerEnterRange(PlayerController player)
        {
            _nearbyPlayer = player;

            if (_interactionPrompt != null)
                _interactionPrompt.SetActive(true);

            Debug.Log($"Player in range of {_npcName}");
        }

        private void OnPlayerExitRange()
        {
            _nearbyPlayer = null;

            if (_interactionPrompt != null)
                _interactionPrompt.SetActive(false);
        }
        #endregion

        #region Interaction
        private void HandlePlayerInteract()
        {
            if (!_isInRange || !_canInteract || _isInteracting)
                return;

            Interact();
        }

        /// <summary>
        /// Main interaction method
        /// </summary>
        public void Interact()
        {
            if (_isInteracting)
            {
                Debug.Log($"Already interacting with {_npcName}");
                return;
            }

            _isInteracting = true;

            if (_interactionPrompt != null)
                _interactionPrompt.SetActive(false);

            OnInteractionStart?.Invoke(this);
            GameEvents.TriggerNPCInteraction(_npcName);

            Debug.Log($"Interacting with {_npcName} ({_npcType})");

            // Handle based on NPC type
            switch (_npcType)
            {
                case NPCType.Info:
                case NPCType.KeyNPC:
                case NPCType.QuestGiver:
                    StartDialogue();
                    break;

                case NPCType.Shopkeeper:
                    OpenShop();
                    break;

                case NPCType.InnKeeper:
                    OpenInn();
                    break;
            }
        }

        /// <summary>
        /// Ends the current interaction
        /// </summary>
        public void EndInteraction()
        {
            if (!_isInteracting)
                return;

            _isInteracting = false;

            OnInteractionEnd?.Invoke(this);

            // Restore interaction prompt if still in range
            if (_isInRange && _interactionPrompt != null)
                _interactionPrompt.SetActive(true);

            Debug.Log($"Ended interaction with {_npcName}");
        }
        #endregion

        #region Dialogue
        private void StartDialogue()
        {
            if (_dialogueTree != null)
            {
                DialogueManager dialogueManager = FindFirstObjectByType<DialogueManager>();
                if (dialogueManager != null)
                {
                    dialogueManager.StartDialogue(_dialogueTree, this);
                }
                else
                {
                    Debug.LogWarning("DialogueManager not found! Showing default dialogue.");
                    ShowDefaultDialogue();
                }
            }
            else
            {
                ShowDefaultDialogue();
            }
        }

        private void ShowDefaultDialogue()
        {
            Debug.Log($"{_npcName}: {_defaultDialogue}");
            // TODO: Show simple text box UI
            EndInteraction();
        }
        #endregion

        #region Shop/Inn
        private void OpenShop()
        {
            if (_shop == null)
            {
                Debug.LogError($"{_npcName} is a shopkeeper but has no shop assigned!");
                EndInteraction();
                return;
            }

            _shop.Open();

            // Shop will call EndInteraction when closed
        }

        private void OpenInn()
        {
            if (_inn == null)
            {
                Debug.LogError($"{_npcName} is an innkeeper but has no inn assigned!");
                EndInteraction();
                return;
            }

            _inn.Open();

            // Inn will call EndInteraction when closed
        }
        #endregion

        #region Public Methods
        /// <summary>
        /// Sets whether the NPC can be interacted with
        /// </summary>
        public void SetInteractable(bool interactable)
        {
            _canInteract = interactable;

            if (!interactable)
            {
                if (_interactionPrompt != null)
                    _interactionPrompt.SetActive(false);

                if (_isInteracting)
                    EndInteraction();
            }
        }

        /// <summary>
        /// Changes the NPC's dialogue tree
        /// </summary>
        public void SetDialogue(DialogueTree newDialogue)
        {
            _dialogueTree = newDialogue;
        }

        /// <summary>
        /// Gets the NPC's dialogue tree
        /// </summary>
        public DialogueTree GetDialogue()
        {
            return _dialogueTree;
        }
        #endregion

        #region Debug
        private void OnDrawGizmosSelected()
        {
            // Draw interaction range
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactionRange);

            // Draw NPC icon
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2f);
        }
        #endregion
    }
}