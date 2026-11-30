using System.Collections.Generic;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// A hull socket lists every module type it accepts. A module still has one type.
    /// </summary>
    public static class SpaceSlotTypes
    {
        public static bool Allows(IReadOnlyList<SpaceSlotType> slotTypes, SpaceSlotType moduleType)
        {
            if (slotTypes == null)
                return false;

            for (var i = 0; i < slotTypes.Count; i++)
            {
                if (slotTypes[i] == moduleType)
                    return true;
            }

            return false;
        }

        public static string Format(IReadOnlyList<SpaceSlotType> slotTypes)
        {
            if (slotTypes == null || slotTypes.Count == 0)
                return "—";

            var text = slotTypes[0].ToString();
            for (var i = 1; i < slotTypes.Count; i++)
                text += ", " + slotTypes[i];

            return text;
        }
    }
}
