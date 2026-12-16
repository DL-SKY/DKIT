using System;
using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Keeps hangar instances, fills a missing active ship, and rebuilds sockets from the hull def.
    /// A ship with <see cref="SpacePlayerShipState.Destroyed"/> is not chosen as the active ship.
    /// An empty engine socket receives <see cref="SpaceProfile.STARTER_ENGINE_ID"/>.
    /// An empty weapon socket receives <see cref="SpaceProfile.STARTER_WEAPON_ID"/>.
    /// An empty shield socket receives <see cref="SpaceProfile.STARTER_SHIELD_ID"/>.
    /// A missing cargo list receives one stack of <see cref="SpaceProfile.STARTER_AMMO_ID"/>.
    /// </summary>
    public sealed class EnsureSpaceShipStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;

        public EnsureSpaceShipStateAction(SpaceDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 911);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 912);

            if (HasKnownShip(state) || _definitions.TryGetHull(SpaceProfile.STARTER_HULL_ID, out _))
                return StateActionValidationResult.Ok;

            return StateActionValidationResult.Fail("Space profile has no ship and the starter hull is missing.", 913);
        }

        public override void Execute(SpaceProfile state)
        {
            if (state.Ships == null)
                state.Ships = new List<SpacePlayerShipState>();

            state.Ships = KeepKnownShips(state.Ships);
            var active = Find(state.Ships, state.ActiveShipId);
            if (active == null || active.Destroyed)
            {
                var living = FirstLiving(state.Ships);
                if (living == null && state.Ships.Count == 0)
                {
                    state.Ships.Add(CreateShip(SpaceProfile.STARTER_HULL_ID));
                    living = state.Ships[0];
                }

                state.ActiveShipId = living != null ? living.Id : null;
            }

            for (var i = 0; i < state.Ships.Count; i++)
            {
                var ship = state.Ships[i];
                if (!_definitions.TryGetHull(ship.HullId, out var hull))
                    continue;

                ship.Slots = RebuildSlots(state, ship, hull, ship.Slots);
                EnsureDefaultModule(ship, SpaceProfile.STARTER_ENGINE_ID, SpaceSlotType.Engine);
                EnsureDefaultModule(ship, SpaceProfile.STARTER_WEAPON_ID, SpaceSlotType.Weapon);
                EnsureDefaultModule(ship, SpaceProfile.STARTER_SHIELD_ID, SpaceSlotType.Shield);
                EnsureStarterCargo(state, ship);
            }
        }

        private bool HasKnownShip(SpaceProfile state)
        {
            var ships = state.Ships;
            if (ships == null)
                return false;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship != null && !string.IsNullOrEmpty(ship.HullId) && _definitions.TryGetHull(ship.HullId, out _))
                    return true;
            }

            return false;
        }

        private SpacePlayerShipState CreateShip(string hullId)
        {
            return new SpacePlayerShipState
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = string.Empty,
                HullId = hullId
            };
        }

        private List<SpacePlayerShipState> KeepKnownShips(List<SpacePlayerShipState> ships)
        {
            var kept = new List<SpacePlayerShipState>();
            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship == null || string.IsNullOrEmpty(ship.HullId) || !_definitions.TryGetHull(ship.HullId, out _))
                    continue;

                if (string.IsNullOrEmpty(ship.Id) || Find(kept, ship.Id) != null)
                    ship.Id = Guid.NewGuid().ToString("N");

                if (ship.Name == null)
                    ship.Name = string.Empty;

                kept.Add(ship);
            }

            return kept;
        }

        private List<SpacePlayerShipSlot> RebuildSlots(SpaceProfile profile, SpacePlayerShipState ship, SpaceHullDef hull, List<SpacePlayerShipSlot> saved)
        {
            var slots = new List<SpacePlayerShipSlot>();
            if (hull?.Slots == null)
                return slots;

            for (var i = 0; i < hull.Slots.Count; i++)
            {
                var source = saved != null && i < saved.Count ? saved[i] : null;
                var slot = new SpacePlayerShipSlot
                {
                    ModuleId = ModuleAt(saved, i, hull.Slots[i])
                };
                KeepLoad(profile, ship, source, slot);
                slots.Add(slot);
            }

            return slots;
        }

        private void KeepLoad(SpaceProfile profile, SpacePlayerShipState ship, SpacePlayerShipSlot source, SpacePlayerShipSlot target)
        {
            if (SpaceSlotLoad.IsEmpty(source))
                return;

            if (!string.IsNullOrEmpty(target.ModuleId) && SpaceSlotLoad.Accepts(_definitions, target, source.ItemId, out var capacity))
            {
                var count = source.Count;
                if (count > capacity && SpaceSlotLoad.TryReturnToCargo(profile, ship, _definitions, source, count - capacity))
                    count = capacity;

                SpaceSlotLoad.Write(target, source.ItemId, count);
                return;
            }

            if (!SpaceSlotLoad.TryReturnToCargo(profile, ship, _definitions, source, source.Count))
                SpaceSlotLoad.Write(target, source.ItemId, source.Count);
        }

        private string ModuleAt(List<SpacePlayerShipSlot> saved, int index, SpaceHullSlotDef defined)
        {
            if (defined == null || saved == null || index < 0 || index >= saved.Count || saved[index] == null)
                return null;

            var moduleId = saved[index].ModuleId;
            if (string.IsNullOrEmpty(moduleId) || !_definitions.TryGetModule(moduleId, out var module) || module == null)
                return null;

            if (!SpaceSlotTypes.Allows(defined.SlotTypes, module.SlotType) || !module.AllowsSlotSize(defined.SizeType))
                return null;

            return module.Id;
        }

        /// <summary>
        /// Puts the starter module into the first empty socket that accepts it.
        /// An occupied socket is left as saved.
        /// </summary>
        private void EnsureDefaultModule(SpacePlayerShipState ship, string moduleId, SpaceSlotType slotType)
        {
            if (ship?.Slots == null || !_definitions.TryGetHull(ship.HullId, out var hull) || hull?.Slots == null)
                return;

            if (!_definitions.TryGetModule(moduleId, out var module) || module == null)
                return;

            if (module.SlotType != slotType || !module.IsUsable())
                return;

            var count = ship.Slots.Count < hull.Slots.Count ? ship.Slots.Count : hull.Slots.Count;
            for (var i = 0; i < count; i++)
            {
                var slot = ship.Slots[i];
                var defined = hull.Slots[i];
                if (slot == null || defined == null || !string.IsNullOrEmpty(slot.ModuleId))
                    continue;

                if (!SpaceSlotTypes.Allows(defined.SlotTypes, slotType) || !module.AllowsSlotSize(defined.SizeType))
                    continue;

                slot.ModuleId = string.IsNullOrEmpty(module.Id) ? moduleId : module.Id;
                return;
            }
        }

        private void EnsureStarterCargo(SpaceProfile profile, SpacePlayerShipState ship)
        {
            if (ship == null || ship.Cargo != null)
                return;

            ship.Cargo = new System.Collections.Generic.List<SpaceCargoStack>();
            SpaceCargo.TryAdd(
                ship,
                profile,
                _definitions,
                SpaceCargoItemType.Ammo,
                SpaceProfile.STARTER_AMMO_ID,
                SpaceProfile.STARTER_AMMO_COUNT,
                out _);
        }

        private static SpacePlayerShipState Find(List<SpacePlayerShipState> ships, string shipId)
        {
            if (ships == null || string.IsNullOrEmpty(shipId))
                return null;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship != null && ship.Id == shipId)
                    return ship;
            }

            return null;
        }

        private static SpacePlayerShipState FirstLiving(List<SpacePlayerShipState> ships)
        {
            if (ships == null)
                return null;

            for (var i = 0; i < ships.Count; i++)
            {
                var ship = ships[i];
                if (ship != null && !ship.Destroyed)
                    return ship;
            }

            return null;
        }
    }
}
