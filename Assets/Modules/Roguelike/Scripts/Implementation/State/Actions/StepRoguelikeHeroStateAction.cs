using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Puts the hero on the next cell and spends a turn. The way is checked by the rules before it.
    /// </summary>
    public sealed class StepRoguelikeHeroStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeCellState _cell;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public StepRoguelikeHeroStateAction(RoguelikeCellState cell)
        {
            _cell = cell;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid?.Hero == null
                ? StateActionValidationResult.Fail("There is no hero in a raid.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid.Hero.Cell = _cell;
            state.Raid.TurnCount++;
        }
    }
}
