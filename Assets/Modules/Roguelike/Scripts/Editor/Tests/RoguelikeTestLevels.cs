using System.Collections.Generic;
using Modules.Localization.Scripts.Implementation;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Small maps drawn by hand.
    /// </summary>
    public static class RoguelikeTestLevels
    {
        private static readonly string[] ROOM =
        {
            "#######",
            "#..S..#",
            "#<..+.#",
            "#######",
        };

        public static RoguelikeLevel Create(params string[] rows)
        {
            return new RoguelikeLevel(rows.Length == 0 ? ROOM : rows, new List<RoguelikeLevelRoom>(), new List<RoguelikeLevelConnection>());
        }

        /// <summary>Puts the hero on the way down of the last level, the only place that leads home.</summary>
        public static void PlaceAtLastDescent(RoguelikeRaidState raid, RoguelikeDefinitionsManager definitions)
        {
            raid.Depth = definitions.Raids[raid.RaidId].Levels.Count;
            RoguelikeLevel level = RoguelikeLevelStateMapper.ToLevel(raid.Level);
            raid.Hero.Cell = RoguelikeCellState.From(level.FindCells(RoguelikeRoomSymbols.DESCENT)[0]);
        }

        /// <summary>A raid with the hero at the entrance.</summary>
        public static RoguelikeRaidState CreateRaid(string characterId, List<RoguelikeEnemyState> enemies, params string[] rows)
        {
            RoguelikeCreatureState hero = RoguelikeHeroRules.CreateAtEntrance(Create(rows));
            hero.Health = 32;
            return new RoguelikeRaidState
            {
                CharacterId = characterId,
                RaidId = RoguelikeRaidDef.DEFAULT_ID,
                Depth = 1,
                Level = CreateState(rows),
                Hero = hero,
                Enemies = enemies,
                RandomState = 12345,
            };
        }

        public static RoguelikeEnemyState CreateEnemy(int id, int x, int y, RoguelikeEnemyMood mood = RoguelikeEnemyMood.Asleep, string enemyId = "Slime")
        {
            return new RoguelikeEnemyState
            {
                Id = id,
                EnemyId = enemyId,
                Cell = new RoguelikeCellState { X = x, Y = y },
                Health = 10,
                Mood = mood,
            };
        }

        /// <summary>Russian texts from the real tables.</summary>
        public static RoguelikeLocalization CreateLocalization(RoguelikeDefinitionsManager definitions)
        {
            RoguelikeStateManager stateManager = new RoguelikeStateManager();
            stateManager.InitWith(new RoguelikeMemorySaveManager());
            stateManager.Load();
            RoguelikeLocalization localization = new RoguelikeLocalization(new LocalizationManager(), definitions, stateManager);
            localization.TryInit();
            localization.TrySelect(SystemLanguage.Russian);
            return localization;
        }

        public static RoguelikeHeroLogic CreateLogic(RoguelikeDefinitionsManager definitions, RoguelikeStateManager stateManager)
        {
            RoguelikeLevelMapCache maps = new RoguelikeLevelMapCache();
            RoguelikeStatusLogic statusLogic = new RoguelikeStatusLogic(definitions);
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(definitions);
            RoguelikeRewardLogic rewardLogic = new RoguelikeRewardLogic(definitions, calculator);
            RoguelikeQuestLogic questLogic = new RoguelikeQuestLogic(definitions, maps);
            RoguelikeHeroItemLogic itemLogic = CreateItemLogic(definitions, calculator, maps, statusLogic, rewardLogic, questLogic);
            RoguelikeEquipmentRules equipmentRules = new RoguelikeEquipmentRules(definitions, calculator);
            RoguelikeTurnLogic turnLogic = new RoguelikeTurnLogic(
                definitions,
                calculator,
                new RoguelikeHeroAttackLogic(definitions, statusLogic, itemLogic),
                new RoguelikeEnemyLogic(definitions, statusLogic, new RoguelikeEnemyFightLogic(statusLogic)),
                statusLogic,
                itemLogic,
                equipmentRules,
                rewardLogic,
                maps,
                questLogic);
            return new RoguelikeHeroLogic(stateManager, turnLogic, maps, itemLogic, equipmentRules, rewardLogic);
        }

        public static RoguelikeHomeProgress CreateHomeProgress(RoguelikeDefinitionsManager definitions, RoguelikeStateManager stateManager)
        {
            RoguelikeCharacterCalculator calculator = new RoguelikeCharacterCalculator(definitions);
            RoguelikeRewardLogic rewardLogic = new RoguelikeRewardLogic(definitions, calculator);
            return new RoguelikeHomeProgress(
                stateManager,
                CreateItemLogic(
                    definitions,
                    calculator,
                    new RoguelikeLevelMapCache(),
                    new RoguelikeStatusLogic(definitions),
                    rewardLogic,
                    new RoguelikeQuestLogic(definitions, new RoguelikeLevelMapCache())),
                rewardLogic);
        }

        private static RoguelikeHeroItemLogic CreateItemLogic(
            RoguelikeDefinitionsManager definitions,
            RoguelikeCharacterCalculator calculator,
            RoguelikeLevelMapCache maps,
            RoguelikeStatusLogic statusLogic,
            RoguelikeRewardLogic rewardLogic,
            RoguelikeQuestLogic questLogic)
        {
            RoguelikeBackpackLogic backpackLogic = new RoguelikeBackpackLogic(definitions, calculator);
            return new RoguelikeHeroItemLogic(
                definitions, calculator, backpackLogic, new RoguelikeFloorLogic(backpackLogic), new RoguelikeLootFactory(definitions), maps, statusLogic, rewardLogic, questLogic);
        }

        public static RoguelikeRaidLevelFactory CreateLevelFactory(RoguelikeDefinitionsManager definitions)
        {
            return new RoguelikeRaidLevelFactory(
                definitions,
                new RoguelikeLevelGenerator(definitions, new RoguelikeLevelChecker()),
                new RoguelikeEnemyFactory(definitions),
                new RoguelikeLootFactory(definitions),
                new RoguelikeQuestLogic(definitions, new RoguelikeLevelMapCache()));
        }

        public static RoguelikeLevelState CreateState(params string[] rows)
        {
            return RoguelikeLevelStateMapper.ToState(Create(rows), "Level_01", 1);
        }
    }
}
