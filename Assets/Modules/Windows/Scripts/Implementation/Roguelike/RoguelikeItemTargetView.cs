using System.Collections.Generic;
using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeItemTargetView : ViewBase<RoguelikeItemTargetViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeItemTargetView";

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private RoguelikeItemTargetRowView _rowPrefab;
        [SerializeField] private Transform _root;
        [SerializeField] private TMP_Text _selectedTitle;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _applyButton;
        [SerializeField] private LocalizationText _applyText;
        [SerializeField] private Button _closeButton;

        private readonly List<RoguelikeItemTargetRowView> _rows = new List<RoguelikeItemTargetRowView>();

        protected override void InitImplementation()
        {
            _titleText.text = _viewModel.Title;
            _applyText.SetText(RoguelikeTextKeys.TARGET_APPLY);
            foreach (RoguelikeItemTargetInfo _ in _viewModel.Targets)
            {
                RoguelikeItemTargetRowView row = Instantiate(_rowPrefab, _root);
                row.Clicked += _viewModel.Select;
                _rows.Add(row);
            }

            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            _applyButton.onClick.AddListener(_viewModel.Apply);
            _closeButton.onClick.AddListener(_viewModel.Cancel);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            _applyButton.onClick.RemoveListener(_viewModel.Apply);
            _closeButton.onClick.RemoveListener(_viewModel.Cancel);
        }

        private void UpdateAll()
        {
            for (int i = 0; i < _rows.Count; i++)
                _rows[i].Show(_viewModel.Targets[i], _viewModel.Targets[i].Cell.Uid == _viewModel.SelectedUid);

            _selectedTitle.text = _viewModel.SelectedTitle;
            _selectedText.text = _viewModel.SelectedText;
            _applyButton.interactable = _viewModel.CanApply;
        }
    }
}
