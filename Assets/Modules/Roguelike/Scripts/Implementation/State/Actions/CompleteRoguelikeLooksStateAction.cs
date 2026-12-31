using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Gives characters and candidates of an old profile what they do not have: a sex, a name as a text and a portrait.
    /// </summary>
    public sealed class CompleteRoguelikeLooksStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeLookLogic _logic;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public CompleteRoguelikeLooksStateAction(RoguelikeLookLogic logic)
        {
            _logic = logic;
        }

        public bool HasWork(RoguelikeProfile state)
        {
            return GetCharacters(state).Exists(_logic.IsIncomplete);
        }

        public override void Execute(RoguelikeProfile state)
        {
            List<RoguelikeCharacterState> characters = GetCharacters(state);
            // Those with names go first: a nameless one must not take a name that another still has as a key.
            List<RoguelikeCharacterState> incomplete = characters
                .Where(_logic.IsIncomplete)
                .OrderBy(character => string.IsNullOrEmpty(character.Name))
                .ToList();
            foreach (RoguelikeCharacterState character in incomplete)
                _logic.Complete(character, characters.Where(other => other != character).ToList());
        }

        private static List<RoguelikeCharacterState> GetCharacters(RoguelikeProfile state)
        {
            return state.Characters.Concat(state.Candidates ?? new List<RoguelikeCharacterState>()).ToList();
        }
    }
}
