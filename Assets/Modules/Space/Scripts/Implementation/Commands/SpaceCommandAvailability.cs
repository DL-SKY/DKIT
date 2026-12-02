using Modules.Space.Scripts.Implementation.Definitions;
using Modules.Space.Scripts.Implementation.Session;
using Modules.Space.Scripts.Implementation.State;

namespace Modules.Space.Scripts.Implementation.Commands
{
    /// <summary>
    /// What a visibility rule can see when the circle is built for one marker.
    /// </summary>
    public struct SpaceCommandContext
    {
        public SpaceCommandDef Command;
        public SpaceDefinitionsManager Definitions;
        public SpacePlayerShipState Ship;
        public int SlotIndex;
        public string MarkerKey;
        public SpaceSessionHost Session;
    }

    /// <summary>
    /// One extra visibility rule for a command, or for a set of commands that depend on the same fact.
    /// The def lists still decide the marker type and relation. A rule only refuses a button.
    /// </summary>
    public interface ISpaceCommandRule
    {
        bool Handles(SpaceCommandType commandType);

        bool Allows(SpaceCommandContext context);
    }

    /// <summary>
    /// Runs the visibility rules. The first rule that handles the command type decides.
    /// A command with no rule is shown whenever its def allows the marker.
    /// </summary>
    public static class SpaceCommandAvailability
    {
        private static readonly ISpaceCommandRule[] Rules =
        {
            new AttackTargetRule(),
            new AttackOrbitRule()
        };

        public static bool Allows(SpaceCommandContext context)
        {
            var command = context.Command;
            if (command == null)
                return false;

            for (var i = 0; i < Rules.Length; i++)
            {
                var rule = Rules[i];
                if (rule != null && rule.Handles(command.CommandType))
                    return rule.Allows(context);
            }

            return true;
        }

        /// <summary>
        /// Attack and cancel are one set. Cancel is shown only on the marker this gun is shooting.
        /// Attack is hidden there and shown on every other allowed marker, so the gun can switch.
        /// </summary>
        private sealed class AttackTargetRule : ISpaceCommandRule
        {
            public bool Handles(SpaceCommandType commandType)
            {
                return commandType == SpaceCommandType.Attack || commandType == SpaceCommandType.CancelAttack;
            }

            public bool Allows(SpaceCommandContext context)
            {
                var aimedHere = context.Session != null
                    && context.Session.IsWeaponAttacking(context.SlotIndex, context.MarkerKey);
                return context.Command.CommandType == SpaceCommandType.CancelAttack ? aimedHere : !aimedHere;
            }
        }

        /// <summary>
        /// Attack orbit needs at least one fitted weapon. The gap itself is resolved when the button is pressed.
        /// </summary>
        private sealed class AttackOrbitRule : ISpaceCommandRule
        {
            public bool Handles(SpaceCommandType commandType)
            {
                return commandType == SpaceCommandType.AttackOrbit;
            }

            public bool Allows(SpaceCommandContext context)
            {
                return SpaceFittedStats.TryAttackGap(context.Definitions, context.Ship, out _);
            }
        }
    }
}
