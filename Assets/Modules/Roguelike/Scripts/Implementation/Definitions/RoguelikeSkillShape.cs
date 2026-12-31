namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>Whom a skill hits.</summary>
    public enum RoguelikeSkillShape
    {
        // Zero value means the JSON record does not set the shape.
        None = 0,

        /// <summary>One chosen enemy, the same way as an attack with a weapon.</summary>
        Target = 1,

        /// <summary>Every enemy straight ahead, up to a wall.</summary>
        Line = 2,

        /// <summary>Three cells side by side right in front of the hero.</summary>
        FrontRow = 3,

        /// <summary>Every enemy in the eight cells around the hero, except for a diagonal closed by a corner.</summary>
        Around = 4,

        /// <summary>Hits nobody: the hero moves to the farthest free cell straight ahead, enemies do not stop it.</summary>
        Leap = 5,

        /// <summary>Hits nobody: the hero heals or gets a status.</summary>
        Self = 6,

        /// <summary>One chosen enemy and everybody in the four cells beside it, except for the hero.</summary>
        Burst = 7,
    }
}
