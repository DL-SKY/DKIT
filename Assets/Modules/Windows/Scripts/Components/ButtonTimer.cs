using System;
using UnityEngine;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// Time when an important button does not work yet, so quick taps meant for something else do not press it.
    /// The model of a window starts it and checks <see cref="IsRunning"/> before the action, <see cref="ButtonTimerView"/> shows it.
    /// </summary>
    public sealed class ButtonTimer
    {
        /// <summary>A rounding error of the clock must not show an extra second.</summary>
        private const float TOLERANCE = 0.001f;

        private readonly float _seconds;

        private float? _endTime;

        /// <summary>Tests put their own clock here.</summary>
        public static Func<float> Now { get; set; } = () => Time.unscaledTime;

        public bool IsRunning => SecondsLeft > 0;

        /// <summary>Whole seconds for the player: the last one is 1. Zero when the button works.</summary>
        public int SecondsLeft => _endTime.HasValue ? Mathf.Max(Mathf.CeilToInt(_endTime.Value - Now() - TOLERANCE), 0) : 0;

        /// <param name="milliseconds">Comes from the settings of the game. Zero turns the countdown off.</param>
        public ButtonTimer(int milliseconds)
        {
            _seconds = milliseconds / 1000f;
        }

        public void Start()
        {
            _endTime = Now() + _seconds;
        }

        /// <summary>The player has chosen something else, so the next tap is meant.</summary>
        public void Stop()
        {
            _endTime = null;
        }
    }
}
