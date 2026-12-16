using System;
using System.Collections.Generic;
using System.IO;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Queues;
using Modules.Space.Scripts.Implementation.State.Actions;
using Modules.State.Scripts.Actions.Core;
using Modules.State.Scripts.Actions.Interfaces;
using Modules.State.Scripts.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using UnityEngine;

namespace Modules.Space.Scripts.Implementation.State
{
    /// <summary>
    /// Space profile on disk. <see cref="Init"/> prepares the folder. <see cref="LoadProfileState"/> reads the file.
        /// Player-progress writes go through state-actions. The file is written after every 10 successful actions and on quit.
        /// An action can force that write immediately. <see cref="Save"/> writes immediately. The flight ECS world does not store this profile.
    /// </summary>
    public sealed class SpaceStateManager : IStateManager<SpaceProfile>
    {
        public const string SAVE_FOLDER = "Space";
        public const string PROFILE_FILE_NAME = "profile.json";

        private static readonly JsonSerializerSettings SETTINGS = new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() },
            Formatting = Formatting.Indented
        };

        private const int SAVE_BATCH_SIZE = 10;

        private SpaceDefinitionsManager _definitions;
        private StateLogic<SpaceProfile> _logic;
        private bool _quitHooked;

        public string ProfileDirectory { get; private set; }
        public string ProfileFilePath { get; private set; }
        public bool IsReady { get; private set; }
        public SpaceProfile Profile { get; private set; }
        public SpaceProfile State => Profile;

        public void Init(SpaceDefinitionsManager definitions)
        {
            if (string.IsNullOrEmpty(Application.persistentDataPath))
                throw new InvalidOperationException("Application.persistentDataPath is empty.");

            _definitions = definitions;
            ProfileDirectory = Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
            Directory.CreateDirectory(ProfileDirectory);
            ProfileFilePath = Path.Combine(ProfileDirectory, PROFILE_FILE_NAME);
            _logic = new StateLogic<SpaceProfile>(this, Save, SAVE_BATCH_SIZE);
            HookQuit();
            Profile = null;
            IsReady = false;
        }

        public bool TrySetMaxCount(string queueId, int maxCount)
        {
            return Apply(new SetSpaceQueueMaxCountStateAction(queueId, maxCount));
        }

        public bool TryEnqueue(string queueId, string targetId, IReadOnlyList<SpaceTimeModifier> modifiers, long nowUnixMs)
        {
            return Apply(new EnqueueSpaceStateAction(_definitions, queueId, targetId, modifiers, nowUnixMs));
        }

        public bool TryEnqueueSkill(string skillId, long nowUnixMs)
        {
            return Apply(new EnqueueSpaceSkillStateAction(_definitions, skillId, nowUnixMs));
        }

        public bool TryRemoveQueuedSkill(string skillId, long nowUnixMs)
        {
            return Apply(new RemoveSpaceQueuedSkillStateAction(skillId, nowUnixMs));
        }

        public bool TryAdvanceQueues(long nowUnixMs)
        {
            return Apply(new AdvanceSpaceQueuesStateAction(_definitions, nowUnixMs));
        }

        public bool TryAddQueueBoost(SpaceQueueType queueType, string tag, int deltaMilli, long expiresAtUnixMs, long nowUnixMs)
        {
            return Apply(new AddSpaceQueueBoostStateAction(_definitions, queueType, tag, deltaMilli, expiresAtUnixMs, nowUnixMs));
        }

        public bool TryInstallModule(string shipId, int slotIndex, string moduleId)
        {
            return Apply(new InstallSpaceModuleStateAction(_definitions, shipId, slotIndex, moduleId));
        }

        public bool TryRemoveModule(string shipId, int slotIndex)
        {
            return Apply(new RemoveSpaceModuleStateAction(_definitions, shipId, slotIndex));
        }

        public bool TryAddCargo(string shipId, SpaceCargoItemType itemType, string defId, int count)
        {
            return Apply(new AddSpaceCargoStateAction(_definitions, shipId, itemType, defId, count));
        }

        public bool TryRemoveCargo(string shipId, int cellIndex, int count)
        {
            return Apply(new RemoveSpaceCargoStateAction(shipId, cellIndex, count));
        }

        public bool TryTakeAmmo(string shipId, string preferredId, SpaceAmmoType ammoType, SpaceSizeType ammoSize, int maxCount, out string ammoId, out int count)
        {
            var action = new TakeSpaceAmmoStateAction(_definitions, shipId, preferredId, ammoType, ammoSize, maxCount);
            var ok = Apply(action);
            ammoId = action.AmmoId;
            count = action.Count;
            return ok && count > 0;
        }

        public bool TryTakeExactAmmo(string shipId, string defId, SpaceAmmoType ammoType, SpaceSizeType ammoSize, int maxCount, out int count)
        {
            var action = new TakeSpaceAmmoStateAction(_definitions, shipId, defId, ammoType, ammoSize, maxCount, true);
            var ok = Apply(action);
            count = action.Count;
            return ok && count > 0;
        }

        public bool TryPutSlotItem(string shipId, int slotIndex, string itemId, int count)
        {
            return Apply(new PutSpaceSlotItemStateAction(_definitions, shipId, slotIndex, itemId, count));
        }

        public bool TrySetSlotItem(string shipId, int slotIndex, string itemId, int count)
        {
            return Apply(new SetSpaceSlotItemStateAction(_definitions, shipId, slotIndex, itemId, count));
        }

        public bool TrySetSlotItemCount(string shipId, int slotIndex, int count)
        {
            return Apply(new SetSpaceSlotItemCountStateAction(_definitions, shipId, slotIndex, count));
        }

        public bool TryClearSlotItem(string shipId, int slotIndex)
        {
            return Apply(new ClearSpaceSlotItemStateAction(_definitions, shipId, slotIndex));
        }

        public bool TryDestroyActiveShip()
        {
            var ship = Profile != null ? Profile.ActiveShip() : null;
            if (ship == null || string.IsNullOrEmpty(ship.Id))
            {
                UnityEngine.Debug.LogError("[Space] Active ship was not marked destroyed. There is no active ship.");
                return false;
            }

            return Apply(new DestroySpaceShipStateAction(ship.Id), true);
        }

        public bool TryGrantSkill(string skillId)
        {
            return Apply(new GrantSpaceSkillStateAction(_definitions, skillId));
        }

        public bool TryStudySkill(string skillId)
        {
            return Apply(new StudySpaceSkillStateAction(_definitions, skillId));
        }

        public bool TrySetSkillLevel(string skillId, int level)
        {
            return Apply(new SetSpaceSkillLevelStateAction(_definitions, skillId, level));
        }

        public void SaveProfileState(string profileId, bool useLightEncryption = false, string encryptionKey = null)
        {
            if (string.IsNullOrEmpty(ProfileDirectory))
                return;

            ProfileFilePath = Path.Combine(ProfileDirectory, FileNameOf(profileId));
            Save();
        }

        public SpaceProfile LoadProfileState(string profileId, bool useLightEncryption = false, string encryptionKey = null)
        {
            if (string.IsNullOrEmpty(ProfileDirectory))
                throw new InvalidOperationException("Space profile folder is not ready. Call Init first.");

            ProfileFilePath = Path.Combine(ProfileDirectory, FileNameOf(profileId));
            Profile = ReadOrCreate();
            IsReady = Apply(new EnsureSpaceQueuesStateAction())
                && Apply(new EnsureSpaceShipStateAction(_definitions))
                && Apply(new EnsureSpaceSkillsStateAction(_definitions));
            Apply(new AdvanceSpaceQueuesStateAction(_definitions, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            return Profile;
        }

        public bool DeleteProfileState(string profileId)
        {
            if (string.IsNullOrEmpty(ProfileDirectory))
                return false;

            var path = Path.Combine(ProfileDirectory, FileNameOf(profileId));
            if (!File.Exists(path))
                return false;

            File.Delete(path);
            if (string.Equals(path, ProfileFilePath, StringComparison.OrdinalIgnoreCase))
            {
                Profile = null;
                IsReady = false;
            }

            return true;
        }

        private bool Apply(IStateAction<SpaceProfile> action, bool forceSave = false)
        {
            if (_logic == null || Profile == null)
                return false;

            var result = _logic.ProcessAction(action, forceSave);
            if (result != null && result.IsValid)
                return true;

            UnityEngine.Debug.LogWarning("[Space] Profile action failed: " + (result != null ? result.ErrorMessage : "no result"));
            return false;
        }

        public void Save()
        {
            if (string.IsNullOrEmpty(ProfileFilePath) || Profile == null)
                return;

            var json = JsonConvert.SerializeObject(Profile, SETTINGS);
            File.WriteAllText(ProfileFilePath, json);
        }

        private void HookQuit()
        {
            if (_quitHooked)
                return;

            Application.quitting += OnQuitting;
            _quitHooked = true;
        }

        private void OnQuitting()
        {
            Save();
        }

        private SpaceProfile ReadOrCreate()
        {
            if (!File.Exists(ProfileFilePath))
                return new SpaceProfile();

            var json = File.ReadAllText(ProfileFilePath);
            if (string.IsNullOrWhiteSpace(json))
                return new SpaceProfile();

            var profile = JsonConvert.DeserializeObject<SpaceProfile>(json, SETTINGS);
            return profile ?? new SpaceProfile();
        }

        private static string FileNameOf(string profileId)
        {
            if (string.IsNullOrEmpty(profileId))
                return PROFILE_FILE_NAME;

            var name = Path.GetFileName(profileId);
            return string.IsNullOrEmpty(name) ? PROFILE_FILE_NAME : name;
        }
    }
}
