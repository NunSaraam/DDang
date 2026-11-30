using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    // 동물 도감 버튼 한 칸 (보여 주기만). 발견 전이면 아이콘을 동물 모양 그대로 검게 (실루엣)
    public class CodexSlotView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;                        // 투명 배경 아이콘 → 색을 검게 하면 동물 실루엣만 남음
        [SerializeField] private Color silhouetteColor = new(0.08f, 0.08f, 0.1f);

        public event Action<CodexSlotView> Clicked;
        public RectTransform Rect => (RectTransform)transform;

        private void Awake() => button.onClick.AddListener(() => Clicked?.Invoke(this));

        public void Show(Sprite sprite, bool unlocked)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.color = unlocked ? Color.white : silhouetteColor;
        }

        // 발견 전 버튼을 눌렀을 때: 좌우로 살짝 흔들림
        public void Shake()
        {
            icon.rectTransform.DOKill(true);
            icon.rectTransform.DOShakeAnchorPos(0.3f, new Vector2(8f, 0f), 20, 0f).SetUpdate(true);
        }

        private void OnDestroy()
        {
            if (icon != null) icon.rectTransform.DOKill();
        }
    }
}
