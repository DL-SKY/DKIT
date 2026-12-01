namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Signed thousandths applied to one incoming damage type. 0 is neutral.
    /// Positive increases damage taken. Negative reduces it. -1000 stops that type on this layer.
    /// </summary>
    public sealed class SpaceDamageModifier
    {
        public SpaceDamageType Type;
        public int DeltaMilli;
        public SpaceDefenseLayer Layer;
    }
}
