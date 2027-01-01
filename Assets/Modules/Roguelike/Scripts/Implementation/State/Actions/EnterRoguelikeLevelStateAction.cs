using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Moves the hero of the raid to another level. It takes one turn: cooldowns get shorter and perks and worn items heal. The hero keeps everything.
    /// </summary>
    public sealed class EnterRoguelikeLevelStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRaidState _next;
        private readonly RoguelikeCharacterStats _stats;
        private readonly RoguelikeRaidChoice _choice;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="next">Made by <see cref="RoguelikeRaidLevelFactory"/>.</param>
        /// <param name="stats">Current numbers of the hero.</param>
        /// <param name="choice">For the statistics.</param>
        public EnterRoguelikeLevelStateAction(RoguelikeRaidState next, RoguelikeCharacterStats stats, RoguelikeRaidChoice choice)
        {
            _next = next;
            _stats = stats;
            _choice = choice;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid?.Hero == null)
                return StateActionValidationResult.Fail("There is no raid to go on.");

            if (_stats == null)
                return StateActionValidationResult.Fail("The class or the race of the hero is lost.");

            return _next?.Hero != null && _next.Enemies != null && RoguelikeLevelStateMapper.IsUsable(_next.Level)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail("The next level is not usable.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeRaidState raid = state.Raid;
            RoguelikeStatisticsLogic.CountChoice(raid, _choice);
            raid.Depth = _next.Depth;
            raid.Level = _next.Level;
            raid.Enemies = _next.Enemies;
            raid.FloorItems = _next.FloorItems;
            raid.Chests = _next.Chests;
            raid.RandomState = _next.RandomState;
            raid.HasQuestTarget = _next.HasQuestTarget;
            raid.QuestTargetCell = _next.QuestTargetCell;
            raid.HasRewardChest = false;
            raid.Hero.Cell = _next.Hero.Cell;
            raid.Hero.Facing = _next.Hero.Facing;
            raid.TurnCount++;
            raid.Hero.Health += RoguelikeTurnLogic.GetBonusHealing(raid, _stats);
            RoguelikeTurnLogic.TickCooldowns(raid);
        }
    }
}
