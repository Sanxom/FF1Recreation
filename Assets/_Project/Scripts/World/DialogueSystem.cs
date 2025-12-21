using UnityEngine;
using System.Collections.Generic;
using FF1.Core;

namespace FF1.World
{
    /// <summary>
    /// Manages dialogue display and progression
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject _dialoguePanel;
        [SerializeField] private TMPro.TextMeshProUGUI _dialogueText;
        [SerializeField] private TMPro.TextMeshProUGUI _speakerNameText;
        [SerializeField] private GameObject _choicesContainer;
        [SerializeField] private DialogueChoiceButton[] _choiceButtons;

        [Header("Settings")]
        [SerializeField] private float _textSpeed = 0.05f;
        [SerializeField] private bool _autoAdvance = false;
        [SerializeField] private float _autoAdvanceDelay = 2f;

        // State
        private DialogueTree _currentTree;
        private DialogueNode _currentNode;
        private NPC _currentNPC;
        private bool _isActive = false;
        private bool _isTyping = false;

        // Events
        public event System.Action OnDialogueStart;
        public event System.Action OnDialogueEnd;
        public event System.Action<DialogueNode> OnNodeChanged;

        #region Properties
        public bool IsActive => _isActive;
        public bool IsTyping => _isTyping;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            if (_dialoguePanel != null)
                _dialoguePanel.SetActive(false);

