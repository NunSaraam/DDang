using System;
using System.Collections.Generic;
using Animal;
using Rules;
using Stats;
using Store;
using UnityEngine;
using UnityEngine.Serialization;

namespace UI
{
    // 게임 씬 HUD의 Presenter를 한곳에서 만들고 정리 (씬의 조립 담당)
    public class GameHudInstaller : MonoBehaviour
    {
        [FormerlySerializedAs("view")]
        [SerializeField] private RoundHudView roundHud;
        [SerializeField] private RoundStatusView roundStatus;
        [SerializeField] private TileShareGaugeView tileShare;
        [SerializeField] private QuestPanelView questPanel;
        [SerializeField] private AnimalWarningView animalWarning;

        [Header("증강 아이콘 줄")]
        [SerializeField] private AugmentStripView[] augmentStrips;          // 1P, 2P
        [SerializeField] private StoreSettings storeSettings;              // 등급 색
        [SerializeField] private Sprite[] debuffIcons;                     // 순서: 이속 감소, 기절 시간 증가, 공격 쿨타임 증가
        [SerializeField] private Color debuffColor = new(0.85f, 0.3f, 0.3f);

        private readonly List<IDisposable> presenters = new();

        private void Awake()
        {
            RoundManager round = RoundManager.Instance;
            if (round != null)
            {
                if (roundHud != null) presenters.Add(new RoundHudPresenter(round, roundHud));
                if (roundStatus != null) presenters.Add(new RoundStatusPresenter(round, roundStatus));
                if (tileShare != null) presenters.Add(new TileShareGaugePresenter(round, tileShare));
            }

            if (augmentStrips != null && augmentStrips.Length > 0 && PlayerDataManager.Instance != null && storeSettings != null)
                presenters.Add(new AugmentStripPresenter(PlayerDataManager.Instance, round, storeSettings,
                                                         augmentStrips, debuffIcons, debuffColor));

            if (questPanel != null && QuestManager.Instance != null)
                presenters.Add(new QuestPresenter(QuestManager.Instance, questPanel));

            if (animalWarning != null && AnimalManager.Instance != null)
                presenters.Add(new AnimalWarningPresenter(AnimalManager.Instance, animalWarning));
        }

        private void OnDestroy()
        {
            foreach (IDisposable p in presenters) p.Dispose();
            presenters.Clear();
        }
    }
}
