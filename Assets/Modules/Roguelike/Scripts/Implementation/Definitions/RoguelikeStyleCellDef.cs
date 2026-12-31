namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Look of one map symbol. All paths are from a Resources folder, without an extension.
    /// </summary>
    public sealed class RoguelikeStyleCellDef
    {
        /// <summary>
        /// Strip of square tiles. It covers the wall, the floor of a floor cell, the door of a passage
        /// or the inner sides of the way out and the way down.
        /// </summary>
        public string Texture;

        /// <summary>Ceiling above the cell.</summary>
        public string CeilingTexture;

        /// <summary>Prefab placed on the floor in the middle of the cell. Replaces the built-in door, way out or way down.</summary>
        public string Object;

        /// <summary>
        /// Strip of square tiles for the sticks of the ladder, only for the way out and the way down. Without it there is no ladder.
        /// </summary>
        public string LadderTexture;
    }
}
