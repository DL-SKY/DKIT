using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Experience and rewards of characters at home. In a raid <see cref="RoguelikeHeroLogic"/> does the same.
    /// </summary>
    public sealed class RoguelikeHomeProgress
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeHeroItemLogic _itemLogic;
        private readonly RoguelikeRewardLogic _rewardLogic;

        public RoguelikeHomeProgress(RoguelikeStateManager stateManager, RoguelikeHeroItemLogic itemLogic, RoguelikeRewardLogic rewardLogic)
        {
            _stateManager = stateManager;
            _itemLogic = itemLogic;
            _rewardLogic = rewardLogic;
        }

        /// <summary>The thing is in the backpack of the character, gives experience, and there is a level to get.</summary>
        public bool CanDrink(string characterId, string itemUid)
        {
            return _stateManager.State.Raid?.CharacterId != characterId
                && _itemLogic.CanDrinkAtHome(_stateManager.State.FindCharacter(characterId), itemUid);
        }

        public bool TryDrink(string characterId, string itemUid)
        {
            return _stateManager.DrinkAtHome(_itemLogic, characterId, itemUid, CreateSeed());
        }

        /// <summary>Experience of the next level. Null at the last one.</summary>
        public int? GetNextExperience(string characterId)
        {
            return _rewardLogic.GetNextExperience(_stateManager.State.FindCharacter(characterId));
        }

        /// <summary>The oldest choice for a new level. Null when there is none.</summary>
        public RoguelikeRewardState FindReward(string characterId)
        {
            return _stateManager.State.FindCharacter(characterId)?.Rewards.FirstOrDefault();
        }

        public bool TryChooseReward(string characterId, string option)
        {
            return _stateManager.ChooseReward(_rewardLogic, characterId, option, CreateSeed());
        }

        private static int CreateSeed()
        {
            return Random.Range(int.MinValue, int.MaxValue);
        }
    }
}
