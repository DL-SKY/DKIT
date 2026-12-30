using System;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Leads the hero from level to level and out of the raid.
    /// </summary>
    public sealed class RoguelikeRaidTravel
    {
        // A seed may give no level at all, the next one almost always does.
        private const int CREATE_ATTEMPTS = 5;

        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeRaidLevelFactory _levelFactory;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeDefinitionsManager _definitions;

        public RoguelikeRaidTravel(
            RoguelikeStateManager stateManager,
            RoguelikeRaidLevelFactory levelFactory,
            RoguelikeLevelMapCache maps,
            RoguelikeCharacterCalculator calculator,
            RoguelikeDefinitionsManager definitions)
        {
            _stateManager = stateManager;
            _levelFactory = levelFactory;
            _maps = maps;
            _calculator = calculator;
            _definitions = definitions;
        }

        /// <summary>The hero stands on the way down.</summary>
        public bool IsAtDescent()
        {
            return IsAt(RoguelikeRoomSymbols.DESCENT);
        }

        /// <summary>The hero can go home from here: from the entrance of every level or from the way down of the last one.</summary>
        public bool CanLeave()
        {
            return IsAt(RoguelikeRoomSymbols.ENTRANCE) || (IsAtDescent() && IsLastLevel());
        }

        /// <summary>The way down of this level leads home.</summary>
        public bool IsLastLevel()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            return raid != null && raid.Depth >= _levelFactory.GetLevelCount(raid.RaidId);
        }

        /// <summary>
        /// Goes to the next level. Enemies do not follow. The level comes from the random source of the raid, so a restart does not change it.
        /// </summary>
        public bool TryDescend()
        {
            if (!IsAtDescent() || IsLastLevel())
                return false;

            RoguelikeRaidState raid = _stateManager.State.Raid;
            RoguelikeRandom random = RoguelikeRandom.FromState(raid.RandomState);
            int luck = _calculator.Calculate(_stateManager.State.FindCharacter(raid.CharacterId))?.Stats.Luck ?? 0;
            for (int i = 0; i < CREATE_ATTEMPTS; i++)
            {
                RoguelikeRaidState next = _levelFactory.Create(raid.RaidId, raid.Depth + 1, random.Next(int.MaxValue), random, luck);
                if (next != null)
                    return _stateManager.EnterLevel(next, CreateChoice(false));
            }

            return false;
        }

        /// <summary>Ends the raid. The hero keeps everything. It takes no turn, so enemies nearby do not matter.</summary>
        public bool TryLeave()
        {
            return CanLeave() && _stateManager.FinishRaid(CreateChoice(true));
        }

        private RoguelikeRaidChoice CreateChoice(bool isHome)
        {
            RoguelikeRaidState raid = _stateManager.State.Raid;
            RoguelikeCharacterState character = _stateManager.State.FindCharacter(raid.CharacterId);
            return new RoguelikeRaidChoice
            {
                IsHome = isHome,
                IsLastLevel = IsAtDescent() && IsLastLevel(),
                Depth = raid.Depth,
                Turn = raid.TurnCount,
                Health = raid.Hero.Health,
                MaxHealth = _calculator.Calculate(character)?.MaxHealth ?? 0,
                HealingPotions = CountPotions(character, potion => potion.Heal != null),
                CooldownPotions = CountPotions(character, potion => potion.CooldownCut > 0),
            };
        }

        private int CountPotions(RoguelikeCharacterState character, Func<RoguelikePotionDef, bool> isRight)
        {
            return character?.Items
                .Where(item => _definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition) && definition.Potion != null && isRight(definition.Potion))
                .Sum(item => item.Count) ?? 0;
        }

        private bool IsAt(char symbol)
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            return raid?.Hero != null
                && raid.Level != null
                && _maps.Get(raid.Level).Level.GetSymbol(raid.Hero.Cell.ToVector()) == symbol;
        }
    }
}
