using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Chooses enemies for the places marked on a level.
    /// </summary>
    public sealed class RoguelikeEnemyFactory
    {
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeEnemyFactory(RoguelikeDefinitionsManager definitions)
        {
            _definitions = definitions;
        }

        /// <summary>Broken and lost enemies are skipped: a level with fewer enemies is better than none.</summary>
        /// <param name="heroCell">Set when the hero already walks on the level.</param>
        public List<RoguelikeEnemyState> Create(RoguelikeLevel level, string levelId, RoguelikeRandom random, Vector2Int? heroCell = null)
        {
            List<RoguelikeEnemyState> result = new List<RoguelikeEnemyState>();
            if (levelId == null || !_definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef settings))
                return result;

            List<RoguelikeLevelEnemyDef> choices = settings.Enemies.Where(choice => choice != null && choice.Weight > 0 && IsUsable(choice.Id)).ToList();
            if (choices.Count == 0)
            {
                if (settings.EnemyCount > 0)
                    UnityEngine.Debug.LogError($"[Roguelike] Level definition '{levelId}' has no usable enemies.");

                return result;
            }

            List<Vector2Int> places = level.FindCells(RoguelikeRoomSymbols.ENEMY);
            places.RemoveAll(place => place == heroCell);
            List<Vector2Int> secretPlaces = places.FindAll(level.IsSecretRoomCell);
            places.RemoveAll(level.IsSecretRoomCell);
            random.Shuffle(places);
            int count = Mathf.Min(settings.EnemyCount, places.Count);
            for (int i = 0; i < count; i++)
                result.Add(CreateEnemy(result.Count + 1, places[i], choices, random));

            foreach (Vector2Int place in secretPlaces)
                result.Add(CreateEnemy(result.Count + 1, place, choices, random));

            return result;
        }

        private RoguelikeEnemyState CreateEnemy(int id, Vector2Int place, List<RoguelikeLevelEnemyDef> choices, RoguelikeRandom random)
        {
            RoguelikeEnemyDef definition = _definitions.Enemies[Choose(choices, random)];
            return new RoguelikeEnemyState
            {
                Id = id,
                EnemyId = definition.Id,
                Cell = RoguelikeCellState.From(place),
                Facing = (RoguelikeDirection)random.Next(RoguelikeGridPaths.DIRECTIONS.Count),
                Health = definition.MaxHealth,
                Mood = definition.StartMood,
            };
        }

        /// <summary>True when the rules can work with the enemy.</summary>
        public bool IsUsable(string enemyId)
        {
            return enemyId != null
                && _definitions.Enemies.TryGetValue(enemyId, out RoguelikeEnemyDef definition)
                && definition.MaxHealth > 0
                && RoguelikeDamage.TryParse(definition.Damage, out _, out _)
                && (definition.StrongDamage == null || RoguelikeDamage.TryParse(definition.StrongDamage, out _, out _))
                && (definition.RageDamage == null || RoguelikeDamage.TryParse(definition.RageDamage, out _, out _));
        }

        private static string Choose(List<RoguelikeLevelEnemyDef> choices, RoguelikeRandom random)
        {
            int roll = random.Next(choices.Sum(choice => choice.Weight));
            foreach (RoguelikeLevelEnemyDef choice in choices)
            {
                roll -= choice.Weight;
                if (roll < 0)
                    return choice.Id;
            }

            return choices[choices.Count - 1].Id;
        }
    }
}
