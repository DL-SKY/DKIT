using Modules.Roguelike.Scripts.Implementation.State.Actions;
using Modules.Save.Scripts.Core;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Interfaces;
using Modules.State.Scripts.Core;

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
            Init(SAVE_FOLDER, SaveManager.DEFAULT_FILE_EXTENSION, SaveManager.DEFAULT_ENCRYPTION_KEY);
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

        protected override void OnApplicationQuitting()
        {
            Save();
        }

        protected override RoguelikeProfile CreateNewState(string profileId)
        {
            return new RoguelikeProfile();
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
