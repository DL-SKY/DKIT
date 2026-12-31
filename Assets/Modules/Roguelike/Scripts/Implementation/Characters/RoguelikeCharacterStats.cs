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

        /// <summary>Percent for a spent piece of ammo to stay near the target: the rules and the perks together.</summary>
        public int AmmoLeftChance;

        /// <summary>Worn items in the order of the race slots, each one once.</summary>
        public List<RoguelikeItemState> Equipped;

        /// <summary>Held weapons in the order of the race slots. A weapon without ammo for one shot does not count. Bare hands when there are none, so it is never empty.</summary>
        public List<RoguelikeWeaponStats> Weapons;

        /// <summary>Active skills in the order they were learned.</summary>
        public List<RoguelikeSkillStats> Skills;

        /// <summary>Skills of worn items in the order of the race slots. Two items may have the same skill.</summary>
        public List<RoguelikeSkillStats> ItemSkills;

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
