using System.Collections.Generic;
using Modules.State.Scripts.Interfaces;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    public sealed class RoguelikeProfile : IStateData
    {
        public string PlayerId;

        public RoguelikeSettingsState Settings = new RoguelikeSettingsState();

        public List<RoguelikeCharacterState> Characters = new List<RoguelikeCharacterState>();

        /// <summary>Who may be hired now. Null after a raid: the main menu makes new ones.</summary>
        public List<RoguelikeCharacterState> Candidates;

        public RoguelikeStashState Stash = new RoguelikeStashState();

        /// <summary>Gold brought home.</summary>
        public int Gold;

        /// <summary>Finished raids for the playtest, the oldest first.</summary>
        public List<RoguelikeRaidReport> Reports = new List<RoguelikeRaidReport>();

        /// <summary>Null when no raid is in progress.</summary>
        public RoguelikeRaidState Raid;

        /// <summary>Null when there is no such character.</summary>
        public RoguelikeCharacterState FindCharacter(string id)
        {
            return Characters.Find(character => character.Id == id);
        }

        /// <summary>Null when there is no such candidate.</summary>
        public RoguelikeCharacterState FindCandidate(string id)
        {
            return Candidates?.Find(candidate => candidate.Id == id);
        }
    }
}
