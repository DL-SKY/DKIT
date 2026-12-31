using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Choice for a new level: the player selects an option and confirms it. It closes only after every waiting choice is made.
    /// </summary>
    public sealed class RoguelikeRewardViewModel : RoguelikeRaidWindowModel
    {
        private readonly RoguelikeLevelPresenter _presenter;
        private readonly RoguelikeHeroLogic _heroLogic;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeLocalization _localization;

        private IReadOnlyList<string> _options = new List<string>();

        public string Title { get; private set; }

        /// <summary>Texts and pictures of the buttons.</summary>
        public IReadOnlyList<RoguelikeChoiceInfo> Choices { get; private set; }

        /// <summary>Null until the player selects something. Every new choice starts without a selection, so quick taps cannot make it.</summary>
        public int? SelectedIndex { get; private set; }

        public RoguelikeRewardViewModel(
            WindowsManager windowsManager,
            RoguelikeLevelPresenter presenter,
            RoguelikeHeroLogic heroLogic,
            RoguelikeDefinitionsManager definitions,
            RoguelikeItemDescriber describer,
            RoguelikeLocalization localization) : base(windowsManager)
        {
            _presenter = presenter;
            _heroLogic = heroLogic;
            _definitions = definitions;
            _describer = describer;
            _localization = localization;
            Update();
        }

        public void Select(int index)
        {
            if (index < 0 || index >= _options.Count)
                return;

            SelectedIndex = index;
            SendOnChange();
        }

        /// <summary>Takes the selected option.</summary>
        public void Confirm()
        {
            if (!SelectedIndex.HasValue)
                return;

            _presenter.TryChooseReward(_options[SelectedIndex.Value]);

            // The last choice is made, or there is nothing to choose any more.
            if (_heroLogic.FindReward() == null)
            {
                Close();
                return;
            }

            Update();
            SendOnChange();
        }

        private void Update()
        {
            RoguelikeRewardState reward = _heroLogic.FindReward();
            _options = reward.Options.ToList();
            SelectedIndex = null;
            bool isPerk = reward.Kind == RoguelikeRewardKind.PerkChoice;
            string hint = _localization.Get(isPerk ? RoguelikeTextKeys.REWARD_PERK : RoguelikeTextKeys.REWARD_STAT);
            Title = $"{_localization.Get(RoguelikeTextKeys.COMMON_LEVEL, reward.Level)}\n<size=70%>{hint}</size>";
            Choices = _options.Select(option => isPerk ? DescribePerk(option) : DescribeStat(option)).ToList();
        }

        private RoguelikeChoiceInfo DescribePerk(string id)
        {
            return _definitions.Perks.TryGetValue(id, out RoguelikePerkDef perk)
                ? new RoguelikeChoiceInfo(Format(_localization.Get(perk.Name), _localization.Get(perk.Description)), perk.Sprite)
                : new RoguelikeChoiceInfo(id, null);
        }

        private RoguelikeChoiceInfo DescribeStat(string name)
        {
            return Enum.TryParse(name, out RoguelikeStat stat)
                ? new RoguelikeChoiceInfo(Format(_describer.GetStatName(stat), _describer.GetStatDescription(stat)), _describer.GetStatSprite(stat))
                : new RoguelikeChoiceInfo(name, null);
        }

        private static string Format(string name, string description)
        {
            return $"{name}\n<size=75%>{description}</size>";
        }
    }
}
