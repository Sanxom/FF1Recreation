using UnityEngine;
using System.Collections.Generic;

namespace FF1.World
{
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