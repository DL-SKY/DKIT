using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Turns a saved character and the definitions into the numbers used by the game.
    /// </summary>
    public sealed class RoguelikeCharacterCalculator
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeCharacterCalculator(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>
        /// Null when the class or the race no longer exists. A lost item gives nothing and does not break the character.
        /// </summary>
        public RoguelikeCharacterStats Calculate(RoguelikeCharacterState character)
        {
            return Calculate(character, false);
        }

        /// <summary>
        /// The same without the properties the player does not know: only these numbers may be shown while <see cref="RoguelikeCharacterStats.HasUnknown"/>.
        /// </summary>
        public RoguelikeCharacterStats CalculateKnown(RoguelikeCharacterState character)
        {
            return Calculate(character, true);
        }

        private RoguelikeCharacterStats Calculate(RoguelikeCharacterState character, bool isOnlyKnown)
        {
            if (character == null
                || !TryGet(_definitions.Classes, character.ClassId, out RoguelikeClassDef characterClass)
                || !TryGet(_definitions.Races, character.RaceId, out RoguelikeRaceDef race))
                return null;

            // Only slots of the race count: an item in a slot that no longer exists is in the backpack.
            // A two-handed item is in two slots but counts once.
            List<RoguelikeItemState> equipped = race.Slots
                .Where(slot => slot != null)
                .Select(slot => character.FindEquipped(slot.Id))
                .Where(item => item != null)
                .Distinct()
                .ToList();
            List<RoguelikePerkDef> perks = race.Perks.Union(character.Perks)
                .Select(perkId => TryGet(_definitions.Perks, perkId, out RoguelikePerkDef perk) ? perk : null)
                .Where(perk => perk != null)
                .ToList();
            List<RoguelikeBonusDef> bonuses = perks
                .Concat<RoguelikeBonusDef>(equipped
                    .SelectMany(item => RoguelikeItemProperties.Find(item, _definitions))
                    .Where(property => property.State.IsKnown || !isOnlyKnown)
                    .Select(property => property.Definition))
                .Concat(equipped.SelectMany(FindConstantProperties))
                .ToList();
            RoguelikeStatsDef stats = GetStats(character, characterClass, bonuses);
            RoguelikeCharacterStats result = new RoguelikeCharacterStats
            {
                Stats = stats,
                Perks = perks,
                Bonuses = bonuses,
                HasUnknown = equipped.Exists(item => RoguelikeItemProperties.HasUnknown(item, _definitions)),
                MaxHealth = Math.Max(
                    characterClass.MaxHealth
                    + characterClass.HealthPerLevel * (character.Level - 1)
                    + bonuses.Sum(bonus => bonus.MaxHealth)
                    + perks.Sum(perk => perk.AdditionalHealthPerLevel) * character.Level, 1),
                ArmorClass = characterClass.BaseArmorClass + stats.Dexterity + bonuses.Sum(bonus => bonus.ArmorClass),
                BackpackSize = Math.Max(_definitions.Rules.GetBackpackSize(stats.Strength) + bonuses.Sum(bonus => bonus.BackpackSlots), 0),
                BackpackUsed = character.Items.Count - equipped.Count,
                CritChance = _definitions.Rules.GetCritChance(stats.Luck) + bonuses.Sum(bonus => bonus.CritChance),
                AmmoLeftBonus = bonuses.Sum(bonus => bonus.AmmoLeftChance),
                Equipped = equipped,
                Weapons = new List<RoguelikeWeaponStats>(),
                EmptyWeaponKinds = new List<RoguelikeWeaponKind>(),
            };

            foreach (RoguelikeItemState item in equipped)
            {
                if (!TryGet(_definitions.Items, item.ItemId, out RoguelikeItemDef definition))
                    continue;

                result.ArmorClass += definition.ArmorClass;
                if (definition.Weapon != null)
                    AddWeapon(result, character, definition.Weapon, item.Uid, definition.Id);
            }

            if (result.Weapons.Count == 0)
                AddWeapon(result, character, _definitions.Rules.Unarmed, null, null);

            string ammo = result.Weapons[0].Ammo;
            result.AmmoLeft = ammo == null ? (int?)null : character.CountItems(ammo);
            result.Skills = characterClass.Skills.Union(race.Skills).Union(character.Skills)
                .Select(skillId => TryGet(_definitions.Skills, skillId, out RoguelikeSkillDef skill) ? CreateSkill(result, character, skill) : null)
                .Where(skill => skill != null)
                .ToList();
            result.ItemSkills = equipped.Select(item => CreateItemSkill(result, character, item)).Where(skill => skill != null).ToList();
            return result;
        }

        private static RoguelikeStatsDef GetStats(RoguelikeCharacterState character, RoguelikeClassDef characterClass, List<RoguelikeBonusDef> bonuses)
        {
            RoguelikeStatsDef stats = new RoguelikeStatsDef();
            stats.Add(characterClass.Stats);
            foreach (RoguelikeBonusDef bonus in bonuses)
                stats.Add(bonus.Stats);

            foreach (KeyValuePair<RoguelikeStat, int> chosen in character.StatBonuses)
                stats.Add(chosen.Key, chosen.Value);

            return stats;
        }

        // Empty when the item is lost.
        private IEnumerable<RoguelikePropertyDef> FindConstantProperties(RoguelikeItemState item)
        {
            return TryGet(_definitions.Items, item.ItemId, out RoguelikeItemDef definition)
                ? RoguelikeItemProperties.FindConstant(definition, _definitions)
                : Enumerable.Empty<RoguelikePropertyDef>();
        }

        // Null when the item has no skill.
        private RoguelikeSkillStats CreateItemSkill(RoguelikeCharacterStats result, RoguelikeCharacterState character, RoguelikeItemState item)
        {
            if (!TryGet(_definitions.Items, item.ItemId, out RoguelikeItemDef definition)
                || definition.Activation?.Kind != RoguelikeActivationKind.Skill
                || !TryGet(_definitions.Skills, definition.Activation.Skill, out RoguelikeSkillDef skill))
                return null;

            RoguelikeSkillStats stats = CreateSkill(result, character, skill);
            if (stats == null)
                return null;

            stats.ItemUid = item.Uid;
            stats.Cooldown = definition.Activation.Cooldown;
            return stats;
        }

        // Null when the damage is wrong: the skill disappears, the character stays.
        private RoguelikeSkillStats CreateSkill(RoguelikeCharacterStats result, RoguelikeCharacterState character, RoguelikeSkillDef skill)
        {
            RoguelikeWeaponStats fittingWeapon = result.Weapons.Find(item => skill.WeaponKinds.Count == 0 || skill.WeaponKinds.Contains(item.Kind));
            RoguelikeWeaponStats weapon = fittingWeapon ?? result.Weapons[0];
            RoguelikeSkillStats stats = new RoguelikeSkillStats
            {
                Definition = skill,
                Cooldown = _definitions.Rules.GetCooldown(skill.Cooldown, result.Bonuses.Sum(bonus => bonus.CooldownCut)),
                AttackBonus = weapon.AttackBonus,
                Damage = weapon.Damage,
                Ammo = weapon.Ammo,
                AmmoPerShot = weapon.AmmoPerShot,
                WeaponUid = weapon.ItemUid,
                IsWeaponRight = fittingWeapon != null,
            };
            stats.HasAmmo = fittingWeapon != null || !result.EmptyWeaponKinds.Exists(skill.WeaponKinds.Contains);
            if (skill.Damage == null)
                return stats;

            if (!RoguelikeDamage.TryParse(skill.Damage, out RoguelikeDamage damage, out string error))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Damage of the skill '{skill.Id}' is wrong: {error}.");
                return null;
            }

            stats.Damage = damage;
            stats.AttackBonus = GetBestStat(result, skill.AttackStats);
            stats.Ammo = skill.AmmoPerShot == 0 ? null : weapon.Ammo;
            stats.AmmoPerShot = stats.Ammo == null ? 0 : skill.AmmoPerShot;
            stats.HasAmmo &= stats.Ammo == null || character.CountItems(stats.Ammo) >= stats.AmmoPerShot;
            return stats;
        }

        private static int GetBestStat(RoguelikeCharacterStats result, List<RoguelikeStat> stats)
        {
            return stats.Count == 0 ? 0 : stats.Max(stat => result.Stats.Get(stat));
        }

        private static void AddWeapon(
            RoguelikeCharacterStats result, RoguelikeCharacterState character, RoguelikeWeaponDef weapon, string uid, string itemId)
        {
            if (!RoguelikeDamage.TryParse(weapon.Damage, out RoguelikeDamage damage, out string error))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Damage of '{itemId}' is wrong: {error}.");
                return;
            }

            if (weapon.Ammo != null && character.CountItems(weapon.Ammo) < weapon.AmmoPerShot)
            {
                result.EmptyWeaponKinds.Add(weapon.Kind);
                return;
            }

            result.Weapons.Add(new RoguelikeWeaponStats
            {
                ItemUid = uid,
                ItemId = itemId,
                AttackBonus = GetBestStat(result, weapon.AttackStats),
                Kind = weapon.Kind,
                Ammo = weapon.Ammo,
                AmmoPerShot = weapon.AmmoPerShot,
                Shot = weapon.Shot,
                Range = weapon.Range,
                Damage = damage,
                Paired = weapon.Paired,
            });
        }

        // A dictionary throws on a null key, and a broken save may have one.
        private static bool TryGet<T>(IReadOnlyDictionary<string, T> definitions, string id, out T definition)
        {
            definition = default;
            return id != null && definitions.TryGetValue(id, out definition);
        }
    }
}
