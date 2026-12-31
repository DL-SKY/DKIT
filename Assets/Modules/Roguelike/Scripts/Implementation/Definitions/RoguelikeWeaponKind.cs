namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>Skills ask for a kind of weapon.</summary>
    public enum RoguelikeWeaponKind
    {
        // Zero value means the JSON record does not set the kind.
        None = 0,
        Melee = 1,
        Bow = 2,
        Staff = 3,
        Bomb = 4,
        Wand = 5,
    }
}
