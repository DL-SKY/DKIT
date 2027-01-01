using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Things and chests on the floor. Follows the state and never changes it.
    /// </summary>
    public sealed class RoguelikeFloorView : MonoBehaviour
    {
        private const string CLOSED_CHEST_PATH = "Effects/Roguelike/ChestClosed";
        private const string OPEN_CHEST_PATH = "Effects/Roguelike/ChestOpen";
        private const string CLOSED_REWARD_CHEST_PATH = "Effects/Roguelike/RewardChestClosed";
        private const string OPEN_REWARD_CHEST_PATH = "Effects/Roguelike/RewardChestOpen";

        // Smaller than enemies: a sword on the floor is not as big as a wolf.
        private const float ITEM_PIXELS_PER_UNIT = 48f;
        private const float CHEST_PIXELS_PER_UNIT = 34f;
        private const float TAKE_SECONDS = 0.3f;
        private const float DROP_SECONDS = 0.35f;
        private const float DROP_HEIGHT = 0.9f;

        // An enemy in the same cell stands behind the thing.
        private const float FRONT_SHIFT = 0.2f;

        // A chest under the feet would hide everything else, so in the own cell figures are smaller and farther.
        private const float FEET_DISTANCE = 0.9f;
        private const float FREE_DISTANCE = 2f;
        private const float FEET_SHIFT = 0.8f;
        private const float FEET_SCALE = 0.45f;

        private readonly Dictionary<Vector2Int, Thing> _items = new Dictionary<Vector2Int, Thing>();
        private readonly Dictionary<Vector2Int, RoguelikeFigureView> _chests = new Dictionary<Vector2Int, RoguelikeFigureView>();
        private readonly HashSet<Vector2Int> _rewardChests = new HashSet<Vector2Int>();
        private readonly List<Flight> _flights = new List<Flight>();
        private RoguelikeDefinitionsManager _definitions;
        private Transform _camera;
        private Mesh _mesh;
        private Material _material;
        private Material _shadowMaterial;
        private Texture2D _shadow;

        public void Init(RoguelikeRaidState raid, RoguelikeDefinitionsManager definitions, Transform cameraTransform, RoguelikeEnemiesView enemies)
        {
            _definitions = definitions;
            _camera = cameraTransform;
            _mesh = enemies.Quad;
            _material = enemies.Material;
            _shadowMaterial = enemies.ShadowMaterial;
            _shadow = enemies.Shadow;
            Sync(raid);
        }

        /// <summary>Makes the scene the same as the state. New things fall when <paramref name="isAnimated"/> is set.</summary>
        public void Sync(RoguelikeRaidState raid, bool isAnimated = false)
        {
            foreach (Vector2Int cell in _items.Keys.Where(cell => raid.FindItemAt(cell)?.Item.ItemId != _items[cell].ItemId).ToList())
                Remove(cell);

            foreach (RoguelikeFloorItemState item in raid.FloorItems)
            {
                Vector2Int cell = item.Cell.ToVector();
                if (_items.ContainsKey(cell))
                    continue;

                Add(cell, item.Item.ItemId);
                if (isAnimated)
                    Drop(_items[cell].Figure);
            }

            foreach (RoguelikeChestState chest in raid.Chests)
                ShowChest(chest);
        }

        /// <summary>The state already has the end of the turn, so the event itself says what to show.</summary>
        public void ShowEvent(RoguelikeTurnEvent turnEvent)
        {
            switch (turnEvent.Kind)
            {
                case RoguelikeTurnEventKind.ItemTaken:
                    if (!_items.TryGetValue(turnEvent.Cell, out Thing taken))
                        return;

                    _items.Remove(turnEvent.Cell);
                    _flights.Add(new Flight { Figure = taken.Figure, From = taken.Figure.transform.position, Duration = TAKE_SECONDS, IsTaken = true });
                    break;
                case RoguelikeTurnEventKind.ItemDropped:
                    if (!_items.ContainsKey(turnEvent.Cell))
                        Add(turnEvent.Cell, turnEvent.ItemId);

                    Drop(_items[turnEvent.Cell].Figure);
                    break;
                case RoguelikeTurnEventKind.ChestOpened:
                    ShowChest(turnEvent.Cell, true, IsRewardChest(turnEvent.Cell));
                    break;
            }
        }

        /// <summary>
        /// Cell of the thing under the point of the screen. The picture nearest to the camera wins,
        /// with a touch zone of <paramref name="minSize"/> pixels the one nearest to the point. Null when there is none.
        /// </summary>
        /// <param name="minSize">Zero for the pictures themselves.</param>
        /// <param name="canSee">Only things in these cells count.</param>
        public Vector2Int? FindItemAt(Vector2 screenPoint, Camera camera, float minSize, Func<Vector2Int, bool> canSee)
        {
            Vector2Int? found = null;
            float best = float.MaxValue;
            foreach (KeyValuePair<Vector2Int, Thing> pair in _items)
            {
                RoguelikeFigureView figure = pair.Value.Figure;
                if (!figure.IsUnder(screenPoint, camera, minSize, out float distance) || !canSee(pair.Key))
                    continue;

                float order = minSize > 0f ? distance : (figure.transform.position - camera.transform.position).sqrMagnitude;
                if (order >= best)
                    continue;

                best = order;
                found = pair.Key;
            }

            return found;
        }

        private void Update()
        {
            for (int i = _flights.Count - 1; i >= 0; i--)
            {
                Flight flight = _flights[i];
                if (flight.Figure == null)
                {
                    _flights.RemoveAt(i);
                    continue;
                }

                flight.Time += UnityEngine.Time.deltaTime;
                float part = Mathf.Clamp01(flight.Time / flight.Duration);
                if (flight.IsTaken)
                {
                    flight.Figure.transform.position = Vector3.Lerp(flight.From, GetHandPoint(), part * part);
                    flight.Figure.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.3f, part);
                }
                else
                {
                    flight.Figure.Body.localPosition = Vector3.up * (DROP_HEIGHT * (1f - part * part)) + Vector3.back * FRONT_SHIFT;
                }

                if (part < 1f)
                    continue;

                _flights.RemoveAt(i);
                if (flight.IsTaken)
                    Destroy(flight.Figure.gameObject);
            }
        }

        // After the camera has moved.
        private void LateUpdate()
        {
            foreach (KeyValuePair<Vector2Int, Thing> pair in _items)
                Turn(pair.Value.Figure, pair.Key);

            foreach (KeyValuePair<Vector2Int, RoguelikeFigureView> pair in _chests)
                Turn(pair.Value, pair.Key);

            foreach (Flight flight in _flights.Where(flight => flight.IsTaken))
                flight.Figure.Face(_camera.forward);
        }

        private void Turn(RoguelikeFigureView figure, Vector2Int cell)
        {
            figure.Face(_camera.forward);
            Vector3 center = RoguelikeLevelGeometry.GetFloorCenter(cell);
            Vector3 way = center - _camera.position;
            way.y = 0f;
            float distance = way.magnitude;
            float closeness = Mathf.InverseLerp(FREE_DISTANCE, FEET_DISTANCE, distance);
            figure.transform.localPosition = center + way.normalized * (FEET_SHIFT * closeness);
            figure.transform.localScale = Vector3.one * Mathf.Lerp(1f, FEET_SCALE, closeness);
        }

        private void Drop(RoguelikeFigureView figure)
        {
            _flights.RemoveAll(flight => flight.Figure == figure);
            _flights.Add(new Flight { Figure = figure, Duration = DROP_SECONDS });
        }

        private void Add(Vector2Int cell, string itemId)
        {
            string path = itemId != null && _definitions.Items.TryGetValue(itemId, out RoguelikeItemDef item) ? item.Sprite : null;
            RoguelikeFigureView figure = CreateFigure($"Item {itemId}", path, cell, ITEM_PIXELS_PER_UNIT);
            _items.Add(cell, new Thing { ItemId = itemId, Figure = figure });
        }

        private void Remove(Vector2Int cell)
        {
            Destroy(_items[cell].Figure.gameObject);
            _items.Remove(cell);
        }

        private void ShowChest(RoguelikeChestState chest)
        {
            Vector2Int cell = chest.Cell.ToVector();
            if (chest.IsReward)
                _rewardChests.Add(cell);

            ShowChest(cell, chest.IsOpen, chest.IsReward);
        }

        private void ShowChest(Vector2Int cell, bool isOpen, bool isReward)
        {
            string path = isReward
                ? (isOpen ? OPEN_REWARD_CHEST_PATH : CLOSED_REWARD_CHEST_PATH)
                : (isOpen ? OPEN_CHEST_PATH : CLOSED_CHEST_PATH);
            if (_chests.TryGetValue(cell, out RoguelikeFigureView chest))
                chest.Show(LoadTexture(path));
            else
                _chests.Add(cell, CreateFigure(isReward ? "RewardChest" : "Chest", path, cell, CHEST_PIXELS_PER_UNIT));
        }

        private bool IsRewardChest(Vector2Int cell)
        {
            return _rewardChests.Contains(cell);
        }

        private RoguelikeFigureView CreateFigure(string figureName, string path, Vector2Int cell, float pixelsPerUnit)
        {
            RoguelikeFigureView figure = RoguelikeFigureView.Create(
                transform, figureName, LoadTexture(path), _shadow, _mesh, _material, _shadowMaterial, pixelsPerUnit);
            figure.transform.localPosition = RoguelikeLevelGeometry.GetFloorCenter(cell);
            figure.Body.localPosition = Vector3.back * FRONT_SHIFT;
            return figure;
        }

        // A thing without a picture can still be taken, so something must be seen.
        private static Texture2D LoadTexture(string path)
        {
            Texture2D texture = string.IsNullOrEmpty(path) ? null : Resources.Load<Texture2D>(path);
            if (texture != null)
                return texture;

            UnityEngine.Debug.LogError($"[Roguelike] Picture '{path}' was not found.");
            return Texture2D.whiteTexture;
        }

        // Below the eye, where the backpack might be.
        private Vector3 GetHandPoint()
        {
            return _camera.position + _camera.forward * 0.5f - _camera.up * 0.6f;
        }

        private sealed class Thing
        {
            public string ItemId;
            public RoguelikeFigureView Figure;
        }

        private sealed class Flight
        {
            public RoguelikeFigureView Figure;
            public Vector3 From;
            public float Duration;
            public float Time;
            public bool IsTaken;
        }
    }
}
