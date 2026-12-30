using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Things of a character at home and the common inventory. Nothing here takes turns.
    /// </summary>
    public sealed class RoguelikeOutfitViewModel : RoguelikeRaidWindowModel
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeEquipmentLogic _equipmentLogic;
        private readonly RoguelikeEquipmentRules _equipmentRules;
        private readonly RoguelikeStashLogic _stashLogic;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;

        private string _characterId;
        private Action _action;
        private Action _move;
        private bool _isDeleteAsked;

        public string Title { get; private set; }
        public string HeroText { get; private set; }
        public string StashTitle { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Worn { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; }
        public int Size { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Stash { get; private set; }
        public int StashSize => _stashLogic.Size;
        public string SelectedUid { get; private set; }
        public string SelectedTitle { get; private set; }
        public string SelectedText { get; private set; }

        /// <summary>Puts on, takes off or takes from the common inventory. Null when nothing of it fits the item.</summary>
        public string ActionTitle { get; private set; }

        public bool CanAct { get; private set; }

        /// <summary>Moves to the common inventory or throws out of it. Null when nothing is selected.</summary>
        public string MoveTitle { get; private set; }

        public bool CanMove { get; private set; }

        public RoguelikeOutfitViewModel(
            WindowsManager windowsManager,
            RoguelikeStateManager stateManager,
            RoguelikeEquipmentLogic equipmentLogic,
            RoguelikeEquipmentRules equipmentRules,
            RoguelikeStashLogic stashLogic,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer) : base(windowsManager)
        {
            _stateManager = stateManager;
            _equipmentLogic = equipmentLogic;
            _equipmentRules = equipmentRules;
            _stashLogic = stashLogic;
            _calculator = calculator;
            _definitions = definitions;
            _describer = describer;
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
            Refresh();
        }

        public void Act()
        {
            if (!CanAct)
                return;

            _action();
            Refresh();
        }

        public void Move()
        {
            if (!CanMove)
                return;

            _move();
            // The question about the deletion must stay on the button.
            if (_isDeleteAsked)
                SendOnChange();
            else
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
                worn.Add(CreateInfo(character.FindEquipped(slot.Id), RoguelikeItemDescriber.GetSlotName(slot)));

            Worn = worn;
            // Also what is in a slot the race has lost: it must not disappear.
            Items = character.Items.Where(item => !worn.Exists(info => info.Uid == item.Uid)).Select(item => CreateInfo(item)).ToList();
            Stash = profile.Stash.Items.Select(item => CreateInfo(item)).ToList();
            Size = stats.BackpackSize;
            Title = $"{character.Name ?? "Наёмник"}: рюкзак {stats.BackpackUsed}/{stats.BackpackSize}";
            StashTitle = $"Общий склад {profile.Stash.Items.Count}/{StashSize}";
            HeroText = $"Здоровье {stats.MaxHealth}   Защита {stats.ArmorClass}\n"
                + $"Сила {stats.Stats.Strength}   Ловкость {stats.Stats.Dexterity}   Магия {stats.Stats.Magic}   Удача {stats.Stats.Luck}";
            UpdateSelected(profile, character);
        }

        private void UpdateSelected(RoguelikeProfile profile, RoguelikeCharacterState character)
        {
            _isDeleteAsked = false;
            ActionTitle = null;
            MoveTitle = null;
            CanAct = false;
            CanMove = false;
            RoguelikeItemState own = SelectedUid == null ? null : character.FindItem(SelectedUid);
            RoguelikeItemState item = own ?? (SelectedUid == null ? null : profile.Stash.FindItem(SelectedUid));
            if (item == null)
            {
                SelectedUid = null;
                SelectedTitle = string.Empty;
                SelectedText = "Нажми на предмет. Со склада в вылазку ничего не берётся: переложи нужное в рюкзак.";
                return;
            }

            string uid = item.Uid;
            SelectedTitle = _describer.GetName(item.ItemId, item.Count);
            SelectedText = _describer.Describe(item.ItemId);
            if (own == null)
            {
                SetAction("В рюкзак", _stashLogic.CanTake(character, item.ItemId), () => _stateManager.TakeItem(_stashLogic, _characterId, uid));
                MoveTitle = "Выкинуть";
                CanMove = true;
                _move = () => Delete(uid);
                return;
            }

            if (character.IsEquipped(uid))
                SetAction("Снять", _equipmentRules.CanTakeOff(character, uid), () => _equipmentLogic.TryTakeOff(_characterId, uid));
            else if (_describer.Find(item.ItemId)?.SlotCount > 0)
                SetAction("Надеть", _equipmentRules.FindSlots(character, uid) != null, () => _equipmentLogic.TryEquip(_characterId, uid));

            MoveTitle = "На склад";
            CanMove = _stashLogic.CanStore(profile, item.ItemId);
            _move = () => _stateManager.StoreItem(_stashLogic, _characterId, uid);
            if (!CanMove)
                SelectedText += " На складе нет места.";
        }

        private void SetAction(string title, bool canAct, Action action)
        {
            ActionTitle = title;
            CanAct = canAct;
            _action = action;
            if (!canAct)
                SelectedText += " В рюкзаке нет места.";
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
            MoveTitle = "Точно?";
        }

        private RoguelikeItemInfo CreateInfo(RoguelikeItemState item, string caption = null)
        {
            return item == null
                ? new RoguelikeItemInfo(null, null, 0, caption)
                : new RoguelikeItemInfo(item.Uid, _describer.Find(item.ItemId)?.Sprite, item.Count, caption);
        }
    }
}
