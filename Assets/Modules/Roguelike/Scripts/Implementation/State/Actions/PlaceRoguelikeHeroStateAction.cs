using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Gives a hero to a raid that was saved without one.
    /// </summary>
    public sealed class PlaceRoguelikeHeroStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeCreatureState _hero;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public PlaceRoguelikeHeroStateAction(RoguelikeCreatureState hero)
        {
            _hero = hero;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid == null || _hero == null
                ? StateActionValidationResult.Fail("There is no raid or no hero to place.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid.Hero = _hero;
        }
    }
}
