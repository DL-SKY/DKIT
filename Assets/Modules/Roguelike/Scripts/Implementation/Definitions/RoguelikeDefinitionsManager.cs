using System.Collections.Generic;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Roguelike definition catalog. Records live in Roguelike Resources.
    /// </summary>
    public sealed class RoguelikeDefinitionsManager
    {
        private readonly List<string> _loadIssues = new List<string>();

        public bool IsReady { get; private set; }
        public RoguelikeCameraSettingsDef CameraSettings { get; private set; }
        public IReadOnlyDictionary<string, RoguelikeRoomDef> Rooms { get; private set; } = new Dictionary<string, RoguelikeRoomDef>();
        public IReadOnlyDictionary<string, RoguelikeLevelDef> Levels { get; private set; } = new Dictionary<string, RoguelikeLevelDef>();
        public IReadOnlyDictionary<string, RoguelikeLevelStyleDef> Styles { get; private set; } = new Dictionary<string, RoguelikeLevelStyleDef>();

        /// <summary>Records that were skipped while loading. They do not affect <see cref="IsReady"/>.</summary>
        public IReadOnlyList<string> LoadIssues => _loadIssues;

        public void Init()
        {
            _loadIssues.Clear();
            CameraSettings = RoguelikeDefinitionLoader.LoadSingle<RoguelikeCameraSettingsDef>(RoguelikeDefinitionLoader.CAMERA_SETTINGS_PATH);
            Rooms = RoguelikeDefinitionLoader.Load<RoguelikeRoomDef>(RoguelikeDefinitionLoader.ROOMS_PATH, _loadIssues);
            Levels = RoguelikeDefinitionLoader.Load<RoguelikeLevelDef>(RoguelikeDefinitionLoader.LEVELS_PATH, _loadIssues);
            Styles = RoguelikeDefinitionLoader.Load<RoguelikeLevelStyleDef>(RoguelikeDefinitionLoader.STYLES_PATH, _loadIssues);
            IsReady = CameraSettings != null && CameraSettings.IsUsable();
        }
    }
}
