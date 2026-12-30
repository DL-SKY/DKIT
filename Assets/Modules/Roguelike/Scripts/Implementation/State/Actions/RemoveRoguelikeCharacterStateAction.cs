using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Deletes a character with everything it has. Not possible while it is in a raid.
    /// </summary>
    public sealed class RemoveRoguelikeCharacterStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly string _characterId;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public RemoveRoguelikeCharacterStateAction(string characterId)
        {
            _characterId = characterId;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (state.FindCharacter(_characterId) == null)
                return StateActionValidationResult.Fail($"Character '{_characterId}' was not found.");

            return state.Raid?.CharacterId == _characterId
                ? StateActionValidationResult.Fail("The character is in a raid.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Characters.Remove(state.FindCharacter(_characterId));
        }
    }
}
