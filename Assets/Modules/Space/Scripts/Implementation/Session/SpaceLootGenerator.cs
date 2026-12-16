using System.Collections.Generic;
using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Session
{
    /// <summary>
    /// Builds the cargo stacks left in a wreck. The list is empty until drop rules exist.
    /// The non-player character supplies the hull and the fit. The profile is the player, read only.
    /// </summary>
    public static class SpaceLootGenerator
    {
        public static List<SpaceCargoStack> Generate(SpaceDefinitionsManager definitions, SpaceNonPlayerCharacterDef nonPlayer, SpaceProfile profile)
        {
            if (definitions == null || nonPlayer == null || string.IsNullOrEmpty(nonPlayer.Id))
                return new List<SpaceCargoStack>();

            if (profile == null)
                return new List<SpaceCargoStack>();

            return new List<SpaceCargoStack>();
        }
    }
}
