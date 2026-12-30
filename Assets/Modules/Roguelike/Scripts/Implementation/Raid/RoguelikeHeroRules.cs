using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// How the hero moves. The rules only read the level and the raid. Attacks and skills are checked by <see cref="RoguelikeHeroLogic"/>.
    /// </summary>
    public static class RoguelikeHeroRules
    {
        public static RoguelikeHeroMove Resolve(RoguelikeLevel level, RoguelikeRaidState raid, RoguelikeHeroCommand command)
        {
            RoguelikeCreatureState hero = raid.Hero;
            Vector2Int cell = hero.Cell.ToVector();
            switch (command)
            {
                case RoguelikeHeroCommand.StepForward:
                    return ResolveStep(level, raid, 0);
                case RoguelikeHeroCommand.StepRight:
                    return ResolveStep(level, raid, 1);
                case RoguelikeHeroCommand.StepBack:
                    return ResolveStep(level, raid, 2);
                case RoguelikeHeroCommand.StepLeft:
                    return ResolveStep(level, raid, 3);
                case RoguelikeHeroCommand.TurnRight:
                    return ResolveTurn(cell, hero.Facing.Turn(1));
                case RoguelikeHeroCommand.TurnLeft:
                    return ResolveTurn(cell, hero.Facing.Turn(3));
                case RoguelikeHeroCommand.Wait:
                    return new RoguelikeHeroMove(RoguelikeHeroMoveKind.Wait, cell, hero.Facing, hero.Facing);
                case RoguelikeHeroCommand.OpenWall:
                    bool isSecretWall = level.GetSymbol(cell + hero.Facing.ToOffset()) == RoguelikeRoomSymbols.SECRET_WALL;
                    return new RoguelikeHeroMove(
                        isSecretWall ? RoguelikeHeroMoveKind.OpenWall : RoguelikeHeroMoveKind.Blocked, cell, hero.Facing, hero.Facing);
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
        private static RoguelikeHeroMove ResolveStep(RoguelikeLevel level, RoguelikeRaidState raid, int quarters)
        {
            Vector2Int cell = raid.Hero.Cell.ToVector();
            RoguelikeDirection facing = raid.Hero.Facing;
            RoguelikeDirection way = facing.Turn(quarters);
            Vector2Int target = cell + way.ToOffset();
            RoguelikeEnemyState enemy = raid.FindEnemyAt(target);
            if (enemy != null)
                return new RoguelikeHeroMove(way == facing ? RoguelikeHeroMoveKind.Attack : RoguelikeHeroMoveKind.Blocked, cell, facing, way, enemy.Id);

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
