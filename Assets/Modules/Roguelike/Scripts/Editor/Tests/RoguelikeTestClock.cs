using System;
using Modules.Roguelike.Scripts.Implementation.Raid;
using NUnit.Framework;

namespace Modules.Roguelike.Scripts.Editor.Tests
{
    /// <summary>
    /// Stops the clock for all tests of the module: the same turns must give the same save.
    /// </summary>
    [SetUpFixture]
    public sealed class RoguelikeTestClock
    {
        public static readonly DateTime START = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        private Func<DateTime> _old;

        [OneTimeSetUp]
        public void Stop()
        {
            _old = RoguelikeStatisticsLogic.Now;
            RoguelikeStatisticsLogic.Now = () => START;
        }

        [OneTimeTearDown]
        public void Return()
        {
            RoguelikeStatisticsLogic.Now = _old;
        }
    }
}
