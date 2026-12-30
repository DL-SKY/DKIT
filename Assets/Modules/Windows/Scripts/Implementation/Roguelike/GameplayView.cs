using System.Linq;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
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
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private Button _menuButton;
        [SerializeField] private DragArea _lookArea;
        [SerializeField] private TMP_Text _turnText;
        [SerializeField] private RoguelikeBarView _healthBar;
        [Tooltip("Statuses of the hero near the health.")]
        [SerializeField] private RoguelikeActionRowView _signs;
        [Tooltip("Hidden without a target.")]
        [SerializeField] private GameObject _targetPanel;
        [SerializeField] private RoguelikeBarView _targetBar;
        [SerializeField] private TMP_Text _hitPercentText;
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

        [Header("Enemies out of the frame")]
        [SerializeField] private GameObject _leftMarker;
        [SerializeField] private GameObject _rightMarker;
        [SerializeField] private GameObject _backMarker;

        [Header("End of a raid")]
        [SerializeField] private RoguelikeDeathPanelView _deathPanel;
        [Tooltip("The way home alive.")]
        [SerializeField] private GameObject _endPanel;
        [SerializeField] private TMP_Text _endText;

        [Tooltip("Black cover with the number of the level, shown for a moment on a new level.")]
        [SerializeField] private CanvasGroup _levelCover;
        [SerializeField] private TMP_Text _levelCoverText;

        [Tooltip("Red cover of the 3D window, shown for a moment when the hero is hit.")]
        [SerializeField] private CanvasGroup _hitCover;

        private int _shownHitCount;
        private int _shownDepth;
        private float _levelCoverTime;

        protected override void InitImplementation()
        {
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
            _lookArea.LongPressed += ShowEnemyInfo;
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
            _menuButton.onClick.AddListener(ReturnToMenu);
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
            _lookArea.LongPressed -= ShowEnemyInfo;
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
            _menuButton.onClick.RemoveListener(ReturnToMenu);
            _descentButton.onClick.RemoveListener(Descend);
            _miniMapButton.onClick.RemoveListener(OpenMap);
            _mapPanelButton.onClick.RemoveListener(CloseMap);
        }

        private void Update()
        {
            // Not from the change itself: the turn is still being finished there.
            _viewModel.OpenWaitingWindow();
            if (_hitCover.alpha > 0f)
                _hitCover.alpha -= Time.deltaTime / HIT_COVER_SECONDS;

            if (_levelCoverTime <= 0f)
                return;

            _levelCoverTime -= Time.deltaTime / LEVEL_COVER_SECONDS;
            _levelCover.alpha = _levelCoverTime;
            _levelCover.blocksRaycasts = _levelCoverTime > 0.5f;
        }

        private void UpdateAll()
        {
            _turnText.text = "Ход: " + _viewModel.TurnCount;
            _healthBar.Show(_viewModel.Health, _viewModel.MaxHealth, $"{_viewModel.Health}/{_viewModel.MaxHealth}");
            _signs.Show(_viewModel.Signs.Select(RoguelikeActionInfo.FromSign).ToList());
            UpdateTarget();
            _messageText.text = _viewModel.Message;
            // The last level has nothing to collect for, its bar is full.
            _experienceBar.Show(_viewModel.Experience, _viewModel.NextExperience ?? _viewModel.Experience, _viewModel.Progress);
            _goldText.text = _viewModel.Gold.ToString();
            _skills.Show(_viewModel.Skills);
            _items.Show(_viewModel.Items);
            _depthText.text = "Уровень " + _viewModel.Depth;
            _descentButton.gameObject.SetActive(_viewModel.DescentTitle != null);
            _descentText.text = _viewModel.DescentTitle;
            _leftMarker.SetActive(_viewModel.Markers.IsLeft);
            _rightMarker.SetActive(_viewModel.Markers.IsRight);
            _backMarker.SetActive(_viewModel.Markers.IsBehind);
            _deathPanel.Show(_viewModel.Death);
            _endPanel.SetActive(_viewModel.IsRaidOver && _viewModel.Death == null);
            _endText.text = _viewModel.EndTitle;
            UpdateMap();
            if (_shownDepth != _viewModel.Depth)
            {
                _shownDepth = _viewModel.Depth;
                _levelCoverText.text = "Уровень " + _shownDepth;
                _levelCoverTime = LEVEL_COVER_POWER;
                _levelCover.alpha = 1f;
                _levelCover.blocksRaycasts = true;
            }

            if (_shownHitCount == _viewModel.HitCount)
                return;

            _shownHitCount = _viewModel.HitCount;
            _hitCover.alpha = 1f;
        }

        private void UpdateTarget()
        {
            _targetPanel.SetActive(_viewModel.Target.HasValue);
            if (!_viewModel.Target.HasValue)
                return;

            RoguelikeTarget target = _viewModel.Target.Value;
            _targetBar.Show(target.Health, target.MaxHealth, $"{target.Name} {target.Health}/{target.MaxHealth}");
            _hitPercentText.text = target.HitPercent + "%";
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
            // The look works on the whole screen, but a miss between the buttons must not spend a turn.
            if (Camera.main != null && Camera.main.pixelRect.Contains(screenPoint))
                _viewModel.Interact(screenPoint);
        }

        private void ShowEnemyInfo(Vector2 screenPoint)
        {
            if (Camera.main != null && Camera.main.pixelRect.Contains(screenPoint))
                _viewModel.ShowEnemyInfo(screenPoint);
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
            _viewModel.ShowInfo("Шаг", "Наёмник переходит на соседнюю клетку и смотрит в ту же сторону. Тратит ход. «Вперёд» во врага — удар.");
        }

        private void ShowTurnInfo()
        {
            _viewModel.ShowInfo("Поворот", "Наёмник поворачивается на месте. Ход не тратится.");
        }

        private void ShowWaitInfo()
        {
            _viewModel.ShowInfo("Ждать", "Пропустить один ход. Умения перезаряжаются, враги действуют.");
        }

        private void ShowBackpackInfo()
        {
            _viewModel.ShowInfo("Инвентарь", "Надеть, снять, выпить или выбросить вещь. Открыть его можно без траты хода.");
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
    }
}
