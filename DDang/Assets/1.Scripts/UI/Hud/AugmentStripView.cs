using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    // 타일 게이지 위 증강 아이콘 줄 (보여 주기만). 칸은 필요한 만큼 만들어 두고 재사용
    public class AugmentStripView : MonoBehaviour
    {
        public readonly struct Item
        {
            public readonly Sprite Icon;
            public readonly Color Frame;
            public readonly int Count;
            public readonly bool Prism;

            public Item(Sprite icon, Color frame, int count, bool prism)
            {
                Icon = icon;
                Frame = frame;
                Count = count;
                Prism = prism;
            }
        }

        [SerializeField] private PlayerType owner;
        [SerializeField] private RectTransform container;          // HorizontalLayoutGroup (2P는 오른쪽 정렬 + Reverse Arrangement)
        [SerializeField] private AugmentIconView iconPrefab;

        private readonly List<AugmentIconView> pool = new();

        public PlayerType Owner => owner;

        public void SetItems(IReadOnlyList<Item> items)
        {
            while (pool.Count < items.Count) pool.Add(Instantiate(iconPrefab, container));

            for (int i = 0; i < pool.Count; i++)
            {
                bool used = i < items.Count;
                pool[i].gameObject.SetActive(used);
                if (used) pool[i].Show(items[i].Icon, items[i].Frame, items[i].Count, items[i].Prism);
            }
        }
    }
}
