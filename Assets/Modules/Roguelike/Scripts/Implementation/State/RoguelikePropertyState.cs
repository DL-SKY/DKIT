namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Property of one certain item.
    /// </summary>
    public sealed class RoguelikePropertyState
    {
        /// <summary>Id of the property definition.</summary>
        public string Id;

        /// <summary>The player sees what it is. An unknown one works in the same way.</summary>
        public bool IsKnown;
    }
}