            if (_choicesContainer != null)
                _choicesContainer.SetActive(false);
        }

        private void Update()
        {
            if (!_isActive) return;

            // Handle input to advance dialogue
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if (_isTyping)
                {
                    // Complete typing instantly
                    StopAllCoroutines();
                    CompleteText();
                }
                else if (_currentNode.choices == null || _currentNode.choices.Length == 0)
                {
                    // Advance to next node
                    AdvanceDialogue();
                }
            }
        }
        #endregion

        #region Dialogue Control
        /// <summary>
        /// Starts a dialogue tree
        /// </summary>
        public void StartDialogue(DialogueTree tree, NPC npc)
        {
            if (tree == null)
            {
                Debug.LogError("Cannot start dialogue with null tree!");
                return;
            }

            _currentTree = tree;
            _currentNPC = npc;
            _isActive = true;

            // Show dialogue panel
            if (_dialoguePanel != null)
                _dialoguePanel.SetActive(true);

            // Set speaker name
            if (_speakerNameText != null && npc != null)
                _speakerNameText.text = npc.NPCName;

            // Lock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
                player.LockMovement();

            // Start from root node
            ShowNode(tree.GetRootNode());

            OnDialogueStart?.Invoke();
            GameEvents.TriggerDialogueStart(npc != null ? npc.NPCName : "Unknown");

            Debug.Log($"Started dialogue: {tree.TreeName}");
        }

        /// <summary>
        /// Ends the current dialogue
        /// </summary>
        public void EndDialogue()
        {
            if (!_isActive) return;

            _isActive = false;
            _isTyping = false;

            StopAllCoroutines();

            // Hide dialogue panel
            if (_dialoguePanel != null)
                _dialoguePanel.SetActive(false);

            if (_choicesContainer != null)
                _choicesContainer.SetActive(false);

            // Unlock player movement
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null)
                player.UnlockMovement();

            // End NPC interaction
            if (_currentNPC != null)
                _currentNPC.EndInteraction();

            OnDialogueEnd?.Invoke();
            GameEvents.TriggerDialogueEnd();

            Debug.Log("Dialogue ended");

            // Cleanup
            _currentTree = null;
            _currentNode = null;
            _currentNPC = null;
        }

        /// <summary>
        /// Advances to the next dialogue node
        /// </summary>
        private void AdvanceDialogue()
        {
            if (_currentNode == null) return;

            // Check if there's a next node
            if (string.IsNullOrEmpty(_currentNode.nextNodeId))
            {
                EndDialogue();
                return;
            }

            // Get next node
            DialogueNode nextNode = _currentTree.GetNode(_currentNode.nextNodeId);
            if (nextNode == null)
            {
                Debug.LogWarning($"Next node '{_currentNode.nextNodeId}' not found!");
                EndDialogue();
                return;
            }

            ShowNode(nextNode);
        }

        /// <summary>
        /// Shows a specific dialogue node
        /// </summary>
        private void ShowNode(DialogueNode node)
        {
            if (node == null)
            {
                EndDialogue();
                return;
            }

            _currentNode = node;
            OnNodeChanged?.Invoke(node);

            // Check conditions
            if (!EvaluateConditions(node.conditions))
            {
                Debug.Log($"Node conditions not met, skipping to next");
                AdvanceDialogue();
                return;
            }

            // Execute node actions
            ExecuteNodeActions(node);

            // Display text
            DisplayText(node.text);

            // Show choices if available
            if (node.choices != null && node.choices.Length > 0)
            {
                ShowChoices(node.choices);
            }
            else
            {
                HideChoices();
            }
        }

        /// <summary>
        /// Handles player selecting a dialogue choice
        /// </summary>
        public void SelectChoice(int choiceIndex)
        {
            if (_currentNode == null || _currentNode.choices == null)
                return;

            if (choiceIndex < 0 || choiceIndex >= _currentNode.choices.Length)
                return;

            DialogueChoice choice = _currentNode.choices[choiceIndex];

            // Check choice conditions
            if (!EvaluateConditions(choice.conditions))
            {
                Debug.Log($"Choice conditions not met");
                return;
            }

            // Execute choice action if any
            if (choice.action != null)
            {
                choice.action.Execute();
            }

            // Go to target node
            if (string.IsNullOrEmpty(choice.targetNodeId))
            {
                EndDialogue();
            }
            else
            {
                DialogueNode targetNode = _currentTree.GetNode(choice.targetNodeId);
                ShowNode(targetNode);
            }
        }
        #endregion

        #region Text Display
        private void DisplayText(string text)
        {
            if (_dialogueText == null) return;

            StopAllCoroutines();
            StartCoroutine(TypeText(text));
        }

        private System.Collections.IEnumerator TypeText(string text)
        {
            _isTyping = true;
            _dialogueText.text = "";

            foreach (char c in text)
            {
                _dialogueText.text += c;
                yield return new WaitForSeconds(_textSpeed);
            }

            CompleteText();
        }

        private void CompleteText()
        {
            _isTyping = false;

            if (_currentNode != null)
                _dialogueText.text = _currentNode.text;

            // Auto advance if enabled and no choices
            if (_autoAdvance && (_currentNode.choices == null || _currentNode.choices.Length == 0))
            {
                StartCoroutine(AutoAdvanceCoroutine());
            }
        }

        private System.Collections.IEnumerator AutoAdvanceCoroutine()
        {
            yield return new WaitForSeconds(_autoAdvanceDelay);
            AdvanceDialogue();
        }
        #endregion

        #region Choices Display
        private void ShowChoices(DialogueChoice[] choices)
        {
            if (_choicesContainer == null || _choiceButtons == null)
                return;

            _choicesContainer.SetActive(true);

            // Setup choice buttons
            int validChoiceCount = 0;
            for (int i = 0; i < _choiceButtons.Length; i++)
            {
                if (i < choices.Length)
                {
                    DialogueChoice choice = choices[i];

                    // Check if choice is available
                    if (EvaluateConditions(choice.conditions))
                    {
                        _choiceButtons[i].gameObject.SetActive(true);
                        _choiceButtons[i].Setup(choice.choiceText, i, this);
                        validChoiceCount++;
                    }
                    else
                    {
                        _choiceButtons[i].gameObject.SetActive(false);
                    }
                }
                else
                {
                    _choiceButtons[i].gameObject.SetActive(false);
                }
            }

            // If no valid choices, just advance
            if (validChoiceCount == 0)
            {
                HideChoices();
                AdvanceDialogue();
            }
        }

        private void HideChoices()
        {
            if (_choicesContainer != null)
                _choicesContainer.SetActive(false);
        }
        #endregion

        #region Conditions & Actions
        private bool EvaluateConditions(DialogueCondition[] conditions)
        {
            if (conditions == null || conditions.Length == 0)
                return true;

            foreach (var condition in conditions)
            {
                if (!condition.Evaluate())
                    return false;
            }

            return true;
        }

        private void ExecuteNodeActions(DialogueNode node)
        {
            if (node.actions == null || node.actions.Length == 0)
                return;

            foreach (var action in node.actions)
            {
                action.Execute();
            }
        }
        #endregion
    }

    /// <summary>
    /// UI button for dialogue choices
    /// </summary>
    public class DialogueChoiceButton : MonoBehaviour
    {
        [SerializeField] private TMPro.TextMeshProUGUI _choiceText;
        [SerializeField] private UnityEngine.UI.Button _button;

        private int _choiceIndex;
        private DialogueManager _dialogueManager;

        public void Setup(string text, int index, DialogueManager manager)
        {
            if (_choiceText != null)
                _choiceText.text = text;

            _choiceIndex = index;
            _dialogueManager = manager;

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(OnClick);
            }
        }

        private void OnClick()
        {
            _dialogueManager?.SelectChoice(_choiceIndex);
        }
    }
}