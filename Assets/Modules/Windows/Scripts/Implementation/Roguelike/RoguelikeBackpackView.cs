using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeBackpackView : ViewBase<RoguelikeBackpackViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeBackpackView";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private RoguelikeHeroTitleView _hero;
        [SerializeField] private TMP_Text _heroText;
        [SerializeField] private RoguelikeItemGridView _worn;
        [SerializeField] private RoguelikeItemGridView _items;
        [SerializeField] private TMP_Text _selectedTitle;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionText;
        [Tooltip("Drinks a potion, reads a scroll of return or opens the window where a scroll and holy water get their target.")]
        [SerializeField] private Button _drinkButton;
        [SerializeField] private Button _throwButton;
        [SerializeField] private Button _closeButton;
        [SerializeField] private LocalizationText _drinkText;
        [SerializeField] private LocalizationText _throwText;

        protected override void InitImplementation()
        {
            _throwText.SetText(RoguelikeTextKeys.BACKPACK_THROW);
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            _hero.RaceClicked += _viewModel.ShowRaceInfo;
            _hero.ClassClicked += _viewModel.ShowClassInfo;
            _worn.Clicked += _viewModel.Select;
            _items.Clicked += _viewModel.Select;
            _actionButton.onClick.AddListener(_viewModel.Act);
            _drinkButton.onClick.AddListener(Use);
            _throwButton.onClick.AddListener(_viewModel.Throw);
            _closeButton.onClick.AddListener(_viewModel.Leave);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            _hero.RaceClicked -= _viewModel.ShowRaceInfo;
            _hero.ClassClicked -= _viewModel.ShowClassInfo;
            _worn.Clicked -= _viewModel.Select;
            _items.Clicked -= _viewModel.Select;
            _actionButton.onClick.RemoveListener(_viewModel.Act);
            _drinkButton.onClick.RemoveListener(Use);
            _throwButton.onClick.RemoveListener(_viewModel.Throw);
            _closeButton.onClick.RemoveListener(_viewModel.Leave);
        }

        private void Use()
        {
            if (_viewModel.NeedsTarget)
                _viewModel.OpenTargets();
            else if (_viewModel.IsReturn)
                _viewModel.OpenReturnConfirm();
            else
                _viewModel.Drink();
        }

        private void UpdateUseButton()
        {
            _drinkButton.gameObject.SetActive(_viewModel.IsPotion || _viewModel.NeedsTarget || _viewModel.IsReturn);
            _drinkButton.interactable = _viewModel.NeedsTarget ? _viewModel.CanApply
                : _viewModel.IsReturn ? _viewModel.CanReturn
                : _viewModel.CanDrink;
            _drinkText.SetText(_viewModel.NeedsTarget ? RoguelikeTextKeys.TARGET_APPLY
                : _viewModel.IsReturn ? RoguelikeTextKeys.BACKPACK_READ
                : RoguelikeTextKeys.BACKPACK_DRINK);
        }

        private void UpdateAll()
        {
            _titleText.text = _viewModel.Title;
            _hero.Show(_viewModel.Hero);
            _heroText.text = _viewModel.HeroText;
            _worn.Show(_viewModel.Worn, _viewModel.Worn.Count, _viewModel.SelectedUid);
            _items.Show(_viewModel.Items, _viewModel.Size, _viewModel.SelectedUid);
            _selectedTitle.text = _viewModel.SelectedTitle;
            _selectedText.text = _viewModel.SelectedText;
            _actionButton.gameObject.SetActive(_viewModel.ActionTitle != null);
            _actionButton.interactable = _viewModel.CanAct;
            _actionText.text = _viewModel.ActionTitle;
            UpdateUseButton();
            _throwButton.gameObject.SetActive(_viewModel.SelectedUid != null);
            _throwButton.interactable = _viewModel.CanThrow;
        }
    }
}
