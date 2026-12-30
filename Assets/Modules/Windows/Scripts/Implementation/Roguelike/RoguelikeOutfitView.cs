using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeOutfitView : ViewBase<RoguelikeOutfitViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeOutfitView";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _heroText;
        [SerializeField] private TMP_Text _stashTitle;
        [SerializeField] private RoguelikeItemGridView _worn;
        [SerializeField] private RoguelikeItemGridView _items;
        [SerializeField] private RoguelikeItemGridView _stash;
        [SerializeField] private TMP_Text _selectedTitle;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _actionButton;
        [SerializeField] private TMP_Text _actionText;
        [SerializeField] private Button _moveButton;
        [SerializeField] private TMP_Text _moveText;
        [SerializeField] private Button _closeButton;

        protected override void InitImplementation()
        {
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            _worn.Clicked += _viewModel.Select;
            _items.Clicked += _viewModel.Select;
            _stash.Clicked += _viewModel.Select;
            _actionButton.onClick.AddListener(_viewModel.Act);
            _moveButton.onClick.AddListener(_viewModel.Move);
            _closeButton.onClick.AddListener(_viewModel.Close);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            _worn.Clicked -= _viewModel.Select;
            _items.Clicked -= _viewModel.Select;
            _stash.Clicked -= _viewModel.Select;
            _actionButton.onClick.RemoveListener(_viewModel.Act);
            _moveButton.onClick.RemoveListener(_viewModel.Move);
            _closeButton.onClick.RemoveListener(_viewModel.Close);
        }

        private void UpdateAll()
        {
            _titleText.text = _viewModel.Title;
            _heroText.text = _viewModel.HeroText;
            _stashTitle.text = _viewModel.StashTitle;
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
        }
    }
}
