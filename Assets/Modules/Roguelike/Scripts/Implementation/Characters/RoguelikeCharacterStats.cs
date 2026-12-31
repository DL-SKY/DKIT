using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Current numbers of a character with everything it wears. They are calculated and never saved.
    /// </summary>
    public sealed class RoguelikeCharacterStats
    {
        public RoguelikeStatsDef Stats;
        public int MaxHealth;
        public int ArmorClass;
        public int BackpackSize;
        public int BackpackUsed;

        /// <summary>Percent for a hit to be critical: the luck, the perks and the worn items together.</summary>
        public int CritChance;

        /// <summary>Percents that the perks and the worn items add to <see cref="RoguelikeItemDef.AmmoLeftChance"/>.</summary>
        public int AmmoLeftBonus;

        /// <summary>Worn items in the order of the race slots, each one once.</summary>
        public List<RoguelikeItemState> Equipped;

        /// <summary>Held weapons in the order of the race slots. A weapon without ammo for one shot does not count. Bare hands when there are none, so it is never empty.</summary>
        public List<RoguelikeWeaponStats> Weapons;

        /// <summary>Kinds of held weapons that have no ammo for one shot.</summary>
        public List<RoguelikeWeaponKind> EmptyWeaponKinds;

        /// <summary>Active skills in the order they were learned.</summary>
        public List<RoguelikeSkillStats> Skills;

        /// <summary>Skills of worn items in the order of the race slots. Two items may have the same skill.</summary>
        public List<RoguelikeSkillStats> ItemSkills;

        /// <summary>Everything that adds numbers: the perks and the properties of worn items. Two items may have the same property.</summary>
        public List<RoguelikeBonusDef> Bonuses;

        /// <summary>A worn item has a property the player does not know yet.</summary>
        public bool HasUnknown;

        /// <summary>Perks with a known definition.</summary>
        public List<RoguelikePerkDef> Perks;

        /// <summary>How many pieces of ammo the first weapon has left. Null when it needs no ammo.</summary>
        public int? AmmoLeft;

        /// <summary>The first weapon for a null uid. Null when the weapon is not held or has no ammo for a shot.</summary>
        public RoguelikeWeaponStats FindWeapon(string itemUid)
        {
            return itemUid == null ? Weapons[0] : Weapons.Find(weapon => weapon.ItemUid == itemUid);
        }

        /// <summary>Null when the character does not know the skill or does not wear the item.</summary>
        /// <param name="itemUid">Set for the skill of a worn item.</param>
        public RoguelikeSkillStats FindSkill(string skillId, string itemUid = null)
        {
            return (itemUid == null ? Skills : ItemSkills)
                .Find(skill => skill.Definition.Id == skillId && skill.ItemUid == itemUid);
        }
    }
}
