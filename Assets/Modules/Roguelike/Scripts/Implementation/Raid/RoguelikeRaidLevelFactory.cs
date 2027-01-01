using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Prepares a level of a raid with everything on it. The profile is not changed.
    /// </summary>
    public sealed class RoguelikeRaidLevelFactory
    {
        // A seed may give no level at all, the next one almost always does.
        private const int CREATE_ATTEMPTS = 5;

        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeLevelGenerator _generator;
        private readonly RoguelikeEnemyFactory _enemyFactory;
        private readonly RoguelikeLootFactory _lootFactory;
        private readonly RoguelikeQuestLogic _questLogic;

        public RoguelikeRaidLevelFactory(
            RoguelikeDefinitionsManager definitions,
            RoguelikeLevelGenerator generator,
            RoguelikeEnemyFactory enemyFactory,
            RoguelikeLootFactory lootFactory,
            RoguelikeQuestLogic questLogic)
        {
            _definitions = definitions;
            _generator = generator;
            _enemyFactory = enemyFactory;
            _lootFactory = lootFactory;
            _questLogic = questLogic;
        }

        /// <summary>See <see cref="RoguelikeRulesDef.SightRange"/>.</summary>
        public int SightRange => _definitions.Rules.SightRange;

        /// <summary>Number of levels in the raid. Zero when its definition is lost.</summary>
        public int GetLevelCount(string raidId)
        {
            return FindRaid(raidId)?.Levels.Count ?? 0;
        }

        /// <summary>
        /// The same as <see cref="Create"/>, but when the seed gives no level, several other ones from the random source are tried.
        /// </summary>
        public RoguelikeRaidState CreateWithAnySeed(string raidId, int depth, int seed, RoguelikeRandom random, int luck)
        {
            RoguelikeRaidState result = Create(raidId, depth, seed, random, luck);
            for (int i = 1; i < CREATE_ATTEMPTS && result == null; i++)
                result = Create(raidId, depth, random.Next(int.MaxValue), random, luck);

            // A tester who has asked for this very seed must know it.
            if (result != null && result.Level.Seed != seed)
                UnityEngine.Debug.LogWarning($"[Roguelike] Seed {seed} gives no level, seed {result.Level.Seed} is used.");

            return result;
        }

        /// <summary>
        /// A raid at the entrance of its level at the given depth. The hero has no health yet. Null when the level was not created.
        /// </summary>
        /// <param name="luck">Of the hero, for things on the level.</param>
        public RoguelikeRaidState Create(string raidId, int depth, int seed, RoguelikeRandom random, int luck = 0)
        {
            RoguelikeRaidDef raid = FindRaid(raidId);
            if (raid == null || depth < 1 || depth > raid.Levels.Count)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Raid definition '{raidId}' has no level at the depth {depth}.");
                return null;
            }

            string levelId = raid.Levels[depth - 1];
            RoguelikeLevel level = Generate(levelId, seed);
            if (level == null)
                return null;

            RoguelikeRaidState result = new RoguelikeRaidState
            {
                RaidId = raid.Id,
                Depth = depth,
                Level = RoguelikeLevelStateMapper.ToState(level, levelId, seed),
                Hero = RoguelikeHeroRules.CreateAtEntrance(level),
                Enemies = _enemyFactory.Create(level, levelId, random),
            };
            _lootFactory.Place(result, level, luck, random);
            _questLogic.PlaceTarget(result, level, random);
            RoguelikeExploration.Explore(result, new RoguelikeLevelMap(level), _definitions.Rules.SightRange);
            result.RandomState = random.State;
            return result;
        }

        // Raids saved before the definitions of raids have no id.
        private RoguelikeRaidDef FindRaid(string raidId)
        {
            return _definitions.Raids.TryGetValue(raidId ?? RoguelikeRaidDef.DEFAULT_ID, out RoguelikeRaidDef raid) ? raid : null;
        }

        private RoguelikeLevel Generate(string levelId, int seed)
        {
            if (levelId == null || !_definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef definition))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Level definition '{levelId}' was not found.");
                return null;
            }

            try
            {
                // The generator reports its own failure and returns null.
                return _generator.Generate(new RoguelikeLevelRequest(seed, definition)).Level;
            }
            catch (ArgumentOutOfRangeException exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Level definition '{levelId}' has a wrong value: {exception.Message}");
                return null;
            }
        }
    }
}
