namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// What using an item does. In a raid it always spends a turn.
    /// </summary>
    public enum RoguelikeActivationKind
    {
        // Zero value means the JSON record does not set the kind.
        None = 0,

        /// <summary>Attacks with the numbers of the Weapon block.</summary>
        Attack = 1,

        /// <summary>Adds armor class while the enemies answer.</summary>
        Guard = 2,

        /// <summary>Drinks a potion with the numbers of the Potion block.</summary>
        Drink = 3,

        /// <summary>Uses a skill of the worn item, whoever wears it.</summary>
        Skill = 4,

        /// <summary>Reads a scroll that makes all properties of another item known.</summary>
        Identify = 5,

        /// <summary>Pours holy water over another item: its curse goes away. Such a potion has no Potion block.</summary>
        RemoveCurse = 6,

        /// <summary>Reads a scroll that takes the living hero home after the enemies answer.</summary>
        Return = 7,
    }
}
