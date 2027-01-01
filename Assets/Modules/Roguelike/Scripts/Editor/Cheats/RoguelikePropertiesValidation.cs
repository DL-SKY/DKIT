using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in properties of items and in the sets of them. Does not change them.
    /// </summary>
    public static class RoguelikePropertiesValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            foreach (RoguelikePropertyDef property in definitions.Properties.Values)
                CheckProperty(property, definitions, issues);

            // The reason is already in the load issues.
            if (definitions.Rules != null)
                CheckRules(definitions, issues);

            CheckIsFound(RoguelikeActivationKind.Identify, "makes unknown properties known", definitions, issues);
            CheckIsFound(RoguelikeActivationKind.RemoveCurse, "removes a curse", definitions, issues);
            CheckIsFound(RoguelikeActivationKind.Return, "takes the hero home", definitions, issues);
        }

        private static void CheckIsFound(RoguelikeActivationKind kind, string purpose, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            List<string> itemIds = definitions.Items.Values.Where(item => item.Activation?.Kind == kind).Select(item => item.Id).ToList();
            if (itemIds.Count == 0)
                issues.Add("There is no item that " + purpose + ".");
            else if (!definitions.Levels.Values.Any(level => level.Loot?.Items != null && level.Loot.Items.Exists(item => itemIds.Contains(item.Id))))
                issues.Add("No level has an item that " + purpose + ".");
        }

        public static void CheckProperty(RoguelikePropertyDef property, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Property '" + property.Id + "': ";
            // Windows show the real cooldown of a skill, so an unknown property would give itself away.
            if (property.CooldownCut != 0)
                issues.Add(prefix + "CooldownCut does not work for unknown properties.");

            if (string.IsNullOrWhiteSpace(property.Name))
                issues.Add(prefix + "Name is empty.");

            if (property.Kind == RoguelikePropertyKind.None || !Enum.IsDefined(typeof(RoguelikePropertyKind), property.Kind))
                issues.Add(prefix + "Kind is missing or unknown.");

            if (property.Weight < 0)
                issues.Add(prefix + "Weight must not be negative.");

            if (string.IsNullOrWhiteSpace(property.Group))
                issues.Add(prefix + "Group is empty.");

            foreach (RoguelikeItemType type in property.ItemTypes.Where(type => !definitions.Items.Values.Any(item => item.Type == type && RoguelikeItemProperties.CanHave(item))))
                issues.Add(prefix + "no item of the type " + type + " is worn.");

            if (property.HealEvery < 0 || (property.HealEvery > 0 && (property.HealAmount < 1 || property.HealLimit < 1 || property.HealLimit > 100)))
                issues.Add(prefix + "a healing property needs HealEvery and HealAmount of at least 1 and HealLimit from 1 to 100.");

            if (Math.Abs(property.CritChance) > 100 || Math.Abs(property.AmmoLeftChance) > 100)
                issues.Add(prefix + "CritChance and AmmoLeftChance must be from -100 to 100.");

            if (property.Kind == RoguelikePropertyKind.Curse != property.IsEmpty())
                issues.Add(prefix + "only a curse, and always a curse, has no numbers.");

            CheckSigns(property, prefix, issues);
        }

        // The kind promises the player and the sets of the rules what the numbers do.
        private static void CheckSigns(RoguelikePropertyDef property, string prefix, List<string> issues)
        {
            RoguelikeStatsDef stats = property.Stats;
            int[] numbers =
            {
                stats.Strength, stats.Dexterity, stats.Magic, stats.Luck, property.MaxHealth, property.ArmorClass,
                property.BackpackSlots, property.CooldownCut, property.AmmoLeftChance, property.CritChance, property.HealEvery,
            };
            bool isGood = property.Kind == RoguelikePropertyKind.Good || property.Kind == RoguelikePropertyKind.Strong;
            if (isGood && numbers.Any(number => number < 0))
                issues.Add(prefix + "a good property must not have negative numbers.");

            if (property.Kind == RoguelikePropertyKind.Bad && numbers.Any(number => number > 0))
                issues.Add(prefix + "a bad property must not have positive numbers.");
        }

        public static void CheckRules(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            RoguelikeRulesDef rules = definitions.Rules;
            if (rules.LearnChance < 0 || rules.LearnChance > 100 || rules.MinLearnChance < 0 || rules.MinLearnChance > 100)
                issues.Add("Rules LearnChance and MinLearnChance must be from 0 to 100.");

            if (rules.CurseRemovalPrice < 0)
                issues.Add("Rules CurseRemovalPrice must not be negative.");

            List<RoguelikeItemDef> worn = definitions.Items.Values.Where(RoguelikeItemProperties.CanHave).ToList();
            if (rules.PropertySets == null || rules.PropertySets.Sum(set => set?.Weight ?? 0) <= 0)
            {
                issues.Add("Rules PropertySets is empty.");
                return;
            }

            for (int i = 0; i < rules.PropertySets.Count; i++)
            {
                RoguelikePropertySetDef set = rules.PropertySets[i];
                string prefix = "Rules PropertySets, record " + (i + 1) + ": ";
                if (set?.Kinds == null || set.Kinds.Count == 0)
                {
                    issues.Add(prefix + "Kinds is empty.");
                    continue;
                }

                if (set.Weight < 0)
                    issues.Add(prefix + "Weight must not be negative.");

                if (set.Kinds.Count(kind => kind == RoguelikePropertyKind.Curse) > 1)
                    issues.Add(prefix + "one curse is enough.");

                // Every property has its own group in an item, so there must be as many groups as records of the kind, and one for each other record.
                foreach (RoguelikePropertyKind kind in set.Kinds.Distinct())
                {
                    int need = kind == RoguelikePropertyKind.Curse ? 1 : set.Kinds.Count(other => other != RoguelikePropertyKind.Curse);
                    foreach (RoguelikeItemType type in worn.Select(item => item.Type).Distinct())
                    {
                        RoguelikeItemDef item = worn.First(other => other.Type == type);
                        int found = definitions.Properties.Values
                            .Where(property => property.Kind == kind && property.Weight > 0 && RoguelikeItemProperties.IsFor(property, item))
                            .Select(property => property.Group)
                            .Distinct()
                            .Count();
                        if (found < need)
                            issues.Add(prefix + "there are not enough properties of the kind " + kind + " for " + type + ".");
                    }
                }
            }
        }
    }
}
