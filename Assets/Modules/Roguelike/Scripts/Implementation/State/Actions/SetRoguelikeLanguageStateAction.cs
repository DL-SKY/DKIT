using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Remembers the language selected by the player.
    /// </summary>
    public sealed class SetRoguelikeLanguageStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly SystemLanguage _language;

        public override StateChangeSource Source => StateChangeSource.Localization;

        public SetRoguelikeLanguageStateAction(SystemLanguage language)
        {
            _language = language;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return _language == SystemLanguage.Unknown
                ? StateActionValidationResult.Fail("The language must not be Unknown.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Settings.Language = _language;
        }
    }
}
