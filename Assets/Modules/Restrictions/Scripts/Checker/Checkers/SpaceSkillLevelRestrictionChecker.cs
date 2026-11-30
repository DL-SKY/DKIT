using Modules.Restrictions.Scripts.Core;
using Modules.Space.Scripts.Implementation.State;
using Zenject;

namespace Modules.Restrictions.Scripts.Checker.Checkers
{
    /// <summary>
    /// Compares a studied Space skill level to <c>Restriction.IntValues[0]</c>.
    /// The skill id is <c>Restriction.StringValues[0]</c>. A missing profile row counts as -1.
    /// </summary>
    public class SpaceSkillLevelRestrictionChecker : IChecker
    {
        [InjectOptional] private readonly SpaceStateManager _stateManager;

        public bool Check(Restriction restriction)
        {
            return SpaceSkillLevels.AllowsOne(_stateManager != null ? _stateManager.Profile : null, restriction);
        }
    }
}
