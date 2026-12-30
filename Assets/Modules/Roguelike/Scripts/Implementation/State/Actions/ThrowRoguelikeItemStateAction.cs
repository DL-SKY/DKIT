using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Throws a thing from the backpack to the floor. It spends no turn.
    /// </summary>
    public sealed class ThrowRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeHeroItemLogic _logic;
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <summary>False when there was no free cell on the level.</summary>
        public bool IsThrown { get; private set; }

        public ThrowRoguelikeItemStateAction(RoguelikeHeroItemLogic logic, string itemUid)
        {
            _logic = logic;
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid?.Hero != null && _logic.CanThrow(state, _itemUid)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Item '{_itemUid}' is not in the backpack of a hero in a raid.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            IsThrown = _logic.TryThrow(state, _itemUid);
        }
    }
}
