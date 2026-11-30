using System;
using System.Collections.Generic;
using Animal;
using Rules;
using Store;

namespace UI
{
    // 룰 북: 탭을 누르면 설정 파일의 실제 수치로 규칙 글·목록을 만들어 View에
    // 탭: 0 기본 규칙 / 1 상점·증강 / 2 동물 도감 (게임 중 처음 만난 동물만 해금, 나머지는 실루엣)
    public class RuleBookPresenter : IDisposable
    {
        private const int CodexTab = 2;

        private readonly RuleBookView view;
        private readonly RoundRuleSettings rules;
        private readonly StoreSettings store;
        private readonly IReadOnlyList<AnimalData> animals;

        public RuleBookPresenter(RuleBookView view, RoundRuleSettings rules, StoreSettings store, IReadOnlyList<AnimalData> animals)
        {
            this.view = view;
            this.rules = rules;
            this.store = store;
            this.animals = animals ?? Array.Empty<AnimalData>();

            view.TabClicked += ShowTab;
            view.CodexSlotClicked += OnCodexSlot;
            view.DetailCloseClicked += view.CloseDetail;
            ShowTab(0);
        }

        public void Dispose()
        {
            view.TabClicked -= ShowTab;
            view.CodexSlotClicked -= OnCodexSlot;
            view.DetailCloseClicked -= view.CloseDetail;
        }

        // ESC·뒤로: 상세 카드가 열려 있으면 그것만 닫고 true
        public bool TryCloseDetail()
        {
            if (!view.IsDetailOpen) return false;
            view.CloseDetail();
            return true;
        }

        public void ShowTab(int index)
        {
            view.CloseDetail();
            view.SetTab(index);
            switch (index)
            {
                case 0: view.Show(Basic()); break;
                case 1: view.Show(Shop(), Augments()); break;
                case CodexTab: view.ShowCodex(CodexHeader(), CodexSlots()); break;   // 열 때마다 새로 그려 방금 해금한 동물도 반영
            }
        }

        // ── 기본 규칙: 라운드 → 동점일 때 → 듀스·결투 → 조작 ──
        private string Basic() => Match() + "\n\n" + ExtraTime() + "\n\n" + Duel() + "\n\n" + Controls();

        private string Match() =>
            "<b>땅따먹기</b>\n" +
            $"토끼가 밟은 칸은 내 색이 돼요. <b>{rules.roundTime:0}초</b>가 끝났을 때 더 많이 칠한 토끼가 라운드 승리!\n" +
            $"먼저 <b>{rules.winsToWin}라운드</b>를 이기면 최종 승리예요.\n\n" +
            "<b>라운드 진행</b>\n" +
            $"· {rules.questTime:0}초: 퀘스트 등장\n" +
            $"· {rules.animalSpawnTime:0}초쯤: <b>무언가</b>가 뛰어들어요...?";

        private string ExtraTime() =>
            "<b>추가 시간</b>\n" +
            $"시간이 끝났을 때 두 토끼의 칸 수 차이가 <b>칠할 수 있는 칸의 {rules.extraTimeMarginRatio * 100f:0.#}% 이하</b>면 " +
            $"<b>추가 시간 {rules.extraTime:0}초</b>가 주어져요.\n\n" +
            "<b>서든데스</b>\n" +
            "추가 시간이 끝나도 칸 수가 똑같으면 서든데스!\n" +
            "더 이상 칠할 수 없고, <b>상대를 먼저 기절시키는 토끼가 승리</b>해요.";

        private string Duel()
        {
            int deuce = rules.winsToWin - 1;
            return "<b>듀스</b>\n" +
                   $"<b>{deuce} : {deuce}</b>이 되면 듀스! 이제부터는 <b>2라운드를 연속으로</b> 이겨야 최종 승리예요.\n\n" +
                   "<b>결투 라운드</b>\n" +
                   "듀스에서 다시 동점이 되면 결투 라운드로 승부를 가려요.\n" +
                   $"· 작은 맵에서 <b>{rules.duelTime:0}초</b>\n" +
                   "· 증강 없이 기본 능력치로\n" +
                   "· 결투 라운드 승자가 최종 승리\n\n" +
                   "<b>골든골</b>\n" +
                   "결투 라운드가 끝나도 칸 수가 같으면 골든골! <b>먼저 앞서는 토끼가 승리</b>해요.";
        }

