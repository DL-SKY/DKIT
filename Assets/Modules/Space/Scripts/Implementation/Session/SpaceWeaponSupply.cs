using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Profile and catalog a gun reads when it loads a magazine. The flight systems do not own the profile.
    /// </summary>
    public sealed class SpaceWeaponSupply
    {
        private readonly SpaceStateManager _profile;
        private readonly SpaceDefinitionsManager _definitions;

        public SpaceWeaponSupply(SpaceStateManager profile, SpaceDefinitionsManager definitions)
        {
            _profile = profile;
            _definitions = definitions;
        }

        public bool HasAmmo(string preferredId, SpaceAmmoType ammoType, SpaceSizeType ammoSize)
        {
            var ship = ActiveShip();
            return ship != null && SpaceCargo.HasAmmo(ship, _definitions, preferredId, ammoType, ammoSize);
        }

        public bool TryTakeAmmo(string preferredId, SpaceAmmoType ammoType, SpaceSizeType ammoSize, int maxCount, out string ammoId, out int count)
        {
            ammoId = null;
            count = 0;
            var ship = ActiveShip();
            if (_profile == null || ship == null)
                return false;

            return _profile.TryTakeAmmo(ship.Id, preferredId, ammoType, ammoSize, maxCount, out ammoId, out count);
        }

        public bool TryTakeExactAmmo(string defId, SpaceAmmoType ammoType, SpaceSizeType ammoSize, int maxCount, out int count)
        {
            count = 0;
            var ship = ActiveShip();
            if (_profile == null || ship == null)
                return false;

            return _profile.TryTakeExactAmmo(ship.Id, defId, ammoType, ammoSize, maxCount, out count);
        }

        public bool TryReturnAmmo(string defId, int count)
        {
            if (count <= 0)
                return true;

            var ship = ActiveShip();
            var profile = _profile != null ? _profile.Profile : null;
            if (_profile == null || ship == null || string.IsNullOrEmpty(defId))
                return false;

            if (SpaceCargo.Room(_definitions, profile, ship, SpaceCargoItemType.Ammo, defId) < count)
                return false;

            return _profile.TryAddCargo(ship.Id, SpaceCargoItemType.Ammo, defId, count);
        }

        public bool TryStoreWeaponLoad(int slotIndex, string itemId, int count)
        {
            var ship = ActiveShip();
            if (_profile == null || ship == null)
                return false;

            if (count <= 0 && string.IsNullOrEmpty(itemId))
                return true;

            return _profile.TrySetSlotItem(ship.Id, slotIndex, itemId, count);
        }

        public bool TryGetAmmo(string ammoId, out SpaceAmmoDef ammo)
        {
            ammo = null;
            return _definitions != null && _definitions.TryGetAmmo(ammoId, out ammo);
        }

        private SpacePlayerShipState ActiveShip()
        {
            var profile = _profile != null ? _profile.Profile : null;
            return profile != null ? profile.ActiveShip() : null;
        }
    }
}
