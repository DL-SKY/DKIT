using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeChestView : ViewBase<RoguelikeChestViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeChestView";

        [SerializeField] private RoguelikeItemGridView _items;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _closeButton;
        [SerializeField] private LocalizationText _titleText;
        [SerializeField] private LocalizationText _closeText;

        protected override void InitImplementation()
        {
            _titleText.SetText(RoguelikeTextKeys.CHEST_TITLE);
            _closeText.SetText(RoguelikeTextKeys.COMMON_CONTINUE);
            _items.Show(_viewModel.Items, _viewModel.Items.Count, null);
            _text.text = _viewModel.Text;
        }

        protected override void Subscribe()
        {
            _closeButton.onClick.AddListener(_viewModel.Close);
        }

        protected override void Unsubscribe()
        {
            _closeButton.onClick.RemoveListener(_viewModel.Close);
        }
    }
}
