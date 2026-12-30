using System.Linq;
using Modules.Cheats.Scripts.Editor.Core;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace Modules.Roguelike.Scripts.Editor.Cheats.Sections
{
    /// <summary>
    /// Starts a raid from a chosen level and looks around it.
    /// </summary>
    public sealed class RoguelikeRaidCheatSection : CheatSectionBase
    {
        private string _raidId = RoguelikeRaidDef.DEFAULT_ID;
        private int _depth = 1;
        private int _seed = 1;
        private int _roomIndex;
        private int _directionIndex;

        public override string Id => "Raid";

        public override int Order => -997;

        public override void DrawContent()
        {
            RoguelikeStateManager stateManager = Resolve<RoguelikeStateManager>();
            if (stateManager == null || !stateManager.IsReady)
            {
                DrawHelpInfo("Нужен Play и загруженный профиль.");
                return;
            }

            DrawRaid(stateManager);

            RoguelikeLevelPresenter presenter = Resolve<RoguelikeLevelPresenter>();
            if (IsLevelShown(presenter))
                DrawLook(presenter);
        }

        private void DrawRaid(RoguelikeStateManager stateManager)
        {
            RoguelikeRaidState raid = stateManager.State.Raid;
            EditorGUILayout.LabelField(raid?.Level == null ? "Raid: —" : $"Raid: {raid.Level.LevelId}, seed {raid.Level.Seed}");
            _raidId = EditorGUILayout.TextField("Raid", _raidId);
            _depth = EditorGUILayout.IntField("Depth", _depth);
            _seed = EditorGUILayout.IntField("Seed", _seed);

            if (GUILayout.Button("Replace raid with this level", GUILayout.Height(24f)))
                ReplaceRaid(stateManager);

            using (new EditorGUI.DisabledScope(raid == null))
            {
                if (GUILayout.Button("Drop raid", GUILayout.Height(24f)))
                    stateManager.DropRaid();
            }
        }

        private void ReplaceRaid(RoguelikeStateManager stateManager)
        {
            RoguelikeProfile profile = stateManager.State;
            string characterId = profile.Raid?.CharacterId
                ?? profile.Characters.FirstOrDefault()?.Id;
            if (characterId == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] Hire somebody in the menu first.");
                return;
            }

            if (!Resolve<RoguelikeRaidStarter>().TryStart(characterId, _raidId, _seed, true, _depth))
                return;

            // In the menu the level appears after the Play button.
            RoguelikeLevelPresenter presenter = Resolve<RoguelikeLevelPresenter>();
            if (IsLevelShown(presenter))
                presenter.TryShow();

            _roomIndex = 0;
        }

        private void DrawLook(RoguelikeLevelPresenter presenter)
        {
            RoguelikeLevel level = presenter.Level;
            EditorGUILayout.Space(6f);
            DrawSectionHeader("Look around:");
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Previous room"))
                LookFromRoom(presenter, _roomIndex + level.Rooms.Count - 1);
            if (GUILayout.Button("Next room"))
                LookFromRoom(presenter, _roomIndex + 1);
            if (GUILayout.Button("Turn right"))
            {
                _directionIndex++;
                LookFromRoom(presenter, _roomIndex);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void LookFromRoom(RoguelikeLevelPresenter presenter, int roomIndex)
        {
            RoguelikeLevel level = presenter.Level;
            _roomIndex = roomIndex % level.Rooms.Count;
            _directionIndex %= RoguelikeGridPaths.DIRECTIONS.Count;
            presenter.PlaceCamera(FindOpenCell(level, level.Rooms[_roomIndex].Bounds), RoguelikeGridPaths.DIRECTIONS[_directionIndex]);
        }

        // The middle of a room may be a wall, so the closest open cell is taken.
        private static Vector2Int FindOpenCell(RoguelikeLevel level, RectInt bounds)
        {
            Vector2Int best = bounds.position;
            float bestDistance = float.MaxValue;
            foreach (Vector2Int cell in bounds.allPositionsWithin)
            {
                float distance = Vector2.Distance(cell, bounds.center - Vector2.one * 0.5f);
                if (distance >= bestDistance || !level.IsWalkable(cell, false))
                    continue;

                bestDistance = distance;
                best = cell;
            }

            return best;
        }

        private static bool IsLevelShown(RoguelikeLevelPresenter presenter)
        {
            return presenter?.Level != null && Object.FindAnyObjectByType<RoguelikeLevelRoot>() != null;
        }

        private static T Resolve<T>() where T : class
        {
            return Application.isPlaying && ProjectContext.HasInstance
                ? ProjectContext.Instance.Container.TryResolve<T>()
                : null;
        }
    }
}
