using System.Collections.Generic;
using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class MainMenuView : ViewBase<MainMenuViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/MainMenuView";

        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private Button _statisticsButton;
        [SerializeField] private TMP_Text _statisticsText;
        [SerializeField] private TMP_Text _charactersTitle;

        [Tooltip("Extra cards are hidden.")]
        [SerializeField] private RoguelikeCharacterCardView[] _characters;
        [SerializeField] private RoguelikeCharacterCardView[] _candidates;
        [SerializeField] private Button _refreshCandidatesButton;
        [SerializeField] private RoguelikeHeroTitleView _selectedTitle;
        [SerializeField] private TMP_Text _selectedText;
        [SerializeField] private Button _outfitButton;
        [SerializeField] private Button _staffButton;
        [SerializeField] private TMP_Text _staffText;
        [SerializeField] private ButtonTimerView _staffTimer;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playText;
        [SerializeField] private LocalizationText _candidatesTitle;
        [SerializeField] private LocalizationText _outfitText;

        protected override void InitImplementation()
        {
            _candidatesTitle.SetText(RoguelikeTextKeys.MENU_CANDIDATES);
            _outfitText.SetText(RoguelikeTextKeys.MENU_OUTFIT);
            _staffTimer.Init(_viewModel.StaffTimer);
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            foreach (RoguelikeCharacterCardView card in _characters)
                card.Clicked += _viewModel.Select;

            foreach (RoguelikeCharacterCardView card in _candidates)
                card.Clicked += _viewModel.Select;

            _selectedTitle.RaceClicked += _viewModel.ShowRaceInfo;
            _selectedTitle.ClassClicked += _viewModel.ShowClassInfo;
            _refreshCandidatesButton.onClick.AddListener(_viewModel.RefreshCandidates);
            _outfitButton.onClick.AddListener(_viewModel.OpenOutfit);
            _staffButton.onClick.AddListener(_viewModel.ChangeStaff);
            _playButton.onClick.AddListener(_viewModel.Play);
            _statisticsButton.onClick.AddListener(_viewModel.CopyStatistics);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            foreach (RoguelikeCharacterCardView card in _characters)
                card.Clicked -= _viewModel.Select;

            foreach (RoguelikeCharacterCardView card in _candidates)
                card.Clicked -= _viewModel.Select;

            _selectedTitle.RaceClicked -= _viewModel.ShowRaceInfo;
            _selectedTitle.ClassClicked -= _viewModel.ShowClassInfo;
            _refreshCandidatesButton.onClick.RemoveListener(_viewModel.RefreshCandidates);
            _outfitButton.onClick.RemoveListener(_viewModel.OpenOutfit);
            _staffButton.onClick.RemoveListener(_viewModel.ChangeStaff);
            _playButton.onClick.RemoveListener(_viewModel.Play);
            _statisticsButton.onClick.RemoveListener(_viewModel.CopyStatistics);
        }

        private void UpdateAll()
        {
            _goldText.text = _viewModel.GoldText;
            _statisticsText.text = _viewModel.StatisticsTitle;
            _charactersTitle.text = _viewModel.CharactersTitle;
            Show(_characters, _viewModel.Characters);
            Show(_candidates, _viewModel.Candidates);
            _refreshCandidatesButton.interactable = _viewModel.CanRefreshCandidates;
            _selectedTitle.Show(_viewModel.SelectedTitle);
            _selectedText.text = _viewModel.SelectedText;
            _outfitButton.interactable = _viewModel.CanOutfit;
            _staffTimer.SetAllowed(_viewModel.CanChangeStaff);
            _staffText.text = _viewModel.StaffTitle;
            _playButton.interactable = _viewModel.CanPlay;
            _playText.text = _viewModel.PlayTitle;
        }

        private void Show(RoguelikeCharacterCardView[] cards, IReadOnlyList<RoguelikeCharacterInfo> characters)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].gameObject.SetActive(i < characters.Count);
                if (i < characters.Count)
                    cards[i].Show(characters[i], characters[i].Id != null && characters[i].Id == _viewModel.SelectedId);
            }
        }
    }
}
