using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Modules.Roguelike.Scripts.Implementation.LevelScene
{
    /// <summary>
    /// Row of icons with numbers over an enemy. It stands on its pivot and is centered.
    /// </summary>
    public sealed class RoguelikeSignRowView : MonoBehaviour
    {
        public const float ICON_SIZE = 0.38f;

        private const float GAP = 0.06f;
        private const float COUNT_WIDTH = 0.16f;
        private const float COUNT_SIZE = 2.4f;

        private readonly List<SpriteRenderer> _icons = new List<SpriteRenderer>();
        private readonly List<TextMeshPro> _counts = new List<TextMeshPro>();

        public static RoguelikeSignRowView Create(Transform parent)
        {
            RoguelikeSignRowView row = new GameObject("Signs").AddComponent<RoguelikeSignRowView>();
            row.transform.SetParent(parent, false);
            return row;
        }

        /// <summary>An icon that stands on its lower edge.</summary>
        public static SpriteRenderer CreateIcon(Transform parent)
        {
            SpriteRenderer icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(parent, false);
            return icon;
        }

        public static void ShowIcon(SpriteRenderer icon, Sprite sprite, float x)
        {
            icon.sprite = sprite;
            if (sprite == null)
                return;

            // The pivot of the sprite is in its middle.
            float size = ICON_SIZE / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            icon.transform.localScale = Vector3.one * size;
            icon.transform.localPosition = new Vector3(x, ICON_SIZE * 0.5f, 0f);
        }

        /// <param name="counts">Number near every icon, null when there is none.</param>
        public void Show(IReadOnlyList<Sprite> sprites, IReadOnlyList<int?> counts)
        {
            while (_icons.Count < sprites.Count)
            {
                _icons.Add(CreateIcon(transform));
                _counts.Add(CreateCount());
            }

            float width = -GAP;
            for (int i = 0; i < sprites.Count; i++)
                width += GetWidth(counts[i]);

            float x = -width * 0.5f;
            for (int i = 0; i < _icons.Count; i++)
            {
                bool isUsed = i < sprites.Count;
                _icons[i].gameObject.SetActive(isUsed);
                _counts[i].gameObject.SetActive(isUsed && counts[i].HasValue);
                if (!isUsed)
                    continue;

                ShowIcon(_icons[i], sprites[i], x + ICON_SIZE * 0.5f);
                _counts[i].text = counts[i]?.ToString() ?? string.Empty;
                _counts[i].transform.localPosition = new Vector3(x + ICON_SIZE, 0f, 0f);
                x += GetWidth(counts[i]);
            }
        }

        private static float GetWidth(int? count)
        {
            return ICON_SIZE + GAP + (count.HasValue ? COUNT_WIDTH : 0f);
        }

        private TextMeshPro CreateCount()
        {
            TextMeshPro text = new GameObject("Count").AddComponent<TextMeshPro>();
            text.transform.SetParent(transform, false);
            text.alignment = TextAlignmentOptions.BottomLeft;
            text.fontSize = COUNT_SIZE;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.pivot = Vector2.zero;
            text.rectTransform.sizeDelta = new Vector2(COUNT_WIDTH, ICON_SIZE);
            return text;
        }
    }
}
