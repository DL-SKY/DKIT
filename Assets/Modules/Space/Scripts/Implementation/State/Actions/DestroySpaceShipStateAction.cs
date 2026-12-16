using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Marks one hangar ship destroyed and clears it from <see cref="SpaceProfile.ActiveShipId"/>.
    /// The caller asks the profile to save immediately after this action.
    /// </summary>
    public sealed class DestroySpaceShipStateAction : StateActionBase<SpaceProfile>
    {
        private readonly string _shipId;

        public DestroySpaceShipStateAction(string shipId)
        {
            _shipId = shipId;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1061);

            if (Find(state, _shipId) == null)
                return StateActionValidationResult.Fail("Ship was not found in the hangar.", 1062);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            var ship = Find(state, _shipId);
            ship.Destroyed = true;
            if (state.ActiveShipId == _shipId)
                state.ActiveShipId = null;
        }

        private static SpacePlayerShipState Find(SpaceProfile state, string shipId)
        {
            var ships = state != null ? state.Ships : null;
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
