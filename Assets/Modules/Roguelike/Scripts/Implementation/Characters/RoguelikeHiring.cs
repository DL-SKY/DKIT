using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Roguelike.Scripts.Implementation.Characters
{
    /// <summary>
    /// Free candidates of the main menu. The list is saved and becomes new after a raid or when the player asks.
    /// </summary>
    public sealed class RoguelikeHiring
    {
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeCharacterFactory _characterFactory;
        private readonly RoguelikeCharacterCalculator _calculator;
        private readonly RoguelikeStashLogic _stashLogic;
        private readonly RoguelikeLookLogic _lookLogic;

        public int MaxCharacters => _definitions.Rules.CharacterSlots;

        public RoguelikeHiring(
            RoguelikeDefinitionsManager definitions,
            RoguelikeStateManager stateManager,
            RoguelikeCharacterFactory characterFactory,
            RoguelikeCharacterCalculator calculator,
            RoguelikeStashLogic stashLogic,
            RoguelikeLookLogic lookLogic)
        {
            _definitions = definitions;
            _stateManager = stateManager;
            _characterFactory = characterFactory;
            _calculator = calculator;
            _stashLogic = stashLogic;
            _lookLogic = lookLogic;
        }

        /// <summary>
        /// Makes new candidates when they are needed: after a raid, when their definitions are lost, and when the player has nobody at all.
        /// </summary>
        public bool TryPrepareCandidates()
        {
            RoguelikeProfile profile = _stateManager.State;
            if (profile == null)
                return false;

            List<RoguelikeCharacterState> old = profile.Candidates;
            bool isUsable = old != null
                && old.All(candidate => _calculator.Calculate(candidate) != null)
                && (old.Count > 0 || profile.Characters.Exists(character => _calculator.Calculate(character) != null));
            if (isUsable)
                return true;

            return TryReplaceCandidates();
        }

        /// <summary>Makes a full list of new candidates instead of the old one. Hired characters stay as they are.</summary>
        public bool TryReplaceCandidates()
        {
            RoguelikeProfile profile = _stateManager.State;
            if (profile == null)
                return false;

            List<RoguelikeCharacterState> candidates = Create(profile.Characters);
            return candidates.Count > 0 && _stateManager.SetCandidates(candidates);
        }

        public bool CanHire()
        {
            return _stateManager.State != null && _stateManager.State.Characters.Count < MaxCharacters;
        }

        public bool TryHire(string candidateId)
        {
            return CanHire() && _stateManager.HireCandidate(candidateId, MaxCharacters);
        }

        /// <summary>The things of the character must fit into the common inventory.</summary>
        public bool CanDismiss(string characterId)
        {
            RoguelikeProfile profile = _stateManager.State;
            RoguelikeCharacterState character = profile?.FindCharacter(characterId);
            return character != null && profile.Raid?.CharacterId != characterId && _stashLogic.CanStoreAll(profile, character);
        }

        /// <summary>The character leaves forever, its things stay in the common inventory.</summary>
        public bool TryDismiss(string characterId)
        {
            return CanDismiss(characterId) && _stateManager.DismissCharacter(_stashLogic, characterId) && TryPrepareCandidates();
        }

        // Every candidate has another class while there are enough of them.
        private List<RoguelikeCharacterState> Create(IEnumerable<RoguelikeCharacterState> characters)
        {
            List<RoguelikeCharacterState> candidates = new List<RoguelikeCharacterState>();
            List<string> classIds = Shuffle(_definitions.Classes.Keys);
            List<string> raceIds = _definitions.Races.Keys.ToList();
            for (int i = 0; i < _definitions.Rules.CandidateCount && classIds.Count > 0 && raceIds.Count > 0; i++)
            {
                string raceId = raceIds[UnityEngine.Random.Range(0, raceIds.Count)];
                RoguelikeCharacterState candidate = _characterFactory.Create(classIds[i % classIds.Count], raceId);
                if (candidate == null)
                    continue;

                _lookLogic.Complete(candidate, characters.Concat(candidates).ToList());
                candidates.Add(candidate);
            }

            return candidates;
        }

        private static List<string> Shuffle(IEnumerable<string> source)
        {
            List<string> list = source.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int other = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[other]) = (list[other], list[i]);
            }

            return list;
        }
    }
}
