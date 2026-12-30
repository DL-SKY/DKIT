namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// What a square button of a skill or of a worn item shows.
    /// </summary>
    public readonly struct RoguelikeActionInfo
    {
        /// <summary>Id of the skill or uid of the item.</summary>
        public readonly string Id;

        /// <summary>Path of the picture in Resources.</summary>
        public readonly string Sprite;

        /// <summary>Small number in the corner. Null when there is nothing to count.</summary>
        public readonly int? Count;

        /// <summary>Turns till the skill is ready, over the picture. Zero when it is ready.</summary>
        public readonly int TurnsLeft;
        public readonly bool CanUse;

        public RoguelikeActionInfo(string id, string sprite, int? count, int turnsLeft, bool canUse)
        {
            Id = id;
            Sprite = sprite;
            Count = count;
            TurnsLeft = turnsLeft;
            CanUse = canUse;
        }
    }
}
