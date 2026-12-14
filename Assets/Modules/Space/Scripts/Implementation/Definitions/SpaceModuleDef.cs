using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One piece of fitted equipment. The file name is the id.
    /// An engine lists the slot sizes it can be fitted to. A missing size forbids that slot.
    /// A module without size rows allows only slots of its own <see cref="SizeType"/>.
    /// </summary>
    public sealed class SpaceModuleDef : AbstractDefinition
    {
        public string Name;
        public string Description;
        public string IconResourcesPath;
        public SpaceSlotType SlotType;

        /// <summary>
        /// Hit points of this shield. Other slot types ignore it. A ship uses the one fitted shield, not a sum.
        /// </summary>
        public float ShieldPoints;

        /// <summary>
        /// Milliseconds after shield damage before recharge starts. Read for <see cref="SpaceSlotType.Shield"/> only.
        /// </summary>
        public long RechargeDelayMs;

        /// <summary>
        /// Shield points restored each second after <see cref="RechargeDelayMs"/>. Read for shields only.
        /// </summary>
        public float RechargePointsPerSecond;

        /// <summary>
        /// Perks granted while this module is fitted. Hull perks and skill perks use the same stats.
        /// </summary>
        public List<string> PerkIds;

        /// <summary>
        /// Incoming damage modifiers. Empty or missing adds nothing.
        /// On a shield, <see cref="SpaceDefenseLayer.None"/> means the shield layer. On any other module, None names no layer.
        /// </summary>
        public List<SpaceDamageModifier> DamageModifiers;

        /// <summary>
        /// Charge kind this weapon chambers. Read for <see cref="SpaceSlotType.Weapon"/> only.
        /// </summary>
        public SpaceAmmoType AmmoType;

        /// <summary>
        /// Chamber size. The charge's own <see cref="SpaceAmmoDef.SizeType"/> must match. Not the target hull size.
        /// </summary>
        public SpaceSizeType AmmoSize;

        /// <summary>
        /// Shots before a reload. Read for weapons.
        /// </summary>
        public int MagazineCount;

        /// <summary>
        /// Reload duration in milliseconds. Read for weapons.
        /// </summary>
        public long ReloadMs;

        /// <summary>
        /// Critical hit chance in thousandths. 1000 is 100%. Read for weapons. A hit rolls this. A critical hit deals double damage.
        /// </summary>
        public int CritChanceMilli;
        public List<string> CommandIds;
        public SpaceSizeType SizeType;
        public List<SpaceModuleSizeParameters> SizeParameters;

        /// <summary>
        /// Most copies of this module that share one cargo cell. Values below 1 are treated as 1.
        /// </summary>
        public int MaxStack;

        public bool TryGetSizeParameters(SpaceSizeType sizeType, out SpaceModuleSizeParameters parameters)
        {
            parameters = null;
            if (SizeParameters == null)
                return false;

            for (var i = 0; i < SizeParameters.Count; i++)
            {
                var row = SizeParameters[i];
                if (row == null || row.SizeType != sizeType)
                    continue;

                parameters = row;
                return true;
            }

            return false;
        }

        public bool AllowsSlotSize(SpaceSizeType slotSize)
        {
            if (HasSizeRows())
            {
                if (CountSize(slotSize) != 1 || !TryGetSizeParameters(slotSize, out var row) || row == null)
                    return false;

                return SlotType != SpaceSlotType.Engine || row.IsUsable();
            }

            return SizeType == slotSize;
        }

        public bool IsUsable()
        {
            if (SizeParameters != null)
            {
                var seen = new HashSet<SpaceSizeType>();
                for (var i = 0; i < SizeParameters.Count; i++)
                {
                    var row = SizeParameters[i];
                    if (row == null || !seen.Add(row.SizeType))
                        return false;

                    if (SlotType == SpaceSlotType.Engine && !row.IsUsable())
                        return false;
                }
            }

            if (SlotType == SpaceSlotType.Engine && !HasSizeRows())
                return false;

            return true;
        }

        private bool HasSizeRows()
        {
            if (SizeParameters == null)
                return false;

            for (var i = 0; i < SizeParameters.Count; i++)
            {
                if (SizeParameters[i] != null)
                    return true;
            }

            return false;
        }

        private int CountSize(SpaceSizeType sizeType)
        {
            var count = 0;
            for (var i = 0; i < SizeParameters.Count; i++)
            {
                if (SizeParameters[i] != null && SizeParameters[i].SizeType == sizeType)
                    count++;
            }

            return count;
        }
    }
}
