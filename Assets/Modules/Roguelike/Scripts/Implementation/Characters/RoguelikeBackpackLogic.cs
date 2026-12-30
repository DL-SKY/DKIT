using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Puts things into the backpack. It changes the character, so only state-actions may call it.
    /// </summary>
    public sealed class RoguelikeBackpackLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeCharacterCalculator _calculator;

        public RoguelikeBackpackLogic(RoguelikeDefinitionsManager definitions, RoguelikeCharacterCalculator calculator)
        {
            _definitions = definitions;
            _calculator = calculator;
        }

        /// <summary>Fills stacks, then free cells. The given thing keeps what has not fitted.</summary>
        /// <returns>How many pieces were taken.</returns>
        public int Take(RoguelikeCharacterState character, RoguelikeItemState item)
        {
            int before = item.Count;
            int stackSize = GetStackSize(item.ItemId);
            FillStacks(character, item, stackSize);
            int freeCells = GetFreeCells(character);
            for (; item.Count > 0 && freeCells > 0; freeCells--)
                AddStack(character, item, stackSize);

            return before - item.Count;
        }

        /// <summary>At least one piece of a new thing fits.</summary>
        public bool CanTake(RoguelikeCharacterState character, string itemId)
        {
            int stackSize = GetStackSize(itemId);
            return GetFreeCells(character) > 0
                || character.Items.Exists(stack => stack.ItemId == itemId && stack.Count < stackSize);
        }

        private static void FillStacks(RoguelikeCharacterState character, RoguelikeItemState item, int stackSize)
        {
            foreach (RoguelikeItemState stack in character.Items)
            {
                if (stack.ItemId != item.ItemId || stack.Count >= stackSize)
                    continue;

                int count = Math.Min(item.Count, stackSize - stack.Count);
                stack.Count += count;
                item.Count -= count;
            }
        }

        private static void AddStack(RoguelikeCharacterState character, RoguelikeItemState item, int stackSize)
        {
            int count = Math.Min(item.Count, stackSize);
            item.Count -= count;
            // The last part keeps the uid: a whole thing stays the same thing.
            character.Items.Add(new RoguelikeItemState
            {
                Uid = item.Count == 0 ? item.Uid : RoguelikeItemState.CreateUid(),
                ItemId = item.ItemId,
                Count = count,
            });
        }

        /// <summary>One for an item without a definition.</summary>
        public int GetStackSize(string itemId)
        {
            return itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef definition) ? Math.Max(definition.StackSize, 1) : 1;
        }

        /// <summary>Zero, not less, when lost strength has made the backpack too small.</summary>
        public int GetFreeCells(RoguelikeCharacterState character)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(character);
            return stats == null ? 0 : Math.Max(stats.BackpackSize - stats.BackpackUsed, 0);
        }
    }
}
