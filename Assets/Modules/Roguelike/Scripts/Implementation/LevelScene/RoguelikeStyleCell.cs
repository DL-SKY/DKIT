using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Loaded assets of one map symbol. Any of them may be null.
    /// </summary>
    public sealed class RoguelikeStyleCell
    {
        public Texture2D Texture { get; }
        public Texture2D CeilingTexture { get; }
        public GameObject Object { get; }
        public Texture2D LadderTexture { get; }

        public RoguelikeStyleCell(Texture2D texture, Texture2D ceilingTexture = null, GameObject cellObject = null, Texture2D ladderTexture = null)
        {
            Texture = texture;
            CeilingTexture = ceilingTexture;
            Object = cellObject;
            LadderTexture = ladderTexture;
        }
    }
}
