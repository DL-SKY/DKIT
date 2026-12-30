using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Square buttons in a horizontal scroll. It makes as many of them as it is asked to show.
    /// </summary>
    public sealed class RoguelikeActionRowView : MonoBehaviour
    {
        [SerializeField] private RoguelikeActionButtonView _buttonPrefab;
        [SerializeField] private RectTransform _root;
        [SerializeField] private ScrollRect _scroll;

        private readonly List<RoguelikeActionButtonView> _buttons = new List<RoguelikeActionButtonView>();

        /// <summary>Width of all shown buttons.</summary>
        public float ContentWidth => _root.rect.width;

        public event Action<string> Tapped;
        public event Action<string> LongPressed;

        public void Show(IReadOnlyList<RoguelikeActionInfo> infos)
        {
            while (_buttons.Count < infos.Count)
            {
                RoguelikeActionButtonView button = Instantiate(_buttonPrefab, _root);
                button.Tapped += id => Tapped?.Invoke(id);
                button.LongPressed += id => LongPressed?.Invoke(id);
                _buttons.Add(button);
            }

            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].gameObject.SetActive(i < infos.Count);
                if (i < infos.Count)
                    _buttons[i].Show(infos[i]);
            }

            // Without a need to scroll a small move of the finger must not cancel a tap.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
            bool isScrolling = _root.rect.width > _scroll.viewport.rect.width;
            if (_scroll.enabled && !isScrolling)
                _root.anchoredPosition = Vector2.zero;

            _scroll.enabled = isScrolling;
        }
    }
}
