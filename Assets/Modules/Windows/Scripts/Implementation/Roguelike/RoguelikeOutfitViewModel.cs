using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Things of a character at home and the common inventory. Nothing here takes turns.
    /// </summary>
    public sealed class RoguelikeOutfitViewModel : RoguelikeRaidWindowModel
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeEquipmentLogic _equipmentLogic;
        private readonly RoguelikeEquipmentRules _equipmentRules;
        private readonly RoguelikeStashLogic _stashLogic;
        private readonly RoguelikeHomeProgress _homeProgress;
        private readonly RoguelikeHomeItems _homeItems;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        private string _characterId;
        private Action _action;
        private Action _move;
        private bool _isDeleteAsked;
        private bool _isCurseAsked;
        private bool _isRewardOpen;
        private bool _isTargetOpen;
        private bool _isInfoOpen;
        private bool _isClosed;

        // What a scroll or holy water has just changed. Shown until the player selects something.
        private string _resultUid;

        // What a drunk potion has given. Shown until the player selects something.
        private string _drinkResult;

        public string Title { get; private set; }
        public string HeroText { get; private set; }
        public string StashTitle { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Worn { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; }
        public int Size { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Stash { get; private set; }
        public int StashSize => _stashLogic.Size;

        /// <summary>At least one unequipped thing of the backpack can go to the common inventory.</summary>
        public bool CanStoreUnequipped { get; private set; }

        /// <summary>What a long press on the button says. Also why it is disabled.</summary>
        public string StoreAllHelpText { get; private set; }

        public string SelectedUid { get; private set; }
        public string SelectedTitle { get; private set; }
        public string SelectedText { get; private set; }

        /// <summary>Puts on, takes off, drinks, pays for the end of a curse or takes from the common inventory. Null when nothing of it fits the item.</summary>
        public string ActionTitle { get; private set; }

        public bool CanAct { get; private set; }

        /// <summary>Moves to the common inventory or throws out of it. Null when nothing is selected.</summary>
        public string MoveTitle { get; private set; }

        public bool CanMove { get; private set; }

        /// <summary>The selected thing is applied to another one: a scroll or holy water. It may lie in the common inventory too.</summary>
        public bool NeedsTarget { get; private set; }

        /// <summary>There is something to apply it to.</summary>
        public bool CanApply { get; private set; }

        public RoguelikeOutfitViewModel(
            WindowsManager windowsManager,
            ViewModelFactory viewModelFactory,
            RoguelikeStateManager stateManager,
            RoguelikeEquipmentLogic equipmentLogic,
            RoguelikeEquipmentRules equipmentRules,
            RoguelikeStashLogic stashLogic,
            RoguelikeHomeProgress homeProgress,
            RoguelikeHomeItems homeItems,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeLocalization localization) : base(windowsManager)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            _stateManager = stateManager;
            _equipmentLogic = equipmentLogic;
            _equipmentRules = equipmentRules;
            _stashLogic = stashLogic;
            _homeProgress = homeProgress;
            _homeItems = homeItems;
            _calculator = calculator;
            _definitions = definitions;
            _describer = describer;
            _localization = localization;
        }

        /// <param name="characterId">Usable and not in a raid.</param>
        public void Init(string characterId)
        {
            _characterId = characterId;
            Update();
        }

        public void Select(string uid)
        {
            SelectedUid = uid;
            _drinkResult = null;
            _resultUid = null;
            Refresh();
        }

        /// <summary>The cross. It does nothing under the window of targets: two fingers may tap two buttons at once.</summary>
        public void Leave()
        {
            if (_isTargetOpen || _isInfoOpen || _isClosed)
                return;

            _isClosed = true;
            Close();
        }

        public void Act()
        {
            if (!CanAct || _isTargetOpen || _isInfoOpen)
                return;

            _action();
            // The question about the gold must stay on the button.
            if (_isCurseAsked)
                SendOnChange();
            else
                Refresh();
        }

        public void Move()
        {
            if (!CanMove || _isTargetOpen || _isInfoOpen)
                return;

            _move();
            // The question about the deletion must stay on the button.
            if (_isDeleteAsked)
                SendOnChange();
            else
                Refresh();
        }

        /// <summary>Moves every unequipped thing of the backpack to the common inventory. Worn things stay.</summary>
        public void StoreUnequipped()
        {
            if (!CanStoreUnequipped || _isTargetOpen || _isInfoOpen)
                return;

            RoguelikeCharacterState character = _stateManager.State.FindCharacter(_characterId);
            bool selectedOwn = SelectedUid != null && character.FindItem(SelectedUid) != null;
            _stateManager.StoreUnequippedItems(_stashLogic, _characterId);
            // A thing that has gone to the stash is not selected any more: the same button deletes things of the common inventory.
            if (selectedOwn && _stateManager.State.FindCharacter(_characterId).FindItem(SelectedUid) == null)
                SelectedUid = null;

            Refresh();
        }

        /// <summary>A long press. It also works when the button is disabled and explains why.</summary>
        public void ShowStoreAllInfo()
        {
            if (_isInfoOpen || _isTargetOpen || _isRewardOpen || _isClosed || _viewModelFactory == null)
                return;

            _isInfoOpen = true;
            RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
            model.Init(_localization.Get(RoguelikeTextKeys.HELP_STORE_ALL), StoreAllHelpText, null);
            model.Closed += () => _isInfoOpen = false;
            _windowsManager.OpenView<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
        }

        /// <summary>The player chooses among things of all characters at home and of the common inventory.</summary>
        public void OpenTargets()
        {
            if (!CanApply || _isTargetOpen || _isInfoOpen || _isRewardOpen || _isClosed)
                return;

            _isTargetOpen = true;
            string sourceUid = SelectedUid;
            RoguelikeItemState source = _homeItems.Find(sourceUid).Value.Item;
            RoguelikeItemTargetViewModel model = _viewModelFactory.Create<RoguelikeItemTargetViewModel>();
            model.Init(source, _homeItems.FindTargets(_describer.Find(source.ItemId).Activation.Kind, _characterId), targetUid => Apply(sourceUid, targetUid));
            model.Closed += () => _isTargetOpen = false;
            _windowsManager.OpenView<RoguelikeItemTargetView, RoguelikeItemTargetViewModel>(RoguelikeItemTargetView.Path, model);
        }

        /// <summary>
        /// Shows the changed thing. Nothing is selected then:
        /// a quick second tap must not hit a button that has come to the same place.
        /// </summary>
        public void Apply(string sourceUid, string targetUid)
        {
            if (!_homeItems.TryApply(sourceUid, targetUid))
                return;

            SelectedUid = null;
            _drinkResult = null;
            _resultUid = targetUid;
            Refresh();
        }

        private void Refresh()
        {
            Update();
            SendOnChange();
        }

        private void Update()
        {
            RoguelikeProfile profile = _stateManager.State;
            RoguelikeCharacterState character = profile.FindCharacter(_characterId);
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            List<RoguelikeItemInfo> worn = new List<RoguelikeItemInfo>();
            foreach (RoguelikeSlotDef slot in _definitions.Races[character.RaceId].Slots)
                worn.Add(CreateInfo(character.FindEquipped(slot.Id), _describer.GetSlotName(slot)));

            Worn = worn;
            // Also what is in a slot the race has lost: it must not disappear.
            Items = character.Items.Where(item => !worn.Exists(info => info.Uid == item.Uid)).Select(item => CreateInfo(item)).ToList();
            Stash = profile.Stash.Items.Select(item => CreateInfo(item)).ToList();
            Size = stats.BackpackSize;
            CanStoreUnequipped = _stashLogic.CanStoreUnequipped(profile, character);
            StoreAllHelpText = _localization.Get(RoguelikeTextKeys.HELP_STORE_ALL_TEXT);
            if (!CanStoreUnequipped)
            {
                bool hasUnequipped = character.Items.Any(item => !character.IsEquipped(item.Uid));
                StoreAllHelpText += "\n\n" + _localization.Get(hasUnequipped
                    ? RoguelikeTextKeys.HELP_STORE_ALL_FULL
                    : RoguelikeTextKeys.HELP_STORE_ALL_EMPTY);
            }
            Title = _localization.Get(
                RoguelikeTextKeys.OUTFIT_TITLE,
                string.IsNullOrEmpty(character.Name) ? _localization.Get(RoguelikeTextKeys.OUTFIT_NO_NAME) : character.Name,
                stats.BackpackUsed,
                stats.BackpackSize);
            StashTitle = _localization.Get(RoguelikeTextKeys.OUTFIT_STASH, profile.Stash.Items.Count, StashSize);
            RoguelikeCharacterStats known = _calculator.CalculateKnown(character);
            HeroText = _localization.Get(
                    RoguelikeTextKeys.OUTFIT_HERO, stats.MaxHealth, RoguelikeItemDescriber.GetNumber(known.ArmorClass, known.HasUnknown))
                + "\n" + _describer.DescribeStats(known.Stats, known.HasUnknown);
            UpdateSelected(profile, character);
        }

        private void UpdateSelected(RoguelikeProfile profile, RoguelikeCharacterState character)
        {
            _isDeleteAsked = false;
            _isCurseAsked = false;
            ActionTitle = null;
            MoveTitle = null;
            CanAct = false;
            CanMove = false;
            NeedsTarget = false;
            CanApply = false;
            RoguelikeItemState own = SelectedUid == null ? null : character.FindItem(SelectedUid);
            RoguelikeItemState item = own ?? (SelectedUid == null ? null : profile.Stash.FindItem(SelectedUid));
            if (item == null)
            {
                SelectedUid = null;
                RoguelikeItemState result = _homeItems.Find(_resultUid)?.Item;
                SelectedTitle = result == null ? string.Empty : _describer.GetName(result.ItemId, result.Count);
                SelectedText = result != null ? _describer.Describe(result) : _drinkResult ?? _localization.Get(RoguelikeTextKeys.OUTFIT_HINT);
                return;
            }

            string uid = item.Uid;
            SelectedTitle = _describer.GetName(item.ItemId, item.Count);
            SelectedText = _describer.Describe(item);
            RoguelikeItemDef definition = _describer.Find(item.ItemId);
            bool canBeWorn = definition?.SlotCount > 0;
            // For a thing in the backpack that is worn the button tells the same.
            if (definition != null && (own == null || !canBeWorn) && !_equipmentRules.IsFor(character, item.ItemId))
                SelectedText += " " + _localization.Get(RoguelikeTextKeys.COMMON_NOT_FOR_YOU);
            else if (own == null && canBeWorn && !_equipmentRules.HasSlotsFor(character, item.ItemId))
                SelectedText += " " + _localization.Get(RoguelikeTextKeys.COMMON_NO_SLOT);

            NeedsTarget = RoguelikeItemUse.NeedsTarget(definition);
            if (NeedsTarget)
            {
                bool hasTargets = _homeItems.FindTargets(definition.Activation.Kind, _characterId).Count > 0;
                CanApply = hasTargets && (own == null || _equipmentRules.IsFor(character, item.ItemId));
                if (!hasTargets)
                    SelectedText += " " + _localization.Get(RoguelikeItemDescriber.GetNoTargetKey(definition.Activation.Kind));
            }

            if (own == null)
            {
                SetAction(_localization.Get(RoguelikeTextKeys.OUTFIT_TAKE), _stashLogic.CanTake(character, item.ItemId), () => _stateManager.TakeItem(_stashLogic, _characterId, uid));
                MoveTitle = _localization.Get(RoguelikeTextKeys.OUTFIT_DELETE);
                CanMove = true;
                _move = () => Delete(uid);
                return;
            }

            MoveTitle = _localization.Get(RoguelikeTextKeys.OUTFIT_STORE);
            if (_equipmentRules.IsHeld(character, uid))
            {
                int price = _equipmentRules.CurseRemovalPrice;
                ActionTitle = _localization.Get(RoguelikeTextKeys.OUTFIT_REMOVE_CURSE, price);
                CanAct = _equipmentLogic.CanRemoveCurse(_characterId, uid);
                _action = () => RemoveCurse(uid);
                if (!CanAct)
                    SelectedText += " " + _localization.Get(RoguelikeTextKeys.OUTFIT_NO_GOLD, profile.Gold, price);

                return;
            }

            if (character.IsEquipped(uid))
                SetAction(_localization.Get(RoguelikeTextKeys.COMMON_TAKE_OFF), _equipmentRules.CanTakeOff(character, uid), () => _equipmentLogic.TryTakeOff(_characterId, uid));
            else if (canBeWorn)
                SetAction(_localization.Get(RoguelikeTextKeys.COMMON_EQUIP), _equipmentRules.FindSlots(character, uid) != null, () => _equipmentLogic.TryEquip(_characterId, uid),
                    RoguelikeItemDescriber.GetRefusalKey(_equipmentRules.IsFor(character, item.ItemId), _equipmentRules.HasSlotsFor(character, item.ItemId),
                        _equipmentRules.IsBlockedByCurse(character, item.ItemId)));
            else if (definition?.Potion?.Experience > 0 && _equipmentRules.IsFor(character, item.ItemId))
                SetAction(_localization.Get(RoguelikeTextKeys.BACKPACK_DRINK), _homeProgress.CanDrink(_characterId, uid), () => Drink(uid), RoguelikeTextKeys.COMMON_LAST_LEVEL);

            CanMove = _stashLogic.CanStore(profile, item.ItemId);
            _move = () => Store(uid);
            if (!CanMove)
                SelectedText += " " + _localization.Get(RoguelikeTextKeys.OUTFIT_STASH_FULL);
        }

        private void SetAction(string title, bool canAct, Action action, string refusalKey = RoguelikeTextKeys.COMMON_BACKPACK_FULL)
        {
            ActionTitle = title;
            CanAct = canAct;
            _action = action;
            if (!canAct)
                SelectedText += " " + _localization.Get(refusalKey);
        }

        // The gold is not returned. A quick second tap after "Equip" must not spend it either, so it takes two taps.
        private void RemoveCurse(string uid)
        {
            if (_isCurseAsked)
            {
                _isCurseAsked = false;
                _equipmentLogic.TryRemoveCurse(_characterId, uid);
                return;
            }

            _isCurseAsked = true;
            ActionTitle = _localization.Get(RoguelikeTextKeys.COMMON_SURE);
        }

        // The potion is not selected any more, so a quick second tap does not drink the next one.
        private void Drink(string uid)
        {
            RoguelikeCharacterState character = _stateManager.State.FindCharacter(_characterId);
            int level = character.Level;
            int experience = character.Experience;
            if (!_homeProgress.TryDrink(_characterId, uid))
                return;

            SelectedUid = null;
            int? next = _homeProgress.GetNextExperience(_characterId);
            _drinkResult = _localization.Get(RoguelikeTextKeys.MESSAGE_EXPERIENCE, character.Experience - experience);
            if (character.Level > level)
                _drinkResult += " " + _localization.Get(RoguelikeTextKeys.MESSAGE_LEVEL_UP, character.Level);

            _drinkResult += "\n" + (next.HasValue
                ? _localization.Get(RoguelikeTextKeys.RAID_PROGRESS, character.Level, character.Experience, next)
                : _localization.Get(RoguelikeTextKeys.RAID_PROGRESS_LAST, character.Level));
            OpenReward();
        }

        // Nothing opens when the new level has no choice.
        private void OpenReward()
        {
            if (_isRewardOpen || _homeProgress.FindReward(_characterId) == null)
                return;

            RoguelikeRewardViewModel model = _viewModelFactory.Create<RoguelikeRewardViewModel>();
            model.Init(_characterId);
            model.Closed += () =>
            {
                _isRewardOpen = false;
                Refresh();
            };
            _isRewardOpen = true;
            _windowsManager.OpenView<RoguelikeRewardView, RoguelikeRewardViewModel>(RoguelikeRewardView.Path, model);
        }

        // The stored thing is not selected any more: the same button deletes things of the common inventory,
        // and quick taps would destroy it.
        private void Store(string uid)
        {
            _stateManager.StoreItem(_stashLogic, _characterId, uid);
            if (_stateManager.State.FindCharacter(_characterId).FindItem(uid) == null)
                SelectedUid = null;
        }

        // It is lost forever, so it takes two taps.
        private void Delete(string uid)
        {
            if (_isDeleteAsked)
            {
                _isDeleteAsked = false;
                _stateManager.DeleteStashItem(uid);
                return;
            }

            _isDeleteAsked = true;
            MoveTitle = _localization.Get(RoguelikeTextKeys.COMMON_SURE);
        }

        private RoguelikeItemInfo CreateInfo(RoguelikeItemState item, string caption = null)
        {
            return item == null
                ? new RoguelikeItemInfo(null, null, 0, caption)
                : new RoguelikeItemInfo(item.Uid, _describer.Find(item.ItemId)?.Sprite, item.Count, caption, _describer.GetMark(item));
        }
    }
}
