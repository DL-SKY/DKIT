using Modules.Space.Scripts.Implementation.Definitions;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// What a fitted module holds. The slot stores <see cref="SpacePlayerShipSlot.ItemId"/> and <see cref="SpacePlayerShipSlot.Count"/>.
    /// The fitted module decides which catalog the id belongs to and how many copies it can hold.
    /// </summary>
    public static class SpaceSlotLoad
    {
        public static bool IsEmpty(SpacePlayerShipSlot slot)
        {
            return slot == null || string.IsNullOrEmpty(slot.ItemId) || slot.Count <= 0;
        }

        public static void Clear(SpacePlayerShipSlot slot)
        {
            if (slot == null)
                return;

            slot.ItemId = null;
            slot.Count = 0;
        }

        public static void Write(SpacePlayerShipSlot slot, string itemId, int count)
        {
            if (slot == null)
                return;

            if (count <= 0 || string.IsNullOrEmpty(itemId))
            {
                Clear(slot);
                return;
            }

            slot.ItemId = itemId;
            slot.Count = count;
        }

        public static bool TryModule(SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, out SpaceModuleDef module)
        {
            module = null;
            if (definitions == null || slot == null || string.IsNullOrEmpty(slot.ModuleId))
                return false;

            return definitions.TryGetModule(slot.ModuleId, out module) && module != null;
        }

        public static bool Accepts(SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, string itemId, out int capacity)
        {
            capacity = 0;
            if (string.IsNullOrEmpty(itemId) || !TryModule(definitions, slot, out var module))
                return false;

            if (module.SlotType != SpaceSlotType.Weapon)
                return false;

            if (!definitions.TryGetAmmo(itemId, out var ammo) || ammo == null)
                return false;

            if (ammo.AmmoType != module.AmmoType || ammo.SizeType != module.AmmoSize)
                return false;

            capacity = module.MagazineCount > 0 ? module.MagazineCount : 0;
            return capacity > 0;
        }

        public static bool TryCargoItem(SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, out SpaceCargoItemType itemType)
        {
            itemType = default;
            if (!TryModule(definitions, slot, out var module))
                return false;

            if (module.SlotType != SpaceSlotType.Weapon)
                return false;

            itemType = SpaceCargoItemType.Ammo;
            return true;
        }

        public static bool TryReadWeapon(SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, int magazine, out string itemId, out int count)
        {
            itemId = null;
            count = 0;
            if (magazine <= 0 || IsEmpty(slot) || !Accepts(definitions, slot, slot.ItemId, out _))
                return false;

            itemId = slot.ItemId;
            count = slot.Count < magazine ? slot.Count : magazine;
            return count > 0;
        }

        public static bool TryReturnToCargo(SpaceProfile profile, SpacePlayerShipState ship, SpaceDefinitionsManager definitions, SpacePlayerShipSlot slot, int count)
        {
            if (count <= 0)
                return true;

            if (slot == null || string.IsNullOrEmpty(slot.ItemId) || !TryCargoItem(definitions, slot, out var itemType))
                return false;

            if (SpaceCargo.Room(definitions, profile, ship, itemType, slot.ItemId) < count)
                return false;

            return SpaceCargo.TryAdd(ship, profile, definitions, itemType, slot.ItemId, count, out var accepted) && accepted >= count;
        }
    }
}
