using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Rotations and mirrored versions of a rectangular room matrix. Source rows are never changed.
    /// </summary>
    public static class RoguelikeRoomTransforms
    {
        private const int ROTATION_COUNT = 4;

        /// <summary>
        /// Up to 8 variants without repeats, the original goes first. A locked room has only the original.
        /// </summary>
        public static List<List<string>> GetVariants(IReadOnlyList<string> rows, bool isTransformLocked)
        {
            List<List<string>> variants = new List<List<string>>();
            List<string> original = new List<string>(rows);
            if (isTransformLocked)
            {
                variants.Add(original);
                return variants;
            }

            HashSet<string> found = new HashSet<string>();
            AddRotations(original, variants, found);
            AddRotations(Mirror(original), variants, found);
            return variants;
        }

        public static List<string> RotateClockwise(IReadOnlyList<string> rows)
        {
            int height = rows.Count;
            int width = height == 0 ? 0 : rows[0].Length;
            List<string> result = new List<string>(width);
            for (int row = 0; row < width; row++)
            {
                char[] cells = new char[height];
                for (int column = 0; column < height; column++)
                    cells[column] = rows[height - 1 - column][row];

                result.Add(new string(cells));
            }

            return result;
        }

        /// <summary>Swaps left and right.</summary>
        public static List<string> Mirror(IReadOnlyList<string> rows)
        {
            List<string> result = new List<string>(rows.Count);
            for (int row = 0; row < rows.Count; row++)
            {
                char[] cells = rows[row].ToCharArray();
                System.Array.Reverse(cells);
                result.Add(new string(cells));
            }

            return result;
        }

        private static void AddRotations(List<string> rows, List<List<string>> variants, HashSet<string> found)
        {
            List<string> current = rows;
            for (int i = 0; i < ROTATION_COUNT; i++)
            {
                if (found.Add(string.Join("\n", current)))
                    variants.Add(current);

                current = RotateClockwise(current);
            }
        }
    }
}
