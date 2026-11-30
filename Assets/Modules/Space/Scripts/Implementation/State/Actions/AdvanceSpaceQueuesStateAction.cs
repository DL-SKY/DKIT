using Modules.Space.Scripts.Implementation.Definitions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Applies the gap from each running skill row's last tick to <see cref="_nowUnixMs"/>, then drops expired boosts.
    /// </summary>
    public sealed class AdvanceSpaceQueuesStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly long _nowUnixMs;

        public AdvanceSpaceQueuesStateAction(SpaceDefinitionsManager definitions, long nowUnixMs)
        {
            _definitions = definitions;
            _nowUnixMs = nowUnixMs;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1031);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 1032);

            if (_nowUnixMs < 0)
                return StateActionValidationResult.Fail("Queue time is invalid.", 1033);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceStudyClock.Advance(state, _definitions, _nowUnixMs);
        }
    }
}
