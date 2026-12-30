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
        private readonly RoguelikeRaidPreparation _preparation;
        private readonly string _characterId;

        public RoguelikeRaidInitTask(int weight, RoguelikeRaidPreparation preparation, string characterId) : base(weight)
        {
            _preparation = preparation;
            _characterId = characterId;
        }

        public override void Run()
        {
            bool isDone;
            try
            {
                isDone = _preparation.TryPrepare(_characterId);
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
