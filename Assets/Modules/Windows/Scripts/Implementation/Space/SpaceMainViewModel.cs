using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Commands;
using Modules.Space.Scripts.Implementation.Session;
using Modules.Space.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
using Modules.Windows.Scripts.Settings;
using Zenject;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Space
{
    public sealed class SpaceMainViewModel : ViewModelBase
    {
        public const string ON_MARKERS = "markers";
        public const string ON_PAUSE = "pause";

        [Inject] private readonly ViewModelFactory _viewModelFactory;
        [Inject] private readonly SpaceSessionHost _sessionHost;
        [Inject] private readonly SpaceDefinitionsManager _definitions;
        [Inject] private readonly SpaceStateManager _state;

        private readonly List<SpaceMarkerViewModel> _markers = new List<SpaceMarkerViewModel>();
        private readonly List<SpaceMarkerSnapshot> _snapshots = new List<SpaceMarkerSnapshot>();
        private SpaceMarkerViewModel _openMarker;

        public IReadOnlyList<SpaceMarkerViewModel> Markers => _markers;
        public bool Paused => _sessionHost != null && _sessionHost.Paused;

        public void TogglePause()
        {
            if (_sessionHost == null)
                return;

            _sessionHost.SetPaused(!_sessionHost.Paused);
            SendOnChange(ON_PAUSE);
        }

        public void Init()
        {
        }

        public void Tick()
        {
            if (_sessionHost == null)
                return;

            _sessionHost.CopyMarkers(_snapshots);
            var changed = false;
            for (var i = _markers.Count - 1; i >= 0; i--)
            {
                if (FindSnapshot(_markers[i].TargetId) >= 0)
                    continue;

                if (_openMarker == _markers[i])
                    _openMarker = null;

                _markers[i].Dispose();
                _markers.RemoveAt(i);
                changed = true;
            }

            for (var i = 0; i < _snapshots.Count; i++)
            {
                var snapshot = _snapshots[i];
                var marker = FindMarker(snapshot.TargetId);
                if (marker == null)
                {
                    marker = CreateMarker(snapshot);
                    _markers.Add(marker);
                    changed = true;
                    continue;
                }

                marker.SetLive(snapshot.WorldPosition, snapshot.MetersPerSecond, snapshot.MaxMetersPerSecond, snapshot.HasShield, snapshot.Shield, snapshot.ShieldMax);
            }

            ApplyMenuRadius();
            if (changed)
                SendOnChange(ON_MARKERS);
        }

        private void ApplyMenuRadius()
        {
            var radius = _definitions != null && _definitions.MarkerSettings != null
                ? _definitions.MarkerSettings.MenuRadius
                : 0f;
            for (var i = 0; i < _markers.Count; i++)
            {
                if (_markers[i] != null)
                    _markers[i].SetMenuRadius(radius);
            }
        }

        protected override Options CreateOptions()
        {
            return new Options(canCloseOnEsc: false, hideInHistory: false, sortingLayer: SortingOrderLayer.COMMON);
        }

        public override void Dispose()
        {
            for (var i = 0; i < _markers.Count; i++)
                _markers[i].Dispose();

            _markers.Clear();
            _openMarker = null;
        }

        private void OnMarkerClick(SpaceMarkerViewModel marker)
        {
            if (marker == null)
                return;

            if (_openMarker == marker)
            {
                marker.SetMenuOpen(false);
                _openMarker = null;
                return;
            }

            if (_openMarker != null)
                _openMarker.SetMenuOpen(false);

            marker.SetMenuOpen(true);
            _openMarker = marker;
        }

        private void OnMarkerCommand(SpaceMarkerViewModel marker, string commandId, string sourceId, int slotIndex)
        {
            var command = SpaceCommandFactory.Create(_definitions, commandId, sourceId);
            command.BindSlot(slotIndex);
            command.Execute(_sessionHost, marker != null ? marker.TargetId : null);

            if (marker != null)
                marker.SetMenuOpen(false);

            if (_openMarker == marker)
                _openMarker = null;
        }

        private int FindSnapshot(string targetId)
        {
            for (var i = 0; i < _snapshots.Count; i++)
            {
                if (_snapshots[i].TargetId == targetId)
                    return i;
            }

            return -1;
        }

        private SpaceMarkerViewModel CreateMarker(SpaceMarkerSnapshot snapshot)
        {
            if (snapshot.Player)
            {
                var player = _viewModelFactory.Create<SpacePlayerMarkerViewModel>();
                player.Init(snapshot, _definitions, _state != null ? _state.Profile : null, _sessionHost, OnMarkerClick, OnMarkerCommand);
                return player;
            }

            if (snapshot.Ship)
            {
                var ship = _viewModelFactory.Create<SpaceShipMarkerViewModel>();
                ship.Init(snapshot, _definitions, _state != null ? _state.Profile : null, _sessionHost, OnMarkerClick, OnMarkerCommand);
                return ship;
            }

            var sector = _viewModelFactory.Create<SpaceSectorMarkerViewModel>();
            sector.Init(snapshot, _definitions, _state != null ? _state.Profile : null, _sessionHost, OnMarkerClick, OnMarkerCommand);
            return sector;
        }

        private SpaceMarkerViewModel FindMarker(string targetId)
        {
            for (var i = 0; i < _markers.Count; i++)
            {
                if (_markers[i].TargetId == targetId)
                    return _markers[i];
            }

            return null;
        }
    }
}
