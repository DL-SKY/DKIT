using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Things on the floor: one thing or one stack in a cell. It changes the raid, so only state-actions may call <see cref="TryPut"/>.
    /// </summary>
    public sealed class RoguelikeFloorLogic
    {
        private readonly RoguelikeBackpackLogic _backpackLogic;

        public RoguelikeFloorLogic(RoguelikeBackpackLogic backpackLogic)
        {
            _backpackLogic = backpackLogic;
        }

        /// <summary>
        /// Puts the thing into the nearest cell, counted in steps: so it never gets behind a wall. False when the level has no place.
        /// </summary>
        /// <param name="origin">It is also used when it is suitable.</param>
        /// <param name="firstDirection">Clockwise search starts here. Empty keeps the map order from the north.</param>
        public bool TryPut(
            RoguelikeRaidState raid,
            RoguelikeLevelMap map,
            Vector2Int origin,
            RoguelikeItemState item,
            out Vector2Int cell,
            RoguelikeDirection? firstDirection = null)
        {
            int stackSize = _backpackLogic.GetStackSize(item.ItemId);
            IReadOnlyList<Vector2Int> directions = firstDirection.HasValue
                ? ClockwiseFrom(firstDirection.Value)
                : RoguelikeGridPaths.DIRECTIONS;
            foreach (Vector2Int next in RoguelikeGridPaths.GetDistances(origin, map.IsWalkable, directions).OrderBy(pair => pair.Value).Select(pair => pair.Key))
            {
                cell = next;
                if (!IsSuitable(raid, map, cell))
                    continue;

                RoguelikeFloorItemState other = raid.FindItemAt(cell);
                if (other == null)
                {
                    raid.FloorItems.Add(new RoguelikeFloorItemState { Cell = RoguelikeCellState.From(cell), Item = item });
                    return true;
                }

                if (other.Item.ItemId != item.ItemId || other.Item.Count + item.Count > stackSize)
                    continue;

                other.Item.Count += item.Count;
                return true;
            }

            cell = default;
            return false;
        }

        // Forward, right, back, left: the first ring around the hero is 8-6-2-4 of a numpad turned to the facing.
        private static Vector2Int[] ClockwiseFrom(RoguelikeDirection facing)
        {
            Vector2Int[] directions = new Vector2Int[RoguelikeGridPaths.DIRECTIONS.Count];
            for (int i = 0; i < directions.Length; i++)
                directions[i] = facing.Turn(i).ToOffset();

            return directions;
        }

        // Under the hero the thing would be picked up at once. An enemy may stand on it.
        private static bool IsSuitable(RoguelikeRaidState raid, RoguelikeLevelMap map, Vector2Int cell)
        {
            if (cell == raid.Hero.Cell.ToVector() || map.IsDoor(cell) || raid.FindChestAt(cell) != null)
                return false;

            switch (map.Level.GetSymbol(cell))
            {
                case RoguelikeRoomSymbols.REQUIRED_PASSAGE:
                case RoguelikeRoomSymbols.ENTRANCE:
                case RoguelikeRoomSymbols.DESCENT:
                case RoguelikeRoomSymbols.TRAP:
                    return false;
                default:
                    return true;
            }
        }
    }
}
