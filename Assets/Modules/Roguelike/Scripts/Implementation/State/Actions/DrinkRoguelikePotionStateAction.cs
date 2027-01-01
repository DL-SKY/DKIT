using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// A character drinks a potion of experience at home and gets new levels at once.
    /// In a raid it takes a turn, so this action is not possible.
    /// </summary>
    public sealed class DrinkRoguelikePotionStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeHeroItemLogic _logic;
        private readonly string _characterId;
        private readonly string _itemUid;
        private readonly int _seed;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="seed">For the options of a new level.</param>
        public DrinkRoguelikePotionStateAction(RoguelikeHeroItemLogic logic, string characterId, string itemUid, int seed)
        {
            _logic = logic;
            _characterId = characterId;
            _itemUid = itemUid;
            _seed = seed;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            RoguelikeCharacterState character = state.FindCharacter(_characterId);
            if (character == null || state.Raid?.CharacterId == _characterId)
                return StateActionValidationResult.Fail($"Character '{_characterId}' is not at home.");

            return _logic.CanDrinkAtHome(character, _itemUid)
                ? StateActionValidationResult.Ok
                : StateActionValidationResult.Fail($"Item '{_itemUid}' gives no experience to this character.");
        }

        public override void Execute(RoguelikeProfile state)
        {
            _logic.DrinkAtHome(state.FindCharacter(_characterId), _itemUid, new RoguelikeRandom(_seed));
        }
    }
}
