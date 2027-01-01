using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Applies a scroll or holy water to another item at home. In a raid it takes a turn, see <see cref="PlayRoguelikeTurnStateAction"/>.
    /// </summary>
    public sealed class ApplyRoguelikeItemStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeHomeItems _logic;
        private readonly string _sourceUid;
        private readonly string _targetUid;

        public override StateChangeSource Source => StateChangeSource.Profile;

        public ApplyRoguelikeItemStateAction(RoguelikeHomeItems logic, string sourceUid, string targetUid)
        {
            _logic = logic;
            _sourceUid = sourceUid;
            _targetUid = targetUid;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return _logic.CanApply(state, _sourceUid, _targetUid)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Item '{_sourceUid}' cannot be applied to '{_targetUid}' at home.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.Apply(state, _sourceUid, _targetUid);
        }
    }
}