        private static string Controls() =>
            "<b>조작</b>\n" +
            "· 1P  이동 W A S D / 공격 Space\n" +
            "· 2P  이동 방향키 / 공격 오른쪽 Shift\n" +
            "· 온라인은 둘 다 1P 키 / 일시정지 ESC\n" +
            "공격에 맞은 토끼는 잠깐 기절해서 움직일 수 없어요.";

        // ── 상점·증강 ──
        private string Shop()
        {
            float total = 0f;
            foreach (float w in store.tierWeights) total += w;
            string Pct(int i) => total > 0f ? $"{store.tierWeights[i] / total * 100f:0}%" : "-";

            return "<b>당근 받기</b>\n" +
                   $"라운드가 끝나면 이긴 토끼 <b>{store.winnerReward}</b>, 진 토끼 <b>{store.loserReward}</b> 당근 + 칠한 칸의 <b>{store.tileRewardRatio * 100f:0}%</b>만큼 더 받아요.\n\n" +
                   "<b>상점</b>\n" +
                   $"· 상점 시간 <b>{store.storeTime:0}초</b>, 증강 카드 {store.cardsPerOffer}장 중 골라 사요.\n" +
                   $"· 가격 <b>{store.basePrice}당근</b>부터, 하나 살 때마다 <b>+{store.priceStepPerPurchase}</b>\n" +
                   $"· 새로고침 <b>{store.refreshCost}당근</b>\n" +
                   $"· 등급 확률  ★ 실버 {Pct(0)} · ★★ 골드 {Pct(1)} · ★★★ 프리즘 {Pct(2)}\n" +
                   "· 진 토끼는 상대에게 <b>디버프 1개</b>를 줄 수 있어요 (다음 라운드만).\n\n" +
                   "<b>증강 목록</b> (실버 / 골드 / 프리즘 수치)";
        }

        private List<RuleBookView.Entry> Augments()
        {
            var list = new List<RuleBookView.Entry>();
            foreach (AugmentData a in store.augments)
            {
                if (a == null) continue;
                string body = $"{a.Describe(AugmentTier.Silver)}  /  {a.Describe(AugmentTier.Gold)}  /  {a.Describe(AugmentTier.Prism)}";
                list.Add(new RuleBookView.Entry(a.icon, $"{a.displayName}  <size=70%>{StoreSettings.TagName(a.tag)}</size>", body));
            }
            return list;
        }

        // ── 동물 도감 ──
        private string CodexHeader()
        {
            int found = 0, total = 0;
            foreach (AnimalData a in animals)
            {
                if (a == null) continue;
                total++;
                if (AnimalCodex.IsUnlocked(a)) found++;
            }
            return $"<b>발견 {found} / {total}</b>\n게임 중에 만난 동물이 여기에 기록돼요. 동물을 눌러 자세히 보세요.";
        }

        private List<RuleBookView.Slot> CodexSlots()
        {
            var list = new List<RuleBookView.Slot>();
            foreach (AnimalData a in animals)
                list.Add(new RuleBookView.Slot(a != null ? a.icon : null, AnimalCodex.IsUnlocked(a)));
            return list;
        }

        private void OnCodexSlot(int index)
        {
            AnimalData a = index >= 0 && index < animals.Count ? animals[index] : null;
            if (a == null) return;
            if (!AnimalCodex.IsUnlocked(a))
            {
                view.ShakeSlot(index);                              // 발견 전: 정체는 비밀
                return;
            }

            string body = string.IsNullOrEmpty(a.codexDescription) ? a.description : a.codexDescription;
            body += $"\n\n<size=80%><color=#8A7A66>머무는 시간 {a.duration:0}초</color></size>";
            view.OpenDetail(index, a.icon, a.displayName, body);
        }
    }
}
