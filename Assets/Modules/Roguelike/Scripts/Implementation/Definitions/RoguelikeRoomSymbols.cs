namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Symbols of <see cref="RoguelikeRoomDef.Rows"/>.
    /// </summary>
    public static class RoguelikeRoomSymbols
    {
        public const char VOID = ' ';
        public const char WALL = '#';
        public const char FLOOR = '.';
        public const char REQUIRED_PASSAGE = '+';
        public const char POSSIBLE_PASSAGE = '?';
        public const char SECRET_WALL = 'S';
        public const char TRAP = '^';
        public const char ENEMY = 'e';
        public const char ITEM = 'i';
        public const char CHEST = 'c';
        public const char NPC = 'n';
        public const char QUEST = 'q';
        public const char ENTRANCE = '<';
        public const char DESCENT = '>';

        public static bool IsKnown(char symbol)
        {
            return symbol == VOID
                || symbol == WALL
                || symbol == SECRET_WALL
                || IsPassage(symbol)
                || IsFloor(symbol);
        }

        public static bool IsPassage(char symbol)
        {
            return symbol == REQUIRED_PASSAGE || symbol == POSSIBLE_PASSAGE;
        }

        /// <summary>
        /// Floor cells, including the ones that may hold content. Passages and secret walls are not floor.
        /// </summary>
        public static bool IsFloor(char symbol)
        {
            switch (symbol)
            {
                case FLOOR:
                case TRAP:
                case ENEMY:
                case ITEM:
                case CHEST:
                case NPC:
                case QUEST:
                case ENTRANCE:
                case DESCENT:
                    return true;
                default:
                    return false;
            }
        }
    }
}
