using TMPro;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// A framed bar with a text over it.
    /// </summary>
    public sealed class RoguelikeBarView : MonoBehaviour
    {
        [Tooltip("Stretched inside the frame, its right anchor is moved.")]
        [SerializeField] private RectTransform _fill;
        [SerializeField] private TMP_Text _text;

        public void Show(float value, float maxValue, string text)
        {
            float part = maxValue > 0f ? Mathf.Clamp01(value / maxValue) : 0f;
            _fill.anchorMax = new Vector2(part, _fill.anchorMax.y);
            _text.text = text;
        }
    }
}
