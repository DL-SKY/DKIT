using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Items of the hero in a raid. Drinking takes a turn, and the window closes to show it.
    /// Wearing takes one too, but the window stays open: only the death of the hero closes it.
    /// </summary>
    public sealed class RoguelikeBackpackViewModel : RoguelikeRaidWindowModel
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeLevelPresenter _presenter;
        private readonly RoguelikeHeroLogic _heroLogic;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeOriginDescriber _originDescriber;
        private readonly RoguelikeLocalization _localization;

        private RoguelikeHeroCommand _command;

        // What a scroll or holy water has just changed. Shown until the player selects something.
        private string _resultUid;

        // False under another window and after the player has closed this one.
        private bool _canOpenInfo = true;

        public IReadOnlyList<RoguelikeItemInfo> Worn { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; }
        public int Size { get; private set; }
        public string Title { get; private set; }
        public RoguelikeHeroTitle Hero { get; private set; }
        public string HeroText { get; private set; }
        public string SelectedUid { get; private set; }
        public string SelectedTitle { get; private set; }
        public string SelectedText { get; private set; }

        /// <summary>Null when nothing can be done with the item at all.</summary>
        public string ActionTitle { get; private set; }

        public bool CanAct { get; private set; }

        /// <summary>The selected thing is a potion.</summary>
        public bool IsPotion { get; private set; }

        public bool CanDrink { get; private set; }
        public bool CanThrow { get; private set; }

        /// <summary>The selected thing is applied to another one: a scroll or holy water.</summary>
        public bool NeedsTarget { get; private set; }

        /// <summary>There is something to apply it to.</summary>
        public bool CanApply { get; private set; }

        /// <summary>The selected thing is a scroll of return.</summary>
        public bool IsReturn { get; private set; }

        /// <summary>The scroll of return may be read now.</summary>
        public bool CanReturn { get; private set; }

        public RoguelikeBackpackViewModel(
            WindowsManager windowsManager,
            ViewModelFactory viewModelFactory,
            RoguelikeStateManager stateManager,
            RoguelikeLevelPresenter presenter,
            RoguelikeHeroLogic heroLogic,
            RoguelikeStatusLogic statusLogic,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeOriginDescriber originDescriber,
            RoguelikeLocalization localization) : base(windowsManager)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            _stateManager = stateManager;
            _presenter = presenter;
            _heroLogic = heroLogic;
            _statusLogic = statusLogic;
            _calculator = calculator;
            _definitions = definitions;
            _describer = describer;
            _originDescriber = originDescriber;
            _localization = localization;
            Closed += OnClosed;
            Update();
            // Last: nobody disposes a model whose constructor has failed.
            _presenter.Changed += OnRaidChanged;
        }

        public void Select(string uid)
        {
            SelectedUid = uid;
            _resultUid = null;
            Update();
            SendOnChange();
        }

        /// <summary>The cross. It does nothing under another window: two fingers may tap two buttons at once.</summary>
        public void Leave()
        {
            if (_canOpenInfo)
                Close();
        }

        public void ShowRaceInfo()
        {
            ShowOrigin(_originDescriber.DescribeRace(FindHero().RaceId));
        }

        public void ShowClassInfo()
        {
            ShowOrigin(_originDescriber.DescribeClass(FindHero().ClassId));
        }

        public void Act()
        {
            if (!CanAct || !_canOpenInfo)
                return;

            _presenter.SendCommand(new RoguelikeHeroAction(_command, itemUid: SelectedUid));
        }

        public void Drink()
        {
            if (!CanDrink || !_canOpenInfo)
                return;

            RoguelikeHeroAction action = new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: SelectedUid);
            Close();
            _presenter.SendCommand(action);
        }

        /// <summary>Asks before the scroll is spent: the raid ends if the hero lives through the turn.</summary>
        public void OpenReturnConfirm()
        {
            if (!CanReturn || !_canOpenInfo || _viewModelFactory == null)
                return;

            _canOpenInfo = false;
            string sourceUid = SelectedUid;
            RoguelikeConfirmViewModel model = _viewModelFactory.Create<RoguelikeConfirmViewModel>();
            model.Init(
                _localization.Get(RoguelikeTextKeys.RAID_RETURN_TITLE),
                _localization.Get(RoguelikeTextKeys.RAID_RETURN_TEXT),
                _localization.Get(RoguelikeTextKeys.RAID_RETURN_CONFIRM),
                _localization.Get(RoguelikeTextKeys.RAID_RETURN_CANCEL));
            model.Confirmed += () => ReadReturn(sourceUid);
            model.Closed += () => _canOpenInfo = true;
            _windowsManager.OpenView<RoguelikeConfirmView, RoguelikeConfirmViewModel>(RoguelikeConfirmView.Path, model);
        }

        private void ReadReturn(string sourceUid)
        {
            Close();
            _presenter.SendCommand(new RoguelikeHeroAction(RoguelikeHeroCommand.Return, itemUid: sourceUid));
        }

        /// <summary>The player chooses the target in another window.</summary>
        public void OpenTargets()
        {
            // Two fingers may tap two buttons at once.
            if (!CanApply || !_canOpenInfo)
                return;

            _canOpenInfo = false;
            string sourceUid = SelectedUid;
            RoguelikeItemState source = FindHero().FindItem(sourceUid);
            RoguelikeItemTargetViewModel model = _viewModelFactory.Create<RoguelikeItemTargetViewModel>();
            model.Init(source, FindTargets(source), targetUid => Apply(sourceUid, targetUid));
            model.Closed += () => _canOpenInfo = true;
            _windowsManager.OpenView<RoguelikeItemTargetView, RoguelikeItemTargetViewModel>(RoguelikeItemTargetView.Path, model);
        }

        /// <summary>
        /// The window stays open and shows the changed thing. It is not selected:
        /// a quick second tap must not hit a button that has come to the same place.
        /// </summary>
        public void Apply(string sourceUid, string targetUid)
        {
            RoguelikeItemState source = FindHero()?.FindItem(sourceUid);
            if (source == null)
                return;

            SelectedUid = null;
            _resultUid = targetUid;
            RoguelikeHeroCommand command = GetCommand(_describer.Find(source.ItemId).Activation.Kind);
            _presenter.SendCommand(new RoguelikeHeroAction(command, itemUid: targetUid, sourceUid: sourceUid));
            // Enemies may have killed the hero in answer, then the window is closed already.
            if (_stateManager.State.Raid == null)
                return;

            Update();
            SendOnChange();
        }

        public void Throw()
        {
            if (!CanThrow || !_canOpenInfo)
                return;

            bool isThrown = _presenter.TryThrow(SelectedUid);
            Update();
            if (!isThrown)
                SelectedText = _localization.Get(RoguelikeTextKeys.BACKPACK_FLOOR_FULL);

            SendOnChange();
        }

        public override void Dispose()
        {
            _presenter.Changed -= OnRaidChanged;
            base.Dispose();
        }

        private void OnClosed()
        {
            _canOpenInfo = false;
            _presenter.Changed -= OnRaidChanged;
        }

        private void OnRaidChanged()
        {
            // Enemies have killed the hero in answer. It is known before it is shown.
            if (_stateManager.State.Raid == null)
            {
                Close();
                return;
            }

            Update();
            SendOnChange();
        }

        private void ShowOrigin(RoguelikeOriginInfo info)
        {
            // Two fingers may tap two buttons at once.
            if (info == null || !_canOpenInfo)
                return;

            _canOpenInfo = false;
            RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
            model.Init(info.Name, info.Text, null, info.Signs);
            model.Closed += () => _canOpenInfo = true;
            _windowsManager.OpenView<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
        }

        private static RoguelikeHeroCommand GetCommand(RoguelikeActivationKind kind)
        {
            switch (kind)
            {
                case RoguelikeActivationKind.Identify:
                    return RoguelikeHeroCommand.Identify;
                case RoguelikeActivationKind.RemoveCurse:
                    return RoguelikeHeroCommand.RemoveCurse;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        private RoguelikeCharacterState FindHero()
        {
            return _stateManager.State.FindCharacter(_stateManager.State.Raid?.CharacterId);
        }

        private List<RoguelikeItemTarget> FindTargets(RoguelikeItemState source)
        {
            return RoguelikeItemUse.FindTargets(_describer.Find(source.ItemId).Activation.Kind, FindHero(), _definitions).ToList();
        }

        private void Update()
        {
            RoguelikeRaidState raid = _stateManager.State.Raid;
            RoguelikeCharacterState character = FindHero();
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            List<RoguelikeItemInfo> worn = new List<RoguelikeItemInfo>();
            foreach (RoguelikeSlotDef slot in _definitions.Races[character.RaceId].Slots)
                worn.Add(CreateInfo(character.FindEquipped(slot.Id), _describer.GetSlotName(slot)));

            Worn = worn;
            // Also what is in a slot the race has lost: it must not disappear.
            Items = character.Items.Where(item => !worn.Exists(info => info.Uid == item.Uid)).Select(item => CreateInfo(item, null)).ToList();
            Size = stats.BackpackSize;
            Title = _localization.Get(RoguelikeTextKeys.BACKPACK_TITLE, stats.BackpackUsed, stats.BackpackSize);
            Hero = new RoguelikeHeroTitle(character, _describer, _originDescriber);
            // Health and the backpack are always real, or the player could not play. The rest is only what is known.
            RoguelikeCharacterStats known = _calculator.CalculateKnown(character);
            int armorClass = known.ArmorClass + _statusLogic.GetArmorClass(raid.Hero);
            HeroText = _localization.Get(RoguelikeTextKeys.BACKPACK_HERO, raid.Hero.Health, stats.MaxHealth,
                    RoguelikeItemDescriber.GetNumber(armorClass, known.HasUnknown), raid.Gold)
                + "\n" + _describer.DescribeStats(known.Stats, known.HasUnknown);
            if (stats.Perks.Count > 0)
                HeroText += "\n" + string.Join(", ", stats.Perks.Select(perk => _localization.Get(perk.Name)));

            UpdateSelected(character);
        }

        private void UpdateSelected(RoguelikeCharacterState character)
        {
            RoguelikeItemState item = SelectedUid == null ? null : character.FindItem(SelectedUid);
            CanAct = false;
            CanThrow = false;
            IsPotion = false;
            CanDrink = false;
            NeedsTarget = false;
            CanApply = false;
            IsReturn = false;
            CanReturn = false;
            ActionTitle = null;
            if (item == null)
            {
                SelectedUid = null;
                RoguelikeItemState result = _resultUid == null ? null : character.FindItem(_resultUid);
                SelectedTitle = result == null ? string.Empty : _describer.GetName(result.ItemId, result.Count);
                SelectedText = result == null ? _localization.Get(RoguelikeTextKeys.BACKPACK_HINT) : _describer.Describe(result);
                return;
            }

            SelectedTitle = _describer.GetName(item.ItemId, item.Count);
            SelectedText = _describer.Describe(item);
            bool isWorn = character.IsEquipped(item.Uid);
            CanThrow = !isWorn;
            RoguelikeItemDef definition = _describer.Find(item.ItemId);
            IsPotion = definition?.Potion != null;
            CanDrink = _heroLogic.CanDrink(item.Uid);
            IsReturn = definition?.Activation?.Kind == RoguelikeActivationKind.Return;
            CanReturn = IsReturn && _heroLogic.CanReturn(item.Uid);
            NeedsTarget = RoguelikeItemUse.NeedsTarget(definition);
            if (NeedsTarget)
            {
                bool hasTargets = FindTargets(item).Count > 0;
                CanApply = hasTargets && _heroLogic.IsFor(item.ItemId);
                if (!CanApply)
                    SelectedText += " " + _localization.Get(
                        hasTargets ? RoguelikeTextKeys.COMMON_NOT_FOR_YOU : RoguelikeItemDescriber.GetNoTargetKey(definition.Activation.Kind));
            }

            if (IsPotion && !CanDrink)
                SelectedText += " " + _localization.Get(
                    !_heroLogic.IsFor(item.ItemId) ? RoguelikeTextKeys.COMMON_NOT_FOR_YOU
                        : definition.Potion.Experience > 0 ? RoguelikeTextKeys.COMMON_LAST_LEVEL
                        : RoguelikeTextKeys.BACKPACK_DRINK_USELESS);

            if (isWorn)
                SetAction(RoguelikeHeroCommand.TakeOff, _localization.Get(RoguelikeTextKeys.COMMON_TAKE_OFF), _heroLogic.CanTakeOff(item.Uid),
                    _heroLogic.IsHeld(item.Uid) ? RoguelikeTextKeys.COMMON_CURSE_HOLDS : RoguelikeTextKeys.COMMON_BACKPACK_FULL);
            else if (definition != null && definition.SlotCount > 0)
                SetAction(RoguelikeHeroCommand.Equip, _localization.Get(RoguelikeTextKeys.COMMON_EQUIP), _heroLogic.CanEquip(item.Uid),
                    RoguelikeItemDescriber.GetRefusalKey(
                        _heroLogic.IsFor(item.ItemId), _heroLogic.HasSlotsFor(item.ItemId), _heroLogic.IsBlockedByCurse(item.ItemId)));

            // The buttons wait for the end of the turn.
            if (_presenter.IsTurnPlaying)
            {
                CanAct = false;
                CanDrink = false;
                CanApply = false;
                CanReturn = false;
                CanThrow = false;
            }
        }

        private void SetAction(RoguelikeHeroCommand command, string title, bool canAct, string refusalKey = RoguelikeTextKeys.COMMON_BACKPACK_FULL)
        {
            _command = command;
            ActionTitle = title;
            CanAct = canAct;
            if (!canAct)
                SelectedText += " " + _localization.Get(refusalKey);
        }

        private RoguelikeItemInfo CreateInfo(RoguelikeItemState item, string caption)
        {
            return item == null
                ? new RoguelikeItemInfo(null, null, 0, caption)
                : new RoguelikeItemInfo(item.Uid, _describer.Find(item.ItemId)?.Sprite, item.Count, caption, _describer.GetMark(item));
        }
    }
}
