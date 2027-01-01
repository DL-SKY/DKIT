using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.Localization;
using Modules.Roguelike.Scripts.Implementation.Raid;
using Modules.Roguelike.Scripts.Implementation.State;
using Modules.Windows.Scripts.Managers;
using Zenject.Scripts.Factories;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Raid quest: the goal and the reward as icons. An icon opens the usual information window.
    /// </summary>
    public sealed class RoguelikeQuestBriefingViewModel : RoguelikeRaidWindowModel
    {
        private readonly WindowsManager _windowsManager;
        private readonly ViewModelFactory _viewModelFactory;
        private readonly RoguelikeDefinitionsManager _definitions;
        private readonly RoguelikeStateManager _stateManager;
        private readonly RoguelikeItemDescriber _describer;
        private readonly RoguelikeEnemyDescriber _enemyDescriber;
        private readonly RoguelikeLocalization _localization;

        private bool _canOpenInfo = true;
        private string _goalTitle;
        private string _goalText;
        private readonly List<RoguelikeItemState> _reward = new List<RoguelikeItemState>();

        public string Title { get; private set; }
        public string Goal { get; private set; }
        public string GoalSprite { get; private set; }
        public string RewardTitle { get; private set; }
        public string Done { get; private set; }
        public IReadOnlyList<RoguelikeItemInfo> Reward { get; private set; } = new List<RoguelikeItemInfo>();

        public RoguelikeQuestBriefingViewModel(
            WindowsManager windowsManager,
            ViewModelFactory viewModelFactory,
            RoguelikeDefinitionsManager definitions,
            RoguelikeStateManager stateManager,
            RoguelikeItemDescriber describer,
            RoguelikeEnemyDescriber enemyDescriber,
            RoguelikeLocalization localization) : base(windowsManager)
        {
            _windowsManager = windowsManager;
            _viewModelFactory = viewModelFactory;
            _definitions = definitions;
            _stateManager = stateManager;
            _describer = describer;
            _enemyDescriber = enemyDescriber;
            _localization = localization;
            Closed += () => _canOpenInfo = false;
        }

        /// <summary>Must be called before the window opens.</summary>
        public void Init()
        {
            RoguelikeRaidState raid = _stateManager.State.Raid;
            Title = _localization.Get(RoguelikeTextKeys.RAID_QUEST_TITLE);
            RewardTitle = _localization.Get(RoguelikeTextKeys.RAID_QUEST_REWARD);
            Done = raid.IsQuestCompleted ? _localization.Get(RoguelikeTextKeys.RAID_QUEST_DONE) : string.Empty;
            Goal = string.Empty;
            GoalSprite = null;
            _reward.Clear();

            if (!_definitions.Quests.TryGetValue(raid.QuestId, out RoguelikeQuestDef quest))
                return;

            if (quest.Kind == RoguelikeQuestKind.FindItem)
            {
                _goalTitle = _describer.GetName(quest.TargetId);
                RoguelikeItemState relic = new RoguelikeItemState { ItemId = quest.TargetId, Count = 1 };
                _goalText = _describer.Describe(relic);
                GoalSprite = _describer.Find(quest.TargetId)?.Sprite;
                Goal = _localization.Get(RoguelikeTextKeys.RAID_QUEST_FIND, _goalTitle);
            }
            else if (_definitions.Enemies.TryGetValue(quest.TargetId, out RoguelikeEnemyDef enemy))
            {
                _goalTitle = _localization.Get(enemy.Name);
                _goalText = _enemyDescriber.DescribeDefinition(enemy);
                GoalSprite = enemy.Sprite;
                Goal = _localization.Get(RoguelikeTextKeys.RAID_QUEST_KILL, _goalTitle);
            }

            List<RoguelikeItemInfo> icons = new List<RoguelikeItemInfo>();
            foreach (RoguelikeItemState item in raid.QuestReward ?? new List<RoguelikeItemState>())
            {
                if (item == null)
                    continue;

                // The cell needs an id. The index points at the saved reward, so its properties stay visible.
                string uid = icons.Count.ToString();
                _reward.Add(item);
                icons.Add(new RoguelikeItemInfo(uid, _describer.Find(item.ItemId)?.Sprite, item.Count));
            }

            Reward = icons;
        }

        public void ShowGoal()
        {
            OpenInfo(_goalTitle, _goalText, GoalSprite);
        }

        public void ShowReward(string uid)
        {
            if (!int.TryParse(uid, out int index) || index < 0 || index >= _reward.Count)
                return;

            RoguelikeItemState item = _reward[index];
            OpenInfo(_describer.GetName(item.ItemId, item.Count), _describer.Describe(item), _describer.Find(item.ItemId)?.Sprite);
        }

        private void OpenInfo(string title, string text, string sprite)
        {
            if (!_canOpenInfo || string.IsNullOrEmpty(title))
                return;

            _canOpenInfo = false;
            RoguelikeInfoViewModel model = _viewModelFactory.Create<RoguelikeInfoViewModel>();
            model.Init(title, text, sprite);
            model.Closed += () => _canOpenInfo = true;
            _windowsManager.OpenView<RoguelikeInfoView, RoguelikeInfoViewModel>(RoguelikeInfoView.Path, model);
        }
    }
}
