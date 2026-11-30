using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Store
{
    // 카드 한 장: 등급 테두리·연출, 아이콘, 이름, 효과, 태그, 가격
    // 등급이 높을수록 화려하게: 실버(기본) < 골드(빛 + 반짝임) < 프리즘(무지개 테두리 + 빛 + 잦은 반짝임)
    public class AugmentCardView : MonoBehaviour
    {
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI effectText;
        [SerializeField] private TextMeshProUGUI tagText;
        [SerializeField] private TextMeshProUGUI priceText;
        [SerializeField] private GameObject selectedMark;
        [SerializeField] private CanvasGroup group;                 // 구매 완료면 흐리게

        [Header("등급 연출 (비우면 그 연출만 생략)")]
        [SerializeField] private TextMeshProUGUI tierText;          // ★ 실버 / ★★ 골드 / ★★★ 프리즘
        [SerializeField] private Image glow;                        // 카드 뒤 은은한 빛 (골드·프리즘)
        [SerializeField] private RectTransform shine;               // 카드 위를 지나가는 빛줄기 (카드에 RectMask2D 필요)
        [SerializeField] private float prismHueSpeed = 0.35f;       // 프리즘 무지개가 도는 속도

        [Header("선택 표시")]
        [SerializeField] private Color selectedColor = new(0.35f, 0.95f, 1f);   // 등급 색과 겹치지 않는 하늘색
        [SerializeField] private float selectedScale = 1.12f;
        [SerializeField, Range(0f, 1f)] private float unselectedAlpha = 0.75f;

        private static readonly string[] TierLabels = { "★ 실버", "★★ 골드", "★★★ 프리즘" };

        private int tier = -1;                                      // -1 = 등급 없음 (디버프 카드)
        private bool sold, selected;
        private Sequence shineLoop;
        private Tween markPulse;

        private void Awake()
        {
            if (selectedMark != null && selectedMark.TryGetComponent(out Image mark)) mark.color = selectedColor;
        }

        public void Show(string title, string effect, string tag, string price, Color color, Sprite sprite, bool sold, int tier = -1)
        {
            border.color = color;
            nameText.text = title;
            effectText.text = effect;
            tagText.text = tag;
            priceText.text = price;
            icon.sprite = sprite;
            icon.enabled = sprite != null;

            bool changed = this.tier != tier || this.sold != sold;
            this.tier = tier;
            this.sold = sold;

            if (tierText != null)
            {
                tierText.gameObject.SetActive(tier >= 0);
                if (tier >= 0)
                {
                    tierText.text = TierLabels[tier];
                    tierText.color = color;
                }
            }
            if (glow != null)
            {
                glow.gameObject.SetActive(tier >= 1 && !sold);
                glow.color = new Color(color.r, color.g, color.b, 0.6f);
            }
            if (changed) RestartShine();
            ApplyAlpha();
        }

        public void SetSelected(bool selected)
        {
            this.selected = selected;
            if (selectedMark != null) selectedMark.SetActive(selected);

            transform.DOKill();
            transform.DOScale(selected ? selectedScale : 1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);

            markPulse?.Kill();
            if (selected && selectedMark != null && selectedMark.TryGetComponent(out Image mark))
            {
                mark.color = selectedColor;
                markPulse = mark.DOFade(0.45f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
            }
            ApplyAlpha();
        }

        // 프리즘: 테두리·빛·등급 글자 색이 무지개로 계속 바뀜
        private void Update()
        {
            if (tier != 2 || sold) return;
            Color c = Color.HSVToRGB(Time.unscaledTime * prismHueSpeed % 1f, 0.5f, 1f);
            border.color = c;
            if (glow != null) glow.color = new Color(c.r, c.g, c.b, 0.6f);
            if (tierText != null) tierText.color = c;
        }

        private void RestartShine()
        {
            shineLoop?.Kill();
            if (shine == null) return;

            bool on = tier >= 1 && !sold;
            shine.gameObject.SetActive(on);
            if (!on) return;

            float width = ((RectTransform)transform).rect.width;
            shine.anchoredPosition = new Vector2(-width, shine.anchoredPosition.y);
            shineLoop = DOTween.Sequence()
                .Append(shine.DOAnchorPosX(width, 0.6f).SetEase(Ease.InOutSine))
                .AppendInterval(tier == 2 ? 0.8f : 2f)                      // 프리즘이 더 자주 반짝
                .SetLoops(-1, LoopType.Restart)
                .SetUpdate(true);
        }

        private void ApplyAlpha()
        {
            if (group != null) group.alpha = sold ? 0.4f : selected ? 1f : unselectedAlpha;
        }

        private void OnDestroy()
        {
            transform.DOKill();
            shineLoop?.Kill();
            markPulse?.Kill();
        }
    }
}
