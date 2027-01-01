using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Enemies on the scene. Plays the events of a turn one by one and never changes the state.
    /// </summary>
    public sealed class RoguelikeEnemiesView : MonoBehaviour
    {
        // They are in Resources, so the shader gets into a build.
        private const string MATERIAL_PATH = "Styles/Roguelike/Creature";
        private const string SHADOW_MATERIAL_PATH = "Styles/Roguelike/CreatureShadow";
        private const string SHADOW_PATH = "Enemies/Roguelike/Shadow";

        private const string DANGER_PATH = "Effects/Roguelike/DangerCell";

        // Above the shadows.
        private const float DANGER_HEIGHT = 0.02f;
        private const float EVENT_SECONDS = 0.3f;
        private const float MISS_SECONDS = 0.35f;
        private const float SHOT_SECONDS = 0.18f;
        private const float PREPARE_SECONDS = 0.45f;

        // They have their own animations and do not make the player wait.
        private const float FREE_SECONDS = 0.02f;

        // Over the head. All of them are in the window of the enemy.
        private const int MAX_SIGNS = 3;

        // Part of the screen width.
        public const float TOUCH_SIZE = 0.16f;

        private static readonly Color DAMAGE_COLOR = new Color(1f, 0.9f, 0.5f);
        private static readonly Color CRITICAL_COLOR = new Color(1f, 0.45f, 0.2f);
        private static readonly Color NOTICE_COLOR = new Color(1f, 0.3f, 0.3f);
        private static readonly Color HEAL_COLOR = new Color(0.45f, 1f, 0.45f);

        private readonly Dictionary<int, RoguelikeEnemyView> _enemies = new Dictionary<int, RoguelikeEnemyView>();
        private readonly Queue<RoguelikeTurnEvent> _events = new Queue<RoguelikeTurnEvent>();
        private readonly Dictionary<int, GameObject> _dangerCells = new Dictionary<int, GameObject>();
        private Mesh _mesh;
        private Material _material;
        private RoguelikeDefinitionsManager _definitions;
        private RoguelikeLocalization _localization;
        private RoguelikeShotView _shot;
        private Camera _view;
        private Transform _camera;
        private RoguelikeLevelRoot _root;
        private RoguelikeTurnEvent _event;
        private float _time;
        private float _duration;

        /// <summary>An event is about to be shown.</summary>
        public event Action<RoguelikeTurnEvent> EventStarted;

        public bool IsPlaying => _event != null || _events.Count > 0 || _enemies.Values.Any(enemy => enemy.IsMoving);

        /// <summary>Flat square one unit in size, it stands on its pivot.</summary>
        public Mesh Quad => _mesh;

        public Material Material => _material;

        public Texture2D Shadow { get; private set; }

        public Material ShadowMaterial { get; private set; }

        public void Init(
            IReadOnlyList<RoguelikeEnemyState> enemies,
            RoguelikeDefinitionsManager definitions,
            RoguelikeLocalization localization,
            Camera eye,
            RoguelikeLevelRoot root)
        {
            _root = root;
            _definitions = definitions;
            _localization = localization;
            _view = eye;
            _camera = eye.transform;
            _mesh = CreateQuad();
            _material = Resources.Load<Material>(MATERIAL_PATH);
            _shot = RoguelikeShotView.Create(transform, _mesh, _material);
            Shadow = Resources.Load<Texture2D>(SHADOW_PATH);
            ShadowMaterial = Resources.Load<Material>(SHADOW_MATERIAL_PATH);
            foreach (RoguelikeEnemyState enemy in enemies)
            {
                RoguelikeEnemyDef definition = definitions.Enemies[enemy.EnemyId];
                Texture2D texture = Resources.Load<Texture2D>(definition.Sprite ?? string.Empty);
                if (texture == null)
                {
                    // The enemy still fights, so something must be seen.
                    UnityEngine.Debug.LogError($"[Roguelike] Sprite of '{enemy.EnemyId}' was not found.");
                    texture = Texture2D.whiteTexture;
                }

                RoguelikeEnemyView view = RoguelikeEnemyView.Create(
                    transform, $"Enemy {enemy.Id} {enemy.EnemyId}", texture, definition.SignHeight, Shadow, _mesh, _material, ShadowMaterial);
                view.PlaceAt(enemy.Cell.ToVector());
                _root.SetDoorOpen(view.Cell, true);
                view.Mood = enemy.Mood;
                _enemies.Add(enemy.Id, view);
                if (enemy.StrikeCell.HasValue)
                    ShowDanger(enemy.Id, enemy.StrikeCell.Value.ToVector());
            }
        }

        /// <summary>
        /// Shows the events that go together with the step of the hero: enemies that only walk.
        /// The rest is passed to <see cref="Play"/> after the step.
        /// </summary>
        /// <returns>Number of shown events.</returns>
        public int PlayFirstMoves(IReadOnlyList<RoguelikeTurnEvent> events)
        {
            int count = 0;
            while (count < events.Count && events[count].Kind == RoguelikeTurnEventKind.EnemyMoved)
                Move(events[count++]);

            return count;
        }

        public void Play(IReadOnlyList<RoguelikeTurnEvent> events, int firstIndex)
        {
            for (int i = firstIndex; i < events.Count; i++)
                _events.Enqueue(events[i]);

            StartNextEvent();
        }

        public bool IsAt(Vector2Int cell)
        {
            return _enemies.Values.Any(enemy => enemy.Cell == cell);
        }

        /// <summary>Icons of the states above the heads, the most urgent ones, and who is the target.</summary>
        public void ShowMarks(
            IReadOnlyList<RoguelikeEnemyState> enemies,
            IReadOnlyCollection<RoguelikeEnemyState> visible,
            int targetId,
            Func<RoguelikeEnemyState, List<RoguelikeSign>> getSigns)
        {
            foreach (RoguelikeEnemyState enemy in enemies)
            {
                if (!_enemies.TryGetValue(enemy.Id, out RoguelikeEnemyView view))
                    continue;

                view.IsSeen = visible.Contains(enemy);
                view.ShowMarks(getSigns(enemy).Where(sign => sign.IsOverHead).Take(MAX_SIGNS).ToList(), enemy.Id == targetId);
            }
        }

        /// <summary>Where to show the health of the target. Null when there is no target or it is out of the frame.</summary>
        /// <param name="canSee">Whether the hero sees the cell: an enemy may go behind a corner in the middle of a turn.</param>
        public RoguelikeTargetMark? FindTargetMark(Func<Vector2Int, bool> canSee)
        {
            foreach (RoguelikeEnemyView enemy in _enemies.Values)
            {
                if (enemy.IsTarget)
                    return canSee(enemy.Cell) ? enemy.FindMark(_view) : null;
            }

            return null;
        }

        /// <summary>
        /// Enemies under the point of the screen. A hit on a picture goes first, the nearest to the camera at the beginning.
        /// When all pictures are missed, wider zones work, the nearest to the point at the beginning.
        /// </summary>
        /// <param name="ids">Only these enemies count.</param>
        public List<int> FindAt(Vector2 screenPoint, Camera camera, IReadOnlyCollection<int> ids)
        {
            List<int> hit = Find(0f, (view, distance) => (view.transform.position - camera.transform.position).sqrMagnitude);
            return hit.Count > 0 ? hit : Find(Screen.width * TOUCH_SIZE, (view, distance) => distance);

            List<int> Find(float minSize, Func<RoguelikeEnemyView, float, float> getOrder)
            {
                List<KeyValuePair<int, float>> found = new List<KeyValuePair<int, float>>();
                foreach (KeyValuePair<int, RoguelikeEnemyView> pair in _enemies)
                {
                    if (ids.Contains(pair.Key) && pair.Value.IsUnder(screenPoint, camera, minSize, out float distance))
                        found.Add(new KeyValuePair<int, float>(pair.Key, getOrder(pair.Value, distance)));
                }

                return found.OrderBy(item => item.Value).Select(item => item.Key).ToList();
            }
        }

        /// <summary>True when the point is on the picture itself, not in the wider zone around it.</summary>
        public bool IsOnPicture(int enemyId, Vector2 screenPoint, Camera camera)
        {
            return _enemies.TryGetValue(enemyId, out RoguelikeEnemyView view) && view.IsUnder(screenPoint, camera, 0f, out _);
        }

        private void ShowDanger(int enemyId, Vector2Int cell)
        {
            HideDanger(enemyId);
            GameObject mark = new GameObject("Danger " + enemyId);
            mark.transform.SetParent(transform, false);
            mark.transform.localPosition = RoguelikeLevelGeometry.GetFloorCenter(cell)
                + new Vector3(0f, DANGER_HEIGHT, -RoguelikeLevelGeometry.CELL_SIZE * 0.5f);
            mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mark.transform.localScale = Vector3.one * RoguelikeLevelGeometry.CELL_SIZE;
            RoguelikePicture.Add(mark, Resources.Load<Texture2D>(DANGER_PATH), _mesh, _material);
            _dangerCells.Add(enemyId, mark);
        }

        private void HideDanger(int enemyId)
        {
            if (!_dangerCells.TryGetValue(enemyId, out GameObject mark))
                return;

            _dangerCells.Remove(enemyId);
            Destroy(mark);
        }

        private void Update()
        {
            if (_event == null)
                StartNextEvent();
            else
                AnimateEvent();
        }

        // Steps take no turn in the queue: all of them are shown together. Any other event waits for them.
        private void StartNextEvent()
        {
            while (_events.Count > 0 && _events.Peek().Kind == RoguelikeTurnEventKind.EnemyMoved)
                Move(_events.Dequeue());

            if (_events.Count > 0 && !_enemies.Values.Any(enemy => enemy.IsMoving))
                StartEvent(_events.Dequeue());
        }

        private void Move(RoguelikeTurnEvent turnEvent)
        {
            if (!_enemies.TryGetValue(turnEvent.EnemyId, out RoguelikeEnemyView enemy))
                return;

            Vector2Int from = enemy.Cell;
            enemy.MoveTo(turnEvent.Cell);
            _root.SetDoorOpen(from, false);
            _root.SetDoorOpen(turnEvent.Cell, true);
        }

        // After the camera has moved.
        private void LateUpdate()
        {
            foreach (RoguelikeEnemyView enemy in _enemies.Values)
                enemy.Face(_view);
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
        }

        private void StartEvent(RoguelikeTurnEvent turnEvent)
        {
            _event = turnEvent;
            _time = 0f;
            _duration = GetDuration(turnEvent.Kind);
            if (_enemies.TryGetValue(turnEvent.EnemyId, out RoguelikeEnemyView enemy))
            {
                switch (turnEvent.Kind)
                {
                    case RoguelikeTurnEventKind.HeroMissed:
                        enemy.ShowText(_localization.Get(RoguelikeTextKeys.ENEMY_MISSED_NOTE), Color.white);
                        break;
                    case RoguelikeTurnEventKind.EnemyDamaged:
                        enemy.ShowText(
                            turnEvent.IsCritical ? turnEvent.Damage + "!" : turnEvent.Damage.ToString(),
                            turnEvent.IsCritical ? CRITICAL_COLOR : DAMAGE_COLOR,
                            FindStatus(turnEvent.StatusId)?.Sprite);
                        break;
                    case RoguelikeTurnEventKind.EnemyHealed:
                        enemy.ShowText("+" + turnEvent.Damage, HEAL_COLOR);
                        break;
                    case RoguelikeTurnEventKind.HeroShot:
                        _shot.Fly(turnEvent.Shot, GetHandPoint(), enemy.Middle, SHOT_SECONDS);
                        break;
                    case RoguelikeTurnEventKind.EnemyShot:
                        _shot.Fly(turnEvent.Shot, enemy.Middle, GetHandPoint(), SHOT_SECONDS);
                        break;
                    case RoguelikeTurnEventKind.StrikePrepared:
                        enemy.ShowText(string.Empty, NOTICE_COLOR, RoguelikeSignDescriber.STRIKE_SPRITE);
                        ShowDanger(turnEvent.EnemyId, turnEvent.Cell);
                        break;
                    case RoguelikeTurnEventKind.StatusApplied:
                        enemy.ShowText(string.Empty, NOTICE_COLOR, FindStatus(turnEvent.StatusId)?.Sprite);
                        break;
                    case RoguelikeTurnEventKind.StatusBlocked:
                        // The icon of what protects the enemy.
                        enemy.ShowText(string.Empty, NOTICE_COLOR, FindStatus(turnEvent.StatusId)?.Sprite);
                        break;
                    case RoguelikeTurnEventKind.EnemyDied:
                        enemy.ShowMarks(new List<RoguelikeSign>(), false);
                        break;
                    case RoguelikeTurnEventKind.StrikeCancelled:
                    case RoguelikeTurnEventKind.EnemySkipped:
                        enemy.ShowText(string.Empty, NOTICE_COLOR, RoguelikeSignDescriber.SKIP_SPRITE);
                        break;
                    case RoguelikeTurnEventKind.EnemyWokeUp:
                    case RoguelikeTurnEventKind.EnemyNoticed:
                        enemy.ShowText(string.Empty, NOTICE_COLOR, RoguelikeSignDescriber.CHASING_SPRITE);
                        enemy.HideSign(RoguelikeSignDescriber.ASLEEP_ID);
                        enemy.Mood = RoguelikeEnemyMood.Chasing;
                        enemy.IsSeen = true;
                        break;
                }
            }

            if (turnEvent.Kind != RoguelikeTurnEventKind.StrikePrepared)
                HideDangerAfter(turnEvent);

            EventStarted?.Invoke(turnEvent);
        }

        // Only a strike and the death take the mark away: other enemies and statuses act while it is on the floor.
        private void HideDangerAfter(RoguelikeTurnEvent turnEvent)
        {
            bool isStrike = turnEvent.Kind == RoguelikeTurnEventKind.HeroDamaged && turnEvent.IsCritical;
            if (isStrike
                || turnEvent.Kind == RoguelikeTurnEventKind.StrikeMissed
                || turnEvent.Kind == RoguelikeTurnEventKind.StrikeCancelled
                || turnEvent.Kind == RoguelikeTurnEventKind.EnemyDied)
            {
                HideDanger(turnEvent.EnemyId);
                if (_enemies.TryGetValue(turnEvent.EnemyId, out RoguelikeEnemyView enemy))
                    enemy.HideSign(RoguelikeSignDescriber.STRIKE_ID);
            }
        }

        private RoguelikeStatusDef FindStatus(string statusId)
        {
            return statusId != null && _definitions.Statuses.TryGetValue(statusId, out RoguelikeStatusDef status) ? status : null;
        }

        // A little below the eye, where the weapon is.
        private Vector3 GetHandPoint()
        {
            return _camera.position + _camera.forward * 0.5f - _camera.up * 0.35f;
        }

        private static float GetDuration(RoguelikeTurnEventKind kind)
        {
            switch (kind)
            {
                case RoguelikeTurnEventKind.HeroMissed:
                    return MISS_SECONDS;
                case RoguelikeTurnEventKind.HeroShot:
                case RoguelikeTurnEventKind.EnemyShot:
                    return SHOT_SECONDS;
                case RoguelikeTurnEventKind.StrikePrepared:
                    return PREPARE_SECONDS;
                case RoguelikeTurnEventKind.ItemTaken:
                case RoguelikeTurnEventKind.ItemDropped:
                case RoguelikeTurnEventKind.HeroHealed:
                case RoguelikeTurnEventKind.EnemyHealed:
                case RoguelikeTurnEventKind.PropertyLearned:
                case RoguelikeTurnEventKind.CurseFound:
                case RoguelikeTurnEventKind.ItemIdentified:
                case RoguelikeTurnEventKind.CurseRemoved:
                case RoguelikeTurnEventKind.HeroStatusApplied:
                    return FREE_SECONDS;
                default:
                    return EVENT_SECONDS;
            }
        }

        private void AnimateEvent()
        {
            _time += Time.deltaTime;
            float part = Mathf.Clamp01(_time / _duration);
            _enemies.TryGetValue(_event.EnemyId, out RoguelikeEnemyView enemy);
            if (enemy != null)
                enemy.Animate(GetAnimation(_event.Kind), part);

            if (part < 1f)
                return;

            if (enemy != null)
                enemy.Stop();

            if (_event.Kind == RoguelikeTurnEventKind.EnemyDied && enemy != null)
            {
                _enemies.Remove(_event.EnemyId);
                // Whoever comes to the door later opens it again.
                _root.SetDoorOpen(enemy.Cell, false);
                Destroy(enemy.gameObject);
            }

            _event = null;
        }

        private static RoguelikeEnemyAnimation GetAnimation(RoguelikeTurnEventKind kind)
        {
            switch (kind)
            {
                case RoguelikeTurnEventKind.EnemyDamaged:
                    return RoguelikeEnemyAnimation.Hit;
                case RoguelikeTurnEventKind.EnemyDied:
                    return RoguelikeEnemyAnimation.Death;
                case RoguelikeTurnEventKind.EnemyWokeUp:
                case RoguelikeTurnEventKind.EnemyNoticed:
                case RoguelikeTurnEventKind.StrikePrepared:
                    return RoguelikeEnemyAnimation.WakeUp;
                case RoguelikeTurnEventKind.StrikeMissed:
                case RoguelikeTurnEventKind.EnemyMissed:
                case RoguelikeTurnEventKind.HeroDamaged:
                    return RoguelikeEnemyAnimation.Attack;
                default:
                    return RoguelikeEnemyAnimation.None;
            }
        }

        // The pivot is at the bottom, where the enemy stands.
        private static Mesh CreateQuad()
        {
            Mesh mesh = new Mesh
            {
                name = "Creature",
                vertices = new[] { new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f), new Vector3(-0.5f, 1f), new Vector3(0.5f, 1f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
