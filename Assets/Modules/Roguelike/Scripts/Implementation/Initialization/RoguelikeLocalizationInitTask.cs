using Modules.Initializer.Scripts.Tasks;
using Modules.Roguelike.Scripts.Implementation.Localization;

namespace Modules.Roguelike.Scripts.Implementation.Initialization
{
    /// <summary>
    /// Runs after the definitions and the profile: the language selected by the player is in the profile.
    /// </summary>
    public sealed class RoguelikeLocalizationInitTask : TaskBase
    {
        private readonly RoguelikeLocalization _localization;

        public RoguelikeLocalizationInitTask(int weight, RoguelikeLocalization localization) : base(weight)
        {
            _localization = localization;
        }

        public override void Run()
        {
            if (!_localization.TryInit())
            {
                UnityEngine.Debug.LogError("[Roguelike] No language could be loaded.");
                Fail(RoguelikeInitErrorCodes.LOCALIZATION);
                return;
            }

            UnityEngine.Debug.Log($"[Roguelike] Language {_localization.Language}.");
            Complete();
        }
    }
}
