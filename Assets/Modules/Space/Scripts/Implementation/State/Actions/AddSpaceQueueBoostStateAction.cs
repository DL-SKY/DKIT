using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Space.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// Settles study work up to now, then stores one temporary speed bonus.
    /// Work already done keeps the previous speed. The new bonus applies after <see cref="_nowUnixMs"/>.
    /// </summary>
    public sealed class AddSpaceQueueBoostStateAction : StateActionBase<SpaceProfile>
    {
        private readonly SpaceDefinitionsManager _definitions;
        private readonly SpaceQueueType _queueType;
        private readonly string _tag;
        private readonly int _deltaMilli;
        private readonly long _expiresAtUnixMs;
        private readonly long _nowUnixMs;

        public AddSpaceQueueBoostStateAction(
            SpaceDefinitionsManager definitions,
            SpaceQueueType queueType,
            string tag,
            int deltaMilli,
            long expiresAtUnixMs,
            long nowUnixMs)
        {
            _definitions = definitions;
            _queueType = queueType;
            _tag = string.IsNullOrWhiteSpace(tag) ? "" : tag.Trim();
            _deltaMilli = deltaMilli;
            _expiresAtUnixMs = expiresAtUnixMs;
            _nowUnixMs = nowUnixMs;
        }

        public override StateChangeSource Source => StateChangeSource.Space;

        public override StateActionValidationResult Validate(SpaceProfile state)
        {
            if (state == null)
                return StateActionValidationResult.Fail("Space profile is not loaded.", 1041);

            if (_definitions == null)
                return StateActionValidationResult.Fail("Space definitions are not loaded.", 1042);

            if (_nowUnixMs < 0 || _expiresAtUnixMs <= _nowUnixMs)
                return StateActionValidationResult.Fail("Boost expiry is not in the future.", 1043);

            return StateActionValidationResult.Ok;
        }

        public override void Execute(SpaceProfile state)
        {
            SpaceStudyClock.Advance(state, _definitions, _nowUnixMs);
            if (state.Boosts == null)
                state.Boosts = new List<SpaceQueueBoost>();

            state.Boosts.Add(new SpaceQueueBoost
            {
                QueueType = _queueType,
                Tag = _tag,
                DeltaMilli = _deltaMilli,
                ExpiresAtUnixMs = _expiresAtUnixMs
            });
        }
    }
}
