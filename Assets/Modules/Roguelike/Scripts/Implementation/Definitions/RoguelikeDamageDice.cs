using Modules.Dices.Scripts;

namespace Modules.Roguelike.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Several equal dice, like 2d4.
    /// </summary>
    public readonly struct RoguelikeDamageDice
    {
        public readonly int Count;
        public readonly DiceType Type;

        public RoguelikeDamageDice(int count, DiceType type)
        {
            Count = count;
            Type = type;
        }
    }
}
