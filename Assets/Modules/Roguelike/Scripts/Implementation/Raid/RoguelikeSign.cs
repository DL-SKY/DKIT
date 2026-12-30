namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Icon of a status or of another state of a creature, with an explanation for the player.
    /// </summary>
    public readonly struct RoguelikeSign
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Text;

        /// <summary>Path of the icon in Resources.</summary>
        public readonly string Sprite;

        /// <summary>Null when the state has no term.</summary>
        public readonly int? TurnsLeft;

        /// <summary>False when the sign is only for the window of the enemy.</summary>
        public readonly bool IsOverHead;

        public RoguelikeSign(string id, string name, string text, string sprite, int? turnsLeft = null, bool isOverHead = true)
        {
            Id = id;
            Name = name;
            Text = text;
            Sprite = sprite;
            TurnsLeft = turnsLeft;
            IsOverHead = isOverHead;
        }
    }
}
