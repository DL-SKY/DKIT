using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Cheats
{
    /// <summary>
    /// Reports problems in classes, races and items. Does not change them.
    /// </summary>
    public static class RoguelikeCharactersValidation
    {
        public static void CheckCatalog(RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            // Items need no such check: a lost one is seen in the starting items.
            if (definitions.Classes.Count == 0)
                issues.Add("Classes: there are no records.");

            if (definitions.Races.Count == 0)
                issues.Add("Races: there are no records.");

            // Checks that combine records skip broken races: their own problems are enough.
            List<RoguelikeRaceDef> validRaces = new List<RoguelikeRaceDef>();
            foreach (RoguelikeRaceDef race in definitions.Races.Values)
            {
                int oldIssueCount = issues.Count;
                CheckRace(race, issues);
                if (issues.Count == oldIssueCount)
                    validRaces.Add(race);

                CheckRaceGifts(race, definitions, issues);
            }

            foreach (RoguelikeItemDef item in definitions.Items.Values)
                CheckItem(item, validRaces, definitions, issues);

            foreach (RoguelikeClassDef definition in definitions.Classes.Values)
                CheckClass(definition, definitions, validRaces, issues);
        }

        public static void CheckRace(RoguelikeRaceDef race, List<string> issues)
        {
            string prefix = "Race '" + race.Id + "': ";
            if (string.IsNullOrWhiteSpace(race.Name))
                issues.Add(prefix + "Name is empty.");

            CheckLooks(race, prefix, issues);
            if (race.Slots.Count == 0)
                issues.Add(prefix + "Slots is empty.");

            int oldIssueCount = issues.Count;
            HashSet<string> foundIds = new HashSet<string>();
            for (int i = 0; i < race.Slots.Count; i++)
            {
                RoguelikeSlotDef slot = race.Slots[i];
                if (slot == null || string.IsNullOrWhiteSpace(slot.Id))
                {
                    issues.Add(prefix + "slot " + (i + 1) + " has no Id.");
                    continue;
                }

                string slotPrefix = prefix + "slot '" + slot.Id + "': ";
                if (!foundIds.Add(slot.Id))
                    issues.Add(slotPrefix + "Id is used more than once.");

                if (!IsSet(slot.Type))
                    issues.Add(slotPrefix + "Type is missing or unknown.");
                else if (slot.Type == RoguelikeSlotType.Hand && !IsSet(slot.Side))
                    issues.Add(slotPrefix + "a hand needs Side, Right or Left.");
                else if (slot.Type != RoguelikeSlotType.Hand && slot.Side != RoguelikeSlotSide.None)
                    issues.Add(slotPrefix + "only a hand may have Side.");
            }

            // Broken slots cannot be counted.
            if (issues.Count != oldIssueCount)
                return;

            int handCount = race.Slots.Count(slot => slot?.Type == RoguelikeSlotType.Hand);
            int ringCount = race.Slots.Count(slot => slot?.Type == RoguelikeSlotType.Ring);
            if (handCount != ringCount)
                issues.Add(prefix + "there must be as many slots for rings as hands: hands " + handCount + ", rings " + ringCount + ".");
        }

        public static void CheckRaceGifts(RoguelikeRaceDef race, RoguelikeDefinitionsManager definitions, List<string> issues)
        {
            string prefix = "Race '" + race.Id + "': ";
            foreach (string perkId in race.Perks.Where(id => id == null || !definitions.Perks.ContainsKey(id)))
                issues.Add(prefix + "perk '" + perkId + "' does not exist.");

            foreach (string skillId in race.Skills.Where(id => id == null || !definitions.Skills.ContainsKey(id)))
                issues.Add(prefix + "skill '" + skillId + "' does not exist.");
        }

        // Repeats are looked for in both sexes together.
        private static void CheckLooks(RoguelikeRaceDef race, string prefix, List<string> issues)
        {
            HashSet<string> foundNames = new HashSet<string>();
            HashSet<string> foundPortraits = new HashSet<string>();
            foreach (RoguelikeSex sex in new[] { RoguelikeSex.Male, RoguelikeSex.Female })
            {
                RoguelikeLookDef look = race.FindLook(sex);
                string lookPrefix = prefix + sex + " ";
                CheckLookValues(look.Names, foundNames, lookPrefix + "Names", issues);
                CheckLookValues(look.Portraits, foundPortraits, lookPrefix + "Portraits", issues);
                foreach (string portrait in look.Portraits)
                {
                    if (!string.IsNullOrWhiteSpace(portrait))
                        CheckSprite(portrait, lookPrefix + "portrait", issues);
                }
            }
        }

        private static void CheckLookValues(List<string> values, HashSet<string> found, string field, List<string> issues)
        {
            if (values.Count == 0)
                issues.Add(field + " is empty.");

            foreach (string value in values)
            {
                if (string.IsNullOrWhiteSpace(value))
                    issues.Add(field + " has an empty value.");
                else if (!found.Add(value))
                    issues.Add(field + ": '" + value + "' is used more than once.");
            }
        }

        public static void CheckItem(
            RoguelikeItemDef item,
            IReadOnlyCollection<RoguelikeRaceDef> validRaces,
            RoguelikeDefinitionsManager definitions,
            List<string> issues)
        {
            string prefix = "Item '" + item.Id + "': ";
            if (!IsSet(item.Type))
                issues.Add(prefix + "Type is missing or unknown.");

            if (string.IsNullOrWhiteSpace(item.Name))
                issues.Add(prefix + "Name is empty.");

            CheckItemSlots(item, validRaces, prefix, issues);
            CheckOwners(item.Classes, definitions.Classes.Keys, prefix + "Classes", issues);
            CheckOwners(item.Races, definitions.Races.Keys, prefix + "Races", issues);
            CheckWeapon(item, definitions.Items, prefix, issues);
            CheckPotion(item, definitions.Statuses, prefix, issues);
            CheckConstantProperties(item, definitions.Properties, prefix, issues);
            CheckActivation(item, definitions.Skills, prefix, issues);
            CheckPictures(item, prefix, issues);

            if (item.Price < 0)
                issues.Add(prefix + "Price must not be negative.");
        }

        private static void CheckOwners(List<string> ids, IEnumerable<string> known, string field, List<string> issues)
        {
            if (ids == null)
                return;

            foreach (string id in ids.Where(id => id == null || !known.Contains(id)))
                issues.Add(field + ": '" + id + "' does not exist.");
        }

        public static void CheckClass(
            RoguelikeClassDef definition,
            RoguelikeDefinitionsManager definitions,
            IEnumerable<RoguelikeRaceDef> validRaces,
            List<string> issues)
        {
            string prefix = "Class '" + definition.Id + "': ";
            if (definition.MaxHealth <= 0)
                issues.Add(prefix + "MaxHealth must be greater than zero.");

            if (definition.BaseArmorClass <= 0)
                issues.Add(prefix + "BaseArmorClass must be greater than zero.");

            if (definition.HealthPerLevel < 0)
                issues.Add(prefix + "HealthPerLevel must not be negative.");

            if (string.IsNullOrWhiteSpace(definition.Name))
                issues.Add(prefix + "Name is empty.");

            foreach (string skillId in definition.Skills)
            {
                if (skillId == null || !definitions.Skills.ContainsKey(skillId))
                    issues.Add(prefix + "skill '" + skillId + "' does not exist.");
            }

            RoguelikeProgressValidation.CheckLevels(definition, definitions, prefix, issues);
            IReadOnlyDictionary<string, RoguelikeItemDef> items = definitions.Items;
            RoguelikeRulesDef rules = definitions.Rules;
            List<RoguelikeItemDef> startingItems = new List<RoguelikeItemDef>();
            foreach (RoguelikeStartingItemDef startingItem in definition.StartingItems)
            {
                string itemId = startingItem?.Id;
                if (itemId != null && items.TryGetValue(itemId, out RoguelikeItemDef item))
                {
                    startingItems.Add(item);
                    if (item.Classes?.Count > 0 && !item.Classes.Contains(definition.Id))
                        issues.Add(prefix + "starting item '" + itemId + "' is not for this class.");

                    if (startingItem.Count < 1 || startingItem.Count > item.StackSize)
                        issues.Add(prefix + "Count of '" + itemId + "' must be from 1 to " + item.StackSize + ", the size of its stack.");
                }
                else
                    issues.Add(prefix + "starting item '" + itemId + "' does not exist.");
            }

            // Without the rules or some of the items the backpack cannot be counted.
            if (rules == null || startingItems.Count != definition.StartingItems.Count)
                return;

            foreach (RoguelikeRaceDef race in validRaces)
            {
                List<RoguelikePerkDef> perks = race.Perks.Where(definitions.Perks.ContainsKey).Select(id => definitions.Perks[id]).ToList();
                int backpackSize = rules.GetBackpackSize(definition.Stats.Strength + perks.Sum(perk => perk.Stats.Strength))
                    + perks.Sum(perk => perk.BackpackSlots);
                int backpackItemCount = CountBackpackItems(startingItems, definition.Id, race);
                if (backpackItemCount > backpackSize)
                    issues.Add(prefix + "race '" + race.Id + "' has to put " + backpackItemCount
                        + " starting items into the backpack, its size is " + backpackSize + ".");
            }
        }

        private static int CountBackpackItems(List<RoguelikeItemDef> items, string classId, RoguelikeRaceDef race)
        {
            int count = 0;
            HashSet<string> occupiedSlotIds = new HashSet<string>();
            foreach (RoguelikeItemDef item in items)
            {
                List<string> slotIds = item.IsFor(classId, race.Id) ? race.FindFreeSlots(item, occupiedSlotIds) : null;
                if (slotIds == null)
                    count++;
                else
                    occupiedSlotIds.UnionWith(slotIds);
            }

            return count;
        }

        private static void CheckItemSlots(
            RoguelikeItemDef item,
            IReadOnlyCollection<RoguelikeRaceDef> validRaces,
            string prefix,
            List<string> issues)
        {
            int oldIssueCount = issues.Count;
            if (item.AmmoLeftChance < 0 || item.AmmoLeftChance > 100)
                issues.Add(prefix + "AmmoLeftChance must be from 0 to 100.");

            if (item.AmmoLeftChance != 0 && item.Type != RoguelikeItemType.Ammo)
                issues.Add(prefix + "only ammo may have AmmoLeftChance.");

            if (item.StackSize < 1 || (item.StackSize > 1 && item.SlotTypes.Count > 0))
                issues.Add(prefix + "StackSize must be at least 1, and exactly 1 for an item that is worn.");

            if (item.Type == RoguelikeItemType.Ammo || item.Type == RoguelikeItemType.Gold
                || item.Type == RoguelikeItemType.Potion || item.Type == RoguelikeItemType.Scroll
                || item.Type == RoguelikeItemType.Artifact)
            {
                if (item.SlotTypes.Count > 0 || item.SlotCount != 0)
                    issues.Add(prefix + "it is not worn, SlotTypes must be empty and SlotCount zero.");

                return;
            }

            if (item.SlotTypes.Count == 0)
                issues.Add(prefix + "SlotTypes is empty.");

            foreach (RoguelikeSlotType type in item.SlotTypes)
            {
                if (!IsSet(type))
                    issues.Add(prefix + "SlotTypes has an unknown type '" + type + "'.");
            }

            if (item.SlotCount < 1)
                issues.Add(prefix + "SlotCount must be at least 1.");

            if (issues.Count != oldIssueCount || validRaces.Count == 0)
                return;

            foreach (RoguelikeRaceDef race in validRaces)
            {
                bool isFor = item.Races == null || item.Races.Count == 0 || item.Races.Contains(race.Id);
                if (isFor && race.FindFreeSlots(item, Array.Empty<string>()) != null)
                    return;
            }

            issues.Add(prefix + "no race that may wear it has " + item.SlotCount + " slot(s) of type " + string.Join(" or ", item.SlotTypes) + ".");
        }

        private static void CheckWeapon(RoguelikeItemDef item, IReadOnlyDictionary<string, RoguelikeItemDef> items, string prefix, List<string> issues)
        {
            RoguelikeWeaponDef weapon = item.Weapon;
            if (weapon == null)
            {
                if (item.Type == RoguelikeItemType.Weapon)
                    issues.Add(prefix + "a weapon needs the Weapon block.");

                return;
            }

            if (item.Type != RoguelikeItemType.Weapon)
                issues.Add(prefix + "only a weapon may have the Weapon block.");

            CheckAttack(weapon, prefix, issues);
            if (weapon.Ammo != null && (!items.TryGetValue(weapon.Ammo, out RoguelikeItemDef ammo) || ammo.Type != RoguelikeItemType.Ammo))
                issues.Add(prefix + "Ammo '" + weapon.Ammo + "' is not an item of the type Ammo.");

            if (weapon.Ammo != null && weapon.AmmoPerShot < 1)
                issues.Add(prefix + "AmmoPerShot must be at least 1 with Ammo.");

            if (weapon.Ammo == null && weapon.AmmoPerShot != 0)
                issues.Add(prefix + "AmmoPerShot must be 0 without Ammo.");
        }

        private static void CheckActivation(
            RoguelikeItemDef item, IReadOnlyDictionary<string, RoguelikeSkillDef> skills, string prefix, List<string> issues)
        {
            RoguelikeActivationDef activation = item.Activation;
            if (activation == null)
            {
                if (item.Weapon != null || item.Potion != null || item.Type == RoguelikeItemType.Shield || item.Type == RoguelikeItemType.Scroll)
                    issues.Add(prefix + "a weapon, a shield, a potion and a scroll need Activation.");

                return;
            }

            if (!IsSet(activation.Kind))
                issues.Add(prefix + "Activation has a missing or unknown Kind.");

            if (item.Type == RoguelikeItemType.Ammo || item.Type == RoguelikeItemType.Gold)
                issues.Add(prefix + "only a worn item, a potion and a scroll may have Activation.");

            if ((activation.Kind == RoguelikeActivationKind.Attack) != (item.Weapon != null))
                issues.Add(prefix + "Activation Attack needs the Weapon block, and a weapon needs Activation Attack.");

            if ((activation.Kind == RoguelikeActivationKind.Drink) != (item.Potion != null))
                issues.Add(prefix + "Activation Drink needs the Potion block, and a potion needs Activation Drink.");

            bool isScrollKind = activation.Kind == RoguelikeActivationKind.Identify
                || activation.Kind == RoguelikeActivationKind.Return;
            if (isScrollKind != (item.Type == RoguelikeItemType.Scroll))
                issues.Add(prefix + "a scroll needs Activation Identify or Return, and only a scroll may have them.");

            if (activation.Kind == RoguelikeActivationKind.RemoveCurse && item.Type != RoguelikeItemType.Potion)
                issues.Add(prefix + "only a potion may have Activation RemoveCurse.");

            bool isGuard = activation.Kind == RoguelikeActivationKind.Guard;
            if (isGuard ? activation.ArmorClass < 1 : activation.ArmorClass != 0)
                issues.Add(prefix + "Activation Guard needs ArmorClass of at least 1, other kinds must not have it.");

            if (activation.Kind != RoguelikeActivationKind.Skill)
            {
                if (activation.Skill != null || activation.Cooldown != 0)
                    issues.Add(prefix + "only Activation Skill may have Skill and Cooldown.");

                return;
            }

            if (activation.Skill == null || !skills.ContainsKey(activation.Skill))
                issues.Add(prefix + "skill '" + activation.Skill + "' of Activation does not exist.");

            if (activation.Cooldown < 1)
                issues.Add(prefix + "Activation Skill needs Cooldown of at least 1.");

            if (item.SlotTypes.Count == 0 || item.Weapon != null || item.Potion != null)
                issues.Add(prefix + "only a worn item without the Weapon and Potion blocks may have Activation Skill.");
        }

        private static void CheckConstantProperties(
            RoguelikeItemDef item, IReadOnlyDictionary<string, RoguelikePropertyDef> properties, string prefix, List<string> issues)
        {
            if (item.Properties.Count > 0 && item.SlotTypes.Count == 0)
                issues.Add(prefix + "only a worn item may have Properties.");

            HashSet<string> foundGroups = new HashSet<string>();
            foreach (string id in item.Properties)
            {
                if (id == null || !properties.TryGetValue(id, out RoguelikePropertyDef property))
                {
                    issues.Add(prefix + "property '" + id + "' does not exist.");
                    continue;
                }

                // A curse of the item itself could never be removed.
                if (property.Kind == RoguelikePropertyKind.Curse)
                    issues.Add(prefix + "a curse must not be in Properties.");

                if (!foundGroups.Add(property.Group))
                    issues.Add(prefix + "Properties has more than one property of the group '" + property.Group + "'.");
            }

            // Without armor, a skill or a property nobody would wear it.
            if (item.Type == RoguelikeItemType.Ring && item.Properties.Count == 0 && item.Activation == null)
                issues.Add(prefix + "a ring needs Properties or Activation.");
        }

        private static void CheckPotion(RoguelikeItemDef item, IReadOnlyDictionary<string, RoguelikeStatusDef> statuses, string prefix, List<string> issues)
        {
            RoguelikePotionDef potion = item.Potion;
            // Holy water is not drunk, so it has no numbers.
            bool isDrunk = item.Type == RoguelikeItemType.Potion && item.Activation?.Kind != RoguelikeActivationKind.RemoveCurse;
            if ((potion != null) != isDrunk)
                issues.Add(prefix + "a potion that is drunk needs the Potion block, and only such a potion may have it.");

            if (potion == null)
                return;

            if (potion.Heal != null && !RoguelikeDamage.TryParse(potion.Heal, out _, out string error))
                issues.Add(prefix + "Heal '" + potion.Heal + "' is wrong: " + error + ".");

            if (potion.CooldownCut < 0 || potion.CooldownCut > 100)
                issues.Add(prefix + "CooldownCut must be from 0 to 100.");

            if (potion.Status != null && !statuses.ContainsKey(potion.Status))
                issues.Add(prefix + "status '" + potion.Status + "' of the potion does not exist.");

            if (potion.Experience < 0)
                issues.Add(prefix + "Experience must not be negative.");

            if (potion.Heal == null && potion.CooldownCut == 0 && potion.Status == null && potion.Experience == 0)
                issues.Add(prefix + "the potion does nothing.");
        }

        public static void CheckAttack(RoguelikeWeaponDef weapon, string prefix, List<string> issues)
        {
            if (!RoguelikeDamage.TryParse(weapon.Damage, out _, out string error))
                issues.Add(prefix + "Damage '" + weapon.Damage + "' is wrong: " + error + ".");

            if (weapon.AttackStats.Count == 0)
                issues.Add(prefix + "AttackStats is empty.");

            foreach (RoguelikeStat stat in weapon.AttackStats)
            {
                if (!IsSet(stat))
                    issues.Add(prefix + "AttackStats has an unknown stat '" + stat + "'.");
            }

            if (weapon.Range < 1)
                issues.Add(prefix + "Range must be at least 1.");

            if (!IsSet(weapon.Kind))
                issues.Add(prefix + "Kind is missing or unknown.");

            if (weapon.Shot != null && Resources.Load<Texture2D>(weapon.Shot) == null)
                issues.Add(prefix + "Shot '" + weapon.Shot + "' was not found in Resources.");
        }

        private static void CheckPictures(RoguelikeItemDef item, string prefix, List<string> issues)
        {
            CheckSprite(item.Sprite, prefix + "Sprite", issues);
            bool isForHand = item.SlotTypes.Contains(RoguelikeSlotType.Hand);
            if (item.HandPrefab == null)
            {
                if (isForHand)
                    issues.Add(prefix + "an item for a hand needs HandPrefab.");

                return;
            }

            if (!isForHand)
                issues.Add(prefix + "only an item for a hand may have HandPrefab.");

            if (RoguelikeHandsView.LoadPrefab(item) == null)
                issues.Add(prefix + "HandPrefab '" + item.HandPrefab + "' was not found in Resources or its RoguelikeHeldItemView is not complete.");
        }

        private static void CheckSprite(string path, string field, List<string> issues)
        {
            if (string.IsNullOrEmpty(path) || Resources.Load<Sprite>(path) == null)
                issues.Add(field + " '" + path + "' was not found in Resources as a sprite.");
        }

        /// <summary>Numbers in JSON may give a value that the enum does not have.</summary>
        private static bool IsSet<T>(T value) where T : struct, Enum
        {
            return !value.Equals(default(T)) && Enum.IsDefined(typeof(T), value);
        }
    }
}
