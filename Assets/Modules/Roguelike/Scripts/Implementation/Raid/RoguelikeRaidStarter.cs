using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Puts a raid into the profile before the gameplay scene is loaded.
    /// </summary>
    public sealed class RoguelikeRaidStarter
    {
        private const long RANDOM_SALT = 0x5DEECE66D;

        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeEnemyFactory _enemyFactory;
        private readonly RoguelikeRaidLevelFactory _levelFactory;
        private readonly RoguelikeQuestLogic _questLogic;

        public RoguelikeRaidStarter(
            RoguelikeStateManager stateManager,
            RoguelikeCharacterCalculator calculator,
            RoguelikeEnemyFactory enemyFactory,
            RoguelikeRaidLevelFactory levelFactory,
            RoguelikeQuestLogic questLogic)
        {
            _stateManager = stateManager;
            _calculator = calculator;
            _enemyFactory = enemyFactory;
            _levelFactory = levelFactory;
            _questLogic = questLogic;
        }

        /// <summary>
        /// Sends a character with full health to a new raid. A raid in progress is lost only on request and only when the new one is ready.
        /// </summary>
        /// <param name="seed">Another one is taken when this one gives no level.</param>
        /// <param name="depth">Later levels are only for cheats.</param>
        public bool TryStart(string characterId, string raidId, int seed, bool canReplace = false, int depth = 1)
        {
            RoguelikeCharacterStats stats = _calculator.Calculate(_stateManager.State?.FindCharacter(characterId));
            if (stats == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Character '{characterId}' was not found or its class or race is lost.");
                return false;
            }

            RoguelikeRandom random = CreateRandom(seed);
            RoguelikeRaidState raid = _levelFactory.CreateWithAnySeed(raidId, depth, seed, random, stats.Stats.Luck);
            if (raid == null)
                return false;

            raid.CharacterId = characterId;
            raid.Hero.Health = stats.MaxHealth;
            _questLogic.Prepare(raid, random);
            raid.RandomState = random.State;
            return _stateManager.StartRaid(raid, canReplace);
        }

        /// <summary>
        /// Checks the saved raid. A broken one is not replaced silently: it may hold the player's things.
        /// </summary>
        public bool TryContinue()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (!RoguelikeLevelStateMapper.IsUsable(raid?.Level))
            {
                UnityEngine.Debug.LogError("[Roguelike] The saved raid has no usable level.");
                return false;
            }

            RoguelikeCharacterStats stats = _calculator.Calculate(_stateManager.State.FindCharacter(raid.CharacterId));
            if (stats == null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Character '{raid.CharacterId}' of the saved raid was not found or its class or race is lost.");
                return false;
            }

            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(raid.Level);
            if (!TryRepairEnemies(raid, level))
                return false;

            // The map of a raid older than the exploration opens with the first placing.
            if (RoguelikeHeroRules.IsPlaced(level, raid.Hero) && raid.Level.Explored != null)
                return true;

            RoguelikeCreatureState hero = raid.Hero;
            if (!RoguelikeHeroRules.IsPlaced(level, hero))
            {
                hero = RoguelikeHeroRules.CreateAtEntrance(level);
                hero.Health = raid.Hero?.Health ?? stats.MaxHealth;
            }

            return _stateManager.PlaceHero(hero, new RoguelikeLevelMap(level), _levelFactory.SightRange);
        }

        // A raid older than enemies gets them now. Enemies without a usable definition stop the start: a mistake in a file must not delete them.
        private bool TryRepairEnemies(RoguelikeRaidState raid, RoguelikeLevel level)
        {
            if (raid.Enemies == null)
            {
                RoguelikeRandom random = CreateRandom(raid.Level.Seed);
                return _stateManager.PlaceEnemies(_enemyFactory.Create(level, raid.Level.LevelId, random, raid.Hero?.Cell.ToVector()), random.State);
            }

            List<RoguelikeEnemyState> enemies = raid.Enemies
                .Where(enemy => enemy != null && enemy.Health > 0 && level.IsWalkable(enemy.Cell.ToVector(), true))
                .ToList();
            RoguelikeEnemyState broken = enemies.Find(enemy => !_enemyFactory.IsUsable(enemy.EnemyId));
            if (broken != null)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Enemy definition '{broken.EnemyId}' of the saved raid is lost or wrong.");
                return false;
            }

            if (enemies.Count == raid.Enemies.Count)
                return true;

            UnityEngine.Debug.LogError($"[Roguelike] {raid.Enemies.Count - enemies.Count} enemies of the saved raid are broken and removed.");
            return _stateManager.PlaceEnemies(enemies, raid.RandomState);
        }

        // Shifted from the seed of the generator, so the rolls do not repeat its choices.
        private static RoguelikeRandom CreateRandom(int seed)
        {
            return RoguelikeRandom.FromState(((long)seed << 32) ^ RANDOM_SALT);
        }
    }
}
