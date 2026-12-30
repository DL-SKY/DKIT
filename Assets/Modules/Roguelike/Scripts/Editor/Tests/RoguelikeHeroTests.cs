using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    public sealed class RoguelikeHeroTests
    {
        private static readonly string[] ROWS =
        {
            "#######",
            "#..S..#",
            "#<..+.#",
            "#######",
        };

        [Test]
        public void HeroAppearsAtTheEntranceAndLooksAlongTheLongestLine()
        {
            RoguelikeCreatureState hero = RoguelikeHeroRules.CreateAtEntrance(CreateLevel());

            Assert.AreEqual(new Vector2Int(1, 2), hero.Cell.ToVector());
            Assert.AreEqual(RoguelikeDirection.East, hero.Facing);
        }

        [TestCase(RoguelikeDirection.North, RoguelikeHeroCommand.StepForward, 2, 1)]
        [TestCase(RoguelikeDirection.North, RoguelikeHeroCommand.StepRight, 3, 2)]
        [TestCase(RoguelikeDirection.North, RoguelikeHeroCommand.StepLeft, 1, 2)]
        [TestCase(RoguelikeDirection.South, RoguelikeHeroCommand.StepBack, 2, 1)]
        [TestCase(RoguelikeDirection.East, RoguelikeHeroCommand.StepLeft, 2, 1)]
        [TestCase(RoguelikeDirection.West, RoguelikeHeroCommand.StepBack, 3, 2)]
        public void StepKeepsTheLookDirection(RoguelikeDirection facing, RoguelikeHeroCommand command, int x, int y)
        {
            RoguelikeHeroMove move = Resolve(2, 2, facing, command);

            Assert.AreEqual(RoguelikeHeroMoveKind.Step, move.Kind);
            Assert.AreEqual(new Vector2Int(x, y), move.Cell);
            Assert.AreEqual(facing, move.Facing);
        }

        [TestCase(RoguelikeDirection.North, RoguelikeHeroCommand.TurnLeft, RoguelikeDirection.West)]
        [TestCase(RoguelikeDirection.West, RoguelikeHeroCommand.TurnRight, RoguelikeDirection.North)]
        [TestCase(RoguelikeDirection.East, RoguelikeHeroCommand.TurnRight, RoguelikeDirection.South)]
        public void TurnKeepsTheCell(RoguelikeDirection facing, RoguelikeHeroCommand command, RoguelikeDirection expected)
        {
            RoguelikeHeroMove move = Resolve(2, 2, facing, command);

            Assert.AreEqual(RoguelikeHeroMoveKind.Turn, move.Kind);
            Assert.AreEqual(new Vector2Int(2, 2), move.Cell);
            Assert.AreEqual(expected, move.Facing);
        }

        [Test]
        public void WallsAndSecretWallsBlockAndDoorsDoNot()
        {
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Resolve(2, 2, RoguelikeDirection.South, RoguelikeHeroCommand.StepForward).Kind);
            Assert.AreEqual(RoguelikeHeroMoveKind.Blocked, Resolve(2, 1, RoguelikeDirection.East, RoguelikeHeroCommand.StepForward).Kind);
            Assert.AreEqual(RoguelikeHeroMoveKind.Step, Resolve(3, 2, RoguelikeDirection.East, RoguelikeHeroCommand.StepForward).Kind);
        }

        [Test]
        public void OnlyStepsSpendTurnsAndTheHeroSurvivesJson()
        {
            RoguelikeProfile profile = new RoguelikeProfile();
            new StartRoguelikeRaidStateAction(RoguelikeLevelStateMapper.ToState(CreateLevel(), "Level_01", 1)).Execute(profile);
            new TurnRoguelikeHeroStateAction(RoguelikeDirection.West).Execute(profile);
            Assert.AreEqual(0, profile.Raid.TurnCount);

            new StepRoguelikeHeroStateAction(new RoguelikeCellState { X = 2, Y = 2 }).Execute(profile);
            RoguelikeRaidState loaded = JsonConvert.DeserializeObject<RoguelikeProfile>(JsonConvert.SerializeObject(profile)).Raid;

            Assert.AreEqual(1, loaded.TurnCount);
            Assert.AreEqual(new Vector2Int(2, 2), loaded.Hero.Cell.ToVector());
            Assert.AreEqual(RoguelikeDirection.West, loaded.Hero.Facing);
        }

        [Test]
        public void HeroInAWallOrMissingIsNotPlaced()
        {
            Assert.IsFalse(RoguelikeHeroRules.IsPlaced(CreateLevel(), null));
            Assert.IsFalse(RoguelikeHeroRules.IsPlaced(CreateLevel(), CreateHero(0, 0, RoguelikeDirection.North)));
            Assert.IsTrue(RoguelikeHeroRules.IsPlaced(CreateLevel(), CreateHero(4, 2, RoguelikeDirection.North)));
        }

        private static RoguelikeHeroMove Resolve(int x, int y, RoguelikeDirection facing, RoguelikeHeroCommand command)
        {
            return RoguelikeHeroRules.Resolve(CreateLevel(), CreateHero(x, y, facing), command);
        }

        private static RoguelikeCreatureState CreateHero(int x, int y, RoguelikeDirection facing)
        {
            return new RoguelikeCreatureState { Cell = new RoguelikeCellState { X = x, Y = y }, Facing = facing };
        }

        private static RoguelikeLevel CreateLevel()
        {
            return new RoguelikeLevel(ROWS, new List<RoguelikeLevelRoom>(), new List<RoguelikeLevelConnection>());
        }
    }
}
