namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Which hit-point layer a module's damage modifier applies to.
    /// <see cref="None"/> on a shield module means <see cref="Shield"/>. On any other module it names no layer.
    /// Hull modifiers do not use this value: the hull list is always the hull layer.
    /// </summary>
    public enum SpaceDefenseLayer
    {
        None,
        Shield,
        Hull
    }
}
