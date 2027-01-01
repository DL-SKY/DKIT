using System;
using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Generation;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Shows the saved level on the current scene. New and loaded raids go the same way.
    /// </summary>
    public sealed class RoguelikeLevelPresenter
    {
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeHeroLogic _heroLogic;
        private readonly RoguelikeLevelMapCache _maps;
        private readonly RoguelikeSignDescriber _signDescriber;
        private readonly RoguelikeLocalization _localization;

        private RoguelikeLevelRoot _root;
        private RoguelikeHeroMotion _heroMotion;
        private RoguelikeHeroLook _heroLook;
        private RoguelikeHandsView _hands;
        private RoguelikeEnemiesView _enemies;
        private RoguelikeFloorView _floor;
        private RoguelikeSecretHintsView _secretHints;
        private int _markedEnemyId;

        /// <summary>The hero has acted, the turn is shown to the end or another level is shown.</summary>
        public event Action Changed;

        /// <summary>An event of the turn is about to be shown. The state already has the result of the whole turn.</summary>
        public event Action<RoguelikeTurnEvent> TurnEventStarted;

        /// <summary>Things from the chest opened in the last turn. Null when there was none.</summary>
        public IReadOnlyList<RoguelikeChestItem> ChestItems { get; private set; }

        /// <summary>Level on the scene. Null until the first successful <see cref="TryShow"/>.</summary>
        public RoguelikeLevel Level { get; private set; }

        /// <summary>Enemy the player has chosen for shots and spells. Zero means the nearest one.</summary>
        public int ChosenEnemyId { get; private set; }

        /// <summary>Whom the next attack is for: the chosen enemy or the marked one. During a turn it is the one marked before it. Zero when there is none.</summary>
        public int TargetId => ChosenEnemyId != 0 ? ChosenEnemyId : _markedEnemyId;

        /// <summary>True from the action of the hero to the end of the last event.</summary>
        public bool IsTurnPlaying => _heroMotion != null && _heroMotion.IsBusy;

        public RoguelikeLevelPresenter(
            RoguelikeStateManager stateManager,
            RoguelikeDefinitionsManager definitions,
            RoguelikeHeroLogic heroLogic,
            RoguelikeLevelMapCache maps,
            RoguelikeSignDescriber signDescriber,
            RoguelikeLocalization localization)
        {
            _stateManager = stateManager;
            _definitions = definitions;
            _heroLogic = heroLogic;
            _maps = maps;
            _signDescriber = signDescriber;
            _localization = localization;
            _stateManager.EquipmentChanged += ShowHands;
        }

        /// <summary>False when the level was not shown to the end. Never throws: the task queue of the start and the descent need a result.</summary>
        public bool TryShow()
        {
            try
            {
                return Show();
            }
            catch (Exception exception)
            {
                UnityEngine.Debug.LogError($"[Roguelike] Level was not shown: {exception}");
                return false;
            }
        }

        private bool Show()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            RoguelikeLevelState state = raid?.Level;
            if (!RoguelikeLevelStateMapper.IsUsable(state) || raid.Enemies == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] There is no saved level to show.");
                return false;
            }

            RoguelikeLevelStyle style = LoadStyle(state.LevelId);
            if (style == null)
                return false;

            RoguelikeLevel level = _maps.Get(state).Level;
            Camera camera = Camera.main;
            if (!RoguelikeHeroRules.IsPlaced(level, raid.Hero) || camera == null)
            {
                UnityEngine.Debug.LogError("[Roguelike] The hero is not on the level or the scene has no main camera.");
                return false;
            }

            if (_root != null)
            {
                // Destroyed at the end of the frame, but it must stop moving the camera now.
                _root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_root.gameObject);
            }

            Level = level;
            ChosenEnemyId = 0;
            ChestItems = null;
            bool isLastLevel = IsLastLevel(raid);
            _root = RoguelikeLevelRoot.Create(level, style, isLastLevel);
            RoguelikeLevelLighting.Apply(level, style.Light, isLastLevel);
            RoguelikeCameraFrame.Attach(camera);
            _enemies = _root.gameObject.AddComponent<RoguelikeEnemiesView>();
            _enemies.Init(raid.Enemies, _definitions, _localization, camera, _root);
            _enemies.EventStarted += OnTurnEventStarted;
            _floor = _root.gameObject.AddComponent<RoguelikeFloorView>();
            _floor.Init(raid, _definitions, camera.transform, _enemies);
            _secretHints = _root.gameObject.AddComponent<RoguelikeSecretHintsView>();
            _secretHints.Init(level, camera, _enemies.Quad, style.WallTexture);
            _hands = RoguelikeHandsView.Attach(camera);
            _heroMotion = _root.gameObject.AddComponent<RoguelikeHeroMotion>();
            _heroLook = new RoguelikeHeroLook(_definitions.CameraSettings);
            _heroMotion.Init(_heroLogic, _root, camera.transform, _heroLook, _enemies, _hands, raid.Hero);
            _heroMotion.TurnShown += OnTurnShown;
            _heroMotion.Acted += () => Changed?.Invoke();
            ShowHands();
            ShowMarks();
            Changed?.Invoke();
            return true;
        }

        private void OnTurnShown(RoguelikeTurn turn)
        {
            // Repairs what the events have not shown. A dead hero has no raid.
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (raid != null)
                _floor.Sync(raid);

            // Not shown yet things of the previous turn are kept.
            ChestItems = turn.ChestItems ?? ChestItems;
            ShowMarks();
            Changed?.Invoke();
        }

        private void ShowMarks()
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (raid?.Enemies == null)
                return;

            RoguelikeTarget? target = _heroLogic.TryGetTarget(out RoguelikeTarget found, ChosenEnemyId) ? found : (RoguelikeTarget?)null;
            // The choice is over when the enemy is dead or out of reach. It must not come back by itself later.
            if (target?.Id != ChosenEnemyId)
                ChosenEnemyId = 0;

            _markedEnemyId = target?.Id ?? 0;
            _enemies.ShowMarks(raid.Enemies, _heroLogic.FindVisibleEnemies(), _markedEnemyId, _signDescriber.GetEnemySigns);
        }

        /// <summary>Where the target is on the screen now. Null when it is not seen. Changes every frame.</summary>
        public RoguelikeTargetMark? FindTargetMark()
        {
            if (_enemies == null)
                return null;

            // A dead hero has no raid, the last picture stays as it is.
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            return _enemies.FindTargetMark(cell => raid?.Hero == null
                || _maps.Get(raid.Level).CanSee(raid, raid.Hero.Cell.ToVector(), cell, _definitions.Rules.SightRange));
        }

        private void OnTurnEventStarted(RoguelikeTurnEvent turnEvent)
        {
            // A dead hero has no raid: the wall stays closed on the last picture.
            RoguelikeLevelState state = _stateManager.State.Raid?.Level;
            if (turnEvent.Kind == RoguelikeTurnEventKind.WallOpened && state != null)
            {
                Level = _maps.Get(state).Level;
                _root.OpenSecretWall(Level, turnEvent.Cell);
                _secretHints.Show(Level);
            }

            _floor.ShowEvent(turnEvent);
            TurnEventStarted?.Invoke(turnEvent);
        }

        // Also called when no level is shown: items are moved in the menu too.
        private void ShowHands()
        {
            RoguelikeProfile profile = _stateManager.State;
            RoguelikeCharacterState character = profile?.FindCharacter(profile.Raid?.CharacterId);
            if (_hands != null)
                _hands.Show(character == null ? new List<RoguelikeHeldItem>() : RoguelikeHeldItems.Find(character, _definitions));
        }

        /// <summary>
        /// A tap on the 3D window. An enemy in reach becomes the target, a secret wall opens. It never attacks.
        /// </summary>
        public void Interact(Vector2 screenPoint)
        {
            if (_enemies == null)
                return;

            List<RoguelikeEnemyState> targets = _heroLogic.FindChoices();
            int enemyId = RoguelikeTargeting.ChooseTouched(
                _enemies.FindAt(screenPoint, Camera.main, targets.ConvertAll(enemy => enemy.Id)), TargetId);
            if (enemyId == 0)
            {
                if (_heroLogic.CanOpenWall())
                    SendCommand(RoguelikeHeroCommand.OpenWall);

                return;
            }

            ChosenEnemyId = enemyId;
            // The marks show the end of the turn, so they wait for its last event.
            if (IsTurnPlaying)
                return;

            ShowMarks();
            Changed?.Invoke();
        }

        /// <summary>Visible enemy under the point of the screen, the current target before others. Null when there is none.</summary>
        public RoguelikeEnemyState FindEnemyAt(Vector2 screenPoint)
        {
            if (_enemies == null)
                return null;

            List<RoguelikeEnemyState> visible = _heroLogic.FindVisibleEnemies();
            List<int> touched = _enemies.FindAt(screenPoint, Camera.main, visible.ConvertAll(enemy => enemy.Id));
            if (touched.Count == 0)
                return null;

            int enemyId = touched.Contains(TargetId) ? TargetId : touched[0];
            return visible.Find(enemy => enemy.Id == enemyId);
        }

        /// <summary>
        /// Visible thing on the floor under the point of the screen. Null when there is none or a nearer enemy is touched. An enemy may stand on the thing.
        /// </summary>
        public RoguelikeFloorItemState FindFloorItemAt(Vector2 screenPoint)
        {
            RoguelikeRaidState raid = _stateManager.State?.Raid;
            if (_floor == null || raid?.Hero == null)
                return null;

            Vector2Int hero = raid.Hero.Cell.ToVector();
            Vector2Int? cell = _floor.FindItemAt(screenPoint, Camera.main, 0f, CanSee);
            RoguelikeEnemyState enemy = FindEnemyAt(screenPoint);
            if (enemy != null)
            {
                // The nearer one is taken. The picture of a thing also wins over the zone around an enemy.
                bool isThing = cell.HasValue
                    && ((cell.Value - hero).sqrMagnitude <= (enemy.Cell.ToVector() - hero).sqrMagnitude
                        || !_enemies.IsOnPicture(enemy.Id, screenPoint, Camera.main));
                return isThing ? raid.FindItemAt(cell.Value) : null;
            }

            cell = cell ?? _floor.FindItemAt(screenPoint, Camera.main, Screen.width * RoguelikeEnemiesView.TOUCH_SIZE, CanSee);
            return cell.HasValue ? raid.FindItemAt(cell.Value) : null;

            bool CanSee(Vector2Int itemCell)
            {
                return _maps.Get(raid.Level).CanSee(raid, hero, itemCell, _definitions.Rules.SightRange);
            }
        }

        /// <summary>Throws a stack from the backpack. It takes no turn. False during a turn and when there is no place.</summary>
        public bool TryThrow(string itemUid)
        {
            if (_floor == null || IsTurnPlaying || !_heroLogic.TryThrow(itemUid))
                return false;

            _floor.Sync(_stateManager.State.Raid, true);
            ShowMarks();
            Changed?.Invoke();
            return true;
        }

        public bool TryChooseReward(string option)
        {
            if (IsTurnPlaying || !_heroLogic.TryChooseReward(option))
                return false;

            // It may change the chance to hit or give a skill.
            ShowMarks();
            Changed?.Invoke();
            return true;
        }

        /// <summary>A window is open: the hero must not go on by itself.</summary>
        public void Pause()
        {
            ChestItems = null;
            StopWalking();
        }

        /// <summary>Forgets the action remembered during the turn. A found chest still waits for its window.</summary>
        public void StopWalking()
        {
            if (_heroMotion != null)
                _heroMotion.Pause();
        }

        /// <summary>Ignored while no level is shown.</summary>
        public void SendCommand(RoguelikeHeroAction action)
        {
            if (_heroMotion != null)
                _heroMotion.Send(action);
        }

        // The map comes from the save and only the look comes from the definitions.
        // A lost level or style must not lock the player out of a started raid.
        private RoguelikeLevelStyle LoadStyle(string levelId)
        {
            string styleId = null;
            if (levelId != null && _definitions.Levels.TryGetValue(levelId, out RoguelikeLevelDef level))
                styleId = level.Style;

            RoguelikeLevelStyle style = TryLoadStyle(styleId);
            if (style != null || styleId == RoguelikeLevelStyleDef.DEFAULT_ID)
                return style;

            UnityEngine.Debug.LogError($"[Roguelike] Level '{levelId}' is shown in the style '{RoguelikeLevelStyleDef.DEFAULT_ID}'.");
            return TryLoadStyle(RoguelikeLevelStyleDef.DEFAULT_ID);
        }

        private RoguelikeLevelStyle TryLoadStyle(string styleId)
        {
            if (styleId == null || !_definitions.Styles.TryGetValue(styleId, out RoguelikeLevelStyleDef definition))
            {
                UnityEngine.Debug.LogError($"[Roguelike] Style '{styleId}' was not found.");
                return null;
            }

            List<string> issues = new List<string>();
            RoguelikeLevelStyle style = RoguelikeLevelStyleLoader.Load(definition, issues);
            if (style == null)
                UnityEngine.Debug.LogError("[Roguelike] " + string.Join("\n", issues));

            return style;
        }

        /// <param name="screenPixels">Movement of the pointer since the last call.</param>
        public void DragLook(Vector2 screenPixels)
        {
            _heroLook?.Drag(screenPixels / Screen.width);
        }

        public void ReleaseLook()
        {
            _heroLook?.Release();
        }

        /// <summary>For cheats: the camera returns to the hero with the next command or a look around.</summary>
        public void PlaceCamera(Vector2Int cell, Vector2Int facing)
        {
            Pose pose = RoguelikeLevelGeometry.GetEyePose(cell, facing);
            Camera.main.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private bool IsLastLevel(RoguelikeRaidState raid)
        {
            return _definitions.Raids.TryGetValue(raid.RaidId, out RoguelikeRaidDef raidDef)
                && raid.Depth >= raidDef.Levels.Count;
        }
    }
}
