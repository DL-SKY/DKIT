namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// What the player must notice about an item without opening its description.
    /// </summary>
    public enum RoguelikeItemMark
    {
        None,

        /// <summary>It has unknown properties.</summary>
        Unknown,

        /// <summary>It is known to be cursed.</summary>
        Cursed,
    }
}
