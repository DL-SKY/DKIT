namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the player asks the hero to do. Steps keep the look direction. A step forward into an enemy is an attack.
    /// </summary>
    public enum RoguelikeHeroCommand
    {
        StepForward,
        StepRight,
        StepBack,
        StepLeft,
        TurnRight,
        TurnLeft,
        Attack,
        Wait,

        /// <summary>Opens a secret wall in front of the hero.</summary>
        OpenWall,
        UseSkill,

        /// <summary>Hides behind the shield till the end of the turn.</summary>
        Guard,

        /// <summary>Drinks a potion.</summary>
        UseItem,

        /// <summary>Puts on an item from the backpack.</summary>
        Equip,

        /// <summary>Moves a worn item to the backpack.</summary>
        TakeOff,

        /// <summary>Reads a scroll over another item. The item is the one to learn, not the scroll.</summary>
        Identify,

        /// <summary>Pours holy water over another item. The item is the cursed one, not the water.</summary>
        RemoveCurse,

        /// <summary>Reads a scroll of return. Spends a turn, then the hero goes home if still alive.</summary>
        Return,
    }
}
