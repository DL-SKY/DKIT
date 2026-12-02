using System.Collections.Generic;
using Modules.Windows.Scripts.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Modules.Windows.Scripts.Implementation.Space
{
    public sealed class SpaceMainView : ViewBase<SpaceMainViewModel>
    {
        public static string Path = "Prefabs/Views/Space/SpaceMainView";

        [SerializeField] private RectTransform _markerHolder;

        private readonly Dictionary<string, SpaceMarkerView> _markers = new Dictionary<string, SpaceMarkerView>();
        private GameObject _markerPrefab;
        private TextMeshProUGUI _pauseLabel;
        private Image _pauseImage;

        protected override void InitImplementation()
        {
            EnsureHolder();
            _markerPrefab = Resources.Load<GameObject>(SpaceMarkerView.Path);
            if (_markerPrefab == null)
                UnityEngine.Debug.LogError("[Space] Marker button prefab was not found at " + SpaceMarkerView.Path + ".");

            EnsurePauseButton();
        }

        protected override void Subscribe()
        {
            _viewModel.OnChangeCustom += OnMarkersChanged;
            ApplyPauseButton();
        }

        protected override void Unsubscribe()
        {
            if (_viewModel != null)
                _viewModel.OnChangeCustom -= OnMarkersChanged;

            ClearMarkers();
        }

        private void LateUpdate()
        {
            if (_viewModel == null || _markerHolder == null)
                return;

            _viewModel.Tick();
            for (var i = 0; i < _viewModel.Markers.Count; i++)
            {
                var marker = _viewModel.Markers[i];
                if (marker == null || !_markers.TryGetValue(marker.TargetId, out var view) || view == null)
                    continue;

                view.Place(_markerHolder);
            }
        }

        private void OnMarkersChanged(string tag)
        {
            if (tag == SpaceMainViewModel.ON_MARKERS)
                SyncMarkers();
            else if (tag == SpaceMainViewModel.ON_PAUSE)
                ApplyPauseButton();
        }

        private void SyncMarkers()
        {
            if (_markerHolder == null || _markerPrefab == null || _viewModel == null)
                return;

            var alive = new HashSet<string>();
            for (var i = 0; i < _viewModel.Markers.Count; i++)
            {
                var marker = _viewModel.Markers[i];
                if (marker == null || string.IsNullOrEmpty(marker.TargetId))
                    continue;

                alive.Add(marker.TargetId);
                if (_markers.ContainsKey(marker.TargetId))
                    continue;

                var instance = Instantiate(_markerPrefab, _markerHolder);
                instance.name = marker.TargetId;
                var view = instance.GetComponent<SpaceMarkerView>();
                if (view == null)
                    view = instance.AddComponent<SpaceMarkerView>();

                view.Init(marker);
                _markers.Add(marker.TargetId, view);
            }

            var removed = new List<string>();
            foreach (var pair in _markers)
            {
                if (!alive.Contains(pair.Key))
                    removed.Add(pair.Key);
            }

            for (var i = 0; i < removed.Count; i++)
            {
                var id = removed[i];
                if (_markers.TryGetValue(id, out var view) && view != null)
                    Destroy(view.gameObject);

                _markers.Remove(id);
            }
        }

        private void EnsurePauseButton()
        {
            if (_pauseLabel != null)
                return;

            var buttonObject = new GameObject("Pause", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(transform, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -16f);
            rect.sizeDelta = new Vector2(160f, 36f);

            _pauseImage = buttonObject.GetComponent<Image>();
            _pauseImage.color = new Color(0.12f, 0.16f, 0.2f, 0.92f);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = _pauseImage;
            button.onClick.AddListener(() => _viewModel?.TogglePause());

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(buttonObject.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            _pauseLabel = labelObject.AddComponent<TextMeshProUGUI>();
            _pauseLabel.fontSize = 16f;
            _pauseLabel.alignment = TextAlignmentOptions.Center;
            _pauseLabel.color = Color.white;
            _pauseLabel.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null)
                _pauseLabel.font = TMP_Settings.defaultFontAsset;

            ApplyPauseButton();
        }

        private void ApplyPauseButton()
        {
            if (_pauseLabel == null || _viewModel == null)
                return;

            var paused = _viewModel.Paused;
            _pauseLabel.text = paused ? "Продолжить" : "Пауза";
            if (_pauseImage != null)
                _pauseImage.color = paused
                    ? new Color(0.45f, 0.28f, 0.1f, 0.95f)
                    : new Color(0.12f, 0.16f, 0.2f, 0.92f);
        }

        private void EnsureHolder()
        {
            if (_markerHolder != null)
                return;

            var holderObject = new GameObject("Markers", typeof(RectTransform));
            holderObject.transform.SetParent(transform, false);
            _markerHolder = holderObject.GetComponent<RectTransform>();
            _markerHolder.anchorMin = Vector2.zero;
            _markerHolder.anchorMax = Vector2.one;
            _markerHolder.offsetMin = Vector2.zero;
            _markerHolder.offsetMax = Vector2.zero;
            _markerHolder.pivot = new Vector2(0.5f, 0.5f);
        }

        private void ClearMarkers()
        {
            foreach (var pair in _markers)
            {
                if (pair.Value != null)
                    Destroy(pair.Value.gameObject);
            }

            _markers.Clear();
        }
    }
}
