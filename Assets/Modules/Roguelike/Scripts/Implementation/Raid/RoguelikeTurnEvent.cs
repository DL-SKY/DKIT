using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    public sealed class RoguelikeTurnEvent
    {
        public readonly RoguelikeTurnEventKind Kind;

        /// <summary>Who has attacked or was attacked. See <see cref="State.RoguelikeEnemyState.Id"/>.</summary>
        public readonly int EnemyId;

        /// <summary>Also the armor class of a guard, the restored health, the experience for a dead enemy and the new level.</summary>
        public readonly int Damage;

        /// <summary>A critical hit of the hero or a strong strike of an enemy.</summary>
        public readonly bool IsCritical;

        /// <summary>Health of the damaged one after the hit.</summary>
        public readonly int HealthLeft;

        /// <summary>Where it has happened: the new cell of an enemy, the cell of a strike, a wall, a thing or a chest.</summary>
        public readonly Vector2Int Cell;

        /// <summary>Status that was put on, that has hurt or that has protected. Null when it is not about a status.</summary>
        public readonly string StatusId;

        /// <summary>Id of the item definition.</summary>
        public readonly string ItemId;

        /// <summary>Number of things in the stack.</summary>
        public readonly int Count;

        /// <summary>Id of the learned property. Null when it is not about one property.</summary>
        public readonly string PropertyId;

        /// <summary>The thing has properties the player does not know.</summary>
        public readonly bool HasUnknown;

        /// <summary>Texture of a flying shot.</summary>
        public readonly string Shot;

        public RoguelikeTurnEvent(
            RoguelikeTurnEventKind kind,
            int enemyId,
            int damage = 0,
            bool isCritical = false,
            int healthLeft = 0,
            Vector2Int cell = default,
            string statusId = null,
            string shot = null,
            string itemId = null,
            int count = 0,
            string propertyId = null,
            bool hasUnknown = false)
        {
            Kind = kind;
            EnemyId = enemyId;
            Damage = damage;
            IsCritical = isCritical;
            HealthLeft = healthLeft;
            Cell = cell;
            StatusId = statusId;
            Shot = shot;
            ItemId = itemId;
            Count = count;
            PropertyId = propertyId;
            HasUnknown = hasUnknown;
        }
    }
}
