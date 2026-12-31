using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Name, race and class of a character in three lines. The race and the class have buttons with explanations.
    /// </summary>
    public sealed class RoguelikeHeroTitleView : MonoBehaviour
    {
        [Tooltip("May be empty: the main menu has the portrait on the card.")]
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _raceText;
        [SerializeField] private Button _raceButton;
        [SerializeField] private TMP_Text _classText;
        [SerializeField] private Button _classButton;

        public event Action RaceClicked;
        public event Action ClassClicked;

        /// <param name="title">Null hides everything.</param>
        public void Show(RoguelikeHeroTitle title)
        {
            gameObject.SetActive(title != null);
            if (title == null)
                return;

            _nameText.text = title.Name;
            _raceText.text = title.Race;
            _classText.text = title.Class;
            _raceButton.gameObject.SetActive(title.HasRaceInfo);
            _classButton.gameObject.SetActive(title.HasClassInfo);
            if (_portrait == null)
                return;

            Sprite sprite = string.IsNullOrEmpty(title.Portrait) ? null : Resources.Load<Sprite>(title.Portrait);
            _portrait.sprite = sprite;
            _portrait.enabled = sprite != null;
        }

        private void Awake()
        {
            _raceButton.onClick.AddListener(() => RaceClicked?.Invoke());
            _classButton.onClick.AddListener(() => ClassClicked?.Invoke());
        }
    }
}
