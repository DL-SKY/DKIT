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

        // Longer than a step: an ordinary tap must not spend a second turn.
        private const float HOLD_SECONDS = 0.4f;

        // The eye is close to the back edge of its cell and must not get into the wall behind.
        private const float BACK_BUMP_DISTANCE = 0.05f;

        private RoguelikeHeroLogic _logic;
        private RoguelikeLevelRoot _root;
        private Transform _camera;
        private RoguelikeHeroLook _look;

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
        private Vector2Int? _doorToClose;
        private RoguelikeHeroCommand? _nextCommand;
        private RoguelikeHeroCommand? _heldStep;
        private float _holdTime;

        /// <summary>The state has changed: a step or a turn has begun.</summary>
        public event Action Acted;

        public void Init(
            RoguelikeHeroLogic logic,
            RoguelikeLevelRoot root,
            Transform cameraTransform,
            RoguelikeHeroLook look,
            RoguelikeCreatureState hero)
        {
            _logic = logic;
            _root = root;
            _camera = cameraTransform;
            _look = look;
            _cell = hero.Cell.ToVector();
            _toPoint = RoguelikeLevelGeometry.GetFloorCenter(_cell);
            _toRotation = GetRotation(hero.Facing);
            _root.SetDoorOpen(_cell, true);
            Place(_toPoint, _toRotation);
        }

        /// <summary>During a move the last command is remembered and carried out right after it.</summary>
        public void Send(RoguelikeHeroCommand command)
        {
            if (_isMoving)
                _nextCommand = command;
            else
                Execute(command);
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

        private void Execute(RoguelikeHeroCommand command)
        {
            if (!_logic.TryExecute(command, out RoguelikeHeroMove move))
                return;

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
                    _root.SetDoorOpen(move.Cell, true);
                    _doorToClose = _cell;
                    _cell = move.Cell;
                    break;
                case RoguelikeHeroMoveKind.Turn:
                    _duration = TURN_SECONDS;
                    break;
                default:
                    _duration = BUMP_SECONDS;
                    _heldStep = null;
                    bool isBack = move.Way == move.Facing.Turn(2);
                    _bump = RoguelikeLevelGeometry.GetDirection(move.Way.ToOffset()) * (isBack ? BACK_BUMP_DISTANCE : BUMP_DISTANCE);
                    break;
            }

            if (move.Kind != RoguelikeHeroMoveKind.Blocked)
                Acted?.Invoke();
        }

        private void Update()
        {
            if (_heldStep.HasValue)
                _holdTime += Time.deltaTime;

            if (!_isMoving && _heldStep.HasValue && _holdTime >= HOLD_SECONDS)
                Execute(_heldStep.Value);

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
            if (_doorToClose.HasValue)
                _root.SetDoorOpen(_doorToClose.Value, false);

            _doorToClose = null;
            if (!_nextCommand.HasValue)
                return;

            RoguelikeHeroCommand command = _nextCommand.Value;
            _nextCommand = null;
            Execute(command);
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
