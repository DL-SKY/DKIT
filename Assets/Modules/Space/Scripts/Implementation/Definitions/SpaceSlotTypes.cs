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

        public static bool Same(IReadOnlyList<SpaceSlotType> left, IReadOnlyList<SpaceSlotType> right)
        {
            if (left == null || right == null || left.Count != right.Count)
                return false;

            for (var i = 0; i < left.Count; i++)
            {
                if (!Allows(right, left[i]) || !Allows(left, right[i]))
                    return false;
            }

            return true;
        }

        public static List<SpaceSlotType> Copy(IReadOnlyList<SpaceSlotType> source)
        {
            var copy = new List<SpaceSlotType>();
            if (source == null)
                return copy;

            for (var i = 0; i < source.Count; i++)
                copy.Add(source[i]);

            return copy;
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
