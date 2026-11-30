using System.Collections.Generic;
using Modules.Definitions.Scripts.Defs;

namespace Modules.Space.Scripts.Implementation.Definitions
{
    /// <summary>
    /// A named hull feature. The file name is the id. <see cref="Name"/> and <see cref="Description"/> are localization keys.
    /// </summary>
    public sealed class SpacePerkDef : AbstractDefinition
    {
        public string Name;
        public string Description;
        public List<SpacePerkEffect> Effects;
    }
}
