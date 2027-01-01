namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    public enum RoguelikeHeroMoveKind
    {
        /// <summary>The way is closed. Nothing has changed and no turn is spent.</summary>
        Blocked,

        /// <summary>Spends a turn.</summary>
        Step,

        /// <summary>Does not spend a turn.</summary>
        Turn,

        /// <summary>Hits an enemy with the weapon. Spends a turn.</summary>
        Attack,

        /// <summary>Spends a turn.</summary>
        Wait,

        /// <summary>Opens a secret wall. Spends a turn.</summary>
        OpenWall,

        /// <summary>Spends a turn.</summary>
        UseSkill,

        /// <summary>Hides behind the shield. Spends a turn.</summary>
        Guard,

        /// <summary>Drinks a potion. Spends a turn.</summary>
        UseItem,

        /// <summary>Spends a turn.</summary>
        Equip,

        /// <summary>Spends a turn.</summary>
        TakeOff,

        /// <summary>Reads a scroll over an item with unknown properties. Spends a turn.</summary>
        Identify,

        /// <summary>Pours holy water over an item that is known to be cursed. Spends a turn.</summary>
        RemoveCurse,

        /// <summary>Reads a scroll of return. Spends a turn.</summary>
        Return,
    }
}
