using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Managers;
using Modules.Windows.Scripts.Settings;
using UnityEngine;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class GameplayViewModel : ViewModelBase
    {
        private readonly RoguelikeLevelPresenter _presenter;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeHeroLogic _heroLogic;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeMainMenuLauncher _mainMenuLauncher;
        private readonly RoguelikeRaidTravel _travel;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeEnemyDescriber _enemyDescriber;
        private readonly RoguelikeSignDescriber _signDescriber;
        private readonly RoguelikeLocalization _localization;
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        private bool _isWindowOpen;

        // The worn item whose button was used last.
        private string _usedItemUid;

        // A long press during a turn.
        private Action _delayedInfo;
        private bool _isLeaveAsked;

        // The way to the main menu waits for the end of the turn: the hero may die in it.
        private bool _isExitAsked;

        // Abandoning waits for the end of the turn for the same reason.
        private bool _isAbandonAsked;

        // The confirmation window has already taken the hero out of the raid.
        private bool _isAbandonDone;

        // Calculated after every change, but not during a turn: the search for enemies in sight is too slow for every frame.
        private bool _canChooseReward;

        // The last turn takes a dead hero out of the profile, but the screen still shows the name and the items.
        private RoguelikeCharacterState _character;

        // The 3D window gets a finger lifted over another window or over the loader of the menu. Nothing may change in the raid behind them.
        private bool IsCovered => _isWindowOpen || IsMenuOpen || _mainMenuLauncher.IsLaunching;

        public int TurnCount { get; private set; }

        public string TurnText => _localization.Get(RoguelikeTextKeys.RAID_TURN, TurnCount);

        /// <summary>Goes down hit by hit while the turn is shown.</summary>
        public int Health { get; private set; }

        public int MaxHealth { get; private set; }

        /// <summary>Chosen or nearest enemy in reach of the weapon or of a ready skill.</summary>
        public RoguelikeTarget? Target { get; private set; }

        /// <summary>Where <see cref="Target"/> is on the screen now. Null when it is not seen.</summary>
        public RoguelikeTargetMark? FindTargetMark()
        {
            return Target.HasValue ? _presenter.FindTargetMark() : null;
        }

        /// <summary>Skills of the hero, the same number all the raid.</summary>
        public IReadOnlyList<RoguelikeActionInfo> Skills { get; private set; } = new List<RoguelikeActionInfo>();

        /// <summary>Worn items with a button.</summary>
        public IReadOnlyList<RoguelikeActionInfo> Items { get; private set; } = new List<RoguelikeActionInfo>();

        /// <summary>Icons of the statuses of the hero.</summary>
        public IReadOnlyList<RoguelikeSign> Signs { get; private set; } = new List<RoguelikeSign>();

        /// <summary>Level and experience of the hero.</summary>
        public string Progress { get; private set; } = string.Empty;

        public int Experience { get; private set; }

        /// <summary>Experience of the next level. Null at the last one.</summary>
        public int? NextExperience { get; private set; }

        /// <summary>What has happened in the last turn.</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>The raid is over: only the way to the menu is left.</summary>
        public bool IsRaidOver { get; private set; }

        /// <summary>The panel of the menu button is open. Nothing changes in the raid behind it.</summary>
        public bool IsMenuOpen { get; private set; }

        /// <summary>Null while the hero is alive.</summary>
        public RoguelikeDeathInfo Death { get; private set; }

        /// <summary>How the raid has ended for a living hero.</summary>
        public string EndTitle { get; private set; } = string.Empty;

        /// <summary>Number of the floor, starts from 1.</summary>
        public int Depth { get; private set; }

        public string DepthText => _localization.Get(RoguelikeTextKeys.RAID_FLOOR, Depth);

        /// <summary>What the button of the way down or home says. Null when the hero is not there.</summary>
        public string DescentTitle { get; private set; }

        public RoguelikeMapPainter Map { get; } = new RoguelikeMapPainter();

        /// <summary>Awake enemies out of the frame. See <see cref="RoguelikeSideMarkers"/>.</summary>
        public RoguelikeSideMarkers Markers { get; private set; }

        /// <summary>Increases with every hit on the hero.</summary>
        public int HitCount { get; private set; }

        public GameplayViewModel(
            RoguelikeLevelPresenter presenter,
            RoguelikeStateManager stateManager,
            RoguelikeHeroLogic heroLogic,
            RoguelikeCharacterCalculator calculator,
            RoguelikeMainMenuLauncher mainMenuLauncher,
            RoguelikeRaidTravel travel,
            RoguelikeLevelMapCache maps,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeEnemyDescriber enemyDescriber,
            RoguelikeSignDescriber signDescriber,
            RoguelikeLocalization localization,
            WindowsManager windowsManager,
            ViewModelFactory viewModelFactory)
        {
            _presenter = presenter;
            _stateManager = stateManager;
            _heroLogic = heroLogic;
            _calculator = calculator;
            _mainMenuLauncher = mainMenuLauncher;
            _travel = travel;
            _maps = maps;
            _definitions = definitions;
            _describer = describer;
            _enemyDescriber = enemyDescriber;
            _signDescriber = signDescriber;
            _localization = localization;
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            Health = _stateManager.State?.Raid?.Hero?.Health ?? 0;
            UpdateFromState();
            // Last: nobody disposes a model whose constructor has failed.
            _presenter.Changed += UpdateFromState;
            _presenter.TurnEventStarted += ShowEvent;
        }

        public void Send(RoguelikeHeroCommand command)
        {
            if (IsCovered)
                return;

            _usedItemUid = null;
            _presenter.SendCommand(new RoguelikeHeroAction(command, GetTargetId()));
        }

        public void UseSkill(string id)
        {
            if (IsCovered)
                return;

            _usedItemUid = null;
            _presenter.SendCommand(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, GetTargetId(), id));
        }

        /// <summary>The button of a worn item.</summary>
        public void UseItem(string uid)
        {
            if (IsCovered || !_heroLogic.TryCreateActivation(uid, GetTargetId(), out RoguelikeHeroAction action))
                return;

            // A second tap during the turn must not guard or use the skill once more.
            if (action.Command != RoguelikeHeroCommand.Attack && _presenter.IsTurnPlaying && _usedItemUid == uid)
                return;

            _usedItemUid = uid;
            _presenter.SendCommand(action);
        }

        /// <summary>The item in a hand. Hands are numbered from 1 in the order of the race.</summary>
        public void UseHandSlot(int handNumber)
        {
            if (IsCovered || _character == null || handNumber < 1)
                return;

            if (!_definitions.Races.TryGetValue(_character.RaceId, out RoguelikeRaceDef race) || race.Slots == null)
                return;

            int found = 0;
            foreach (RoguelikeSlotDef slot in race.Slots)
            {
                if (slot == null || slot.Type != RoguelikeSlotType.Hand)
                    continue;

                found++;
                if (found != handNumber)
                    continue;

                RoguelikeItemState item = _character.FindEquipped(slot.Id);
                if (item == null)
                    return;

                // Same rule as the square button: a blocked item does not spend a turn.
                RoguelikeActionInfo button = Items.FirstOrDefault(info => info.Id == item.Uid);
                if (button.Id == item.Uid && button.CanUse)
                    UseItem(item.Uid);

                return;
            }
        }

        public void ShowSkillInfo(string id)
        {
            if (IsInfoDelayed(() => ShowSkillInfo(id)))
                return;

            RoguelikeSkillStats skill = _heroLogic.FindSkill(id);
            if (skill == null)
                return;

            RoguelikeSkillInfo info = _heroLogic.GetSkills(GetTargetId()).Find(item => item.Id == id);
            ShowInfo(
                _localization.Get(info.Name),
                $"{_describer.DescribeSkill(skill.Definition, skill.Cooldown)}\n\n{_describer.GetReason(info.Reason, info.TurnsLeft)}",
                skill.Definition.Sprite);
        }

        public void ShowItemInfo(string uid)
        {
            if (IsInfoDelayed(() => ShowItemInfo(uid)))
                return;

            RoguelikeActivationInfo info = _heroLogic.GetActivations(GetTargetId()).Find(item => item.ItemUid == uid);
            RoguelikeItemState worn = _character?.FindItem(info.ItemUid);
            if (worn != null)
                ShowInfo(
                    _describer.GetName(info.ItemId),
                    $"{_describer.Describe(worn)}\n\n{_describer.GetReason(info.Reason, info.TurnsLeft)}",
                    _describer.Find(info.ItemId).Sprite);
        }

        /// <summary>An icon of the hero.</summary>
        public void ShowSignInfo(string id)
        {
            // The turns left may change by the end of the turn. The shield is gone by then, so its text is kept.
            if (id != RoguelikeSignDescriber.GUARD_ID && IsInfoDelayed(() => ShowSignInfo(id)))
                return;

            RoguelikeSign sign = Signs.FirstOrDefault(item => item.Id == id);
            if (sign.Id != null)
                ShowInfo(sign.Name, sign.Text, sign.Sprite);
        }

        /// <summary>A long press on the 3D window: a thing on the floor or an enemy.</summary>
        public void ShowSceneInfo(Vector2 screenPoint)
        {
            RoguelikeFloorItemState floorItem = _presenter.FindFloorItemAt(screenPoint);
            // The enemy that stands on the thing matters more.
            RoguelikeEnemyState enemy = floorItem == null
                ? _presenter.FindEnemyAt(screenPoint)
                : _heroLogic.FindVisibleEnemies().Find(item => item.Cell.ToVector() == floorItem.Cell.ToVector());
            if (enemy != null)
                ShowEnemyInfo(enemy.Id);
            else if (floorItem != null)
                ShowFloorItemInfo(floorItem.Item);
        }

        private void ShowFloorItemInfo(RoguelikeItemState item)
        {
            ShowInfo(_describer.GetName(item.ItemId, item.Count), _describer.Describe(item), _describer.Find(item.ItemId)?.Sprite);
        }

        private void ShowEnemyInfo(int enemyId)
        {
            if (IsInfoDelayed(() => ShowEnemyInfo(enemyId)))
                return;

            // It may have died or gone during the turn.
            RoguelikeEnemyState enemy = _heroLogic.FindVisibleEnemies().Find(item => item.Id == enemyId);
            if (enemy == null)
                return;

            bool isReached = _heroLogic.TryGetTarget(out RoguelikeTarget target, enemyId) && target.Id == enemyId;
            int? percent = isReached ? target.HitPercent : (int?)null;
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            ShowInfo(
                _localization.Get(definition.Name),
                _enemyDescriber.Describe(enemy, percent, isReached && target.IsHitUnsure),
                definition.Sprite,
                _signDescriber.GetEnemySigns(enemy));
        }

        /// <summary>What a button of the controls does.</summary>
        public void ShowHelp(string titleKey, string textKey)
        {
            ShowInfo(_localization.Get(titleKey), _localization.Get(textKey));
        }

        // It is free: the hero only waits while the player reads.
        private void ShowInfo(string title, string text, string sprite = null, IReadOnlyList<RoguelikeSign> signs = null)
        {
            if (IsInfoDelayed(() => ShowInfo(title, text, sprite, signs)) || !CanOpenWindow())
                return;

            RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
            model.Init(title, text, sprite, signs);
            OpenWindow<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
        }

        // During a turn the request waits for its end. The chest goes first.
        private bool IsInfoDelayed(Action show)
        {
            if (!_presenter.IsTurnPlaying && _presenter.ChestItems == null)
                return false;

            _delayedInfo = show;
            return true;
        }

        // The enemy on the screen: a remembered attack must not go to another one.
        private int GetTargetId()
        {
            return _presenter.TargetId;
        }

        public void OpenBackpack()
        {
            // The window of a chest goes first.
            if (CanOpenWindow() && _presenter.ChestItems == null)
                OpenWindow<RoguelikeBackpackView, RoguelikeBackpackViewModel>(
                    RoguelikeBackpackView.Path, _viewModelFactory.Create<RoguelikeBackpackViewModel>());
        }

        /// <summary>Works during a turn too: its end is shown behind the panel.</summary>
        public void OpenMenu()
        {
            if (IsRaidOver || IsCovered)
                return;

            IsMenuOpen = true;
            _presenter.StopWalking();
            SendOnChange();
        }

        /// <summary>True when this raid has a goal to show.</summary>
        public bool HasQuest => !string.IsNullOrEmpty(_stateManager.State?.Raid?.QuestId);

        /// <summary>Opens the briefing from the raid menu.</summary>
        public void OpenQuest()
        {
            if (!HasQuest)
                return;

            CloseMenu();
            ShowQuestBriefing();
        }

        public void CloseMenu()
        {
            // The loader of the main menu is already on its way.
            if (_mainMenuLauncher.IsLaunching)
                return;

            _isExitAsked = false;
            _isAbandonAsked = false;
            IsMenuOpen = false;
            SendOnChange();
        }

        /// <summary>To the main menu from the open panel. The raid stays saved.</summary>
        public void ExitFromMenu()
        {
            _isExitAsked = IsMenuOpen;
            ExitIfAsked();
        }

        /// <summary>Asks to leave the hero in the dungeon. The raid ends only after the confirmation window.</summary>
        public void AbandonFromMenu()
        {
            _isAbandonAsked = IsMenuOpen;
            OpenAbandonIfAsked();
        }

        private void ExitIfAsked()
        {
            if (!_isExitAsked || _presenter.IsTurnPlaying)
                return;

            _isExitAsked = false;
            ReturnToMenu();
        }

        private void OpenAbandonIfAsked()
        {
            if (!_isAbandonAsked || _presenter.IsTurnPlaying)
                return;

            _isAbandonAsked = false;
            if (_stateManager.State?.Raid == null || _viewModelFactory == null)
                return;

            CloseMenu();
            RoguelikeConfirmViewModel model = _viewModelFactory.Create<RoguelikeConfirmViewModel>();
            model.Init(
                _localization.Get(RoguelikeTextKeys.RAID_ABANDON_TITLE),
                _localization.Get(RoguelikeTextKeys.RAID_ABANDON_TEXT),
                _localization.Get(RoguelikeTextKeys.RAID_ABANDON_CONFIRM),
                _localization.Get(RoguelikeTextKeys.RAID_ABANDON_CANCEL));
            model.Confirmed += AbandonRaid;
            OpenWindow<RoguelikeConfirmView, RoguelikeConfirmViewModel>(RoguelikeConfirmView.Path, model);
        }

        private void AbandonRaid()
        {
            _isAbandonDone = _travel.TryAbandon();
        }

        /// <summary>A chest or a new level may wait for the player. The choice for a level also waits after a restart of the game.</summary>
        public void OpenWaitingWindow()
        {
            ExitIfAsked();
            OpenAbandonIfAsked();
            if (!CanOpenWindow())
                return;

            if (_presenter.ChestItems != null)
            {
                RoguelikeChestViewModel chest = _viewModelFactory.Create<RoguelikeChestViewModel>();
                chest.Init(_presenter.ChestItems);
                OpenWindow<RoguelikeChestView, RoguelikeChestViewModel>(RoguelikeChestView.Path, chest);
            }
            else if (ShouldShowQuestBriefing())
            {
                _stateManager.ShowQuestBriefing();
                ShowQuestBriefing();
            }
            else if (_canChooseReward)
            {
                RoguelikeRewardViewModel reward = _viewModelFactory.Create<RoguelikeRewardViewModel>();
                reward.Init();
                OpenWindow<RoguelikeRewardView, RoguelikeRewardViewModel>(RoguelikeRewardView.Path, reward);
            }
            else if (_delayedInfo != null)
            {
                Action show = _delayedInfo;
                _delayedInfo = null;
                show();
            }
        }

        private bool CanOpenWindow()
        {
            return !_presenter.IsTurnPlaying && !IsRaidOver && !IsCovered;
        }

        private void OpenWindow<TView, TModel>(string path, TModel model)
            where TView : ViewBase<TModel>
            where TModel : RoguelikeRaidWindowModel
        {
            _isWindowOpen = true;
            _presenter.Pause();
            model.Closed += OnWindowClosed;
            _windowsManager.OpenView<TView, TModel>(path, model);
        }

        private void OnWindowClosed()
        {
            _isWindowOpen = false;
            if (_isAbandonDone)
            {
                _isAbandonDone = false;
                ReturnToMenu();
                return;
            }

            // The backpack may be closed during a turn: the message about its first events must stay.
            if (_presenter.IsTurnPlaying)
                SendOnChange();
            else
                UpdateFromState();
        }

        public void DragLook(Vector2 screenPixels)
        {
            _presenter.DragLook(screenPixels);
        }

        public void ReleaseLook()
        {
            _presenter.ReleaseLook();
        }

        /// <summary>A tap on the 3D window.</summary>
        public void Interact(Vector2 screenPoint)
        {
            if (!IsCovered)
                _presenter.Interact(screenPoint);
        }

        /// <summary>Goes down, or home from the last level.</summary>
        public void Descend()
        {
            if (_presenter.IsTurnPlaying || IsCovered)
                return;

            if (_travel.CanLeave())
            {
                Leave();
            }
            else if (_travel.TryDescend())
            {
                Message = string.Empty;
                // The hero is already on the new level in the profile, but the screen has the old one or a half-built new one.
                if (!_presenter.TryShow())
                    ReturnToMenu();
            }
            else if (_travel.IsAtDescent())
            {
                Message = _localization.Get(RoguelikeTextKeys.RAID_WAY_BLOCKED);
                SendOnChange();
            }
        }

        // The raid ends at once, so a chance tap must not do it.
        private void Leave()
        {
            if (!_isLeaveAsked)
            {
                _isLeaveAsked = true;
                DescentTitle = _localization.Get(RoguelikeTextKeys.RAID_LEAVE_SURE);
                SendOnChange();
                return;
            }

            bool isLastLevel = _travel.IsLastLevel() && _travel.IsAtDescent();
            if (_travel.TryLeave())
            {
                string title = _localization.Get(isLastLevel ? RoguelikeTextKeys.END_LAST_LEVEL : RoguelikeTextKeys.END_HOME);
                ShowEnd($"{title}\n<size=60%>{_localization.Get(RoguelikeTextKeys.END_ITEMS_KEPT)}\n{DescribeRaid()}</size>");
            }
        }

        public void ReturnToMenu()
        {
            _mainMenuLauncher.Launch(this);
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
            _presenter.Changed -= UpdateFromState;
            _presenter.TurnEventStarted -= ShowEvent;
            Map.Dispose();
        }

        private void UpdateFromState()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            // A new turn has begun, its events will write again.
            if (_presenter.IsTurnPlaying)
                Message = string.Empty;

            // A dead hero has no raid, the last numbers stay on the screen.
            if (raid?.Hero != null)
            {
                TurnCount = raid.TurnCount;
                _character = _stateManager.State.FindCharacter(raid.CharacterId);
                RoguelikeCharacterStats stats = _calculator.Calculate(_character);
                MaxHealth = stats?.MaxHealth ?? 0;
                Depth = raid.Depth;
                IsRaidOver = false;
            }

            // The state already has the end of the turn. The events lead to it one by one.
            if (!_presenter.IsTurnPlaying)
            {
                Health = raid?.Hero?.Health ?? Health;
                // The one who has killed the hero stays marked.
                if (raid?.Hero != null)
                    Target = _heroLogic.TryGetTarget(out RoguelikeTarget target, _presenter.ChosenEnemyId) ? target : (RoguelikeTarget?)null;

                _isLeaveAsked = false;
                _canChooseReward = _heroLogic.CanChooseReward();
                DescentTitle = _travel.CanLeave() ? _localization.Get(RoguelikeTextKeys.RAID_LEAVE)
                    : _travel.IsAtDescent() ? _localization.Get(RoguelikeTextKeys.RAID_DESCEND)
                    : null;
                Skills = _heroLogic.GetSkills(GetTargetId())
                    .Select(skill => new RoguelikeActionInfo(
                        skill.Id, _definitions.Skills[skill.Id].Sprite, null, skill.TurnsLeft, skill.CanUse))
                    .ToList();
                Items = _heroLogic.GetActivations(GetTargetId())
                    .Select(item => new RoguelikeActionInfo(item.ItemUid, _describer.Find(item.ItemId).Sprite, item.Count, item.TurnsLeft, item.CanUse))
                    .ToList();
                UpdateProgress(raid);
                if (raid?.Hero != null)
                {
                    Signs = _signDescriber.GetStatusSigns(raid.Hero);
                    ShowSurroundings(raid);
                }
            }

            SendOnChange();
        }

        private void UpdateProgress(RoguelikeRaidState raid)
        {
            RoguelikeCharacterState character = _stateManager.State?.FindCharacter(raid?.CharacterId);
            if (character == null)
                return;

            Experience = character.Experience;
            NextExperience = _heroLogic.GetNextExperience();
            Progress = NextExperience.HasValue
                ? _localization.Get(RoguelikeTextKeys.RAID_PROGRESS, character.Level, Experience, NextExperience)
                : _localization.Get(RoguelikeTextKeys.RAID_PROGRESS_LAST, character.Level);
        }

        private void ShowSurroundings(RoguelikeRaidState raid)
        {
            List<RoguelikeEnemyState> enemies = _heroLogic.FindVisibleEnemies();
            Map.Paint(raid, _maps.Get(raid.Level), enemies, _travel.IsLastLevel());
            Markers = RoguelikeSideMarkers.Find(raid.Hero, enemies);
        }

        private string DescribeRaid()
        {
            RoguelikeRaidReport report = _stateManager.State.Reports.Last();
            return _localization.Get(
                RoguelikeTextKeys.END_SUMMARY, report.Depth, report.TurnCount, report.Statistics.KillCount, report.Gold);
        }

        private void ShowEnd(string title)
        {
            IsRaidOver = true;
            IsMenuOpen = false;
            _isExitAsked = false;
            _isAbandonAsked = false;
            EndTitle = title;
            DescentTitle = null;
            Markers = default;
            SendOnChange();
        }

        private void ChangeTargetHealth(RoguelikeTurnEvent turnEvent)
        {
            if (Target?.Id != turnEvent.EnemyId)
                return;

            RoguelikeTarget old = Target.Value;
            Target = new RoguelikeTarget(old.Id, turnEvent.HealthLeft, old.MaxHealth, old.HitPercent, old.IsHitUnsure, old.CanAttack);
        }

        private void ShowEvent(RoguelikeTurnEvent turnEvent)
        {
            switch (turnEvent.Kind)
            {
                case RoguelikeTurnEventKind.HeroMissed:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_HERO_MISSED));
                    break;
                case RoguelikeTurnEventKind.EnemyDamaged:
                    AddMessage(turnEvent.StatusId != null
                        ? _localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_STATUS_DAMAGE, GetStatusName(turnEvent.StatusId), turnEvent.Damage)
                        : _localization.Get(turnEvent.IsCritical ? RoguelikeTextKeys.MESSAGE_HERO_CRITICAL : RoguelikeTextKeys.MESSAGE_HERO_HIT, turnEvent.Damage));
                    ChangeTargetHealth(turnEvent);
                    break;
                case RoguelikeTurnEventKind.EnemyDied:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_DIED, turnEvent.Damage));
                    if (Target?.Id == turnEvent.EnemyId)
                        Target = null;

                    break;
                case RoguelikeTurnEventKind.EnemyWokeUp:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_WOKE_UP));
                    break;
                case RoguelikeTurnEventKind.EnemyMissed:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_MISSED));
                    break;
                case RoguelikeTurnEventKind.HeroDamaged:
                    AddMessage(turnEvent.StatusId != null
                        ? _localization.Get(RoguelikeTextKeys.MESSAGE_HERO_STATUS_DAMAGE, GetStatusName(turnEvent.StatusId), turnEvent.Damage)
                        : _localization.Get(turnEvent.IsCritical ? RoguelikeTextKeys.MESSAGE_ENEMY_STRONG_HIT : RoguelikeTextKeys.MESSAGE_ENEMY_HIT, turnEvent.Damage));
                    Health = turnEvent.HealthLeft;
                    HitCount++;
                    break;
                case RoguelikeTurnEventKind.HeroDied:
                    // The raid with the counter is already gone.
                    TurnCount++;
                    Death = RoguelikeDeathDescriber.Create(_character, _stateManager.State.Reports.Last(), _definitions, _describer, _localization);
                    ShowEnd(string.Empty);
                    break;
                case RoguelikeTurnEventKind.HeroReturned:
                    // The raid is already gone, the report still has the numbers.
                    TurnCount++;
                    ShowEnd($"{_localization.Get(RoguelikeTextKeys.END_HOME)}\n<size=60%>{_localization.Get(RoguelikeTextKeys.END_ITEMS_KEPT)}\n{DescribeRaid()}</size>");
                    break;
                case RoguelikeTurnEventKind.EnemyNoticed:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_NOTICED));
                    break;
                case RoguelikeTurnEventKind.StrikePrepared:
                    // The state is already after the turn, so it tells about the next action.
                    AddMessage(_localization.Get(_heroLogic.CanLeaveCell()
                        ? RoguelikeTextKeys.MESSAGE_STRIKE_PREPARED
                        : RoguelikeTextKeys.MESSAGE_STRIKE_PREPARED_HELD));
                    break;
                case RoguelikeTurnEventKind.StrikeMissed:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_STRIKE_MISSED));
                    break;
                case RoguelikeTurnEventKind.StrikeCancelled:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_STRIKE_CANCELLED));
                    break;
                case RoguelikeTurnEventKind.StatusApplied:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_STATUS_APPLIED, GetStatusName(turnEvent.StatusId)));
                    break;
                case RoguelikeTurnEventKind.StatusBlocked:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_STATUS_BLOCKED, GetStatusName(turnEvent.StatusId)));
                    break;
                case RoguelikeTurnEventKind.HeroSkipped:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_HERO_SKIPPED));
                    break;
                case RoguelikeTurnEventKind.EnemyHealed:
                    if (_heroLogic.FindVisibleEnemies().Exists(enemy => enemy.Id == turnEvent.EnemyId))
                        AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ENEMY_HEALED, turnEvent.Damage));

                    ChangeTargetHealth(turnEvent);
                    break;
                case RoguelikeTurnEventKind.HeroGuarded:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_HERO_GUARDED, turnEvent.Damage));
                    // Till the end of the turn, then the state is shown again.
                    Signs = Signs.Append(_signDescriber.GetGuardSign(turnEvent.Damage)).ToList();
                    break;
                case RoguelikeTurnEventKind.HeroStatusApplied:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_HERO_STATUS, GetStatusName(turnEvent.StatusId)));
                    break;
                case RoguelikeTurnEventKind.HeroHealed:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_HERO_HEALED, turnEvent.Damage));
                    Health = turnEvent.HealthLeft;
                    break;
                case RoguelikeTurnEventKind.CooldownsCut:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_COOLDOWNS_CUT));
                    break;
                case RoguelikeTurnEventKind.ItemTaken:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ITEM_TAKEN, _describer.GetFoundName(turnEvent.ItemId, turnEvent.Count, turnEvent.HasUnknown)));
                    break;
                case RoguelikeTurnEventKind.ItemLeft:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ITEM_LEFT, _describer.GetFoundName(turnEvent.ItemId, turnEvent.Count, turnEvent.HasUnknown)));
                    break;
                case RoguelikeTurnEventKind.PropertyLearned:
                    AddMessage(_localization.Get(
                        RoguelikeTextKeys.MESSAGE_PROPERTY_LEARNED, _describer.GetName(turnEvent.ItemId), _describer.GetPropertyName(turnEvent.PropertyId)));
                    break;
                case RoguelikeTurnEventKind.CurseFound:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_CURSE_FOUND, _describer.GetName(turnEvent.ItemId)));
                    break;
                case RoguelikeTurnEventKind.ItemIdentified:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_ITEM_IDENTIFIED, _describer.GetName(turnEvent.ItemId)));
                    break;
                case RoguelikeTurnEventKind.CurseRemoved:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_CURSE_REMOVED, _describer.GetName(turnEvent.ItemId)));
                    break;
                case RoguelikeTurnEventKind.ExperienceGained:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_EXPERIENCE, turnEvent.Damage));
                    break;
                case RoguelikeTurnEventKind.LevelUp:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_LEVEL_UP, turnEvent.Damage));
                    Health = turnEvent.HealthLeft;
                    break;
                case RoguelikeTurnEventKind.WallOpened:
                    AddMessage(_localization.Get(RoguelikeTextKeys.MESSAGE_WALL_OPENED));
                    break;
            }

            SendOnChange();
        }

        private string GetStatusName(string statusId)
        {
            return _definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef status) ? _localization.Get(status.Name) : statusId;
        }

        private void AddMessage(string text)
        {
            Message = Message.Length == 0 ? text : Message + " " + text;
        }

        private bool ShouldShowQuestBriefing()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            return _viewModelFactory != null
                && raid != null
                && raid.Depth == 1
                && !string.IsNullOrEmpty(raid.QuestId)
                && !raid.IsQuestBriefingShown;
        }

        private void ShowQuestBriefing()
        {
            if (_viewModelFactory == null || !CanOpenWindow() || !HasQuest)
                return;

            RoguelikeQuestBriefingViewModel model = _viewModelFactory.Create<RoguelikeQuestBriefingViewModel>();
            model.Init();
            OpenWindow<RoguelikeQuestBriefingView, RoguelikeQuestBriefingViewModel>(RoguelikeQuestBriefingView.Path, model);
        }
    }
}
