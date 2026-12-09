using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace UI
{
    // 룰 북 페이지 (보여 주기만): 위쪽 탭 + 플레이 영상 + 본문 글 + 증강 목록 + 동물 도감 격자·상세 카드
    public class RuleBookView : MonoBehaviour
    {
        public readonly struct Entry
        {
            public readonly Sprite Icon;
            public readonly string Title;
            public readonly string Body;

            public Entry(Sprite icon, string title, string body)
            {
                Icon = icon;
                Title = title;
                Body = body;
            }
        }

        public readonly struct Slot
        {
            public readonly Sprite Icon;
            public readonly bool Unlocked;

            public Slot(Sprite icon, bool unlocked)
            {
                Icon = icon;
                Unlocked = unlocked;
            }
        }

        [Header("탭")]
        [SerializeField] private Button[] tabButtons;               // 기본 규칙 / 상점·증강 / 동물 도감
        [SerializeField] private Color tabOnColor = Color.white;
        [SerializeField] private Color tabOffColor = new(1f, 1f, 1f, 0.5f);

        [Header("플레이 영상 (탭마다 1개, 비우면 숨김)")]
        [SerializeField] private GameObject videoFrame;             // 영상 칸 (본문 맨 위, 영상이 없으면 숨김)
        [SerializeField] private RawImage videoImage;               // 영상이 그려지는 곳
        [SerializeField] private VideoClip[] tabClips;              // 기본 규칙 / 상점·증강 / 동물 도감
        [SerializeField] private Vector2Int videoSize = new(1280, 720);

        [Header("본문")]
        [SerializeField] private TextMeshProUGUI bodyText;          // 글 (리치 텍스트)
        [SerializeField] private ScrollRect scroll;                 // 탭을 바꾸면 맨 위로

        [Header("증강 목록")]
        [SerializeField] private RectTransform listRoot;            // VerticalLayoutGroup
        [SerializeField] private RuleBookEntryView entryPrefab;

        [Header("동물 도감")]
        [SerializeField] private RectTransform codexGrid;           // GridLayoutGroup
        [SerializeField] private CodexSlotView slotPrefab;
        [SerializeField] private CodexDetailView detail;

        public event Action<int> TabClicked;
        public event Action<int> CodexSlotClicked;                  // 몇 번째 동물
        public event Action DetailCloseClicked;

        private readonly List<RuleBookEntryView> entries = new();
        private readonly List<CodexSlotView> slots = new();

        public int TabCount => tabButtons.Length;
        public bool IsDetailOpen => detail != null && detail.IsOpen;

        private void Awake()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => TabClicked?.Invoke(index));
            }
            if (detail != null) detail.CloseClicked += () => DetailCloseClicked?.Invoke();
        }

        public void SetTab(int index)
        {
            for (int i = 0; i < tabButtons.Length; i++)
                if (tabButtons[i].targetGraphic != null)
                    tabButtons[i].targetGraphic.color = i == index ? tabOnColor : tabOffColor;
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            PlayTabVideo(index);
        }

        // ── 플레이 영상: VideoPlayer·RenderTexture는 코드에서 만들어 씬 설정 실수를 막음 ──
        private VideoPlayer video;
        private RenderTexture videoTexture;

        private bool EnsureVideo()
        {
            if (video != null) return true;
            if (videoFrame == null || videoImage == null) return false;

            videoTexture = new RenderTexture(videoSize.x, videoSize.y, 0);
            videoTexture.Create();
            videoImage.texture = videoTexture;

            video = videoImage.gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = true;
            video.audioOutputMode = VideoAudioOutputMode.None;      // 소리 없이
            video.renderMode = VideoRenderMode.RenderTexture;
            video.targetTexture = videoTexture;
            video.aspectRatio = VideoAspectRatio.FitInside;
            video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            video.started += _ => videoImage.color = Color.white;   // 첫 장면이 나오기 전엔 빈 화면을 가림
            return true;
        }

        private void PlayTabVideo(int index)
        {
            VideoClip clip = tabClips != null && index >= 0 && index < tabClips.Length ? tabClips[index] : null;
            if (clip == null || !EnsureVideo())
            {
                if (video != null) video.Stop();
                if (videoFrame != null) videoFrame.SetActive(false);
                return;
            }

            videoFrame.SetActive(true);
            if (video.clip == clip && video.isPlaying) return;
            videoImage.color = Color.clear;
            video.clip = clip;
            video.Play();
        }

        private void OnEnable()
        {
            if (video != null && video.clip != null && videoFrame.activeSelf) video.Play();   // 다시 열면 이어서 재생
        }

        private void OnDisable()
        {
            if (video != null) video.Stop();
        }

        private void OnDestroy()
        {
            if (videoTexture != null)
            {
                videoTexture.Release();
                Destroy(videoTexture);
            }
        }

        // 글만, 또는 글 + 증강 목록 (도감 격자는 숨김)
        public void Show(string body, IReadOnlyList<Entry> list = null)
        {
            SetBody(body);

            int count = list?.Count ?? 0;
            while (entries.Count < count) entries.Add(Instantiate(entryPrefab, listRoot));
            for (int i = 0; i < entries.Count; i++)
            {
                bool used = i < count;
                entries[i].gameObject.SetActive(used);
                if (used) entries[i].Show(list[i].Icon, list[i].Title, list[i].Body);
            }
            listRoot.gameObject.SetActive(count > 0);
            if (codexGrid != null) codexGrid.gameObject.SetActive(false);
        }

        // 글 + 도감 격자 (증강 목록은 숨김)
        public void ShowCodex(string body, IReadOnlyList<Slot> list)
        {
            SetBody(body);
            listRoot.gameObject.SetActive(false);
            if (codexGrid == null) return;

            while (slots.Count < list.Count)
            {
                CodexSlotView slot = Instantiate(slotPrefab, codexGrid);
                int index = slots.Count;
                slot.Clicked += _ => CodexSlotClicked?.Invoke(index);
                slots.Add(slot);
            }
            for (int i = 0; i < slots.Count; i++)
            {
                bool used = i < list.Count;
                slots[i].gameObject.SetActive(used);
                if (used) slots[i].Show(list[i].Icon, list[i].Unlocked);
            }
            codexGrid.gameObject.SetActive(true);
        }

        public void OpenDetail(int slot, Sprite icon, string title, string description)
        {
            if (detail != null && slot >= 0 && slot < slots.Count) detail.Open(slots[slot].Rect, icon, title, description);
        }

        public void CloseDetail()
        {
            if (detail != null) detail.Close();
        }

        public void ShakeSlot(int slot)
        {
            if (slot >= 0 && slot < slots.Count) slots[slot].Shake();
        }

        private void SetBody(string body)
        {
            bodyText.gameObject.SetActive(!string.IsNullOrEmpty(body));
            bodyText.text = body;
        }
    }
}
