using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// A profile may be older than the skills of the class levels. Replaces the skills a class does not give any more
    /// and adds the ones of the levels that the character already has.
    /// </summary>
    public sealed class CompleteRoguelikeSkillsStateAction : StateActionBase<RoguelikeProfile>
    {
        private static readonly Dictionary<string, string> NEW_IDS = new Dictionary<string, string>
        {
            { "Leap", "Teleport" },
        };

        private readonly IReadOnlyDictionary<string, RoguelikeClassDef> _classes;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public CompleteRoguelikeSkillsStateAction(IReadOnlyDictionary<string, RoguelikeClassDef> classes)
        {
            _classes = classes;
        }

        public bool HasWork(RoguelikeProfile state)
        {
            return GetCharacters(state).Any(character => !GetSkills(character).SequenceEqual(character.Skills));
        }

        public override void Execute(RoguelikeProfile state)
        {
            foreach (RoguelikeCharacterState character in GetCharacters(state))
            {
                // Skills of worn items have their own cooldowns, so this one belongs to the character.
                if (state.Raid?.CharacterId == character.Id)
                    RenameCooldowns(character, state.Raid.Cooldowns);

                character.Skills = GetSkills(character);
            }
        }

        private static void RenameCooldowns(RoguelikeCharacterState character, Dictionary<string, int> cooldowns)
        {
            foreach (string oldId in NEW_IDS.Keys.Where(character.Skills.Contains))
            {
                if (cooldowns.TryGetValue(oldId, out int turns))
                {
                    cooldowns.Remove(oldId);
                    cooldowns[NEW_IDS[oldId]] = turns;
                }
            }
        }

        private List<string> GetSkills(RoguelikeCharacterState character)
        {
            // The list of levels starts with the second one.
            IEnumerable<string> given = character.ClassId != null && _classes.TryGetValue(character.ClassId, out RoguelikeClassDef definition)
                ? definition.Levels.Take(character.Level - 1).SelectMany(level => level.GetSkills())
                : Enumerable.Empty<string>();
            return character.Skills
                .Select(id => id != null && NEW_IDS.TryGetValue(id, out string newId) ? newId : id)
                .Union(given)
                .ToList();
        }

        private static IEnumerable<RoguelikeCharacterState> GetCharacters(RoguelikeProfile state)
        {
            return state.Characters.Concat(state.Candidates ?? new List<RoguelikeCharacterState>());
        }
    }
}
