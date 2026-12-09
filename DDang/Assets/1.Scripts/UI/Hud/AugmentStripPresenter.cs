using System;
using System.Collections.Generic;
using Rules;
using Stats;
using Store;
using UnityEngine;

namespace UI
{
    // 증강 아이콘 줄: 산 순서대로, 증강과 등급이 모두 같을 때만 ×개수로 묶음 + 이번 라운드 디버프
    public class AugmentStripPresenter : IDisposable
    {
        private readonly PlayerDataManager data;
        private readonly RoundManager round;
        private readonly StoreSettings settings;
        private readonly AugmentStripView[] views;
        private readonly Sprite[] debuffIcons;                          // DebuffType 순서
        private readonly Color debuffColor;

        public AugmentStripPresenter(PlayerDataManager data, RoundManager round, StoreSettings settings,
                                     AugmentStripView[] views, Sprite[] debuffIcons, Color debuffColor)
        {
            this.data = data;
            this.round = round;
            this.settings = settings;
            this.views = views;
            this.debuffIcons = debuffIcons;
            this.debuffColor = debuffColor;

            data.LoadoutChanged += OnLoadoutChanged;
            if (round != null) round.PhaseChanged += OnPhaseChanged;    // 디버프 적용·해제 시점
            RefreshAll();
        }

        public void Dispose()
        {
            data.LoadoutChanged -= OnLoadoutChanged;
            if (round != null) round.PhaseChanged -= OnPhaseChanged;
        }

        private void OnLoadoutChanged(PlayerType p) => RefreshAll();
        private void OnPhaseChanged(RoundPhase phase) => RefreshAll();

        private void RefreshAll()
        {
            foreach (AugmentStripView v in views)
                if (v != null) v.SetItems(Build(data.GetLoadout(v.Owner)));
        }

        private List<AugmentStripView.Item> Build(PlayerLoadout loadout)
        {
            // 산 순서대로. 증강과 등급이 모두 같을 때만 처음 산 자리에 ×개수로 묶음
            var counts = new Dictionary<(AugmentData, AugmentTier), int>();
            var order = new List<(AugmentData data, AugmentTier tier)>();
            foreach (OwnedAugment a in loadout.Augments)
            {
                var key = (a.Data, a.Tier);
                if (counts.ContainsKey(key)) counts[key]++;
                else
                {
                    counts[key] = 1;
                    order.Add(key);
                }
            }

            var items = new List<AugmentStripView.Item>();
            foreach (var key in order)
                items.Add(new AugmentStripView.Item(key.data.icon, settings.tierColors[(int)key.tier],
                                                    counts[key], key.tier == AugmentTier.Prism));

            if (loadout.ActiveDebuff.HasValue)                                  // 디버프는 항상 맨 끝
                items.Add(new AugmentStripView.Item(DebuffIcon(loadout.ActiveDebuff.Value), debuffColor, 1, false));
            return items;
        }

        private Sprite DebuffIcon(DebuffType type)
        {
            int i = (int)type;
            return debuffIcons != null && i < debuffIcons.Length ? debuffIcons[i] : null;
        }
    }
}
