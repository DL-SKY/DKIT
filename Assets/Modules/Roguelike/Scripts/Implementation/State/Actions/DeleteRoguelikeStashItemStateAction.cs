using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Throws a thing out of the common inventory forever.
    /// </summary>
    public sealed class DeleteRoguelikeStashItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly string _itemUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public DeleteRoguelikeStashItemStateAction(string itemUid)
        {
            _itemUid = itemUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Stash.FindItem(_itemUid) == null
                ? StateActionValidationResult.Fail($"Item '{_itemUid}' is not in the common inventory.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            state.Stash.Items.Remove(state.Stash.FindItem(_itemUid));
        }
    }
}
