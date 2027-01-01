using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using Modules.Windows.Scripts.Managers;
using Modules.Windows.Scripts.Settings;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Characters of the player, free candidates and the way to a raid.
    /// </summary>
    public sealed class MainMenuViewModel : ViewModelBase
    {
        private readonly RoguelikeGameplayLauncher _gameplayLauncher;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeHiring _hiring;
        private readonly RoguelikeRaidPreparation _preparation;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeOriginDescriber _originDescriber;
        private readonly RoguelikeLocalization _localization;
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        private bool _isWindowOpen;
        private bool _isDismissAsked;
        private bool _isLaunchFailed;

        public string GoldText { get; private set; }
        public string StatisticsTitle { get; private set; }
        public string CharactersTitle { get; private set; }

        /// <summary>With empty places up to the limit.</summary>
        public IReadOnlyList<RoguelikeCharacterInfo> Characters { get; private set; }

        public IReadOnlyList<RoguelikeCharacterInfo> Candidates { get; private set; }

        public bool CanRefreshCandidates { get; private set; }

        /// <summary>A character or a candidate. Null when there is nobody.</summary>
        public string SelectedId { get; private set; }

        /// <summary>Null when nobody is selected.</summary>
        public RoguelikeHeroTitle SelectedTitle { get; private set; }

        /// <summary>Everything under the title.</summary>
        public string SelectedText { get; private set; }

        public string PlayTitle { get; private set; }
        public bool CanPlay { get; private set; }
        public bool CanOutfit { get; private set; }

        /// <summary>Hires a candidate or lets a character go.</summary>
        public string StaffTitle { get; private set; }

        public bool CanChangeStaff { get; private set; }

        /// <summary>Runs after the staff button has done something or has asked to confirm it.</summary>
        public ButtonTimer StaffTimer { get; }

        private RoguelikeProfile Profile => _stateManager.State;
        private bool IsCandidateSelected => Profile.FindCandidate(SelectedId) != null;

        public MainMenuViewModel(
            RoguelikeGameplayLauncher gameplayLauncher,
            RoguelikeStateManager stateManager,
            RoguelikeHiring hiring,
            RoguelikeRaidPreparation preparation,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeOriginDescriber originDescriber,
            RoguelikeLocalization localization,
            WindowsManager windowsManager,
            ViewModelFactory viewModelFactory)
        {
            _gameplayLauncher = gameplayLauncher;
            _stateManager = stateManager;
            _hiring = hiring;
            _preparation = preparation;
            _calculator = calculator;
            _definitions = definitions;
            _describer = describer;
            _originDescriber = originDescriber;
            _localization = localization;
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            StaffTimer = new ButtonTimer(_definitions.Rules.ButtonTimerMs);
            _hiring.TryPrepareCandidates();
            Update();
            // Last: nobody disposes a model whose constructor has failed.
            _gameplayLauncher.Failed += OnLaunchFailed;
            _localization.LanguageChanged += OnLanguageChanged;
        }

        public void Select(string id)
        {
            if (_preparation.CanContinue())
                return;

            SelectedId = id;
            _isLaunchFailed = false;
            StaffTimer.Stop();
            Refresh();
        }

        /// <summary>Replaces all candidates with new ones. Works with no free places too: the player may just look.</summary>
        public void RefreshCandidates()
        {
            if (!CanRefreshCandidates || _isWindowOpen || _gameplayLauncher.IsLaunching)
                return;

            int selectedIndex = Profile.Candidates?.FindIndex(candidate => candidate.Id == SelectedId) ?? -1;
            _hiring.TryReplaceCandidates();
            // The selected candidate is gone, so the new one on the same card is selected.
            if (selectedIndex >= 0 && selectedIndex < Profile.Candidates.Count)
                SelectedId = Profile.Candidates[selectedIndex].Id;

            _isLaunchFailed = false;
            StaffTimer.Stop();
            Refresh();
        }

        /// <summary>Continues the raid or starts a new one. A candidate is hired on the way.</summary>
        public void Play()
        {
            if (!CanPlay || _isWindowOpen || _gameplayLauncher.IsLaunching)
                return;

            if (IsCandidateSelected && !_hiring.TryHire(SelectedId))
                return;

            _isLaunchFailed = false;
            Refresh();
            _gameplayLauncher.Launch(this, SelectedId);
        }

        /// <summary>For testers: the numbers are not sent anywhere, the player pastes them into a message.</summary>
        public void CopyStatistics()
        {
            GUIUtility.systemCopyBuffer = RoguelikeStatisticsText.CreateFull(Profile);
            StatisticsTitle = _localization.Get(RoguelikeTextKeys.MENU_STATISTICS_COPIED);
            SendOnChange();
        }

        public void OpenOutfit()
        {
            if (!CanOutfit || _isWindowOpen || _gameplayLauncher.IsLaunching)
                return;

            _isWindowOpen = true;
            // A choice for a new level may wait since the raid or since a restart of the game.
            if (Find(SelectedId).Rewards.Count > 0)
            {
                RoguelikeRewardViewModel reward = _viewModelFactory.Create<RoguelikeRewardViewModel>();
                reward.Init(SelectedId);
                reward.Closed += ShowOutfit;
                _windowsManager.OpenView<RoguelikeRewardView, RoguelikeRewardViewModel>(RoguelikeRewardView.Path, reward);
                return;
            }

            ShowOutfit();
        }

        private void ShowOutfit()
        {
            RoguelikeOutfitViewModel model = _viewModelFactory.Create<RoguelikeOutfitViewModel>();
            model.Init(SelectedId);
            model.Closed += OnWindowClosed;
            _windowsManager.OpenView<RoguelikeOutfitView, RoguelikeOutfitViewModel>(RoguelikeOutfitView.Path, model);
        }

        public void ShowRaceInfo()
        {
            ShowOrigin(_originDescriber.DescribeRace(Find(SelectedId)?.RaceId));
        }

        public void ShowClassInfo()
        {
            ShowOrigin(_originDescriber.DescribeClass(Find(SelectedId)?.ClassId));
        }

        public void ChangeStaff()
        {
            if (!CanChangeStaff || _gameplayLauncher.IsLaunching || StaffTimer.IsRunning)
                return;

            if (IsCandidateSelected && !_preparation.CanContinue())
            {
                _hiring.TryHire(SelectedId);
            }
            else if (!_isDismissAsked)
            {
                // Neither the character nor the raid can be returned, so it takes two taps with a countdown between them.
                _isDismissAsked = true;
                StaffTimer.Start();
                StaffTitle = _localization.Get(RoguelikeTextKeys.COMMON_SURE);
                WarnAboutCursedItems();
                SendOnChange();
                return;
            }
            else if (_preparation.CanContinue())
            {
                // The raid is broken by a mistake of the game, so the hero keeps everything.
                _stateManager.FinishRaid(null, _definitions);
                _hiring.TryPrepareCandidates();
            }
            else
            {
                _hiring.TryDismiss(SelectedId);
            }

            // Now the same button is about a hired, a returned or the next character, and quick taps must not even ask to let them go.
            StaffTimer.Start();
            _isLaunchFailed = false;
            Refresh();
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
            _gameplayLauncher.Failed -= OnLaunchFailed;
            _localization.LanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(SystemLanguage _)
        {
            Refresh();
        }

        private void OnLaunchFailed()
        {
            _isLaunchFailed = true;
            Refresh();
        }

        private void ShowOrigin(RoguelikeOriginInfo info)
        {
            if (info == null || _isWindowOpen || _gameplayLauncher.IsLaunching)
                return;

            RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
            model.Init(info.Name, info.Text, null, info.Signs);
            // Nothing changes in this window, so there is no refresh.
            model.Closed += () => _isWindowOpen = false;
            _isWindowOpen = true;
            _windowsManager.OpenView<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
        }

        private void OnWindowClosed()
        {
            _isWindowOpen = false;
            Refresh();
        }

        private void Refresh()
        {
            Update();
            SendOnChange();
        }

        private void Update()
        {
            _isDismissAsked = false;
            bool isRaid = _preparation.CanContinue();
            List<RoguelikeCharacterState> candidates = Profile.Candidates ?? new List<RoguelikeCharacterState>();
            if (isRaid)
                SelectedId = Profile.Raid.CharacterId;
            else if (Find(SelectedId) == null)
                SelectedId = Profile.Characters.Concat(candidates).FirstOrDefault(character => _calculator.Calculate(character) != null)?.Id;

            int size = _hiring.MaxCharacters;
            StatisticsTitle = _localization.Get(RoguelikeTextKeys.MENU_STATISTICS);
            GoldText = _localization.Get(RoguelikeTextKeys.COMMON_GOLD, Profile.Gold);
            CharactersTitle = _localization.Get(RoguelikeTextKeys.MENU_CHARACTERS, Profile.Characters.Count, size);
            // An old profile may have more characters than places: the one in the raid must be seen.
            List<RoguelikeCharacterInfo> characters = Profile.Characters
                .OrderBy(character => isRaid && character.Id == SelectedId ? 0 : 1)
                .Select(CreateInfo)
                .ToList();
            while (characters.Count < size)
                characters.Add(new RoguelikeCharacterInfo(null, _localization.Get(RoguelikeTextKeys.MENU_FREE_PLACE), null));

            Characters = characters;
            Candidates = candidates.Select(CreateInfo).ToList();
            CanRefreshCandidates = !isRaid;

            RoguelikeCharacterState selected = Find(SelectedId);
            bool isUsable = _calculator.Calculate(selected) != null;
            bool isCandidate = IsCandidateSelected;
            SelectedTitle = selected == null ? null : new RoguelikeHeroTitle(selected, _describer, _originDescriber);
            SelectedText = selected == null ? _localization.Get(RoguelikeTextKeys.MENU_NOBODY) : Describe(selected);
            PlayTitle = _localization.Get(isRaid ? RoguelikeTextKeys.MENU_CONTINUE_RAID
                : isCandidate ? RoguelikeTextKeys.MENU_HIRE_AND_GO
                : RoguelikeTextKeys.MENU_GO);
            // A broken raid also has the button: the error is written when it is pressed.
            CanPlay = isRaid || (isUsable && (!isCandidate || _hiring.CanHire()));
            CanOutfit = !isRaid && isUsable && !isCandidate;
            StaffTitle = _localization.Get(isCandidate ? RoguelikeTextKeys.MENU_HIRE : RoguelikeTextKeys.MENU_DISMISS);
            CanChangeStaff = !isRaid && selected != null && (isCandidate ? _hiring.CanHire() : _hiring.CanDismiss(SelectedId));
            if (isRaid && _isLaunchFailed)
            {
                StaffTitle = _localization.Get(RoguelikeTextKeys.MENU_RETURN_HOME);
                CanChangeStaff = true;
                SelectedText += "\n" + _localization.Get(RoguelikeTextKeys.MENU_RAID_BROKEN);
                return;
            }

            if (_isLaunchFailed && selected != null)
                SelectedText += "\n" + _localization.Get(RoguelikeTextKeys.MENU_RAID_NOT_STARTED);

            if (isRaid || selected == null || CanChangeStaff)
                return;

            SelectedText += "\n" + _localization.Get(isCandidate ? RoguelikeTextKeys.MENU_NO_PLACES : RoguelikeTextKeys.MENU_STASH_SMALL);
        }

        // They cannot be taken off and moved to the common inventory. A broken raid takes nothing away.
        private void WarnAboutCursedItems()
        {
            RoguelikeCharacterState character = Find(SelectedId);
            if (_preparation.CanContinue() || character == null)
                return;

            List<string> names = character.Items
                .Where(item => character.IsEquipped(item.Uid) && _describer.GetMark(item) == RoguelikeItemMark.Cursed)
                .Select(item => _describer.GetName(item.ItemId))
                .ToList();
            if (names.Count > 0)
                SelectedText += "\n" + _localization.Get(RoguelikeTextKeys.MENU_CURSED_ITEMS, string.Join(", ", names));
        }

        private RoguelikeCharacterState Find(string id)
        {
            return id == null ? null : Profile.FindCharacter(id) ?? Profile.FindCandidate(id);
        }

        private RoguelikeCharacterInfo CreateInfo(RoguelikeCharacterState character)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            string health = stats == null ? _localization.Get(RoguelikeTextKeys.MENU_BROKEN) : _localization.Get(RoguelikeTextKeys.MENU_HEALTH, stats.MaxHealth);
            string text = "<size=80%>"
                + _localization.Get(RoguelikeTextKeys.MENU_CLASS_LEVEL, _describer.GetClassName(character.ClassId), character.Level)
                + $"\n{health}</size>";
            if (!string.IsNullOrEmpty(character.Name))
                text = $"{character.Name}\n{text}";

            return new RoguelikeCharacterInfo(character.Id, text, character.Portrait);
        }

        private string Describe(RoguelikeCharacterState character)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            if (stats == null)
                return _localization.Get(RoguelikeTextKeys.MENU_BROKEN_TEXT);

            RoguelikeCharacterStats known = _calculator.CalculateKnown(character);
            string text = _localization.Get(RoguelikeTextKeys.MENU_HERO, stats.MaxHealth,
                    RoguelikeItemDescriber.GetNumber(known.ArmorClass, known.HasUnknown), character.Experience) + "\n"
                + _describer.DescribeStats(known.Stats, known.HasUnknown) + "\n"
                + _localization.Get(RoguelikeTextKeys.MENU_SKILLS, string.Join(", ", stats.Skills.Select(skill => _localization.Get(skill.Definition.Name))));
            if (stats.Perks.Count > 0)
                text += "\n" + _localization.Get(RoguelikeTextKeys.MENU_PERKS, string.Join(", ", stats.Perks.Select(perk => _localization.Get(perk.Name))));

            return text;
        }
    }
}
