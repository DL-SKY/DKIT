using System.Collections.Generic;
using System.Linq;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Replaces ids of renamed classes in an old profile.
    /// </summary>
    public sealed class RenameRoguelikeClassesStateAction : StateActionBase<RoguelikeProfile>
    {
        private static readonly Dictionary<string, string> NEW_IDS = new Dictionary<string, string>
        {
            { "Mage", "Pyromancer" },
        };

        public override StateChangeSource Source => StateChangeSource.Profile;

        public bool HasWork(RoguelikeProfile state)
        {
            return GetCharacters(state).Any(character => IsOld(character.ClassId)) || GetReports(state).Any(report => IsOld(report.ClassId));
        }

        public override void Execute(RoguelikeProfile state)
        {
            foreach (RoguelikeCharacterState character in GetCharacters(state))
                character.ClassId = GetNew(character.ClassId);

            foreach (RoguelikeRaidReport report in GetReports(state))
                report.ClassId = GetNew(report.ClassId);
        }

        private static IEnumerable<RoguelikeCharacterState> GetCharacters(RoguelikeProfile state)
        {
            return state.Characters.Concat(state.Candidates ?? new List<RoguelikeCharacterState>());
        }

        // The list of a broken save may be null. It must not stop the game from starting.
        private static IEnumerable<RoguelikeRaidReport> GetReports(RoguelikeProfile state)
        {
            return (state.Reports ?? new List<RoguelikeRaidReport>()).Where(report => report != null);
        }

        // A dictionary throws on a null key, and a broken save may have one.
        private static bool IsOld(string id)
        {
            return id != null && NEW_IDS.ContainsKey(id);
        }

        private static string GetNew(string id)
        {
            return IsOld(id) ? NEW_IDS[id] : id;
        }
    }
}
