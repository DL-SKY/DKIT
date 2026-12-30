using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Puts a new character into the profile.
    /// </summary>
    public sealed class AddRoguelikeCharacterStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeCharacterState _character;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public AddRoguelikeCharacterStateAction(RoguelikeCharacterState character)
        {
            _character = character;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            if (string.IsNullOrEmpty(_character?.Id))
                return StateActionValidationResult.Fail("The character has no id.");

            return state.FindCharacter(_character.Id) == null
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Character '{_character.Id}' already exists.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Characters.Add(_character);
        }
    }
}
