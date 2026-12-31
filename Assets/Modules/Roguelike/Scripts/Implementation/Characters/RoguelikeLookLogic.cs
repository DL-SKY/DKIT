using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Gives a character its sex, name and portrait. The name is taken in the current language and is never translated later.
    /// </summary>
    public sealed class RoguelikeLookLogic
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLocalization _localization;

        public RoguelikeLookLogic(RoguelikeDefinitionsManager definitions, RoguelikeLocalization localization)
        {
            _definitions = definitions;
            _localization = localization;
        }

        /// <summary>True for a new character and for one from an old profile.</summary>
        public bool IsIncomplete(RoguelikeCharacterState character)
        {
            // Without a race only an old name can be read, there is nothing to give.
            if (!_definitions.Races.ContainsKey(character.RaceId ?? string.Empty))
                return character.Sex == RoguelikeSex.None && TryReadOldName(character.Name, out _, out _);

            return character.Sex == RoguelikeSex.None || string.IsNullOrEmpty(character.Name) || string.IsNullOrEmpty(character.Portrait);
        }

        /// <summary>
        /// Fills only what is missing. The localization must be ready.
        /// </summary>
        /// <param name="others">Their names and portraits are repeated only when there are no free ones.</param>
        public void Complete(RoguelikeCharacterState character, IReadOnlyCollection<RoguelikeCharacterState> others)
        {
            // A character with a sex already has a text for the name, even when it looks like a key.
            if (character.Sex == RoguelikeSex.None && TryReadOldName(character.Name, out string oldName, out RoguelikeSex oldSex))
            {
                character.Name = oldName;
                character.Sex = oldSex;
            }

            if (!_definitions.Races.TryGetValue(character.RaceId ?? string.Empty, out RoguelikeRaceDef race))
                return;

            if (character.Sex == RoguelikeSex.None)
                character.Sex = UnityEngine.Random.Range(0, 2) == 0 ? RoguelikeSex.Male : RoguelikeSex.Female;

            RoguelikeLookDef look = race.FindLook(character.Sex);
            if (string.IsNullOrEmpty(character.Name))
                character.Name = PickRarest(look.Names.ConvertAll(key => _localization.Get(key)), others.Select(other => other.Name));

            if (string.IsNullOrEmpty(character.Portrait))
                character.Portrait = PickRarest(look.Portraits, others.Select(other => other.Portrait));
        }

        // Old profiles have a localization key here, and the oldest ones have the name itself. Both tell the sex,
        // but a name written in another language is not recognized.
        private bool TryReadOldName(string oldName, out string name, out RoguelikeSex sex)
        {
            name = null;
            sex = RoguelikeSex.None;
            if (string.IsNullOrEmpty(oldName))
                return false;

            foreach (RoguelikeRaceDef race in _definitions.Races.Values)
            {
                foreach (RoguelikeSex raceSex in new[] { RoguelikeSex.Male, RoguelikeSex.Female })
                {
                    foreach (string key in race.FindLook(raceSex).Names)
                    {
                        string text = _localization.Get(key);
                        if (oldName != key && oldName != text)
                            continue;

                        name = text;
                        sex = raceSex;
                        return true;
                    }
                }
            }

            return false;
        }

        // Null when there are no options.
        private static string PickRarest(IReadOnlyCollection<string> options, IEnumerable<string> used)
        {
            ILookup<string, string> uses = used.ToLookup(value => value);
            List<string> rarest = options
                .GroupBy(option => uses[option].Count())
                .OrderBy(group => group.Key)
                .FirstOrDefault()
                ?.ToList();
            return rarest == null ? null : rarest[UnityEngine.Random.Range(0, rarest.Count)];
        }
    }
}
