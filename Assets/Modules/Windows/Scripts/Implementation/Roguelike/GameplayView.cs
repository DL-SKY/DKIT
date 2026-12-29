using Modules.Windows.Scripts.Base;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Core gameplay controls: movement, turns and so on. Empty for now.
    /// </summary>
    public sealed class GameplayView : ViewBase<GameplayViewModel>
    {
        public static string Path = "Prefabs/Views/Roguelike/GameplayView";

        protected override void InitImplementation()
        {
        }

        protected override void Subscribe()
        {
        }

        protected override void Unsubscribe()
        {
        }
    }
}
