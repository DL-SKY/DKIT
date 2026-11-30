using System.Collections.Generic;
using Modules.Restrictions.Scripts.Core;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// One studied step of a skill. Level 1 is the first entry. Reached levels stack.
    /// </summary>
    public sealed class SpaceSkillLevelDef
    {
        public long TimeMs;
        public List<Restriction> Restrictions;
        public List<string> PerkIds;
    }
}
