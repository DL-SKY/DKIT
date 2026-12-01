using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Removes a count from one occupied cargo cell. The cell is dropped when its count reaches zero.
    /// </summary>
    public sealed class RemoveSpaceCargoStateAction : StateActionBase<SpaceProfile>
    {
        private readonly string _shipId;
        private readonly int _cellIndex;
        private readonly int _count;

        public int Removed;

        public RemoveSpaceCargoStateAction(string shipId, int cellIndex, int count)
        {
            _shipId = shipId;
            _cellIndex = cellIndex;
            _count = count;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 977);

            var ship = Find(state, _shipId);
            var cargo = ship != null ? ship.Cargo : null;
            if (ship == null || cargo == null || _cellIndex < 0 || _cellIndex >= cargo.Count || cargo[_cellIndex] == null)
                return StateActionValidationResult.Fail("Cargo cell was not found.", 978);

            if (_count <= 0 || _count > cargo[_cellIndex].Count)
                return StateActionValidationResult.Fail("Cargo remove count is outside the stack.", 979);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var ship = Find(state, _shipId);
            SpaceCargo.TryRemoveAt(ship, _cellIndex, _count, out Removed);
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
