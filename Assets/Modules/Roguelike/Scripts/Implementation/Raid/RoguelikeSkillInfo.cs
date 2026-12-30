namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// What the player sees about a skill of the hero.
    /// </summary>
    public readonly struct RoguelikeSkillInfo
    {
        public readonly string Id;

        /// <summary>Localization key.</summary>
        public readonly string Name;

        /// <summary>Turns till the skill is ready.</summary>
        public readonly int TurnsLeft;

        /// <summary>It is ready, the weapon fits and there is somebody to hit.</summary>
        public bool CanUse => Reason == RoguelikeBlockReason.None;

        public readonly RoguelikeBlockReason Reason;

        public RoguelikeSkillInfo(string id, string name, int turnsLeft, RoguelikeBlockReason reason)
        {
            Id = id;
            Name = name;
            TurnsLeft = turnsLeft;
            Reason = reason;
        }
    }
}
