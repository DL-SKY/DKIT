using Modules.Roguelike.Scripts.Implementation.Characters;
using Modules.Roguelike.Scripts.Implementation.State;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Who the character is: the picture, the name, the race and the class.
    /// </summary>
    public sealed class RoguelikeHeroTitle
    {
        public readonly string Name;
        public readonly string Race;
        public readonly string Class;

        /// <summary>Path of the picture in Resources.</summary>
        public readonly string Portrait;

        /// <summary>False when the definition is lost and there is nothing to tell.</summary>
        public readonly bool HasRaceInfo;
        public readonly bool HasClassInfo;

        public RoguelikeHeroTitle(RoguelikeCharacterState character, RoguelikeItemDescriber describer, RoguelikeOriginDescriber originDescriber)
        {
            Name = character.Name;
            Race = describer.GetRaceName(character.RaceId);
            Class = describer.GetClassName(character.ClassId);
            Portrait = character.Portrait;
            HasRaceInfo = originDescriber.HasRace(character.RaceId);
            HasClassInfo = originDescriber.HasClass(character.ClassId);
        }
    }
}
