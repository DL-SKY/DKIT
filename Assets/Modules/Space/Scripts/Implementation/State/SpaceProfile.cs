using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;
using Modules.State.Scripts.Interfaces;

namespace Modules.Space.Scripts.Implementation.State
{
    public sealed class SpaceProfile : IStateData
    {
        public const string STARTER_HULL_ID = "Fighter";
        public const string STARTER_ENGINE_ID = "engine_default";
        public const string STARTER_WEAPON_ID = "laser_a";
        public const string STARTER_SHIELD_ID = "shield_s";
        public const string STARTER_AMMO_ID = "laser_battery";
        public const int STARTER_AMMO_COUNT = 48;

        public string ActiveShipId;
        public List<SpacePlayerShipState> Ships = new List<SpacePlayerShipState>();
        public List<SpaceSkillState> Skills = new List<SpaceSkillState>();
        public List<SpaceQueueState> Queues = new List<SpaceQueueState>();
        public List<SpaceQueueBoost> Boosts = new List<SpaceQueueBoost>();

        public SpacePlayerShipState ActiveShip()
        {
            var ships = Ships;
            if (ships == null || string.IsNullOrEmpty(ActiveShipId))
                return null;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship != null && ship.Id == ActiveShipId)
                    return ship;
            }

            return null;
        }

        public static bool TryDefinedSlot(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, int slotIndex, out SpaceHullSlotDef defined)
        {
            defined = null;
            if (definitions == null || ship == null || slotIndex < 0)
                return false;

            if (!definitions.TryGetHull(ship.HullId, out var hull) || hull == null || hull.Slots == null)
                return false;

            if (slotIndex >= hull.Slots.Count)
                return false;

            defined = hull.Slots[slotIndex];
            return defined != null;
        }
    }

    /// <summary>
    /// One hangar ship. <see cref="Id"/> is this instance. <see cref="HullId"/> is the hull def.
    /// <see cref="Name"/> is the player's label and is not read by flight.
    /// </summary>
    public sealed class SpacePlayerShipState
    {
        public string Id;
        public string Name;
        public string HullId;

        /// <summary>
        /// The hull was lost in a sector. Current shield and hull points are not stored.
        /// A destroyed ship is not selected as <see cref="SpaceProfile.ActiveShipId"/>.
        /// </summary>
        public bool Destroyed;
        public List<SpacePlayerShipSlot> Slots = new List<SpacePlayerShipSlot>();

        /// <summary>
        /// Occupied cargo cells. Null means the starter stack has not been seeded yet.
        /// An empty list is a hold with nothing in it. Capacity is the hull cell count after cargo perks, rounded up.
        /// </summary>
        public List<SpaceCargoStack> Cargo;
    }

    /// <summary>
    /// One known skill. <see cref="Level"/> 0 is visible and untrained. A missing row means the skill was not granted.
    /// </summary>
    public sealed class SpaceSkillState
    {
        public string SkillId;
        public int Level;
    }

    /// <summary>
    /// One fitted module. The socket is the hull slot at the same index. An empty <see cref="ModuleId"/> means the socket is free.
    /// <see cref="ItemId"/> and <see cref="Count"/> are the consumable already inside that module, not the cargo.
    /// An empty <see cref="ItemId"/> or a <see cref="Count"/> of zero means the module holds nothing.
    /// </summary>
    public sealed class SpacePlayerShipSlot
    {
        public string ModuleId;
        public string ItemId;
        public int Count;
    }
}
