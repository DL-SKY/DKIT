using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Gives a hero or a map to a raid that was saved without them.
    /// </summary>
    public sealed class PlaceRoguelikeHeroStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeCreatureState _hero;
        private readonly RoguelikeLevelMap _map;
        private readonly int _sightRange;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public PlaceRoguelikeHeroStateAction(RoguelikeCreatureState hero, RoguelikeLevelMap map, int sightRange)
        {
            _hero = hero;
            _map = map;
            _sightRange = sightRange;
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
            RoguelikeExploration.Explore(state.Raid, _map, _sightRange);
        }
    }
}
