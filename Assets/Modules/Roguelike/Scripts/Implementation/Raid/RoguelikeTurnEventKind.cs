namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    public enum RoguelikeTurnEventKind
    {
        /// <summary>The hero has missed the enemy.</summary>
        HeroMissed,
        EnemyDamaged,

        /// <summary>A shot or a spell flies to the enemy. What it has done comes next.</summary>
        HeroShot,
        EnemyDied,
        EnemyWokeUp,

        /// <summary>An enemy on guard has seen the hero.</summary>
        EnemyNoticed,
        EnemyMoved,

        /// <summary>A secret wall has become a way.</summary>
        WallOpened,

        /// <summary>A shot flies to the hero. What it has done comes next.</summary>
        EnemyShot,

        /// <summary>The enemy will hit the cell in its next action.</summary>
        StrikePrepared,

        /// <summary>The hero has left the cell in time.</summary>
        StrikeMissed,

        /// <summary>The enemy was stunned before the strike.</summary>
        StrikeCancelled,

        /// <summary>The enemy has got a status.</summary>
        StatusApplied,

        /// <summary>The enemy is protected from the status. The status id is of what protects it.</summary>
        StatusBlocked,

        /// <summary>The enemy skips its action.</summary>
        EnemySkipped,

        /// <summary>The enemy has restored health by itself.</summary>
        EnemyHealed,

        /// <summary>The enemy has missed the hero.</summary>
        EnemyMissed,
        HeroDamaged,

        /// <summary>A status has taken the action of the hero.</summary>
        HeroSkipped,

        /// <summary>The hero has more armor class while the enemies answer.</summary>
        HeroGuarded,

        /// <summary>The hero has got a status from the own skill, a potion or an enemy.</summary>
        HeroStatusApplied,

        /// <summary>By a potion, a skill or a perk.</summary>
        HeroHealed,

        /// <summary>A potion has made the skills ready or almost ready.</summary>
        CooldownsCut,

        /// <summary>The hero has taken a thing from the floor.</summary>
        ItemTaken,

        /// <summary>There is no place in the backpack, the thing stays in the cell.</summary>
        ItemLeft,

        /// <summary>A thing has fallen on the floor: from an enemy, from a chest or a shot arrow.</summary>
        ItemDropped,
        ChestOpened,

        /// <summary>One property of a worn item has become known by itself.</summary>
        PropertyLearned,

        /// <summary>The hero has put on a cursed item and cannot take it off.</summary>
        CurseFound,

        /// <summary>A scroll has made all properties of an item known.</summary>
        ItemIdentified,

        /// <summary>Holy water has removed the curse of an item.</summary>
        CurseRemoved,

        /// <summary>The hero has got experience not from an enemy. For a dead enemy it is in <see cref="EnemyDied"/>.</summary>
        ExperienceGained,

        /// <summary>The character has a new level.</summary>
        LevelUp,

        /// <summary>The raid is over and the character is lost.</summary>
        HeroDied,

        /// <summary>The hero has read a scroll of return and gone home alive.</summary>
        HeroReturned,
    }
}
