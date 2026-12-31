using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What was in the chest. Everything is already taken, the window only tells about it.
    /// </summary>
    public sealed class RoguelikeChestViewModel : RoguelikeRaidWindowModel
    {
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; } = new List<RoguelikeItemInfo>();
        public string Text { get; private set; } = string.Empty;

        public RoguelikeChestViewModel(WindowsManager windowsManager, RoguelikeItemDescriber describer, RoguelikeLocalization localization)
            : base(windowsManager)
        {
            _describer = describer;
            _localization = localization;
        }

        /// <summary>Must be called before the window opens.</summary>
        public void Init(IReadOnlyList<RoguelikeChestItem> items)
        {
            // Things in this window have no uid of their own: nothing can be done with them here.
            Items = items.Select(item => new RoguelikeItemInfo(null, _describer.Find(item.ItemId)?.Sprite, item.Count,
                mark: item.HasUnknown ? RoguelikeItemMark.Unknown : RoguelikeItemMark.None)).ToList();
            Text = items.Count == 0 ? _localization.Get(RoguelikeTextKeys.CHEST_EMPTY) : string.Join("\n", items.Select(Describe));
        }

        private string Describe(RoguelikeChestItem item)
        {
            string name = _describer.GetFoundName(item.ItemId, item.Count, item.HasUnknown);
            if (item.TakenCount == item.Count)
                return name;

            // Whole phrases: parts of a phrase do not fit together in every language.
            if (item.TakenCount == 0)
                return _localization.Get(item.IsLeftInChest ? RoguelikeTextKeys.CHEST_NOTHING_TAKEN_CHEST : RoguelikeTextKeys.CHEST_NOTHING_TAKEN_FLOOR, name);

            return _localization.Get(
                item.IsLeftInChest ? RoguelikeTextKeys.CHEST_PART_TAKEN_CHEST : RoguelikeTextKeys.CHEST_PART_TAKEN_FLOOR, name, item.TakenCount);
        }
    }
}
