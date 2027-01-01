using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// The player chooses what to apply a scroll or holy water to. Nothing is spent until the button is pressed, and one opening spends one piece.
    /// </summary>
    public sealed class RoguelikeItemTargetViewModel : RoguelikeRaidWindowModel
    {
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        private IReadOnlyList<RoguelikeItemTarget> _targets;
        private Action<string> _apply;
        private bool _isFinished;

        public string Title { get; private set; }
        public IReadOnlyList<RoguelikeItemTargetInfo> Targets { get; private set; }

        /// <summary>Nothing is selected at first, even when there is only one target.</summary>
        public string SelectedUid { get; private set; }

        public string SelectedTitle { get; private set; }
        public string SelectedText { get; private set; }
        public bool CanApply => SelectedUid != null && !_isFinished;

        public RoguelikeItemTargetViewModel(WindowsManager windowsManager, RoguelikeItemDescriber describer, RoguelikeLocalization localization)
            : base(windowsManager)
        {
            _describer = describer;
            _localization = localization;
        }

        /// <summary>Must be called before the window opens.</summary>
        /// <param name="source">What is applied.</param>
        /// <param name="apply">Gets the uid of the chosen thing. Called after the window is closed.</param>
        public void Init(RoguelikeItemState source, IReadOnlyList<RoguelikeItemTarget> targets, Action<string> apply)
        {
            _targets = targets;
            _apply = apply;
            Title = _describer.GetName(source.ItemId, source.Count);
            Targets = targets.Select(CreateInfo).ToList();
            SelectedTitle = string.Empty;
            SelectedText = _localization.Get(RoguelikeTextKeys.TARGET_HINT);
        }

        public void Select(string uid)
        {
            RoguelikeItemState item = _targets.Select(target => target.Item).FirstOrDefault(target => target.Uid == uid);
            if (item == null || _isFinished)
                return;

            SelectedUid = uid;
            SelectedTitle = _describer.GetName(item.ItemId, item.Count);
            SelectedText = _describer.Describe(item);
            SendOnChange();
        }

        public void Apply()
        {
            if (!CanApply)
                return;

            Cancel();
            _apply(SelectedUid);
        }

        /// <summary>Two fingers may tap both buttons at once: only the first one counts.</summary>
        public void Cancel()
        {
            if (_isFinished)
                return;

            _isFinished = true;
            Close();
        }

        private RoguelikeItemTargetInfo CreateInfo(RoguelikeItemTarget target)
        {
            RoguelikeItemState item = target.Item;
            string owner = string.IsNullOrEmpty(target.Owner?.Name) ? _localization.Get(RoguelikeTextKeys.OUTFIT_NO_NAME) : target.Owner.Name;
            string place = target.Owner == null
                ? _localization.Get(RoguelikeTextKeys.TARGET_STASH)
                : _localization.Get(target.IsWorn ? RoguelikeTextKeys.TARGET_WORN : RoguelikeTextKeys.TARGET_BACKPACK, owner);
            return new RoguelikeItemTargetInfo(
                new RoguelikeItemInfo(item.Uid, _describer.Find(item.ItemId)?.Sprite, item.Count, mark: _describer.GetMark(item)),
                _describer.GetName(item.ItemId),
                place);
        }
    }
}
