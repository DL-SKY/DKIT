using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Modules.Save.Scripts.Interfaces;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Interfaces;
using Modules.State.Scripts.Core;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.State
{
    /// <summary>
    /// Roguelike profile on disk. Player-progress writes go through state-actions.
    /// The file is written after every 10 successful actions and on quit. An action can force that write immediately.
    /// </summary>
    public sealed class RoguelikeStateManager : StateManager<RoguelikeProfile>
    {
        public const string SAVE_FOLDER = "Roguelike";
        public const string PROFILE_ID = "profile";

        private const int SAVE_BATCH_SIZE = 10;

        private StateLogic<RoguelikeProfile> _logic;
        private int _unsavedCount;

        /// <summary>A character has put on or moved an item.</summary>
        public event Action EquipmentChanged;

        public bool IsReady { get; private set; }

        public void Init()
        {
            InitWith(new RoguelikeSaveManager(Path.Combine(Application.persistentDataPath, SAVE_FOLDER)));
        }

        public void InitWith(ISaveManager saveManager)
        {
            Init(saveManager);
            // It does not save by itself: an error there would lose the result of an action that is already done.
            _logic = new StateLogic<RoguelikeProfile>(this, null, SAVE_BATCH_SIZE);
            _unsavedCount = 0;
            State = null;
            IsReady = false;
        }

        public void Load()
        {
            LoadProfileState(PROFILE_ID);
            // The id is assigned by an action: the base load creates a new state twice, so a random id in CreateNewState would differ from the saved one.
            IsReady = Apply(new EnsureRoguelikePlayerIdStateAction(), true);
            // Before anything looks at the class: with an unknown one the character would lose what it wears.
            RenameRoguelikeClassesStateAction rename = new RenameRoguelikeClassesStateAction();
            if (IsReady && rename.HasWork(State))
                ApplyAndTrySave(rename, true);
        }

        public void Save()
        {
            if (State == null)
                return;

            SaveProfileState(PROFILE_ID);
            _unsavedCount = 0;
        }

        /// <summary>
        /// Saved at once: the level must be the same after a restart. When the save fails, the profile keeps its previous raid.
        /// </summary>
        public bool StartRaid(RoguelikeRaidState raid, bool canReplace = false)
        {
            RoguelikeRaidState previous = State?.Raid;
            double? secondsToNextRaid = State?.Reports.LastOrDefault()?.SecondsToNextRaid;
            try
            {
                return Apply(new StartRoguelikeRaidStateAction(raid, canReplace), true);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] The new raid was not saved: {exception.Message}");
                // Saved too: the failed save could have left the new raid in a temporary file.
                ApplyAndTrySave(new RestoreRoguelikeRaidStateAction(previous, secondsToNextRaid), true);
                return false;
            }
        }

        public bool SetLanguage(SystemLanguage language)
        {
            return ApplyAndTrySave(new SetRoguelikeLanguageStateAction(language), true);
        }

        /// <summary>Saved at once: a restart must not open the briefing again.</summary>
        public bool ShowQuestBriefing()
        {
            return ApplyAndTrySave(new ShowRoguelikeQuestBriefingStateAction(), true);
        }

        public bool AddCharacter(RoguelikeCharacterState character)
        {
            return ApplyAndTrySave(new AddRoguelikeCharacterStateAction(character), true);
        }

        public bool RemoveCharacter(string characterId)
        {
            return ApplyAndTrySave(new RemoveRoguelikeCharacterStateAction(characterId), true);
        }

        /// <summary>Saved at once: a restart must not give other candidates.</summary>
        public bool SetCandidates(List<RoguelikeCharacterState> candidates)
        {
            return ApplyAndTrySave(new SetRoguelikeCandidatesStateAction(candidates), true);
        }

        public bool HireCandidate(string candidateId, int maxCharacters)
        {
            return ApplyAndTrySave(new HireRoguelikeCandidateStateAction(candidateId, maxCharacters), true);
        }

        public bool DismissCharacter(RoguelikeStashLogic logic, string characterId)
        {
            return ApplyAndTrySave(new DismissRoguelikeCharacterStateAction(logic, characterId), true);
        }

        public bool StoreItem(RoguelikeStashLogic logic, string characterId, string itemUid)
        {
            return ApplyAndTrySave(new StoreRoguelikeItemStateAction(logic, characterId, itemUid), true);
        }

        public bool StoreUnequippedItems(RoguelikeStashLogic logic, string characterId)
        {
            return ApplyAndTrySave(new StoreRoguelikeUnequippedItemsStateAction(logic, characterId), true);
        }

        public bool TakeItem(RoguelikeStashLogic logic, string characterId, string itemUid)
        {
            return ApplyAndTrySave(new TakeRoguelikeItemStateAction(logic, characterId, itemUid), true);
        }

        public bool DeleteStashItem(string itemUid)
        {
            return ApplyAndTrySave(new DeleteRoguelikeStashItemStateAction(itemUid), true);
        }

        /// <summary>Whether the slots fit the item is checked by <see cref="Characters.RoguelikeEquipmentRules"/>.</summary>
        public bool EquipItem(RoguelikeEquipmentRules rules, string characterId, string itemUid, IReadOnlyList<string> slotIds)
        {
            if (!ApplyAndTrySave(new EquipRoguelikeItemStateAction(rules, characterId, itemUid, slotIds), true))
                return false;

            EquipmentChanged?.Invoke();
            return true;
        }

        /// <summary>A profile may be older than the slots of its race and than Classes, Races and SlotCount of items. What may not be worn any more goes to the backpack, even an overfull one.</summary>
        public void TakeOffLostItems(RoguelikeEquipmentRules rules)
        {
            TakeOffLostRoguelikeItemsStateAction action = new TakeOffLostRoguelikeItemsStateAction(rules);
            if (action.HasWork(State))
                ApplyAndTrySave(action, true);
        }

        /// <summary>See <see cref="CompleteRoguelikeSkillsStateAction"/>.</summary>
        public void CompleteSkills(RoguelikeDefinitionsManager definitions)
        {
            CompleteRoguelikeSkillsStateAction action = new CompleteRoguelikeSkillsStateAction(definitions.Classes);
            if (action.HasWork(State))
                ApplyAndTrySave(action, true);
        }

        /// <summary>A profile may be older than portraits and names without keys. Saved at once: the next start must show the same people.</summary>
        public void CompleteLooks(RoguelikeLookLogic logic)
        {
            CompleteRoguelikeLooksStateAction action = new CompleteRoguelikeLooksStateAction(logic);
            if (action.HasWork(State))
                ApplyAndTrySave(action, true);
        }

        public bool TakeOffItem(RoguelikeEquipmentRules rules, string characterId, string itemUid)
        {
            if (!ApplyAndTrySave(new TakeOffRoguelikeItemStateAction(rules, characterId, itemUid), true))
                return false;

            EquipmentChanged?.Invoke();
            return true;
        }

        /// <summary>Costs gold of the player, see <see cref="Definitions.RoguelikeRulesDef.CurseRemovalPrice"/>.</summary>
        public bool RemoveCurse(RoguelikeEquipmentRules rules, string characterId, string itemUid)
        {
            return ApplyAndTrySave(new RemoveRoguelikeCurseStateAction(rules, characterId, itemUid), true);
        }

        /// <summary>A scroll or holy water at home. In a raid it is a turn. Saved at once: the spent thing must not return.</summary>
        public bool ApplyItemAtHome(RoguelikeHomeItems logic, string sourceUid, string targetUid)
        {
            return ApplyAndTrySave(new ApplyRoguelikeItemStateAction(logic, sourceUid, targetUid), true);
        }

        /// <summary>False when there is no free cell on the level.</summary>
        public bool ThrowItem(RoguelikeHeroItemLogic logic, string itemUid)
        {
            ThrowRoguelikeItemStateAction action = new ThrowRoguelikeItemStateAction(logic, itemUid);
            return ApplyAndTrySave(action, true) && action.IsThrown;
        }

        /// <param name="homeSeed">For the next options of a character at home. A raid has its own random state.</param>
        public bool ChooseReward(RoguelikeRewardLogic logic, string characterId, string option, int homeSeed = 0)
        {
            return ApplyAndTrySave(new ChooseRoguelikeRewardStateAction(logic, characterId, option, homeSeed), true);
        }

        /// <summary>A potion of experience at home. In a raid it is a turn. Saved at once: a restart must not give other rewards.</summary>
        /// <param name="seed">For the options of a new level.</param>
        public bool DrinkAtHome(RoguelikeHeroItemLogic logic, string characterId, string itemUid, int seed)
        {
            return ApplyAndTrySave(new DrinkRoguelikePotionStateAction(logic, characterId, itemUid, seed), true);
        }

        public bool PlaceHero(RoguelikeCreatureState hero, RoguelikeLevelMap map, int sightRange)
        {
            return ApplyAndTrySave(new PlaceRoguelikeHeroStateAction(hero, map, sightRange), true);
        }

        public bool PlaceEnemies(List<RoguelikeEnemyState> enemies, long randomState)
        {
            return ApplyAndTrySave(new PlaceRoguelikeEnemiesStateAction(enemies, randomState), true);
        }

        /// <summary>
        /// Saved at once: a phone may close the game without a quit event. A new look direction waits for the next turn, losing it costs nothing.
        /// </summary>
        public bool PlayTurn(RoguelikeTurnLogic logic, RoguelikeHeroMove move, out RoguelikeTurn turn)
        {
            PlayRoguelikeTurnStateAction action = new PlayRoguelikeTurnStateAction(logic, move);
            bool isDone = ApplyAndTrySave(action, move.SpendsTurn);
            turn = action.Turn;
            if (isDone && (move.Kind == RoguelikeHeroMoveKind.Equip || move.Kind == RoguelikeHeroMoveKind.TakeOff))
                EquipmentChanged?.Invoke();

            return isDone && turn != null;
        }

        /// <summary>Saved at once, as every turn.</summary>
        public bool EnterLevel(RoguelikeRaidState next, RoguelikeCharacterStats stats, RoguelikeRaidChoice choice)
        {
            return ApplyAndTrySave(new EnterRoguelikeLevelStateAction(next, stats, choice), true);
        }

        public bool FinishRaid(RoguelikeRaidChoice choice, RoguelikeDefinitionsManager definitions)
        {
            return ApplyAndTrySave(new FinishRoguelikeRaidStateAction(choice, definitions), true);
        }

        /// <summary>Saved at once: the character and its things must not come back after a restart.</summary>
        public bool AbandonRaid()
        {
            return ApplyAndTrySave(new AbandonRoguelikeRaidStateAction(), true);
        }

        public bool DropRaid()
        {
            return Apply(new DropRoguelikeRaidStateAction(), true);
        }

        protected override void OnApplicationQuitting()
        {
            Save();
        }

        protected override RoguelikeProfile CreateNewState(string profileId)
        {
            return new RoguelikeProfile();
        }

        // The action is already done when the save fails. The game goes on, and the next action saves again.
        private bool ApplyAndTrySave(IStateAction<RoguelikeProfile> action, bool forceSave)
        {
            // An error in the rules is not hidden behind a failed save.
            if (!Apply(action))
                return false;

            if (!forceSave && _unsavedCount < SAVE_BATCH_SIZE)
                return true;

            try
            {
                Save();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] The profile was not saved: {exception.Message}");
            }

            return true;
        }

        // Throws when the save fails.
        private bool Apply(IStateAction<RoguelikeProfile> action, bool forceSave = false)
        {
            if (_logic == null)
                return false;

            var result = _logic.ProcessAction(action);
            if (!result.IsValid)
            {
                UnityEngine.Debug.LogWarning("[Roguelike] Profile action failed: " + result.ErrorMessage);
                return false;
            }

            _unsavedCount++;
            if (forceSave)
                Save();

            return true;
        }
    }
}
