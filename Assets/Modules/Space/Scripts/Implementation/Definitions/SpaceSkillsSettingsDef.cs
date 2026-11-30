using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// Single record for the starting studied level of skills.
    /// Public skills begin at <see cref="InitialLevel"/> plus any <see cref="BonusLevels"/> for that id.
    /// </summary>
    public sealed class SpaceSkillsSettingsDef : AbstractDefinition
    {
        public int InitialLevel;
        public List<SpaceSkillBonusLevel> BonusLevels;
    }
}
