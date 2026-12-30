using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Makes sure the profile has a raid. The level is generated only for a new one.
    /// </summary>
    public sealed class RoguelikeRaidStarter
    {
        // Temporary: the raid quest definition will choose a level for each depth.
        private const string FIRST_LEVEL_ID = "Level_01";

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeLevelGenerator _generator;

        public RoguelikeRaidStarter(
            RoguelikeDefinitionsManager definitions,
            RoguelikeStateManager stateManager,
            RoguelikeLevelGenerator generator)
        {
            _definitions = definitions;
            _stateManager = stateManager;
            _generator = generator;
        }

        public bool TryEnsureRaid()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (raid == null)
                return TryStart(FIRST_LEVEL_ID, Guid.NewGuid().GetHashCode());

            if (RoguelikeLevelStateMapper.IsUsable(raid.Level))
                return TryEnsureHero(raid);

            // Not replaced silently: the raid may hold the player's things.
            UnityEngine.Debug.LogError("[Roguelike] The saved raid has no usable level.");
            return false;
        }

        private bool TryEnsureHero(RoguelikeRaidState raid)
        {
            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(raid.Level);
            return RoguelikeHeroRules.IsPlaced(level, raid.Hero)
                || _stateManager.PlaceHero(RoguelikeHeroRules.CreateAtEntrance(level));
        }

        /// <summary>Fails when a raid is already in progress.</summary>
        public bool TryStart(string levelId, int seed)
        {
            return TryCreateLevel(levelId, seed, out RoguelikeLevelState level) && _stateManager.StartRaid(level);
        }

        /// <summary>The raid in progress is lost only when the new one is ready.</summary>
        public bool TryReplace(string levelId, int seed)
        {
            return TryCreateLevel(levelId, seed, out RoguelikeLevelState level) && _stateManager.StartRaid(level, true);
        }

        private bool TryCreateLevel(string levelId, int seed, out RoguelikeLevelState state)
        {
            state = null;
            if (!_definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef definition))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Level definition '{levelId}' was not found.");
                return false;
            }

            RoguelikeLevel level;
            try
            {
                level = _generator.Generate(new RoguelikeLevelRequest(seed, definition)).Level;
            }
            catch (ArgumentOutOfRangeException exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Level definition '{levelId}' has a wrong value: {exception.Message}");
                return false;
            }

            // The generator has already reported the failure.
            if (level == null)
                return false;

            state = RoguelikeLevelStateMapper.ToState(level, levelId, seed);
            return true;
        }
    }
}
