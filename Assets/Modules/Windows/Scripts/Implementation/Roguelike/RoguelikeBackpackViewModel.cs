using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Items of the hero in a raid. Using or wearing something takes a turn, so the window closes to show it.
    /// </summary>
    public sealed class RoguelikeBackpackViewModel : RoguelikeRaidWindowModel
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeLevelPresenter _presenter;
        private readonly RoguelikeHeroLogic _heroLogic;
        private readonly RoguelikeStatusLogic _statusLogic;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        private RoguelikeHeroCommand _command;

        public IReadOnlyList<RoguelikeItemInfo> Worn { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; }
        public int Size { get; private set; }
        public string Title { get; private set; }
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

        public RoguelikeBackpackViewModel(
            WindowsManager windowsManager,
            RoguelikeStateManager stateManager,
            RoguelikeLevelPresenter presenter,
            RoguelikeHeroLogic heroLogic,
            RoguelikeStatusLogic statusLogic,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeLocalization localization) : base(windowsManager)
        {
            _stateManager = stateManager;
            _presenter = presenter;
            _heroLogic = heroLogic;
            _statusLogic = statusLogic;
            _calculator = calculator;
            _definitions = definitions;
            _describer = describer;
            _localization = localization;
            Update();
        }

        public void Select(string uid)
        {
            SelectedUid = uid;
            Update();
            SendOnChange();
        }

        public void Act()
        {
            if (!CanAct)
                return;

            RoguelikeHeroAction action = new RoguelikeHeroAction(_command, itemUid: SelectedUid);
            Close();
            _presenter.SendCommand(action);
        }

        public void Drink()
        {
            if (!CanDrink)
                return;

            RoguelikeHeroAction action = new RoguelikeHeroAction(RoguelikeHeroCommand.UseItem, itemUid: SelectedUid);
            Close();
            _presenter.SendCommand(action);
        }

        public void Throw()
        {
            if (!CanThrow)
                return;

            bool isThrown = _presenter.TryThrow(SelectedUid);
            Update();
            if (!isThrown)
                SelectedText = _localization.Get(RoguelikeTextKeys.BACKPACK_FLOOR_FULL);

            SendOnChange();
        }

        private void Update()
        {
            RoguelikeRaidState raid = _stateManager.State.Raid;
            RoguelikeCharacterState character = _stateManager.State.FindCharacter(raid.CharacterId);
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            List<RoguelikeItemInfo> worn = new List<RoguelikeItemInfo>();
            foreach (RoguelikeSlotDef slot in _definitions.Races[character.RaceId].Slots)
                worn.Add(CreateInfo(character.FindEquipped(slot.Id), _describer.GetSlotName(slot)));

            Worn = worn;
            // Also what is in a slot the race has lost: it must not disappear.
            Items = character.Items.Where(item => !worn.Exists(info => info.Uid == item.Uid)).Select(item => CreateInfo(item, null)).ToList();
            Size = stats.BackpackSize;
            Title = _localization.Get(RoguelikeTextKeys.BACKPACK_TITLE, stats.BackpackUsed, stats.BackpackSize);
            int armorClass = stats.ArmorClass + _statusLogic.GetArmorClass(raid.Hero);
            HeroText = _localization.Get(RoguelikeTextKeys.BACKPACK_HERO, raid.Hero.Health, stats.MaxHealth, armorClass, raid.Gold)
                + "\n" + _describer.DescribeStats(stats.Stats);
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
            ActionTitle = null;
            if (item == null)
            {
                SelectedUid = null;
                SelectedTitle = string.Empty;
                SelectedText = _localization.Get(RoguelikeTextKeys.BACKPACK_HINT);
                return;
            }

            SelectedTitle = _describer.GetName(item.ItemId, item.Count);
            SelectedText = _describer.Describe(item.ItemId);
            CanThrow = !character.IsEquipped(item.Uid);
            RoguelikeItemDef definition = _describer.Find(item.ItemId);
            IsPotion = definition?.Potion != null;
            CanDrink = _heroLogic.CanDrink(item.Uid);
            if (IsPotion && !CanDrink)
                SelectedText += " " + _localization.Get(
                    _heroLogic.IsFor(item.ItemId) ? RoguelikeTextKeys.BACKPACK_DRINK_USELESS : RoguelikeTextKeys.COMMON_NOT_FOR_YOU);

            if (character.IsEquipped(item.Uid))
                SetAction(RoguelikeHeroCommand.TakeOff, _localization.Get(RoguelikeTextKeys.COMMON_TAKE_OFF), _heroLogic.CanTakeOff(item.Uid));
            else if (definition != null && definition.SlotCount > 0)
                SetAction(RoguelikeHeroCommand.Equip, _localization.Get(RoguelikeTextKeys.COMMON_EQUIP), _heroLogic.CanEquip(item.Uid),
                    RoguelikeItemDescriber.GetRefusalKey(_heroLogic.IsFor(item.ItemId), _heroLogic.HasSlotsFor(item.ItemId)));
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
                : new RoguelikeItemInfo(item.Uid, _describer.Find(item.ItemId)?.Sprite, item.Count, caption);
        }
    }
}
