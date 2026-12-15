using System;
using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Commands;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Session;
using Modules.Space.Scripts.Implementation.State;
using Modules.Windows.Scripts.Base;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Space
{
    /// <summary>
    /// Общая модель метки на экране. Свой корабль — <see cref="SpacePlayerMarkerViewModel"/>.
    /// Чужой корабль — <see cref="SpaceShipMarkerViewModel"/>.
    /// Остальные цели — <see cref="SpaceSectorMarkerViewModel"/>.
    /// Картинку выбирает наследник. Кнопки круга собирает база из корпуса игрока и надетых модулей.
    /// Команда видна, только если тип и отношение этой метки есть в её дефе.
    /// Живые условия, например «пушка уже атакует», решает <see cref="SpaceCommandAvailability"/>. Круг пересобирается при открытии.
    /// Вид рисует <see cref="MenuButtons"/> и сам кнопки не добавляет и не выбрасывает.
    /// <para>
    /// Скорость, радиус и прочность не приходят событием. Их читают с сущности сектора в том же
    /// обходе, что уже делает <see cref="SpaceSessionHost.CopyMarkers"/> каждый кадр.
    /// Корабль игрока — сущность с <c>SpacePlayerHull</c>. Остальное тело узнаётся по
    /// <c>SpaceLabel.Value</c> = <see cref="DefId"/> и по <c>SpaceBodyType</c> = <see cref="ObjectType"/>.
    /// </para>
    /// <para>
    /// Текущая скорость — <c>SpaceMotion.MetersPerSecond</c>, метры в секунду вдоль носа.
    /// Потолок — <c>SpaceMotion.MaxMetersPerSecond</c>. Тестовая подпись корабля копирует оба числа:
    /// текущую скорость и в скобках процент от потолка. Если на корпусе есть пул щита, вторая строка
    /// показывает текущие очки и ёмкость. Секторная метка подпись скорости не показывает.
    /// Если компонента нет, скорость цели равна нулю: так сейчас у неподвижных тел.
    /// <c>MaxMetersPerSecond</c> и <c>InertiaSeconds</c> — потолок и время набора, их при спавне
    /// копируют со строки надетого двигателя для типоразмера гнезда. В дефе корпуса скорости нет.
    /// Строки лежат в <c>SpaceModuleDef.SizeParameters</c>, модуль находится по слоту в надетом
    /// оснащении профиля. Скорость поворота, если метке понадобится, —
    /// <c>SpaceTurnRate.DegreesPerSecond</c> из <c>SpaceHullDef.ManeuverabilityDegreesPerSecond</c>.
    /// </para>
    /// <para>
    /// Радиус в метрах — <c>SpaceRadius.Meters</c> на той же сущности. Кораблю его копируют из
    /// <c>SpaceHullDef.Radius</c>, телу — из <c>SpaceObjectDef.Radius</c>. Те же числа остаются
    /// в дефах: <c>TryGetHull</c> и <c>TryGetObject</c> по <see cref="DefId"/>. Ноль значит, что
    /// тело никого не отталкивает. Дистанция до игрока — разница между <see cref="WorldPosition"/>
    /// и <c>SpacePosition</c> корпуса игрока.
    /// </para>
    /// <para>
    /// Hull and shield points live on SpaceHullPoints. The ship label reads the current shield and its max from there.
    /// </para>
    /// </summary>
    public abstract class SpaceMarkerViewModel : ViewModelBase
    {
        public const string ON_MENU = "menu";

        private readonly List<SpaceMarkerMenuButton> _menuButtons = new List<SpaceMarkerMenuButton>();
        private SpaceDefinitionsManager _commandDefinitions;
        private SpaceProfile _commandProfile;
        private SpaceSessionHost _commandSession;
        private Action<SpaceMarkerViewModel> _onClick;
        private Action<SpaceMarkerViewModel, string, string, int> _onCommand;
        private bool _menuOpen;

        public string TargetId { get; private set; }
        public string DefId { get; private set; }
        public bool Ship { get; private set; }
        public bool Player { get; private set; }
        public SpaceObjectType ObjectType { get; private set; }
        public SpaceRelation Relation { get; private set; }
        public Vector3 WorldPosition { get; private set; }
        public float MetersPerSecond { get; private set; }
        public float MaxMetersPerSecond { get; private set; }
        public bool HasShield { get; private set; }
        public float Shield { get; private set; }
        public float ShieldMax { get; private set; }
        public string IconResourcesPath { get; private set; }
        public bool MenuOpen => _menuOpen;
        public float MenuRadius { get; private set; } = 78f;
        public IReadOnlyList<SpaceMarkerMenuButton> MenuButtons => _menuButtons;
        public virtual bool ShowSpeed => true;

        public void SetMenuRadius(float radius)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius <= 0f)
                return;

            MenuRadius = radius;
        }

        public void SetLive(Vector3 worldPosition, float metersPerSecond, float maxMetersPerSecond, bool hasShield, float shield, float shieldMax)
        {
            WorldPosition = worldPosition;
            MetersPerSecond = metersPerSecond;
            MaxMetersPerSecond = maxMetersPerSecond;
            HasShield = hasShield;
            Shield = shield;
            ShieldMax = shieldMax;
        }

        public void SetMenuOpen(bool open)
        {
            if (open)
                AddPlayerCommands(_commandDefinitions, _commandProfile, _commandSession);

            if (_menuOpen == open)
                return;

            _menuOpen = open;
            SendOnChange(ON_MENU);
        }

        public void Click()
        {
            _onClick?.Invoke(this);
        }

        public void ClickCommand(string commandId, string sourceId, int slotIndex)
        {
            _onCommand?.Invoke(this, commandId, sourceId, slotIndex);
        }

        public override void Dispose()
        {
            _onClick = null;
            _onCommand = null;
            _menuButtons.Clear();
            _menuOpen = false;
        }

        protected void Bind(
            SpaceMarkerSnapshot snapshot,
            string iconResourcesPath,
            Action<SpaceMarkerViewModel> onClick,
            Action<SpaceMarkerViewModel, string, string, int> onCommand)
        {
            TargetId = snapshot.TargetId;
            DefId = snapshot.DefId;
            Ship = snapshot.Ship;
            Player = snapshot.Player;
            ObjectType = snapshot.ObjectType;
            Relation = snapshot.Relation;
            WorldPosition = snapshot.WorldPosition;
            MetersPerSecond = snapshot.MetersPerSecond;
            MaxMetersPerSecond = snapshot.MaxMetersPerSecond;
            HasShield = snapshot.HasShield;
            Shield = snapshot.Shield;
            ShieldMax = snapshot.ShieldMax;
            IconResourcesPath = iconResourcesPath ?? string.Empty;
            _onClick = onClick;
            _onCommand = onCommand;
            _menuButtons.Clear();
        }

        protected void AddPlayerCommands(SpaceDefinitionsManager definitions, SpaceProfile profile, SpaceSessionHost session)
        {
            _commandDefinitions = definitions;
            _commandProfile = profile;
            _commandSession = session;
            _menuButtons.Clear();

            var ship = profile != null ? profile.ActiveShip() : null;
            if (definitions == null || ship == null)
                return;

            var ranked = new List<RankedCommand>();
            if (definitions.TryGetHull(ship.HullId, out var hull) && hull != null)
                Collect(definitions, ship, hull.CommandIds, hull.Id, -1, ranked);

            var slots = ship.Slots;
            if (slots != null)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    var slot = slots[i];
                    if (slot == null || string.IsNullOrEmpty(slot.ModuleId))
                        continue;

                    if (!definitions.TryGetModule(slot.ModuleId, out var module) || module == null)
                        continue;

                    Collect(definitions, ship, module.CommandIds, module.Id, i, ranked);
                }
            }

            ranked.Sort(CompareCommands);
            for (var i = 0; i < ranked.Count; i++)
                _menuButtons.Add(new SpaceMarkerMenuButton(ranked[i].Id, ranked[i].SourceId, ranked[i].SlotIndex, ranked[i].Label, ranked[i].IconResourcesPath));
        }

        private void Collect(SpaceDefinitionsManager definitions, SpacePlayerShipState ship, List<string> commandIds, string sourceId, int slotIndex, List<RankedCommand> ranked)
        {
            if (commandIds == null)
                return;

            for (var i = 0; i < commandIds.Count; i++)
            {
                var commandId = commandIds[i];
                if (string.IsNullOrEmpty(commandId))
                    continue;

                if (!definitions.TryGetCommand(commandId, out var command) || command == null)
                    continue;

                var perGun = command.CommandType == SpaceCommandType.Reload
                    || command.CommandType == SpaceCommandType.Attack
                    || command.CommandType == SpaceCommandType.CancelAttack;
                if (AlreadyListed(ranked, commandId, slotIndex, perGun))
                    continue;

                if (!command.Allows(ObjectType, Relation))
                    continue;

                if (!SpaceCommandAvailability.Allows(new SpaceCommandContext
                {
                    Command = command,
                    Definitions = definitions,
                    Ship = ship,
                    SlotIndex = slotIndex,
                    MarkerKey = TargetId,
                    Session = _commandSession
                }))
                    continue;

                var label = string.IsNullOrEmpty(command.Name) ? commandId : command.Name;
                if (perGun)
                    label = label + " #" + slotIndex;

                ranked.Add(new RankedCommand
                {
                    Id = commandId,
                    SourceId = sourceId,
                    SlotIndex = perGun ? slotIndex : -1,
                    Priority = command.PriorityOrder,
                    Label = label,
                    IconResourcesPath = command.IconResourcesPath
                });
            }
        }

        private static bool AlreadyListed(List<RankedCommand> ranked, string commandId, int slotIndex, bool perGun)
        {
            for (var i = 0; i < ranked.Count; i++)
            {
                if (ranked[i].Id != commandId)
                    continue;

                if (!perGun || ranked[i].SlotIndex == slotIndex)
                    return true;
            }

            return false;
        }

        private static int CompareCommands(RankedCommand left, RankedCommand right)
        {
            var order = left.Priority.CompareTo(right.Priority);
            if (order != 0)
                return order;

            order = left.SlotIndex.CompareTo(right.SlotIndex);
            if (order != 0)
                return order;

            return string.CompareOrdinal(left.Id, right.Id);
        }

        private struct RankedCommand
        {
            public string Id;
            public string SourceId;
            public int SlotIndex;
            public int Priority;
            public string Label;
            public string IconResourcesPath;
        }

        protected static string ReadHullIcon(SpaceMarkerSnapshot snapshot, SpaceDefinitionsManager definitions)
        {
            if (definitions != null
                && definitions.TryGetHull(snapshot.DefId, out var hull)
                && hull != null
                && !string.IsNullOrWhiteSpace(hull.IconResourcesPath))
                return hull.IconResourcesPath;

            UnityEngine.Debug.LogError($"[Space] Ship marker '{snapshot.DefId}' has no icon on its hull def.");
            return string.Empty;
        }
    }
}
