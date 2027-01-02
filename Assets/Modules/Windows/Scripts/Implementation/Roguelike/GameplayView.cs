using System.Linq;
using Modules.Localization.Scripts.Components;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Components;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Core gameplay controls. A short tap on a button acts, a long one shows information.
    /// </summary>
    public sealed class GameplayView : ViewBase<GameplayViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/GameplayView";

        private const float HIT_COVER_SECONDS = 0.3f;
        private const float LEVEL_COVER_SECONDS = 0.6f;

        // More than one: the cover stays full for a while before it fades.
        private const float LEVEL_COVER_POWER = 2.2f;
        private const int MINI_MAP_CELLS = 13;

        [SerializeField] private PressButton _stepForwardButton;
        [SerializeField] private PressButton _stepRightButton;
        [SerializeField] private PressButton _stepBackButton;
        [SerializeField] private PressButton _stepLeftButton;
        [SerializeField] private PressButton _turnRightButton;
        [SerializeField] private PressButton _turnLeftButton;
        [SerializeField] private PressButton _waitButton;
        [SerializeField] private RoguelikeActionRowView _skills;
        [SerializeField] private RoguelikeActionRowView _items;
        [SerializeField] private PressButton _backpackButton;
        [SerializeField] private RoguelikeBarView _experienceBar;
        [SerializeField] private DragArea _lookArea;
        [SerializeField] private TMP_Text _turnText;
        [SerializeField] private RoguelikeBarView _healthBar;
        [Tooltip("Statuses of the hero near the health.")]
        [SerializeField] private RoguelikeActionRowView _signs;
        [Tooltip("Over the head of the target.")]
        [SerializeField] private RoguelikeTargetPlateView _targetPlate;
        [Tooltip("Back of the message, over the lower edge of the 3D window.")]
        [SerializeField] private GameObject _messagePanel;
        [SerializeField] private TMP_Text _messageText;
        [SerializeField] private TMP_Text _depthText;
        [SerializeField] private Button _descentButton;
        [SerializeField] private TMP_Text _descentText;

        [Header("Map")]
        [SerializeField] private RawImage _miniMap;
        [SerializeField] private Button _miniMapButton;
        [SerializeField] private GameObject _mapPanel;
        [SerializeField] private Button _mapPanelButton;
        [SerializeField] private RawImage _fullMap;
        [SerializeField] private AspectRatioFitter _fullMapFitter;
        [SerializeField] private LocalizationText _mapHintText;

        [Header("Menu")]
        [SerializeField] private PressButton _menuButton;
        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private LocalizationText _menuTitle;
        [SerializeField] private LocalizationText _menuText;
        [SerializeField] private Button _continueButton;
        [SerializeField] private LocalizationText _continueText;
        [SerializeField] private Button _exitButton;
        [SerializeField] private LocalizationText _exitText;
        [SerializeField] private Button _questButton;
        [SerializeField] private LocalizationText _questText;
        [SerializeField] private Button _abandonButton;
        [SerializeField] private LocalizationText _abandonText;

        [Header("Enemies out of the frame")]
        [SerializeField] private GameObject _leftMarker;
        [SerializeField] private GameObject _rightMarker;
        [SerializeField] private GameObject _backMarker;

        [Header("End of a raid")]
        [SerializeField] private RoguelikeDeathPanelView _deathPanel;
        [Tooltip("The way home alive.")]
        [SerializeField] private GameObject _endPanel;
        [SerializeField] private TMP_Text _endText;
        [SerializeField] private Button _endMenuButton;
        [SerializeField] private LocalizationText _endMenuText;

        [Tooltip("Black cover with the number of the floor, shown for a moment on a new floor.")]
        [SerializeField] private CanvasGroup _levelCover;
        [SerializeField] private TMP_Text _levelCoverText;

        [Tooltip("Red cover of the 3D window, shown for a moment when the hero is hit.")]
        [SerializeField] private CanvasGroup _hitCover;

        private int _shownHitCount;
        private int _shownDepth;
        private float _levelCoverTime;

        protected override void InitImplementation()
        {
            _mapHintText.SetText(RoguelikeTextKeys.RAID_MAP_HINT);
            _endMenuText.SetText(RoguelikeTextKeys.COMMON_TO_MENU);
            _menuTitle.SetText(RoguelikeTextKeys.RAID_MENU_TITLE);
            _menuText.SetText(RoguelikeTextKeys.RAID_MENU_TEXT);
            _continueText.SetText(RoguelikeTextKeys.RAID_MENU_CONTINUE);
            _exitText.SetText(RoguelikeTextKeys.RAID_MENU_EXIT);
            if (_questText != null)
                _questText.SetText(RoguelikeTextKeys.RAID_MENU_QUEST);
            if (_abandonText != null)
                _abandonText.SetText(RoguelikeTextKeys.RAID_MENU_ABANDON);
            _hitCover.alpha = 0f;
            _levelCover.alpha = 0f;
            _shownDepth = _viewModel.Depth;
            _mapPanel.SetActive(false);
            UpdateAll();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChange += UpdateAll;
            _lookArea.Dragged += DragLook;
            _lookArea.Released += ReleaseLook;
            _lookArea.Tapped += Interact;
            _lookArea.LongPressed += ShowSceneInfo;
            _stepForwardButton.Tapped += StepForward;
            _stepForwardButton.LongPressed += ShowStepInfo;
            _stepRightButton.Tapped += StepRight;
            _stepRightButton.LongPressed += ShowStepInfo;
            _stepBackButton.Tapped += StepBack;
            _stepBackButton.LongPressed += ShowStepInfo;
            _stepLeftButton.Tapped += StepLeft;
            _stepLeftButton.LongPressed += ShowStepInfo;
            _turnRightButton.Tapped += TurnRight;
            _turnRightButton.LongPressed += ShowTurnInfo;
            _turnLeftButton.Tapped += TurnLeft;
            _turnLeftButton.LongPressed += ShowTurnInfo;
            _waitButton.Tapped += Wait;
            _waitButton.LongPressed += ShowWaitInfo;
            _skills.Tapped += _viewModel.UseSkill;
            _skills.LongPressed += _viewModel.ShowSkillInfo;
            _items.Tapped += _viewModel.UseItem;
            _items.LongPressed += _viewModel.ShowItemInfo;
            _signs.Tapped += _viewModel.ShowSignInfo;
            _signs.LongPressed += _viewModel.ShowSignInfo;
            _backpackButton.Tapped += _viewModel.OpenBackpack;
            _backpackButton.LongPressed += ShowBackpackInfo;
            _deathPanel.MenuClicked += ReturnToMenu;
            _endMenuButton.onClick.AddListener(ReturnToMenu);
            _menuButton.Tapped += _viewModel.OpenMenu;
            _menuButton.LongPressed += ShowMenuInfo;
            _continueButton.onClick.AddListener(_viewModel.CloseMenu);
            _exitButton.onClick.AddListener(_viewModel.ExitFromMenu);
            if (_questButton != null)
                _questButton.onClick.AddListener(_viewModel.OpenQuest);
            if (_abandonButton != null)
                _abandonButton.onClick.AddListener(_viewModel.AbandonFromMenu);
            _descentButton.onClick.AddListener(Descend);
            _miniMapButton.onClick.AddListener(OpenMap);
            _mapPanelButton.onClick.AddListener(CloseMap);
        }

        protected override void Unsubscribe()
        {
            _viewModel.OnChange -= UpdateAll;
            _lookArea.Dragged -= DragLook;
            _lookArea.Released -= ReleaseLook;
            _lookArea.Tapped -= Interact;
            _lookArea.LongPressed -= ShowSceneInfo;
            _stepForwardButton.Tapped -= StepForward;
            _stepForwardButton.LongPressed -= ShowStepInfo;
            _stepRightButton.Tapped -= StepRight;
            _stepRightButton.LongPressed -= ShowStepInfo;
            _stepBackButton.Tapped -= StepBack;
            _stepBackButton.LongPressed -= ShowStepInfo;
            _stepLeftButton.Tapped -= StepLeft;
            _stepLeftButton.LongPressed -= ShowStepInfo;
            _turnRightButton.Tapped -= TurnRight;
            _turnRightButton.LongPressed -= ShowTurnInfo;
            _turnLeftButton.Tapped -= TurnLeft;
            _turnLeftButton.LongPressed -= ShowTurnInfo;
            _waitButton.Tapped -= Wait;
            _waitButton.LongPressed -= ShowWaitInfo;
            _skills.Tapped -= _viewModel.UseSkill;
            _skills.LongPressed -= _viewModel.ShowSkillInfo;
            _items.Tapped -= _viewModel.UseItem;
            _items.LongPressed -= _viewModel.ShowItemInfo;
            _signs.Tapped -= _viewModel.ShowSignInfo;
            _signs.LongPressed -= _viewModel.ShowSignInfo;
            _backpackButton.Tapped -= _viewModel.OpenBackpack;
            _backpackButton.LongPressed -= ShowBackpackInfo;
            _deathPanel.MenuClicked -= ReturnToMenu;
            _endMenuButton.onClick.RemoveListener(ReturnToMenu);
            _menuButton.Tapped -= _viewModel.OpenMenu;
            _menuButton.LongPressed -= ShowMenuInfo;
            _continueButton.onClick.RemoveListener(_viewModel.CloseMenu);
            _exitButton.onClick.RemoveListener(_viewModel.ExitFromMenu);
            if (_questButton != null)
                _questButton.onClick.RemoveListener(_viewModel.OpenQuest);
            if (_abandonButton != null)
                _abandonButton.onClick.RemoveListener(_viewModel.AbandonFromMenu);
            _descentButton.onClick.RemoveListener(Descend);
            _miniMapButton.onClick.RemoveListener(OpenMap);
            _mapPanelButton.onClick.RemoveListener(CloseMap);
        }

        private void Update()
        {
            // Not from the change itself: the turn is still being finished there.
            _viewModel.OpenWaitingWindow();
#if UNITY_EDITOR
            ReadNumpad();
#endif
            if (_hitCover.alpha > 0f)
                _hitCover.alpha -= Time.deltaTime / HIT_COVER_SECONDS;

            if (_levelCoverTime <= 0f)
                return;

            _levelCoverTime -= Time.deltaTime / LEVEL_COVER_SECONDS;
            _levelCover.alpha = _levelCoverTime;
            _levelCover.blocksRaycasts = _levelCoverTime > 0.5f;
        }

        // After the camera and the enemies have moved.
        private void LateUpdate()
        {
            _targetPlate.Place(_viewModel.FindTargetMark());
        }

        private void UpdateAll()
        {
            _turnText.text = _viewModel.TurnText;
            _healthBar.Show(_viewModel.Health, _viewModel.MaxHealth, $"{_viewModel.Health}/{_viewModel.MaxHealth}");
            _signs.Show(_viewModel.Signs.Select(RoguelikeActionInfo.FromSign).ToList());
            if (_viewModel.Target.HasValue)
                _targetPlate.Show(_viewModel.Target.Value);

            _messagePanel.SetActive(_viewModel.Message.Length > 0);
            _messageText.text = _viewModel.Message;
            // The last level has nothing to collect for, its bar is full.
            _experienceBar.Show(_viewModel.Experience, _viewModel.NextExperience ?? _viewModel.Experience, _viewModel.Progress);
            _skills.Show(_viewModel.Skills);
            _items.Show(_viewModel.Items);
            _depthText.text = _viewModel.DepthText;
            _descentButton.gameObject.SetActive(_viewModel.DescentTitle != null);
            _descentText.text = _viewModel.DescentTitle;
            _leftMarker.SetActive(_viewModel.Markers.IsLeft);
            _rightMarker.SetActive(_viewModel.Markers.IsRight);
            _backMarker.SetActive(_viewModel.Markers.IsBehind);
            _menuPanel.SetActive(_viewModel.IsMenuOpen);
            if (_questButton != null)
                _questButton.gameObject.SetActive(_viewModel.HasQuest);
            _deathPanel.Show(_viewModel.Death);
            _endPanel.SetActive(_viewModel.IsRaidOver && _viewModel.Death == null);
            _endText.text = _viewModel.EndTitle;
            UpdateMap();
            if (_shownDepth != _viewModel.Depth)
            {
                _shownDepth = _viewModel.Depth;
                _levelCoverText.text = _viewModel.DepthText;
                _levelCoverTime = LEVEL_COVER_POWER;
                _levelCover.alpha = 1f;
                _levelCover.blocksRaycasts = true;
            }

            if (_shownHitCount == _viewModel.HitCount)
                return;

            _shownHitCount = _viewModel.HitCount;
            _hitCover.alpha = 1f;
        }

        private void UpdateMap()
        {
            RoguelikeMapPainter map = _viewModel.Map;
            _miniMap.enabled = map.Texture != null;
            if (map.Texture == null)
                return;

            _miniMap.texture = map.Texture;
            _fullMap.texture = map.Texture;
            _fullMapFitter.aspectRatio = (float)map.Texture.width / map.Texture.height;
            Vector2 size = map.CellSize * MINI_MAP_CELLS;
            _miniMap.uvRect = new Rect(map.HeroPoint - size * 0.5f, size);
        }

        private void Interact(Vector2 screenPoint)
        {
            // The look works on the whole screen, but a miss between the buttons must not spend a turn. Neither must a finger lifted over the open map.
            if (!_mapPanel.activeSelf && Camera.main != null && Camera.main.pixelRect.Contains(screenPoint))
                _viewModel.Interact(screenPoint);
        }

        private void ShowSceneInfo(Vector2 screenPoint)
        {
            if (Camera.main != null && Camera.main.pixelRect.Contains(screenPoint))
                _viewModel.ShowSceneInfo(screenPoint);
        }

        private void Descend()
        {
            _viewModel.Descend();
        }

        private void OpenMap()
        {
            _mapPanel.SetActive(true);
        }

        private void CloseMap()
        {
            _mapPanel.SetActive(false);
        }

        private void ShowStepInfo()
        {
            _viewModel.ShowHelp(RoguelikeTextKeys.HELP_STEP, RoguelikeTextKeys.HELP_STEP_TEXT);
        }

        private void ShowTurnInfo()
        {
            _viewModel.ShowHelp(RoguelikeTextKeys.HELP_TURN, RoguelikeTextKeys.HELP_TURN_TEXT);
        }

        private void ShowWaitInfo()
        {
            _viewModel.ShowHelp(RoguelikeTextKeys.HELP_WAIT, RoguelikeTextKeys.HELP_WAIT_TEXT);
        }

        private void ShowMenuInfo()
        {
            _viewModel.ShowHelp(RoguelikeTextKeys.HELP_MENU, RoguelikeTextKeys.HELP_MENU_TEXT);
        }

        private void ShowBackpackInfo()
        {
            _viewModel.ShowHelp(RoguelikeTextKeys.HELP_BACKPACK, RoguelikeTextKeys.HELP_BACKPACK_TEXT);
        }

        private void Wait()
        {
            _viewModel.Send(RoguelikeHeroCommand.Wait);
        }

        private void ReturnToMenu()
        {
            _viewModel.ReturnToMenu();
        }

        private void StepForward()
        {
            _viewModel.Send(RoguelikeHeroCommand.StepForward);
        }

        private void StepRight()
        {
            _viewModel.Send(RoguelikeHeroCommand.StepRight);
        }

        private void StepBack()
        {
            _viewModel.Send(RoguelikeHeroCommand.StepBack);
        }

        private void StepLeft()
        {
            _viewModel.Send(RoguelikeHeroCommand.StepLeft);
        }

        private void DragLook(Vector2 screenPixels)
        {
            _viewModel.DragLook(screenPixels);
        }

        private void ReleaseLook()
        {
            _viewModel.ReleaseLook();
        }

        private void TurnRight()
        {
            _viewModel.Send(RoguelikeHeroCommand.TurnRight);
        }

        private void TurnLeft()
        {
            _viewModel.Send(RoguelikeHeroCommand.TurnLeft);
        }

#if UNITY_EDITOR
        // Play mode in the editor: one press is one action, the same as a tap on the button.
        private void ReadNumpad()
        {
            if (_viewModel == null)
                return;

            if (Input.GetKeyDown(KeyCode.Keypad8))
                StepForward();
            else if (Input.GetKeyDown(KeyCode.Keypad2))
                StepBack();
            else if (Input.GetKeyDown(KeyCode.Keypad4))
                StepLeft();
            else if (Input.GetKeyDown(KeyCode.Keypad6))
                StepRight();
            else if (Input.GetKeyDown(KeyCode.Keypad7))
                TurnLeft();
            else if (Input.GetKeyDown(KeyCode.Keypad9))
                TurnRight();
            else if (Input.GetKeyDown(KeyCode.Keypad5))
                Wait();
            else if (Input.GetKeyDown(KeyCode.Keypad1))
                _viewModel.UseHandSlot(1);
            else if (Input.GetKeyDown(KeyCode.Keypad3))
                _viewModel.UseHandSlot(2);
        }
#endif
    }
}
