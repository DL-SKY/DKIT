using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Models;

namespace Modules.Roguelike.Scripts.Implementation.State.Actions
{
    /// <summary>
    /// The hero comes home alive and keeps everything except the quest artifact.
    /// </summary>
    public sealed class FinishRoguelikeRaidStateAction : StateActionBase<RoguelikeProfile>
    {
        private readonly RoguelikeRaidChoice _choice;
        private readonly RoguelikeDefinitionsManager _definitions;

        public override StateChangeSource Source => StateChangeSource.Profile;

        /// <param name="choice">For the statistics. Null when the raid is broken and could not be opened.</param>
        public FinishRoguelikeRaidStateAction(RoguelikeRaidChoice choice, RoguelikeDefinitionsManager definitions)
        {
            _choice = choice;
            _definitions = definitions;
        }

        public override StateActionValidationResult Validate(RoguelikeProfile state)
        {
            return state.Raid == null
                ? StateActionValidationResult.Fail("There is no raid to finish.")
                : StateActionValidationResult.Ok;
        }

        public override void Execute(RoguelikeProfile state)
        {
            RoguelikeStatisticsLogic.CountChoice(state.Raid, _choice);
            RoguelikeStatisticsLogic.Finish(state, null, _choice == null);
            state.Gold += state.Raid.Gold;
            // The one who has just come home is the first in the main menu.
            RoguelikeCharacterState character = state.FindCharacter(state.Raid.CharacterId);
            if (character != null)
            {
                RemoveArtifacts(character);
                state.Characters.Remove(character);
                state.Characters.Insert(0, character);
            }

            state.Raid = null;
            state.Candidates = null;
        }

        private void RemoveArtifacts(RoguelikeCharacterState character)
        {
            for (int i = character.Items.Count - 1; i >= 0; i--)
            {
                RoguelikeItemState item = character.Items[i];
                if (!_definitions.Items.TryGetValue(item.ItemId, out RoguelikeItemDef definition)
                    || definition.Type != RoguelikeItemType.Artifact)
                    continue;

                character.Items.RemoveAt(i);
                foreach (string slot in new List<string>(character.Equipment.Keys))
                {
                    if (character.Equipment[slot] == item.Uid)
                        character.Equipment.Remove(slot);
                }
            }
        }
    }
}
