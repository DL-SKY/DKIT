namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// How a marker stands toward the player. A craft copies its own value onto the hull. A hull without one stays <see cref="Neutral"/>.
    /// </summary>
    public enum SpaceRelation
    {
        Player,
        Ally,
        Enemy,
        Neutral
    }
}
