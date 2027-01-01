namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    public enum RoguelikeItemType
    {
        // Zero value means the JSON record does not set the type.
        None = 0,
        Weapon = 1,
        Shield = 2,
        Armor = 3,

        /// <summary>Is not worn, the weapon takes it from the backpack.</summary>
        Ammo = 4,

        /// <summary>Is drunk from the backpack or poured over another item.</summary>
        Potion = 5,

        /// <summary>Goes to the purse and takes no cell of the backpack.</summary>
        Gold = 6,

        /// <summary>Is read from the backpack: identification or return home.</summary>
        Scroll = 7,
        Helmet = 8,
        Boots = 9,
        Ring = 10,

        /// <summary>Goal of a raid quest. It goes to the backpack and is not used.</summary>
        Artifact = 11,
    }
}
