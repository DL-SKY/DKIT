using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Rules of walking. They only read the level and the hero.
    /// </summary>
    public static class RoguelikeHeroRules
    {
        public static RoguelikeHeroMove Resolve(RoguelikeLevel level, RoguelikeCreatureState hero, RoguelikeHeroCommand command)
        {
            Vector2Int cell = hero.Cell.ToVector();
            switch (command)
            {
                case RoguelikeHeroCommand.StepForward:
                    return ResolveStep(level, cell, hero.Facing, 0);
                case RoguelikeHeroCommand.StepRight:
                    return ResolveStep(level, cell, hero.Facing, 1);
                case RoguelikeHeroCommand.StepBack:
                    return ResolveStep(level, cell, hero.Facing, 2);
                case RoguelikeHeroCommand.StepLeft:
                    return ResolveStep(level, cell, hero.Facing, 3);
                case RoguelikeHeroCommand.TurnRight:
                    return ResolveTurn(cell, hero.Facing.Turn(1));
                case RoguelikeHeroCommand.TurnLeft:
                    return ResolveTurn(cell, hero.Facing.Turn(3));
                default:
                    throw new ArgumentOutOfRangeException(nameof(command), command, "Unknown hero command.");
            }
        }

        /// <summary>
        /// Hero at the entrance, looking along the longest free line, so the first look is not into a wall.
        /// Null when the level has no entrance.
        /// </summary>
        public static RoguelikeCreatureState CreateAtEntrance(RoguelikeLevel level)
        {
            List<Vector2Int> entrances = level.FindCells(RoguelikeRoomSymbols.ENTRANCE);
            if (entrances.Count == 0)
                return null;

            RoguelikeDirection best = RoguelikeDirection.North;
            int bestLength = -1;
            foreach (RoguelikeDirection direction in Enum.GetValues(typeof(RoguelikeDirection)))
            {
                int length = 0;
                while (level.IsWalkable(entrances[0] + direction.ToOffset() * (length + 1), false))
                    length++;

                if (length <= bestLength)
                    continue;

                bestLength = length;
                best = direction;
            }

            return new RoguelikeCreatureState { Cell = RoguelikeCellState.From(entrances[0]), Facing = best };
        }

        /// <summary>False for a raid saved before walking existed or edited by hand.</summary>
        public static bool IsPlaced(RoguelikeLevel level, RoguelikeCreatureState hero)
        {
            return hero != null
                && Enum.IsDefined(typeof(RoguelikeDirection), hero.Facing)
                && level.IsWalkable(hero.Cell.ToVector(), false);
        }

        // Doors open by themselves, so a passage is an ordinary step.
        private static RoguelikeHeroMove ResolveStep(RoguelikeLevel level, Vector2Int cell, RoguelikeDirection facing, int quarters)
        {
            RoguelikeDirection way = facing.Turn(quarters);
            Vector2Int target = cell + way.ToOffset();
            return level.IsWalkable(target, false)
                ? new RoguelikeHeroMove(RoguelikeHeroMoveKind.Step, target, facing, way)
                : new RoguelikeHeroMove(RoguelikeHeroMoveKind.Blocked, cell, facing, way);
        }

        private static RoguelikeHeroMove ResolveTurn(Vector2Int cell, RoguelikeDirection facing)
        {
            return new RoguelikeHeroMove(RoguelikeHeroMoveKind.Turn, cell, facing, facing);
        }
    }
}
