using System;
using System.Collections.Generic;
using System.Linq;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.LevelScene;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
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

        private IReadOnlyList<string> _options = new List<string>();

        public string Title { get; private set; }

        /// <summary>Texts of the buttons.</summary>
        public IReadOnlyList<string> Choices { get; private set; }

        public RoguelikeRewardViewModel(
            WindowsManager windowsManager,
            RoguelikeLevelPresenter presenter,
            RoguelikeHeroLogic heroLogic,
            RoguelikeDefinitionsManager definitions) : base(windowsManager)
        {
            _presenter = presenter;
            _heroLogic = heroLogic;
            _definitions = definitions;
            Update();
        }

        public void Choose(int index)
        {
            if (index < _options.Count)
                _presenter.TryChooseReward(_options[index]);

            // Also when there was nothing to choose from: the window must never lock the game.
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
            bool isPerk = reward.Kind == RoguelikeRewardKind.PerkChoice;
            Title = $"Уровень {reward.Level}\n<size=70%>{(isPerk ? "Выбери способность" : "Выбери характеристику")}</size>";
            Choices = _options.Select(option => isPerk ? DescribePerk(option) : DescribeStat(option)).ToList();
        }

        private string DescribePerk(string id)
        {
            return _definitions.Perks.TryGetValue(id, out RoguelikePerkDef perk) ? Format(perk.Name, perk.Description) : id;
        }

        private static string DescribeStat(string name)
        {
            return Enum.TryParse(name, out RoguelikeStat stat)
                ? Format(RoguelikeItemDescriber.GetStatName(stat), RoguelikeItemDescriber.GetStatDescription(stat))
                : name;
        }

        private static string Format(string name, string description)
        {
            return $"{name}\n<size=65%>{description}</size>";
        }
    }
}
