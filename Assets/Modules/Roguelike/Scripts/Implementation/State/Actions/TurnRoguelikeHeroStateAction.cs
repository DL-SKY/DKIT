using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Changes the look direction of the hero. No turn is spent.
    /// </summary>
    public sealed class TurnRoguelikeHeroStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeDirection _facing;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public TurnRoguelikeHeroStateAction(RoguelikeDirection facing)
        {
            _facing = facing;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid?.Hero == null
                ? StateActionValidationResult.Fail("There is no hero in a raid.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid.Hero.Facing = _facing;
        }
    }
}
