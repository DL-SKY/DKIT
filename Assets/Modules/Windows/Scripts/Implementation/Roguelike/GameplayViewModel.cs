using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Initialization;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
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
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;

        private bool _isWindowOpen;

        // The worn item whose button was used last.
        private string _usedItemUid;

        // A long press during a turn.
        private Action _delayedInfo;
        private bool _isLeaveAsked;

        // The last turn takes a dead hero out of the profile, but the screen still shows the name and the items.
        private RoguelikeCharacterState _character;

        public int TurnCount { get; private set; }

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

        /// <summary>Gold found in this raid.</summary>
        public int Gold { get; private set; }

        /// <summary>What has happened in the last turn.</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>The raid is over: only the way to the menu is left.</summary>
        public bool IsRaidOver { get; private set; }

        /// <summary>Null while the hero is alive.</summary>
        public RoguelikeDeathInfo Death { get; private set; }

        /// <summary>How the raid has ended for a living hero.</summary>
        public string EndTitle { get; private set; } = string.Empty;

        /// <summary>Number of the level, starts from 1.</summary>
        public int Depth { get; private set; }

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
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            _presenter.Changed += UpdateFromState;
            _presenter.TurnEventStarted += ShowEvent;
            Health = _stateManager.State?.Raid?.Hero?.Health ?? 0;
            UpdateFromState();
        }

        public void Send(RoguelikeHeroCommand command)
        {
            _usedItemUid = null;
            _presenter.SendCommand(new RoguelikeHeroAction(command, GetTargetId()));
        }

        public void UseSkill(string id)
        {
            _usedItemUid = null;
            _presenter.SendCommand(new RoguelikeHeroAction(RoguelikeHeroCommand.UseSkill, GetTargetId(), id));
        }

        /// <summary>The button of a worn item.</summary>
        public void UseItem(string uid)
        {
            if (!_heroLogic.TryCreateActivation(uid, GetTargetId(), out RoguelikeHeroAction action))
                return;

            // A second tap during the turn must not guard once more.
            if (action.Command != RoguelikeHeroCommand.Attack && _presenter.IsTurnPlaying && _usedItemUid == uid)
                return;

            _usedItemUid = uid;
            _presenter.SendCommand(action);
        }

        public void ShowSkillInfo(string id)
        {
            if (IsInfoDelayed(() => ShowSkillInfo(id)))
                return;

            RoguelikeSkillStats skill = _heroLogic.FindSkill(id);
            if (skill == null)
                return;

            RoguelikeSkillInfo info = _heroLogic.GetSkills(GetTargetId()).Find(item => item.Id == id);
            string reason = info.Reason == RoguelikeBlockReason.Cooldown
                ? $"Ходов до готовности: {info.TurnsLeft}."
                : RoguelikeItemDescriber.GetReason(info.Reason);
            ShowInfo(info.Name, $"{_describer.DescribeSkill(skill)}\n\n{reason}", skill.Definition.Sprite);
        }

        public void ShowItemInfo(string uid)
        {
            if (IsInfoDelayed(() => ShowItemInfo(uid)))
                return;

            RoguelikeActivationInfo info = _heroLogic.GetActivations(GetTargetId()).Find(item => item.ItemUid == uid);
            if (info.ItemUid != null)
                ShowInfo(
                    _describer.GetName(info.ItemId),
                    $"{_describer.Describe(info.ItemId)}\n\n{RoguelikeItemDescriber.GetReason(info.Reason)}",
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

        /// <summary>A long press on the 3D window.</summary>
        public void ShowEnemyInfo(Vector2 screenPoint)
        {
            RoguelikeEnemyState enemy = _presenter.FindEnemyAt(screenPoint);
            if (enemy != null)
                ShowEnemyInfo(enemy.Id);
        }

        private void ShowEnemyInfo(int enemyId)
        {
            if (IsInfoDelayed(() => ShowEnemyInfo(enemyId)))
                return;

            // It may have died or gone during the turn.
            RoguelikeEnemyState enemy = _heroLogic.FindVisibleEnemies().Find(item => item.Id == enemyId);
            if (enemy == null)
                return;

            int? percent = _heroLogic.TryGetTarget(out RoguelikeTarget target, enemyId) && target.Id == enemyId ? target.HitPercent : (int?)null;
            RoguelikeEnemyDef definition = _definitions.Enemies[enemy.EnemyId];
            ShowInfo(definition.Name, _enemyDescriber.Describe(enemy, percent), definition.Sprite, _signDescriber.GetEnemySigns(enemy));
        }

        /// <summary>It is free: the hero only waits while the player reads.</summary>
        public void ShowInfo(string title, string text, string sprite = null, IReadOnlyList<RoguelikeSign> signs = null)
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

        /// <summary>A chest or a new level may wait for the player. The choice for a level also waits after a restart of the game.</summary>
        public void OpenWaitingWindow()
        {
            if (!CanOpenWindow())
                return;

            if (_presenter.ChestItems != null)
            {
                RoguelikeChestViewModel chest = _viewModelFactory.Create<RoguelikeChestViewModel>();
                chest.Init(_presenter.ChestItems);
                OpenWindow<RoguelikeChestView, RoguelikeChestViewModel>(RoguelikeChestView.Path, chest);
            }
            else if (_heroLogic.CanChooseReward())
            {
                OpenWindow<RoguelikeRewardView, RoguelikeRewardViewModel>(
                    RoguelikeRewardView.Path, _viewModelFactory.Create<RoguelikeRewardViewModel>());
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
            return !_presenter.IsTurnPlaying && !IsRaidOver && !_isWindowOpen && !_mainMenuLauncher.IsLaunching;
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
            _presenter.Interact(screenPoint);
        }

        /// <summary>Goes down, or home from the last level.</summary>
        public void Descend()
        {
            if (_presenter.IsTurnPlaying)
                return;

            if (_travel.CanLeave())
            {
                Leave();
            }
            else if (_travel.TryDescend())
            {
                Message = string.Empty;
                _presenter.TryShow();
            }
            else if (_travel.IsAtDescent())
            {
                Message = "Проход завален.";
                SendOnChange();
            }
        }

        // The raid ends at once, so a chance tap must not do it.
        private void Leave()
        {
            if (!_isLeaveAsked)
            {
                _isLeaveAsked = true;
                DescentTitle = "Точно домой?";
                SendOnChange();
                return;
            }

            bool isLastLevel = _travel.IsLastLevel() && _travel.IsAtDescent();
            if (_travel.TryLeave())
                ShowEnd($"{(isLastLevel ? "Подземелье пройдено" : "Наёмник вернулся домой")}\n<size=60%>Вещи остались у него\n{DescribeRaid()}</size>");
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
                DescentTitle = _travel.CanLeave() ? "Выйти домой" : _travel.IsAtDescent() ? "Спуститься" : null;
                Skills = _heroLogic.GetSkills(GetTargetId())
                    .Select(skill => new RoguelikeActionInfo(
                        skill.Id, _definitions.Skills[skill.Id].Sprite, null, skill.TurnsLeft, skill.CanUse))
                    .ToList();
                Items = _heroLogic.GetActivations(GetTargetId())
                    .Select(item => new RoguelikeActionInfo(item.ItemUid, _describer.Find(item.ItemId).Sprite, item.Count, 0, item.CanUse))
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
            Gold = raid.Gold;
            Progress = $"Герой {character.Level} ур., опыт {Experience}{(NextExperience.HasValue ? "/" + NextExperience : string.Empty)}";
        }

        private void ShowSurroundings(RoguelikeRaidState raid)
        {
            List<RoguelikeEnemyState> enemies = _heroLogic.FindVisibleEnemies();
            Map.Paint(raid, _maps.Get(raid.Level), enemies);
            Markers = RoguelikeSideMarkers.Find(raid.Hero, enemies);
        }

        private string DescribeRaid()
        {
            RoguelikeRaidReport report = _stateManager.State.Reports.Last();
            return $"Уровень {report.Depth}, ходов {report.TurnCount}, убито врагов {report.Statistics.KillCount}, золото +{report.Gold}";
        }

        private void ShowEnd(string title)
        {
            IsRaidOver = true;
            EndTitle = title;
            DescentTitle = null;
            Markers = default;
            SendOnChange();
        }

        private void ShowEvent(RoguelikeTurnEvent turnEvent)
        {
            switch (turnEvent.Kind)
            {
                case RoguelikeTurnEventKind.HeroMissed:
                    AddMessage("Ты промахнулся.");
                    break;
                case RoguelikeTurnEventKind.EnemyDamaged:
                    AddMessage(turnEvent.StatusId != null
                        ? $"Враг {GetStatusName(turnEvent.StatusId)}: {turnEvent.Damage}."
                        : turnEvent.IsCritical ? $"Критический удар: {turnEvent.Damage}." : $"Ты ударил: {turnEvent.Damage}.");
                    if (Target?.Id == turnEvent.EnemyId)
                    {
                        RoguelikeTarget old = Target.Value;
                        Target = new RoguelikeTarget(old.Id, turnEvent.HealthLeft, old.MaxHealth, old.HitPercent, old.CanAttack);
                    }

                    break;
                case RoguelikeTurnEventKind.EnemyDied:
                    AddMessage($"Враг убит, опыт +{turnEvent.Damage}.");
                    if (Target?.Id == turnEvent.EnemyId)
                        Target = null;

                    break;
                case RoguelikeTurnEventKind.EnemyWokeUp:
                    AddMessage("Враг проснулся!");
                    break;
                case RoguelikeTurnEventKind.EnemyMissed:
                    AddMessage("Враг промахнулся.");
                    break;
                case RoguelikeTurnEventKind.HeroDamaged:
                    AddMessage(turnEvent.StatusId != null
                        ? $"Урон ({GetStatusName(turnEvent.StatusId)}): {turnEvent.Damage}."
                        : turnEvent.IsCritical ? $"Сильный удар: {turnEvent.Damage}!" : $"Враг ударил: {turnEvent.Damage}.");
                    Health = turnEvent.HealthLeft;
                    HitCount++;
                    break;
                case RoguelikeTurnEventKind.HeroDied:
                    // The raid with the counter is already gone.
                    TurnCount++;
                    Death = RoguelikeDeathDescriber.Create(_character, _stateManager.State.Reports.Last(), _definitions, _describer);
                    ShowEnd(string.Empty);
                    break;
                case RoguelikeTurnEventKind.EnemyNoticed:
                    AddMessage("Враг заметил тебя!");
                    break;
                case RoguelikeTurnEventKind.StrikePrepared:
                    AddMessage("Враг замахивается: уйди с клетки!");
                    break;
                case RoguelikeTurnEventKind.StrikeMissed:
                    AddMessage("Сильный удар прошёл мимо.");
                    break;
                case RoguelikeTurnEventKind.StrikeCancelled:
                    AddMessage("Удар сорван.");
                    break;
                case RoguelikeTurnEventKind.StatusApplied:
                    AddMessage($"Враг {GetStatusName(turnEvent.StatusId)}.");
                    break;
                case RoguelikeTurnEventKind.StatusBlocked:
                    AddMessage("Враг неуязвим.");
                    break;
                case RoguelikeTurnEventKind.HeroGuarded:
                    AddMessage($"Закрылся щитом: защита +{turnEvent.Damage}.");
                    // Till the end of the turn, then the state is shown again.
                    Signs = Signs.Append(RoguelikeSignDescriber.GetGuardSign(turnEvent.Damage)).ToList();
                    break;
                case RoguelikeTurnEventKind.HeroHealed:
                    AddMessage($"Здоровье +{turnEvent.Damage}.");
                    Health = turnEvent.HealthLeft;
                    break;
                case RoguelikeTurnEventKind.CooldownsCut:
                    AddMessage("Умения перезарядились быстрее.");
                    break;
                case RoguelikeTurnEventKind.ItemTaken:
                    AddMessage($"Подобрано: {_describer.GetName(turnEvent.ItemId, turnEvent.Count)}.");
                    break;
                case RoguelikeTurnEventKind.ItemLeft:
                    AddMessage($"Нет места: {_describer.GetName(turnEvent.ItemId, turnEvent.Count)}.");
                    break;
                case RoguelikeTurnEventKind.LevelUp:
                    AddMessage($"Новый уровень: {turnEvent.Damage}!");
                    Health = turnEvent.HealthLeft;
                    break;
                case RoguelikeTurnEventKind.WallOpened:
                    AddMessage("Тайник открыт.");
                    break;
            }

            SendOnChange();
        }

        private string GetStatusName(string statusId)
        {
            return _definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef status) ? status.Name : statusId;
        }

        private void AddMessage(string text)
        {
            Message = Message.Length == 0 ? text : Message + " " + text;
        }
    }
}
