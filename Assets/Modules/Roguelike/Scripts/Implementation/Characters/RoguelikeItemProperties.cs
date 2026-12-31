using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Properties of found items: how they are chosen, read and learned. What changes an item may be called only by state-actions.
    /// </summary>
    public static class RoguelikeItemProperties
    {
        /// <summary>A property without a definition does not exist for the game. Empty for an ordinary item.</summary>
        public static IEnumerable<RoguelikeItemProperty> Find(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            if (item?.Properties == null)
                yield break;

            foreach (RoguelikePropertyState state in item.Properties)
            {
                if (state?.Id != null && definitions.Properties.TryGetValue(state.Id, out RoguelikePropertyDef definition))
                    yield return new RoguelikeItemProperty(state, definition);
            }
        }

        /// <summary>What every item of the kind has, always known. A property without a definition does not exist for the game.</summary>
        public static IEnumerable<RoguelikePropertyDef> FindConstant(RoguelikeItemDef item, RoguelikeDefinitionsManager definitions)
        {
            return item.Properties.Where(id => id != null && definitions.Properties.ContainsKey(id)).Select(id => definitions.Properties[id]);
        }

        public static bool HasUnknown(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            return Find(item, definitions).Any(property => !property.State.IsKnown);
        }

        /// <summary>It may be still unknown to the player.</summary>
        public static bool IsCursed(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            return Find(item, definitions).Any(property => property.Definition.Kind == RoguelikePropertyKind.Curse);
        }

        public static bool IsKnownCursed(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            return Find(item, definitions).Any(property => property.State.IsKnown && property.Definition.Kind == RoguelikePropertyKind.Curse);
        }

        /// <summary>Only what is worn may have properties.</summary>
        public static bool CanHave(RoguelikeItemDef definition)
        {
            return definition.SlotCount > 0;
        }

        /// <summary>Chooses one of the sets of the rules and a property for every kind in it. All of them are unknown.</summary>
        /// <returns>Null when the thing stays ordinary.</returns>
        /// <param name="chance">Percent for the thing to get properties.</param>
        public static List<RoguelikePropertyState> Roll(
            RoguelikeItemDef item, int chance, RoguelikeDefinitionsManager definitions, RoguelikeRandom random)
        {
            // Without a chance the random source is not touched.
            if (chance <= 0 || !CanHave(item) || random.Next(100) >= chance)
                return null;

            RoguelikePropertySetDef set = Choose(definitions.Rules.PropertySets, record => record.Weight, random);
            if (set == null)
                return null;

            HashSet<string> usedGroups = new HashSet<string>(FindConstant(item, definitions).Select(property => property.Group));
            List<RoguelikePropertyDef> chosen = new List<RoguelikePropertyDef>();
            foreach (RoguelikePropertyKind kind in set.Kinds)
            {
                // Sorted: the order of files must not change the result.
                List<RoguelikePropertyDef> choices = definitions.Properties.Values
                    .Where(property => property.Kind == kind && IsFor(property, item) && !usedGroups.Contains(property.Group))
                    .OrderBy(property => property.Id, StringComparer.Ordinal)
                    .ToList();
                RoguelikePropertyDef choice = Choose(choices, property => property.Weight, random);
                if (choice == null)
                    continue;

                chosen.Add(choice);
                usedGroups.Add(choice.Group);
            }

            // The order of learning must not tell which kind comes next.
            random.Shuffle(chosen);
            return chosen.Count == 0 ? null : chosen.Select(property => new RoguelikePropertyState { Id = property.Id }).ToList();
        }

        public static bool IsFor(RoguelikePropertyDef property, RoguelikeItemDef item)
        {
            return property.ItemTypes.Count == 0 || property.ItemTypes.Contains(item.Type);
        }

        /// <summary>One more property becomes known.</summary>
        /// <returns>Its definition. Null when everything is known.</returns>
        public static RoguelikePropertyDef LearnNext(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            foreach (RoguelikeItemProperty property in Find(item, definitions))
            {
                if (property.State.IsKnown)
                    continue;

                property.State.IsKnown = true;
                return property.Definition;
            }

            return null;
        }

        public static void LearnAll(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            while (LearnNext(item, definitions) != null)
            {
            }
        }

        /// <summary>The one who has put the thing on feels the curse at once. Other properties stay unknown.</summary>
        /// <returns>The curse, if it was unknown. Null otherwise.</returns>
        public static RoguelikePropertyDef LearnCurse(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            foreach (RoguelikeItemProperty property in Find(item, definitions))
            {
                if (property.State.IsKnown || property.Definition.Kind != RoguelikePropertyKind.Curse)
                    continue;

                property.State.IsKnown = true;
                return property.Definition;
            }

            return null;
        }

        /// <summary>The rest of the properties stays.</summary>
        public static void RemoveCurse(RoguelikeItemState item, RoguelikeDefinitionsManager definitions)
        {
            List<RoguelikePropertyState> curses = Find(item, definitions)
                .Where(property => property.Definition.Kind == RoguelikePropertyKind.Curse)
                .Select(property => property.State)
                .ToList();
            item.Properties.RemoveAll(curses.Contains);
            if (item.Properties.Count == 0)
                item.Properties = null;
        }

        // Null when there is nothing to choose from.
        private static T Choose<T>(IReadOnlyList<T> choices, Func<T, int> getWeight, RoguelikeRandom random) where T : class
        {
            int sum = choices.Sum(getWeight);
            if (sum <= 0)
                return null;

            int roll = random.Next(sum);
            int index = 0;
            while (roll >= getWeight(choices[index]))
                roll -= getWeight(choices[index++]);

            return choices[index];
        }
    }
}
