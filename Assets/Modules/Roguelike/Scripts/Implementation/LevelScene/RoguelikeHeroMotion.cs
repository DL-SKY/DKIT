using System;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Passes commands to the logic and shows their results with the camera and the doors.
    /// It lives on the level object, so a new level starts with a clean one.
    /// </summary>
    public sealed class RoguelikeHeroMotion : MonoBehaviour
    {
        private const float STEP_SECONDS = 0.25f;
        private const float TURN_SECONDS = 0.2f;
        private const float BUMP_SECONDS = 0.15f;
        private const float BUMP_DISTANCE = 0.15f;
        private const float ATTACK_SECONDS = 0.2f;
        private const float ATTACK_DISTANCE = 0.35f;
        private const float WAIT_SECONDS = 0.1f;

        // Longer than a step: an ordinary tap must not spend a second turn.
        private const float HOLD_SECONDS = 0.4f;

        // The eye is close to the back edge of its cell and must not get into the wall behind.
        private const float BACK_BUMP_DISTANCE = 0.05f;

        private RoguelikeHeroLogic _logic;
        private RoguelikeLevelRoot _root;
        private Transform _camera;
        private RoguelikeHeroLook _look;
        private RoguelikeEnemiesView _enemies;
        private RoguelikeHandsView _hands;

        private Vector2Int _cell;
        private Vector3 _point;
        private Quaternion _rotation;
        private Quaternion _shownLook = Quaternion.identity;
        private Vector3 _fromPoint;
        private Vector3 _toPoint;
        private Quaternion _fromRotation;
        private Quaternion _toRotation;
        private Vector3 _bump;
        private float _duration;
        private float _time;
        private bool _isMoving;
        private bool _isWatching;
        private RoguelikeTurn _turn;
        private bool _stopsSteps;
        private int _shownEventCount;
        private Vector2Int? _doorToClose;
        private RoguelikeHeroAction? _nextAction;
        private bool _isNextBlind;
        private RoguelikeHeroCommand? _heldStep;
        private float _holdTime;

        /// <summary>The state has changed: an action has begun.</summary>
        public event Action Acted;

        /// <summary>Everything that has happened in the turn is shown.</summary>
        public event Action<RoguelikeTurn> TurnShown;

        public bool IsBusy => _isMoving || _isWatching;

        public void Init(
            RoguelikeHeroLogic logic,
            RoguelikeLevelRoot root,
            Transform cameraTransform,
            RoguelikeHeroLook look,
            RoguelikeEnemiesView enemies,
            RoguelikeHandsView hands,
            RoguelikeCreatureState hero)
        {
            _logic = logic;
            _root = root;
            _camera = cameraTransform;
            _look = look;
            _enemies = enemies;
            _hands = hands;
            _cell = hero.Cell.ToVector();
            _toPoint = RoguelikeLevelGeometry.GetFloorCenter(_cell);
            _toRotation = GetRotation(hero.Facing);
            _root.SetDoorOpen(_cell, true);
            Place(_toPoint, _toRotation);
        }

        /// <summary>During a turn the last command is remembered and carried out right after it.</summary>
        public void Send(RoguelikeHeroAction action)
        {
            if (!IsBusy)
            {
                Execute(action);
                return;
            }

            _nextAction = action;
            // The hero still moves, so the player has not seen the events of this turn.
            _isNextBlind = _isMoving;
        }

        /// <summary>Makes a step and keeps walking until <see cref="Release"/> or a wall.</summary>
        public void Hold(RoguelikeHeroCommand step)
        {
            _heldStep = step;
            _holdTime = 0f;
            Send(step);
        }

        public void Release()
        {
            _heldStep = null;
        }

        /// <summary>Forgets everything the player has asked for: a window is open now.</summary>
        public void Pause()
        {
            _heldStep = null;
            _nextAction = null;
        }

        private static bool IsStop(RoguelikeTurnEventKind kind)
        {
            return kind != RoguelikeTurnEventKind.EnemyMoved
                && kind != RoguelikeTurnEventKind.ItemTaken
                && kind != RoguelikeTurnEventKind.HeroHealed;
        }

        private void Execute(RoguelikeHeroAction action)
        {
            if (!_logic.TryExecute(action, out RoguelikeTurn turn))
                return;

            _turn = turn;
            _stopsSteps = turn.StopsWalking || turn.Events.Exists(turnEvent => IsStop(turnEvent.Kind));
            RoguelikeHeroMove move = turn.Move;
            // Walking stops when something happens: the player decides what to do next.
            if (_stopsSteps)
                _heldStep = null;

            _fromPoint = _toPoint;
            _fromRotation = _toRotation;
            _toPoint = RoguelikeLevelGeometry.GetFloorCenter(move.Cell);
            _toRotation = GetRotation(move.Facing);
            _bump = Vector3.zero;
            _time = 0f;
            _isMoving = true;
            switch (move.Kind)
            {
                case RoguelikeHeroMoveKind.Step:
                    _duration = STEP_SECONDS;
                    _hands.PlayStep();
                    LeaveCell(move.Cell);
                    break;
                case RoguelikeHeroMoveKind.Turn:
                    _duration = TURN_SECONDS;
                    break;
                case RoguelikeHeroMoveKind.Attack:
                    _duration = ATTACK_SECONDS;
                    _hands.PlayAttack(turn.WeaponUid);
                    _heldStep = null;
                    _bump = RoguelikeLevelGeometry.GetDirection(move.Way.ToOffset()) * ATTACK_DISTANCE;
                    break;
                case RoguelikeHeroMoveKind.UseSkill:
                    // A leap is the only skill that moves the hero.
                    if (move.Cell != _cell)
                    {
                        _duration = STEP_SECONDS;
                        LeaveCell(move.Cell);
                        break;
                    }

                    _duration = WAIT_SECONDS;
                    _hands.PlayAttack(turn.WeaponUid);
                    break;
                case RoguelikeHeroMoveKind.Guard:
                case RoguelikeHeroMoveKind.UseItem:
                case RoguelikeHeroMoveKind.Equip:
                case RoguelikeHeroMoveKind.TakeOff:
                case RoguelikeHeroMoveKind.Wait:
                case RoguelikeHeroMoveKind.OpenWall:
                    _duration = WAIT_SECONDS;
                    break;
                default:
                    _duration = BUMP_SECONDS;
                    _heldStep = null;
                    bool isBack = move.Way == move.Facing.Turn(2);
                    _bump = RoguelikeLevelGeometry.GetDirection(move.Way.ToOffset()) * (isBack ? BACK_BUMP_DISTANCE : BUMP_DISTANCE);
                    break;
            }

            _shownEventCount = _enemies.PlayFirstMoves(turn.Events);
            if (move.Kind != RoguelikeHeroMoveKind.Blocked)
                Acted?.Invoke();
        }

        private void LeaveCell(Vector2Int cell)
        {
            _root.SetDoorOpen(cell, true);
            _doorToClose = _cell;
            _cell = cell;
        }

        private void Update()
        {
            if (_heldStep.HasValue)
                _holdTime += Time.deltaTime;

            if (_isWatching && !_enemies.IsPlaying)
                FinishTurn();

            if (!IsBusy && _heldStep.HasValue && _holdTime >= HOLD_SECONDS)
            {
                // Holding only walks: it must not start a fight with a sleeping enemy.
                if (_logic.IsStep(_heldStep.Value))
                    Execute(_heldStep.Value);
                else
                    _heldStep = null;
            }

            _look.Tick(Time.deltaTime);
            if (_isMoving)
                Animate();
            else if (_shownLook != _look.Rotation)
                PlaceCamera();
        }

        private void Animate()
        {
            _time += Time.deltaTime;
            float part = Mathf.Clamp01(_time / _duration);
            float smooth = Mathf.SmoothStep(0f, 1f, part);
            Place(
                Vector3.Lerp(_fromPoint, _toPoint, smooth) + _bump * Mathf.Sin(part * Mathf.PI),
                Quaternion.Slerp(_fromRotation, _toRotation, smooth));
            if (part >= 1f)
                Finish();
        }

        private void Finish()
        {
            _isMoving = false;
            // An enemy may already stand in the door behind the hero.
            if (_doorToClose.HasValue && !_enemies.IsAt(_doorToClose.Value))
                _root.SetDoorOpen(_doorToClose.Value, false);

            _doorToClose = null;
            _enemies.Play(_turn.Events, _shownEventCount);
            if (_enemies.IsPlaying)
                _isWatching = true;
            else
                FinishTurn();
        }

        private void FinishTurn()
        {
            _isWatching = false;
            // The window of the chest comes first, a remembered command would hide it.
            if (_turn.ChestItems != null)
                Pause();

            TurnShown?.Invoke(_turn);
            if (!_nextAction.HasValue)
                return;

            RoguelikeHeroAction action = _nextAction.Value;
            _nextAction = null;
            if (_stopsSteps && _isNextBlind && IsStep(action.Command))
                _heldStep = null;
            else if (!_logic.IsTargetLost(action))
                Execute(action);
        }

        private static bool IsStep(RoguelikeHeroCommand command)
        {
            return command == RoguelikeHeroCommand.StepForward
                || command == RoguelikeHeroCommand.StepRight
                || command == RoguelikeHeroCommand.StepBack
                || command == RoguelikeHeroCommand.StepLeft;
        }

        private void Place(Vector3 point, Quaternion rotation)
        {
            _point = point;
            _rotation = rotation;
            PlaceCamera();
        }

        // Looking around turns the head only: the eye stays in place and does not get into walls.
        private void PlaceCamera()
        {
            _shownLook = _look.Rotation;
            _camera.SetPositionAndRotation(RoguelikeLevelGeometry.GetEyePosition(_point, _rotation), _rotation * _shownLook);
        }

        private static Quaternion GetRotation(RoguelikeDirection facing)
        {
            return Quaternion.LookRotation(RoguelikeLevelGeometry.GetDirection(facing.ToOffset()));
        }
    }
}
