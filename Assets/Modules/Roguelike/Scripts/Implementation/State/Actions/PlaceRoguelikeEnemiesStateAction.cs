using System.Collections.Generic;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Replaces the enemies of the raid in progress, when the saved ones are missing or broken.
    /// </summary>
    public sealed class PlaceRoguelikeEnemiesStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly List<RoguelikeEnemyState> _enemies;
        private readonly long _randomState;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public PlaceRoguelikeEnemiesStateAction(List<RoguelikeEnemyState> enemies, long randomState)
        {
            _enemies = enemies;
            _randomState = randomState;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid == null
                ? StateActionValidationResult.Fail("There is no raid.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Raid.Enemies = _enemies;
            state.Raid.RandomState = _randomState;
        }
    }
}
