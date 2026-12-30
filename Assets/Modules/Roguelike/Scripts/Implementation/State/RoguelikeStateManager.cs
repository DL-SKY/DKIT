using System;
using System.IO;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State.Actions;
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

        public bool IsReady { get; private set; }

        public void Init()
        {
            Init(new RoguelikeSaveManager(Path.Combine(Application.persistentDataPath, SAVE_FOLDER)));
            _logic = new StateLogic<RoguelikeProfile>(this, Save, SAVE_BATCH_SIZE);
            State = null;
            IsReady = false;
        }

        public void Load()
        {
            LoadProfileState(PROFILE_ID);
            // The id is assigned by an action: the base load creates a new state twice, so a random id in CreateNewState would differ from the saved one.
            IsReady = Apply(new EnsureRoguelikePlayerIdStateAction(), true);
        }

        public void Save()
        {
            if (State != null)
                SaveProfileState(PROFILE_ID);
        }

        /// <summary>
        /// Saved at once: the level must be the same after a restart. When the save fails, the profile keeps its previous raid.
        /// </summary>
        public bool StartRaid(RoguelikeLevelState level, bool canReplace = false)
        {
            RoguelikeRaidState previous = State?.Raid;
            try
            {
                return Apply(new StartRoguelikeRaidStateAction(level, canReplace), true);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] The new raid was not saved: {exception.Message}");
                if (State != null)
                    State.Raid = previous;

                return false;
            }
        }

        public bool PlaceHero(RoguelikeCreatureState hero)
        {
            return ApplyAndTrySave(new PlaceRoguelikeHeroStateAction(hero), true);
        }

        /// <summary>Saved at once: a phone may close the game without a quit event.</summary>
        public bool StepHero(Vector2Int cell)
        {
            return ApplyAndTrySave(new StepRoguelikeHeroStateAction(RoguelikeCellState.From(cell)), true);
        }

        /// <summary>Saved with the next step: a lost look direction costs nothing.</summary>
        public bool TurnHero(RoguelikeDirection facing)
        {
            return ApplyAndTrySave(new TurnRoguelikeHeroStateAction(facing), false);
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
            try
            {
                return Apply(action, forceSave);
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] The profile was not saved: {exception.Message}");
                return true;
            }
        }

        private bool Apply(IStateAction<RoguelikeProfile> action, bool forceSave = false)
        {
            if (_logic == null)
                return false;

            var result = _logic.ProcessAction(action, forceSave);
            if (result.IsValid)
                return true;

            UnityEngine.Debug.LogWarning("[Roguelike] Profile action failed: " + result.ErrorMessage);
            return false;
        }
    }
}
