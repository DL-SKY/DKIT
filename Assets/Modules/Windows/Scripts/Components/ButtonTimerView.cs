using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Components
{
    /// <summary>
    /// Seconds of a <see cref="ButtonTimer"/> under a button or several ones. The buttons are seen, but do not work until it ends.
    /// The interactable flag of these buttons is changed only here, a window uses <see cref="SetAllowed"/>.
    /// </summary>
    public sealed class ButtonTimerView : MonoBehaviour
    {
        [SerializeField] private Button[] _buttons;

        [Tooltip("Empty while the timer does not run. The object stays active and keeps its place.")]
        [SerializeField] private TMP_Text _text;

        private ButtonTimer _timer;
        private bool _isAllowed = true;
        private int _shownSeconds;

        public void Init(ButtonTimer timer)
        {
            _timer = timer;
            Refresh();
        }

        /// <summary>Whether the buttons may work when the timer does not run.</summary>
        public void SetAllowed(bool isAllowed)
        {
            _isAllowed = isAllowed;
            Refresh();
        }

        private void Update()
        {
            if (_timer != null && _timer.SecondsLeft != _shownSeconds)
                Refresh();
        }

        private void Refresh()
        {
            _shownSeconds = _timer?.SecondsLeft ?? 0;
            _text.text = _shownSeconds > 0 ? _shownSeconds.ToString() : string.Empty;
            foreach (Button button in _buttons)
                button.interactable = _isAllowed && _shownSeconds == 0;
        }
    }
}
