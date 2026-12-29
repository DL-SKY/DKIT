using System;
using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Raid;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Continues the saved raid or starts a new one. Runs before the scene is replaced, so a failure leaves the player in the menu.
    /// </summary>
    public sealed class RoguelikeRaidInitTask : TaskBase
    {
        private readonly RoguelikeRaidStarter _raidStarter;

        public RoguelikeRaidInitTask(int weight, RoguelikeRaidStarter raidStarter) : base(weight)
        {
            _raidStarter = raidStarter;
        }

        public override void Run()
        {
            bool isDone;
            try
            {
                isDone = _raidStarter.TryEnsureRaid();
            }
            catch (Exception exception)
            {
                // Without a result the task queue never ends and the loader stays on the screen.
                UnityEngine.Debug.LogError($"[Roguelike] Raid was not started: {exception}");
                isDone = false;
            }

            // Outside of the try block: the next tasks run inside Complete.
            if (isDone)
                Complete();
            else
                Fail(RoguelikeInitErrorCodes.RAID);
        }
    }
}
