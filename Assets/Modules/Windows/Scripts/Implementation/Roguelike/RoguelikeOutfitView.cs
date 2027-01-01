using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeOutfitView : ViewBase<RoguelikeOutfitViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeOutfitView";

        // Units. The buttons share one row: two wide ones or three narrow ones.
        private const float ROW_WIDTH = 960f;
        private const float BUTTON_GAP = 12f;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _heroText;
        [SerializeField] private TMP_Text _stashTitle;
        [Tooltip("A short tap moves every unequipped thing of the backpack to the common inventory. A long one explains the button.")]
        [SerializeField] private PressButton _storeAllButton;
        [SerializeField] private RoguelikeItemGridView _worn;
        [SerializeField] private RoguelikeItemGridView _items;
        [SerializeField] private RoguelikeItemGridView _stash;
        [SerializeField] private TMP_Text _selectedTitle;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionText;
        [SerializeField] private Button _moveButton;
        [SerializeField] private TMP_Text _moveText;
        [Tooltip("Opens the window where a scroll and holy water get their target.")]
        [SerializeField] private Button _applyButton;
        [SerializeField] private LocalizationText _applyText;
        [SerializeField] private Button _closeButton;

        protected override void InitImplementation()
        {
            _applyText.SetText(RoguelikeTextKeys.TARGET_APPLY);
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            _worn.Clicked += _viewModel.Select;
            _items.Clicked += _viewModel.Select;
            _stash.Clicked += _viewModel.Select;
            _storeAllButton.Tapped += _viewModel.StoreUnequipped;
            _storeAllButton.LongPressed += _viewModel.ShowStoreAllInfo;
            _actionButton.onClick.AddListener(_viewModel.Act);
            _moveButton.onClick.AddListener(_viewModel.Move);
            _applyButton.onClick.AddListener(_viewModel.OpenTargets);
            _closeButton.onClick.AddListener(_viewModel.Leave);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            _worn.Clicked -= _viewModel.Select;
            _items.Clicked -= _viewModel.Select;
            _stash.Clicked -= _viewModel.Select;
            _storeAllButton.Tapped -= _viewModel.StoreUnequipped;
            _storeAllButton.LongPressed -= _viewModel.ShowStoreAllInfo;
            _actionButton.onClick.RemoveListener(_viewModel.Act);
            _moveButton.onClick.RemoveListener(_viewModel.Move);
            _applyButton.onClick.RemoveListener(_viewModel.OpenTargets);
            _closeButton.onClick.RemoveListener(_viewModel.Leave);
        }

        private void UpdateAll()
        {
            _titleText.text = _viewModel.Title;
            _heroText.text = _viewModel.HeroText;
            _stashTitle.text = _viewModel.StashTitle;
            _storeAllButton.IsInteractable = _viewModel.CanStoreUnequipped;
            _worn.Show(_viewModel.Worn, _viewModel.Worn.Count, _viewModel.SelectedUid);
            _items.Show(_viewModel.Items, _viewModel.Size, _viewModel.SelectedUid);
            _stash.Show(_viewModel.Stash, _viewModel.StashSize, _viewModel.SelectedUid);
            _selectedTitle.text = _viewModel.SelectedTitle;
            _selectedText.text = _viewModel.SelectedText;
            _actionButton.gameObject.SetActive(_viewModel.ActionTitle != null);
            _actionButton.interactable = _viewModel.CanAct;
            _actionText.text = _viewModel.ActionTitle;
            _moveButton.gameObject.SetActive(_viewModel.MoveTitle != null);
            _moveButton.interactable = _viewModel.CanMove;
            _moveText.text = _viewModel.MoveTitle;
            _applyButton.gameObject.SetActive(_viewModel.NeedsTarget);
            _applyButton.interactable = _viewModel.CanApply;
            PlaceButtons();
        }

        // The move button is always the last one. The apply button goes first, and the action button makes room for it.
        private void PlaceButtons()
        {
            int count = _viewModel.NeedsTarget && _viewModel.ActionTitle != null ? 3 : 2;
            Place(_applyButton, 0, count);
            Place(_actionButton, count - 2, count);
            Place(_moveButton, count - 1, count);
        }

        private static void Place(Button button, int index, int count)
        {
            RectTransform rect = (RectTransform)button.transform;
            float width = (ROW_WIDTH - BUTTON_GAP * (count - 1)) / count;
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            rect.anchoredPosition = new Vector2((index - (count - 1) * 0.5f) * (width + BUTTON_GAP), rect.anchoredPosition.y);
        }
    }
}
