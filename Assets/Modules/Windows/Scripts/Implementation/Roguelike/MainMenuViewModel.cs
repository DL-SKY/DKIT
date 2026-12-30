using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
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
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        private bool _isWindowOpen;
        private bool _isDismissAsked;
        private bool _isLaunchFailed;

        public string GoldText { get; private set; }
        public string StatisticsTitle { get; private set; } = "Статистика";
        public string CharactersTitle { get; private set; }

        /// <summary>With empty places up to the limit.</summary>
        public IReadOnlyList<RoguelikeCharacterInfo> Characters { get; private set; }

        public IReadOnlyList<RoguelikeCharacterInfo> Candidates { get; private set; }

        /// <summary>A character or a candidate. Null when there is nobody.</summary>
        public string SelectedId { get; private set; }

        public string SelectedText { get; private set; }
        public string PlayTitle { get; private set; }
        public bool CanPlay { get; private set; }
        public bool CanOutfit { get; private set; }

        /// <summary>Hires a candidate or lets a character go.</summary>
        public string StaffTitle { get; private set; }

        public bool CanChangeStaff { get; private set; }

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
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            _gameplayLauncher.Failed += OnLaunchFailed;
            _hiring.TryPrepareCandidates();
            Update();
        }

        public void Select(string id)
        {
            if (_preparation.CanContinue())
                return;

            SelectedId = id;
            Refresh();
        }

        /// <summary>Continues the raid or starts a new one. A candidate is hired on the way.</summary>
        public void Play()
        {
            if (!CanPlay || _gameplayLauncher.IsLaunching)
                return;

            if (IsCandidateSelected && !_hiring.TryHire(SelectedId))
                return;

            Refresh();
            _gameplayLauncher.Launch(this, SelectedId);
        }

        /// <summary>For testers: the numbers are not sent anywhere, the player pastes them into a message.</summary>
        public void CopyStatistics()
        {
            GUIUtility.systemCopyBuffer = RoguelikeStatisticsText.CreateFull(Profile);
            StatisticsTitle = "Скопировано";
            SendOnChange();
        }

        public void OpenOutfit()
        {
            if (!CanOutfit || _isWindowOpen || _gameplayLauncher.IsLaunching)
                return;

            RoguelikeOutfitViewModel model = _viewModelFactory.Create<RoguelikeOutfitViewModel>();
            model.Init(SelectedId);
            model.Closed += OnWindowClosed;
            _isWindowOpen = true;
            _windowsManager.OpenView<RoguelikeOutfitView, RoguelikeOutfitViewModel>(RoguelikeOutfitView.Path, model);
        }

        public void ChangeStaff()
        {
            if (!CanChangeStaff || _gameplayLauncher.IsLaunching)
                return;

            if (IsCandidateSelected && !_preparation.CanContinue())
            {
                _hiring.TryHire(SelectedId);
            }
            else if (!_isDismissAsked)
            {
                // Neither the character nor the raid can be returned, so it takes two taps.
                _isDismissAsked = true;
                StaffTitle = "Точно?";
                SendOnChange();
                return;
            }
            else if (_preparation.CanContinue())
            {
                // The raid is broken by a mistake of the game, so the hero keeps everything.
                _isLaunchFailed = false;
                _stateManager.FinishRaid(null);
                _hiring.TryPrepareCandidates();
            }
            else
            {
                _hiring.TryDismiss(SelectedId);
            }

            Refresh();
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
            _gameplayLauncher.Failed -= OnLaunchFailed;
        }

        private void OnLaunchFailed()
        {
            _isLaunchFailed = true;
            Refresh();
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
            GoldText = $"Золото: {Profile.Gold}";
            CharactersTitle = $"Твои наёмники {Profile.Characters.Count}/{size}";
            // An old profile may have more characters than places: the one in the raid must be seen.
            List<RoguelikeCharacterInfo> characters = Profile.Characters
                .OrderBy(character => isRaid && character.Id == SelectedId ? 0 : 1)
                .Select(CreateInfo)
                .ToList();
            while (characters.Count < size)
                characters.Add(new RoguelikeCharacterInfo(null, "Свободно", null));

            Characters = characters;
            Candidates = candidates.Select(CreateInfo).ToList();

            RoguelikeCharacterState selected = Find(SelectedId);
            bool isUsable = _calculator.Calculate(selected) != null;
            bool isCandidate = IsCandidateSelected;
            SelectedText = selected == null ? "Нанимать некого." : Describe(selected);
            PlayTitle = isRaid ? "Продолжить вылазку" : isCandidate ? "Нанять и в подземелье" : "В подземелье";
            // A broken raid also has the button: the error is written when it is pressed.
            CanPlay = isRaid || (isUsable && (!isCandidate || _hiring.CanHire()));
            CanOutfit = !isRaid && isUsable && !isCandidate;
            StaffTitle = isCandidate ? "Нанять" : "Отпустить";
            CanChangeStaff = !isRaid && selected != null && (isCandidate ? _hiring.CanHire() : _hiring.CanDismiss(SelectedId));
            if (isRaid && _isLaunchFailed)
            {
                StaffTitle = "Вернуть домой";
                CanChangeStaff = true;
                SelectedText += "\nВылазка не открылась. Наёмника можно вернуть домой с вещами, но сама вылазка закончится.";
                return;
            }

            if (isRaid || selected == null || CanChangeStaff)
                return;

            SelectedText += isCandidate ? "\nВсе места заняты: сначала отпусти кого-нибудь." : "\nЕго вещи не поместятся на склад.";
        }

        private RoguelikeCharacterState Find(string id)
        {
            return id == null ? null : Profile.FindCharacter(id) ?? Profile.FindCandidate(id);
        }

        private RoguelikeCharacterInfo CreateInfo(RoguelikeCharacterState character)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            string health = stats == null ? "Сломан" : $"Здоровье {stats.MaxHealth}";
            RoguelikeItemState item = _definitions.Races.TryGetValue(character.RaceId ?? string.Empty, out RoguelikeRaceDef race)
                ? race.Slots.Select(slot => character.FindEquipped(slot.Id)).FirstOrDefault(worn => worn != null)
                : null;
            string className = GetClassName(character);
            string title = character.Name == null ? className : $"{character.Name}\n<size=80%>{className}</size>";
            return new RoguelikeCharacterInfo(
                character.Id, $"{title}\n<size=80%>Уровень {character.Level}\n{health}</size>", _describer.Find(item?.ItemId)?.Sprite);
        }

        private string Describe(RoguelikeCharacterState character)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            string title = character.Name == null ? GetClassName(character) : $"{character.Name}, {GetClassName(character)}";
            if (stats == null)
                return $"{title}\nЕго класс или раса потеряны.";

            string text = $"{title}\n<size=80%>Здоровье {stats.MaxHealth}   Защита {stats.ArmorClass}   Опыт {character.Experience}\n"
                + $"Сила {stats.Stats.Strength}   Ловкость {stats.Stats.Dexterity}   Магия {stats.Stats.Magic}   Удача {stats.Stats.Luck}\n"
                + $"Умения: {string.Join(", ", stats.Skills.Select(skill => skill.Definition.Name))}";
            if (stats.Perks.Count > 0)
                text += $"\nСпособности: {string.Join(", ", stats.Perks.Select(perk => perk.Name))}";

            return text + "</size>";
        }

        private string GetClassName(RoguelikeCharacterState character)
        {
            return _definitions.Classes.TryGetValue(character.ClassId ?? string.Empty, out RoguelikeClassDef definition)
                ? definition.Name
                : character.ClassId;
        }
    }
}
