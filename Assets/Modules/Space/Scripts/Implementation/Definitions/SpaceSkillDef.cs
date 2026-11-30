using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One pilot skill. The file name is the id. <see cref="Name"/> and <see cref="Description"/> are localization keys.
    /// <see cref="Hidden"/> skills are absent from a new profile until a book grants them.
    /// <see cref="Disabled"/> skills stay in the profile but are omitted from the UI and from stat math.
    /// </summary>
    public sealed class SpaceSkillDef : AbstractDefinition
    {
        public string Name;
        public string Description;
        public bool Hidden;
        public bool Disabled;
        public List<string> Tags;
        public List<SpaceSkillLevelDef> Levels;
    }
}
