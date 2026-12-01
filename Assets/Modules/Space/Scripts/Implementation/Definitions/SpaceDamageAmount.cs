namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Raw damage of one type on a charge, before layer modifiers and before the target-size multiplier.
    /// </summary>
    public sealed class SpaceDamageAmount
    {
        public SpaceDamageType Type;
        public float Amount;
    }
}
