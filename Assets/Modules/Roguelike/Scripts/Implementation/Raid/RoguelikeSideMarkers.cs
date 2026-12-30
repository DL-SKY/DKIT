using System.Collections.Generic;
using Modules.Roguelike.Scripts.Implementation.Definitions;
using Modules.Roguelike.Scripts.Implementation.State;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.Raid
{
    /// <summary>
    /// Where the enemies that hunt the hero are when they are out of the frame.
    /// </summary>
    public readonly struct RoguelikeSideMarkers
    {
        // The camera stands near the back edge of the cell and sees a bit more than this to each side.
        private const float EYE_OFFSET = 0.45f;
        private const float FRAME_SLOPE = 0.6f;

        public readonly bool IsLeft;
        public readonly bool IsRight;
        public readonly bool IsBehind;

        private RoguelikeSideMarkers(bool isLeft, bool isRight, bool isBehind)
        {
            IsLeft = isLeft;
            IsRight = isRight;
            IsBehind = isBehind;
        }

        /// <param name="visibleEnemies">Enemies the hero could see by turning around. Sleeping and guarding ones are not marked.</param>
        public static RoguelikeSideMarkers Find(RoguelikeCreatureState hero, IEnumerable<RoguelikeEnemyState> visibleEnemies)
        {
            Vector2Int forward = hero.Facing.ToOffset();
            Vector2Int right = hero.Facing.Turn(1).ToOffset();
            bool isLeft = false;
            bool isRight = false;
            bool isBehind = false;
            foreach (RoguelikeEnemyState enemy in visibleEnemies)
            {
                if (enemy.Mood != RoguelikeEnemyMood.Chasing)
                    continue;

                Vector2Int offset = enemy.Cell.ToVector() - hero.Cell.ToVector();
                int ahead = offset.x * forward.x + offset.y * forward.y;
                int aside = offset.x * right.x + offset.y * right.y;
                if (ahead > 0 && Mathf.Abs(aside) <= (ahead + EYE_OFFSET) * FRAME_SLOPE)
                    continue;

                if (ahead < 0 && Mathf.Abs(aside) <= -ahead)
                    isBehind = true;
                else if (aside < 0)
                    isLeft = true;
                else
                    isRight = true;
            }

            return new RoguelikeSideMarkers(isLeft, isRight, isBehind);
        }
    }
}
