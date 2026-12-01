using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Occupied cargo cells of one ship. Empty cells are not stored.
    /// How many cells the ship has is the hull <see cref="SpaceHullDef.CargoCells"/> after cargo perks, rounded down.
    /// </summary>
    public static class SpaceCargo
    {
        public static int Capacity(SpaceDefinitionsManager definitions, SpaceProfile profile, SpacePlayerShipState ship)
        {
            if (definitions == null || ship == null)
                return 0;

            var stats = SpaceFittedStats.Build(definitions, profile, ship);
            return SpacePerkMath.FloorCells(stats.CargoCells.Base, stats.CargoCells.Absolute, stats.CargoCells.Milli);
        }

        public static int MaxStack(SpaceDefinitionsManager definitions, SpaceCargoItemType itemType, string defId)
        {
            var value = 1;
            if (itemType == SpaceCargoItemType.Ammo && definitions != null && definitions.TryGetAmmo(defId, out var ammo) && ammo != null)
                value = ammo.MaxStack;
            else if (itemType == SpaceCargoItemType.Module && definitions != null && definitions.TryGetModule(defId, out var module) && module != null)
                value = module.MaxStack;

            return value < 1 ? 1 : value;
        }

        public static bool Exists(SpaceDefinitionsManager definitions, SpaceCargoItemType itemType, string defId)
        {
            if (definitions == null || string.IsNullOrEmpty(defId))
                return false;

            if (itemType == SpaceCargoItemType.Ammo)
                return definitions.TryGetAmmo(defId, out var ammo) && ammo != null;

            if (itemType == SpaceCargoItemType.Module)
                return definitions.TryGetModule(defId, out var module) && module != null;

            return false;
        }

        public static int Room(SpaceDefinitionsManager definitions, SpaceProfile profile, SpacePlayerShipState ship, SpaceCargoItemType itemType, string defId)
        {
            if (!Exists(definitions, itemType, defId))
                return 0;

            var maxStack = MaxStack(definitions, itemType, defId);
            var room = 0;
            var cargo = ship != null ? ship.Cargo : null;
            if (cargo != null)
            {
                for (var i = 0; i < cargo.Count; i++)
                {
                    var stack = cargo[i];
                    if (stack == null || stack.ItemType != itemType || stack.DefId != defId || stack.Count >= maxStack)
                        continue;

                    room += maxStack - stack.Count;
                }
            }

            var occupied = cargo != null ? cargo.Count : 0;
            var freeCells = Capacity(definitions, profile, ship) - occupied;
            if (freeCells > 0)
                room += freeCells * maxStack;

            return room > 0 ? room : 0;
        }

        public static bool TryAdd(SpacePlayerShipState ship, SpaceProfile profile, SpaceDefinitionsManager definitions, SpaceCargoItemType itemType, string defId, int count, out int accepted)
        {
            accepted = 0;
            if (ship == null || count <= 0 || !Exists(definitions, itemType, defId))
                return false;

            if (ship.Cargo == null)
                ship.Cargo = new List<SpaceCargoStack>();

            var maxStack = MaxStack(definitions, itemType, defId);
            var capacity = Capacity(definitions, profile, ship);
            var left = count;
            for (var i = 0; i < ship.Cargo.Count && left > 0; i++)
            {
                var stack = ship.Cargo[i];
                if (stack == null || stack.ItemType != itemType || stack.DefId != defId || stack.Count >= maxStack)
                    continue;

                var moved = maxStack - stack.Count;
                if (moved > left)
                    moved = left;

                stack.Count += moved;
                left -= moved;
            }

            while (left > 0 && ship.Cargo.Count < capacity)
            {
                var moved = left < maxStack ? left : maxStack;
                ship.Cargo.Add(new SpaceCargoStack
                {
                    ItemType = itemType,
                    DefId = defId,
                    Count = moved
                });
                left -= moved;
            }

            accepted = count - left;
            return accepted > 0;
        }

        public static bool TryRemoveAt(SpacePlayerShipState ship, int cellIndex, int count, out int removed)
        {
            removed = 0;
            var cargo = ship != null ? ship.Cargo : null;
            if (cargo == null || cellIndex < 0 || cellIndex >= cargo.Count || count <= 0)
                return false;

            var stack = cargo[cellIndex];
            if (stack == null || stack.Count <= 0 || count > stack.Count)
                return false;

            stack.Count -= count;
            removed = count;
            if (stack.Count <= 0)
                cargo.RemoveAt(cellIndex);

            return true;
        }

        public static bool HasAmmo(SpacePlayerShipState ship, SpaceDefinitionsManager definitions, string preferredId, SpaceAmmoType ammoType, SpaceSizeType ammoSize)
        {
            return FindAmmo(ship, definitions, preferredId, ammoType, ammoSize) >= 0;
        }

        public static bool TryTakeAmmo(
            SpacePlayerShipState ship,
            SpaceDefinitionsManager definitions,
            string preferredId,
            SpaceAmmoType ammoType,
            SpaceSizeType ammoSize,
            int maxCount,
            out string defId,
            out int taken)
        {
            defId = null;
            taken = 0;
            if (maxCount <= 0)
                return false;

            var index = FindAmmo(ship, definitions, preferredId, ammoType, ammoSize);
            var cargo = ship != null ? ship.Cargo : null;
            if (index < 0 || cargo == null)
                return false;

            var stack = cargo[index];
            var count = stack.Count < maxCount ? stack.Count : maxCount;
            if (!TryRemoveAt(ship, index, count, out taken))
                return false;

            defId = stack.DefId;
            return taken > 0;
        }

        private static int FindAmmo(SpacePlayerShipState ship, SpaceDefinitionsManager definitions, string preferredId, SpaceAmmoType ammoType, SpaceSizeType ammoSize)
        {
            var cargo = ship != null ? ship.Cargo : null;
            if (cargo == null)
                return -1;

            if (!string.IsNullOrEmpty(preferredId))
            {
                for (var i = 0; i < cargo.Count; i++)
                {
                    var stack = cargo[i];
                    if (stack == null || stack.DefId != preferredId)
                        continue;

                    if (Matches(definitions, stack, ammoType, ammoSize))
                        return i;
                }
            }

            for (var i = 0; i < cargo.Count; i++)
            {
                if (Matches(definitions, cargo[i], ammoType, ammoSize))
                    return i;
            }

            return -1;
        }

        private static bool Matches(SpaceDefinitionsManager definitions, SpaceCargoStack stack, SpaceAmmoType ammoType, SpaceSizeType ammoSize)
        {
            if (stack == null || stack.ItemType != SpaceCargoItemType.Ammo || stack.Count <= 0 || string.IsNullOrEmpty(stack.DefId))
                return false;

            if (definitions == null || !definitions.TryGetAmmo(stack.DefId, out var ammo) || ammo == null)
                return false;

            return ammo.AmmoType == ammoType && ammo.SizeType == ammoSize;
        }
    }
}
