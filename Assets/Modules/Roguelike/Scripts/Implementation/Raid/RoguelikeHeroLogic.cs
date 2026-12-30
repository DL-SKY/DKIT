using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Carries out commands of the player: checks the rules, changes the profile and tells what has happened.
    /// It knows nothing about the scene.
    /// </summary>
    public sealed class RoguelikeHeroLogic
    {
        private readonly RoguelikeStateManager _stateManager;

        private RoguelikeLevelState _levelState;
        private RoguelikeLevel _level;

        public RoguelikeHeroLogic(RoguelikeStateManager stateManager)
        {
            _stateManager = stateManager;
        }

        /// <summary>False when there is no raid to act in.</summary>
        public bool TryExecute(RoguelikeHeroCommand command, out RoguelikeHeroMove move)
        {
            move = default;
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (raid?.Hero == null || raid.Level == null)
                return false;

            move = RoguelikeHeroRules.Resolve(GetLevel(raid.Level), raid.Hero, command);
            switch (move.Kind)
            {
                case RoguelikeHeroMoveKind.Step:
                    return _stateManager.StepHero(move.Cell);
                case RoguelikeHeroMoveKind.Turn:
                    return _stateManager.TurnHero(move.Facing);
                default:
                    return true;
            }
        }

        // The map never changes during a raid, so it is converted once.
        private RoguelikeLevel GetLevel(RoguelikeLevelState state)
        {
            if (_levelState != state)
            {
                _levelState = state;
                _level = RoguelikeLevelStateMapper.ToLevel(state);
            }

            return _level;
        }
    }
}
