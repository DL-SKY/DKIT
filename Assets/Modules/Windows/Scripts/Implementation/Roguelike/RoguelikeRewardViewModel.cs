using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Components;
using Modules.Windows.Scripts.Managers;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Choice for a new level. It closes only after every waiting choice is made.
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

        /// <summary>Runs after the window has opened and after every choice but the last one.</summary>
        public ButtonTimer ChoiceTimer { get; }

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
            ChoiceTimer = new ButtonTimer(_definitions.Rules.ButtonTimerMs);
            // The window opens by itself over the buttons of the fight.
            ChoiceTimer.Start();
            Update();
        }

        public void Choose(int index)
        {
            if (ChoiceTimer.IsRunning)
                return;

            bool isChosen = index < _options.Count && _presenter.TryChooseReward(_options[index]);

            // The last choice is made, or there is nothing to choose any more.
            if (_heroLogic.FindReward() == null)
            {
                Close();
                return;
            }

            // The next choice is on the same buttons, and a double tap would make it unread.
            if (isChosen)
                ChoiceTimer.Start();

            Update();
            SendOnChange();
        }

        private void Update()
        {
            RoguelikeRewardState reward = _heroLogic.FindReward();
            _options = reward.Options.ToList();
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
