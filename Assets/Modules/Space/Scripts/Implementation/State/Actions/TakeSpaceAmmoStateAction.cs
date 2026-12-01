using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Takes rounds for one magazine from the ship cargo.
    /// The previous charge id is used first. Otherwise the first stack of the same ammo type and size is used.
    /// A short stack loads only as many rounds as it holds.
    /// </summary>
    public sealed class TakeSpaceAmmoStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly string _shipId;
        private readonly string _preferredId;
        private readonly SpaceAmmoType _ammoType;
        private readonly SpaceSizeType _ammoSize;
        private readonly int _maxCount;
        private readonly bool _exact;

        public string AmmoId;
        public int Count;

        public TakeSpaceAmmoStateAction(
            SpaceDefinitionsManager definitions,
            string shipId,
            string preferredId,
            SpaceAmmoType ammoType,
            SpaceSizeType ammoSize,
            int maxCount,
            bool exact = false)
        {
            _definitions = definitions;
            _shipId = shipId;
            _preferredId = preferredId;
            _ammoType = ammoType;
            _ammoSize = ammoSize;
            _maxCount = maxCount;
            _exact = exact;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 980);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 981);

            var ship = Find(state, _shipId);
            if (ship == null)
                return StateActionValidationResult.Fail("Ship was not found in the hangar.", 982);

            if (_maxCount <= 0)
                return StateActionValidationResult.Fail("Magazine count must be greater than zero.", 983);

            var has = _exact
                ? SpaceCargo.HasExact(ship, _definitions, _preferredId, _ammoType, _ammoSize)
                : SpaceCargo.HasAmmo(ship, _definitions, _preferredId, _ammoType, _ammoSize);
            if (!has)
                return StateActionValidationResult.Fail("Cargo has no matching charge.", 984);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var ship = Find(state, _shipId);
            if (_exact)
            {
                if (SpaceCargo.TryTakeExact(ship, _definitions, _preferredId, _ammoType, _ammoSize, _maxCount, out Count))
                    AmmoId = _preferredId;
                return;
            }

            SpaceCargo.TryTakeAmmo(ship, _definitions, _preferredId, _ammoType, _ammoSize, _maxCount, out AmmoId, out Count);
        }

        private static SpacePlayerShipState Find(SpaceProfile state, string shipId)
        {
            var ships = state?.Ships;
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
    }
}
