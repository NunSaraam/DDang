using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    // 동물 도감 상세 카드 (보여 주기만): 누른 버튼 자리에서 화면 가운데로 커지며 열림
    public class CodexDetailView : MonoBehaviour
    {
        [SerializeField] private GameObject root;                   // 어두운 배경 + 카드 전체
        [SerializeField] private CanvasGroup group;                 // root에 붙임
        [SerializeField] private RectTransform card;
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backgroundButton;           // 어두운 배경 클릭 = 닫기
        [SerializeField] private float openTime = 0.3f;

        public event Action CloseClicked;
        public bool IsOpen => root.activeSelf;

        private Vector2 cardHome;                                   // 카드가 열렸을 때 자리 (에디터에 배치한 위치)

        private void Awake()
        {
            closeButton.onClick.AddListener(() => CloseClicked?.Invoke());
            backgroundButton.onClick.AddListener(() => CloseClicked?.Invoke());
            cardHome = card.anchoredPosition;
            root.SetActive(false);
        }

        // from 버튼의 위치·크기에서 시작해 제자리로 커짐
        public void Open(RectTransform from, Sprite sprite, string title, string description)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            nameText.text = title;
            descriptionText.text = description;

            root.SetActive(true);
            group.DOKill();
            card.DOKill();

            group.alpha = 0f;
            group.DOFade(1f, openTime * 0.6f).SetUpdate(true);

            card.position = from.position;
            float startScale = card.rect.width > 0f ? from.rect.width / card.rect.width : 0.3f;
            card.localScale = Vector3.one * startScale;
            card.DOAnchorPos(cardHome, openTime).SetEase(Ease.OutCubic).SetUpdate(true);
            card.DOScale(1f, openTime).SetEase(Ease.OutBack).SetUpdate(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            group.DOKill();
            card.DOKill();
            card.DOScale(0.8f, openTime * 0.6f).SetEase(Ease.InBack).SetUpdate(true);
            group.DOFade(0f, openTime * 0.6f).SetUpdate(true).OnComplete(() => root.SetActive(false));
        }

        private void OnDestroy()
        {
            if (group != null) group.DOKill();
            if (card != null) card.DOKill();
        }
    }
}
