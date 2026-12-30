using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// One turn as a whole: the action of the hero and the answers of the enemies. So a save never has a half of a turn.
    /// </summary>
    public sealed class PlayRoguelikeTurnStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeTurnLogic _logic;
        private readonly RoguelikeHeroMove _move;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <summary>What has happened. Null until the action is carried out.</summary>
        public RoguelikeTurn Turn { get; private set; }

        /// <param name="move">Already checked by <see cref="RoguelikeHeroRules"/>.</param>
        public PlayRoguelikeTurnStateAction(RoguelikeTurnLogic logic, RoguelikeHeroMove move)
        {
            _logic = logic;
            _move = move;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.Raid?.Hero == null || state.Raid.Enemies == null)
                return StateActionValidationResult.Fail("There is no raid to act in.");

            return state.FindCharacter(state.Raid.CharacterId) == null
                ? StateActionValidationResult.Fail("The character of the raid was not found.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            Turn = _logic.Play(state, _move);
        }
    }
}
