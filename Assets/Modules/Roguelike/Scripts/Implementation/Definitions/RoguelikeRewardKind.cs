namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>What a new level of a character gives.</summary>
    public enum RoguelikeRewardKind
    {
        // Zero value means the JSON record does not set the kind.
        None = 0,

        /// <summary>The player takes one of several random perks.</summary>
        PerkChoice = 1,

        /// <summary>The player adds a point to one of the stats.</summary>
        StatChoice = 2,

        /// <summary>A certain perk. Someone who already has it chooses another one.</summary>
        Perk = 3,

        /// <summary>A certain active skill.</summary>
        Skill = 4,
    }
}
