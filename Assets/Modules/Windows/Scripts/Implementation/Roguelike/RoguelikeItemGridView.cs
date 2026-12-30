using System;
using System.Collections.Generic;
using UnityEngine;

namespace Modules.Windows.Scripts.Implementation.Roguelike
{
    /// <summary>
    /// Cells with items. It makes as many of them as it is asked to show.
    /// </summary>
    public sealed class RoguelikeItemGridView : MonoBehaviour
    {
        [SerializeField] private RoguelikeItemCellView _cellPrefab;
        [SerializeField] private Transform _root;

        private readonly List<RoguelikeItemCellView> _cells = new List<RoguelikeItemCellView>();

        public event Action<string> Clicked;

        /// <param name="cellCount">Empty cells are added up to this number.</param>
        public void Show(IReadOnlyList<RoguelikeItemInfo> items, int cellCount, string selectedUid)
        {
            int count = Mathf.Max(items.Count, cellCount);
            while (_cells.Count < count)
            {
                RoguelikeItemCellView cell = Instantiate(_cellPrefab, _root);
                cell.Clicked += uid => Clicked?.Invoke(uid);
                _cells.Add(cell);
            }

            for (int i = 0; i < _cells.Count; i++)
            {
                _cells[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;

                RoguelikeItemInfo item = i < items.Count ? items[i] : default;
                _cells[i].Show(item, item.Uid != null && item.Uid == selectedUid);
            }
        }
    }
}
