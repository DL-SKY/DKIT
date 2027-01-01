using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    public sealed class RoguelikeQuestBriefingView : ViewBase<RoguelikeQuestBriefingViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/RoguelikeQuestBriefingView";

        private const float ICON_SIZE = 160f;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _goalText;
        [SerializeField] private Button _goalButton;
        [SerializeField] private RawImage _goalIcon;
        [SerializeField] private TMP_Text _rewardText;
        [SerializeField] private RoguelikeItemGridView _reward;
        [SerializeField] private TMP_Text _doneText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private LocalizationText _closeText;

        protected override void InitImplementation()
        {
            _titleText.text = _viewModel.Title;
            _goalText.text = _viewModel.Goal;
            _rewardText.text = _viewModel.RewardTitle;
            _doneText.text = _viewModel.Done;
            _doneText.gameObject.SetActive(!string.IsNullOrEmpty(_viewModel.Done));
            _closeText.SetText(RoguelikeTextKeys.COMMON_CONTINUE);
            ShowGoalIcon();
            _reward.Show(_viewModel.Reward, _viewModel.Reward.Count, null);
        }

        protected override void Subscribe()
        {
            _closeButton.onClick.AddListener(_viewModel.Close);
            _goalButton.onClick.AddListener(_viewModel.ShowGoal);
            _reward.Clicked += _viewModel.ShowReward;
        }

        protected override void Unsubscribe()
        {
            _closeButton.onClick.RemoveListener(_viewModel.Close);
            _goalButton.onClick.RemoveListener(_viewModel.ShowGoal);
            _reward.Clicked -= _viewModel.ShowReward;
        }

        private void ShowGoalIcon()
        {
            Texture2D texture = string.IsNullOrEmpty(_viewModel.GoalSprite)
                ? null
                : Resources.Load<Texture2D>(_viewModel.GoalSprite);
            _goalIcon.texture = texture;
            _goalButton.gameObject.SetActive(texture != null);
            if (texture == null)
                return;

            _goalIcon.rectTransform.sizeDelta = new Vector2(texture.width, texture.height)
                * (ICON_SIZE / Mathf.Max(texture.width, texture.height));
        }
    }
}
