using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeRewardView : ViewBase<RoguelikeRewardViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeRewardView";

        [SerializeField] private TMP_Text _titleText;

        [Tooltip("Extra buttons are hidden.")]
        [SerializeField] private Button[] _buttons;
        [SerializeField] private TMP_Text[] _texts;
        [SerializeField] private Image[] _icons;
        [SerializeField] private ButtonTimerView _timer;

        protected override void InitImplementation()
        {
            _timer.Init(_viewModel.ChoiceTimer);
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            for (int i = 0; i < _buttons.Length; i++)
            {
                int index = i;
                _buttons[i].onClick.AddListener(() => _viewModel.Choose(index));
            }
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            foreach (Button button in _buttons)
                button.onClick.RemoveAllListeners();
        }

        private void UpdateAll()
        {
            _titleText.text = _viewModel.Title;
            for (int i = 0; i < _buttons.Length; i++)
            {
                bool isShown = i < _viewModel.Choices.Count;
                _buttons[i].gameObject.SetActive(isShown);
                if (!isShown)
                    continue;

                RoguelikeChoiceInfo choice = _viewModel.Choices[i];
                _texts[i].text = choice.Text;
                Sprite sprite = string.IsNullOrEmpty(choice.Sprite) ? null : Resources.Load<Sprite>(choice.Sprite);
                _icons[i].sprite = sprite;
                _icons[i].enabled = sprite != null;
            }
        }
    }
}
