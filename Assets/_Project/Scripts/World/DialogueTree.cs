using System.Collections.Generic;
using UnityEngine;
using FF1.Core;
using FF1.Character;

namespace FF1.World
{
    /// <summary>
    /// Dialogue tree ScriptableObject containing all nodes and choices
    /// </summary>
    [CreateAssetMenu(fileName = "New Dialogue", menuName = "FF1/World/Dialogue Tree")]
    public class DialogueTree : ScriptableObject
    {
        [Header("Tree Properties")]
        [SerializeField] private string _treeName = "New Dialogue";
        [SerializeField] private string _description;
        [SerializeField] private string _rootNodeId = "start";

        [Header("Nodes")]
        [SerializeField] private DialogueNode[] _nodes;

        // Cached lookup
        private Dictionary<string, DialogueNode> _nodeMap;

        #region Properties
        public string TreeName => _treeName;
        public string Description => _description;
        #endregion

        #region Node Access
        /// <summary>
        /// Gets the root node of the dialogue tree
        /// </summary>
        public DialogueNode GetRootNode()
        {
            return GetNode(_rootNodeId);
        }

        /// <summary>
        /// Gets a node by ID
        /// </summary>
        public DialogueNode GetNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
                return null;

            // Build lookup if not cached
            if (_nodeMap == null)
                BuildNodeMap();

            _nodeMap.TryGetValue(nodeId, out DialogueNode node);
            return node;
        }

        private void BuildNodeMap()
        {
            _nodeMap = new Dictionary<string, DialogueNode>();

            if (_nodes != null)
            {
                foreach (DialogueNode node in _nodes)
                {
                    if (node != null && !string.IsNullOrEmpty(node.nodeId))
                    {
                        _nodeMap[node.nodeId] = node;
                    }
                }
            }
        }

        /// <summary>
        /// Gets all nodes in the tree
        /// </summary>
        public DialogueNode[] GetAllNodes()
        {
            return _nodes;
        }
        #endregion

        #region Validation
        private void OnValidate()
        {
            // Clear cache on validation
            _nodeMap = null;

            // Validate nodes
            if (_nodes != null)
            {
                HashSet<string> nodeIds = new HashSet<string>();
                foreach (var node in _nodes)
                {
                    if (node != null && !string.IsNullOrEmpty(node.nodeId))
                    {
                        if (nodeIds.Contains(node.nodeId))
                        {
                            Debug.LogWarning($"Duplicate node ID found: {node.nodeId}");
                        }
                        nodeIds.Add(node.nodeId);
                    }
                }
            }
        }
        #endregion
    }

    /// <summary>
    /// Individual dialogue node
    /// </summary>
    [System.Serializable]
    public class DialogueNode
    {
        [Header("Node Identity")]
        [Tooltip("Unique identifier for this node")]
        public string nodeId = "node_1";

        [Header("Content")]
        [TextArea(3, 10)]
        public string text = "Dialogue text here...";

        [Header("Navigation")]
        [Tooltip("Next node to go to (leave empty to end dialogue)")]
        public string nextNodeId;

        [Header("Choices")]
        public DialogueChoice[] choices;

        [Header("Conditions")]
        [Tooltip("Conditions that must be met to show this node")]
        public DialogueCondition[] conditions;

        [Header("Actions")]
        [Tooltip("Actions to execute when this node is shown")]
        public DialogueAction[] actions;
    }

    /// <summary>
    /// Player choice in dialogue
    /// </summary>
    [System.Serializable]
    public class DialogueChoice
    {
        [Header("Choice Text")]
        [Tooltip("Text shown on the choice button")]
        public string choiceText = "Say this...";

        [Header("Target")]
        [Tooltip("Node to go to when this choice is selected")]
        public string targetNodeId;

        [Header("Conditions")]
        [Tooltip("Conditions that must be met to show this choice")]
        public DialogueCondition[] conditions;

        [Header("Action")]
        [Tooltip("Action to execute when this choice is selected")]
        public DialogueAction action;
    }

    /// <summary>
    /// Base class for dialogue conditions
    /// </summary>
    [System.Serializable]
    public abstract class DialogueCondition
    {
        public abstract bool Evaluate();
    }

    /// <summary>
    /// Quest flag condition
    /// </summary>
    [System.Serializable]
    public class QuestFlagCondition : DialogueCondition
    {
        public string flagName;
        public bool requiredValue = true;

        public override bool Evaluate()
        {
            // TODO: Check quest flag in save system
            // For now, always return true
            return true;
        }
    }

    /// <summary>
    /// Gold amount condition
    /// </summary>
    [System.Serializable]
    public class GoldCondition : DialogueCondition
    {
        public int requiredGold;

        public override bool Evaluate()
        {
            // TODO: Check party gold
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager != null)
            {
                return partyManager.Gold >= requiredGold;
            }
            return false;
        }
    }

    /// <summary>
    /// Item possession condition
    /// </summary>
    [System.Serializable]
    public class ItemCondition : DialogueCondition
    {
        public string itemId;

        public override bool Evaluate()
        {
            // TODO: Check party inventory
            // For now, always return true
            return true;
        }
    }

    /// <summary>
    /// Base class for dialogue actions
    /// </summary>
    [System.Serializable]
    public abstract class DialogueAction
    {
        public abstract void Execute();
    }

    /// <summary>
    /// Set quest flag action
    /// </summary>
    [System.Serializable]
    public class SetQuestFlagAction : DialogueAction
    {
        public string flagName;
        public bool value = true;

        public override void Execute()
        {
            // TODO: Set quest flag in save system
            Debug.Log($"Quest flag set: {flagName} = {value}");
        }
    }

    /// <summary>
    /// Give item action
    /// </summary>
    [System.Serializable]
    public class GiveItemAction : DialogueAction
    {
        public string itemId;
        public int quantity = 1;

        public override void Execute()
        {
            // TODO: Add item to party inventory
            Debug.Log($"Gave item: {itemId} x{quantity}");
        }
    }

    /// <summary>
    /// Give gold action
    /// </summary>
    [System.Serializable]
    public class GiveGoldAction : DialogueAction
    {
        public int amount;

        public override void Execute()
        {
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager != null)
            {
                partyManager.AddGold(amount);
                Debug.Log($"Gave gold: {amount}");
            }
        }
    }

    /// <summary>
    /// Take gold action
    /// </summary>
    [System.Serializable]
    public class TakeGoldAction : DialogueAction
    {
        public int amount;

        public override void Execute()
        {
            PartyManager partyManager = ServiceLocator.Instance.Get<PartyManager>();
            if (partyManager != null)
            {
                partyManager.RemoveGold(amount);
                Debug.Log($"Took gold: {amount}");
            }
        }
    }

    /// <summary>
    /// Unlock transport action
    /// </summary>
    [System.Serializable]
    public class UnlockTransportAction : DialogueAction
    {
        public MovementMode transportMode;

        public override void Execute()
        {
            TransportManager transport = Object.FindFirstObjectByType<TransportManager>();
            if (transport != null)
            {
                transport.UnlockMode(transportMode);
                Debug.Log($"Unlocked transport: {transportMode}");
            }
        }
    }
}