using System;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Continues the saved raid or sends the chosen character to a new one.
    /// </summary>
    public sealed class RoguelikeRaidPreparation
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeRaidStarter _raidStarter;
        private readonly RoguelikeQuestLogic _questLogic;

        public RoguelikeRaidPreparation(
            RoguelikeStateManager stateManager, RoguelikeRaidStarter raidStarter, RoguelikeQuestLogic questLogic)
        {
            _stateManager = stateManager;
            _raidStarter = raidStarter;
            _questLogic = questLogic;
        }

        /// <summary>There is a raid with a hero to go on with.</summary>
        public bool CanContinue()
        {
            return !string.IsNullOrEmpty(_stateManager.State?.Raid?.CharacterId);
        }

        /// <param name="characterId">Who goes down. It means nothing when a raid is in progress.</param>
        public bool TryPrepare(string characterId)
        {
            RoguelikeProfile profile = _stateManager.State;
            if (profile == null)
                return false;

            if (CanContinue())
                return _raidStarter.TryContinue();

            bool isOldRaid = profile.Raid != null;
            if (isOldRaid)
                UnityEngine.Debug.LogWarning("[Roguelike] The saved raid is older than characters and is replaced with a new one.");

            int seed = Guid.NewGuid().GetHashCode();
            string raidId = _questLogic.ChoosePlayableRaidId(new Modules.Roguelike.Scripts.Implementation.Generation.RoguelikeRandom(seed));
            return characterId != null
                && _raidStarter.TryStart(characterId, raidId, seed, isOldRaid);
        }
    }
}
