using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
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

        public IReadOnlyList<RoguelikeItemInfo> Items { get; private set; } = new List<RoguelikeItemInfo>();
        public string Text { get; private set; } = string.Empty;

        public RoguelikeChestViewModel(WindowsManager windowsManager, RoguelikeItemDescriber describer) : base(windowsManager)
        {
            _describer = describer;
        }

        /// <summary>Must be called before the window opens.</summary>
        public void Init(IReadOnlyList<RoguelikeChestItem> items)
        {
            // Things in this window have no uid of their own: nothing can be done with them here.
            Items = items.Select(item => new RoguelikeItemInfo(null, _describer.Find(item.ItemId)?.Sprite, item.Count)).ToList();
            Text = items.Count == 0 ? "Пусто." : string.Join("\n", items.Select(Describe));
        }

        private string Describe(RoguelikeChestItem item)
        {
            string name = _describer.GetName(item.ItemId, item.Count);
            if (item.TakenCount == item.Count)
                return name;

            string rest = item.IsLeftInChest ? "осталось в сундуке" : "упало на пол";
            return item.TakenCount == 0
                ? $"{name}: нет места, {rest}"
                : $"{name}: взято {item.TakenCount}, остальное {rest}";
        }
    }
}
