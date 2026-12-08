using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UI
{
    // 로컬 2인 플레이 때 각 화면 아래에 조작법을 보여 주는 안내 (교수님 피드백)
    //  - GameScene 아래쪽 노란 띠(Canvas/Lower)의 왼쪽 끝 = 1P(WASD + Space), 오른쪽 끝 = 2P(방향키 + R Shift)
    //  - 온라인 플레이에서는 숨김
    // 씬에 따로 놓을 필요 없음: GameScene이 열리면 스스로 만들어짐 (씬 파일을 안 건드려서 팀원 작업과 충돌 없음)
    public class LocalControlsGuide : MonoBehaviour
    {
        private const string TargetScene = "GameScene";
        private const string BandName = "Lower";                    // 아래 노란 띠 (높이 80)

        // ───── 모양 (1920×1080 기준 픽셀) ─────
        private const float KeySize = 50f;
        private const float KeyGap = 6f;
        private const float WideKey = 120f;
        private const float ShadowDepth = 5f;
        private const float EdgeMargin = 28f;
        private const float GroupGap = 34f;
        private const float LabelGap = 10f;
        private const float FontSize = 24f;

        private static readonly Color KeyFace = Color.white;
        private static readonly Color KeyShadow = new Color(0.62f, 0.60f, 0.58f);
        private static readonly Color KeyText = new Color(0.25f, 0.23f, 0.22f);
        private static readonly Color LabelColor = new Color(0.30f, 0.22f, 0.14f);
        private GameObject p1Group, p2Group;
        private TMP_FontAsset font;
        private static Sprite roundSprite, arrowSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);   // GameScene에서 바로 Play한 경우
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != TargetScene) return;
            if (FindAnyObjectByType<LocalControlsGuide>() != null) return;

            Transform band = FindInScene(scene, BandName);
            var go = new GameObject("LocalControlsGuide", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(go, scene);          // 씬이 바뀌면 같이 사라지게
            var rt = (RectTransform)go.transform;

            if (band != null)
            {
                rt.SetParent(band, false);
                rt.SetAsLastSibling();                              // 띠 위에 그려지게
                Stretch(rt);
            }
            else
            {
                // 띠를 못 찾으면 자체 캔버스로 화면 맨 아래 80px에 표시
                var canvas = go.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                var inner = new GameObject("Band", typeof(RectTransform)).GetComponent<RectTransform>();
                inner.SetParent(rt, false);
                inner.anchorMin = Vector2.zero; inner.anchorMax = new Vector2(1, 0);
                inner.pivot = new Vector2(0.5f, 0); inner.sizeDelta = new Vector2(0, 80);
                go.AddComponent<LocalControlsGuide>().Build(inner);
                return;
            }
            go.AddComponent<LocalControlsGuide>().Build(rt);
        }

        private static Transform FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == name) return t;
            return null;
        }

        private void Build(RectTransform area)
        {
            font = FindFont();
            p1Group = BuildGroup(area, true, new[] { "W", "A", "S", "D" }, "Space");
            p2Group = BuildGroup(area, false, null, "R Shift");             // null = 방향키 화살표
            RefreshVisible();
        }

        // [이동 키 4개] 이동   [공격 키] 공격 — 1P는 왼쪽 끝부터, 2P는 오른쪽 끝에 맞춤
        private GameObject BuildGroup(RectTransform area, bool left, string[] moveText, string attackText)
        {
            var group = new GameObject(left ? "P1Controls" : "P2Controls", typeof(RectTransform));
            var g = (RectTransform)group.transform;
            g.SetParent(area, false);
            float ax = left ? 0f : 1f;
            g.anchorMin = g.anchorMax = new Vector2(ax, 0.5f);
            g.pivot = new Vector2(ax, 0.5f);
            g.anchoredPosition = new Vector2(left ? EdgeMargin : -EdgeMargin, ShadowDepth * 0.5f);

            float x = 0f;
            for (int i = 0; i < 4; i++)
            {
                float rot = moveText == null ? new[] { 0f, 90f, 180f, -90f }[i] : 0f;   // 화살표: 위·왼·아래·오른
                AddKey(g, x, KeySize, moveText?[i], rot);
                x += KeySize + KeyGap;
            }
            x += LabelGap - KeyGap;
            x += AddLabel(g, x, "이동");
            x += GroupGap;
            AddKey(g, x, WideKey, attackText, 0f);
            x += WideKey + LabelGap;
            x += AddLabel(g, x, "공격");

            g.sizeDelta = new Vector2(x, KeySize + ShadowDepth);
            return group;
        }

        private void AddKey(RectTransform parent, float x, float width, string text, float arrowRot)
        {
            var root = NewRect("Key_" + (text ?? "Arrow"), parent);
            root.anchorMin = root.anchorMax = new Vector2(0, 0.5f);
            root.pivot = new Vector2(0, 0.5f);
            root.anchoredPosition = new Vector2(x, 0);
            root.sizeDelta = new Vector2(width, KeySize + ShadowDepth);

            var shadow = NewRect("Shadow", root);
            shadow.anchorMin = shadow.anchorMax = shadow.pivot = new Vector2(0.5f, 0);
            shadow.sizeDelta = new Vector2(width, KeySize);
            var shadowImg = shadow.gameObject.AddComponent<Image>();
            shadowImg.sprite = RoundSprite(); shadowImg.type = Image.Type.Sliced; shadowImg.color = KeyShadow;
            shadowImg.raycastTarget = false;

            var face = NewRect("Face", root);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(0.5f, 0);
            face.sizeDelta = new Vector2(width, KeySize);
            face.anchoredPosition = new Vector2(0, ShadowDepth);
            var faceImg = face.gameObject.AddComponent<Image>();
            faceImg.sprite = RoundSprite(); faceImg.type = Image.Type.Sliced; faceImg.color = KeyFace;
            faceImg.raycastTarget = false;

            if (text == null)                                       // 방향키: 글꼴에 화살표가 없을 수 있어 그림으로
            {
                var arrow = NewRect("Arrow", face);
                arrow.sizeDelta = new Vector2(KeySize * 0.46f, KeySize * 0.46f);
                arrow.localRotation = Quaternion.Euler(0, 0, arrowRot);
                var img = arrow.gameObject.AddComponent<Image>();
                img.sprite = ArrowSprite(); img.color = KeyText; img.raycastTarget = false;
            }
            else
            {
                var label = NewRect("Text", face);
                Stretch(label);
                var tmp = label.gameObject.AddComponent<TextMeshProUGUI>();
                if (font != null) tmp.font = font;
                tmp.text = text;
                tmp.fontSize = text.Length > 1 ? FontSize * 0.85f : FontSize;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = KeyText;
                tmp.raycastTarget = false;
            }
        }

        private float AddLabel(RectTransform parent, float x, string text)
        {
            var rt = NewRect("Label_" + text, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.anchoredPosition = new Vector2(x, ShadowDepth * 0.5f);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = FontSize;
            tmp.color = LabelColor;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            float w = tmp.GetPreferredValues(text).x;
            rt.sizeDelta = new Vector2(w, KeySize);
            return w;
        }

        private void Update()
        {
            RefreshVisible();
        }

        private void RefreshVisible()
        {
            bool show = !Online.OnlineSession.IsOnline;             // 로컬에서만
            if (p1Group.activeSelf != show) { p1Group.SetActive(show); p2Group.SetActive(show); }
        }

        // ───── 도우미 ─────
        private static RectTransform NewRect(string name, Transform parent)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // 게임 UI가 쓰는 Cafe24 글꼴을 찾아 씀 (한글 "이동/공격"), 없으면 TMP 기본 글꼴
        private static TMP_FontAsset FindFont()
        {
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                if (f.name.StartsWith("Cafe24")) return f;
            return TMP_Settings.defaultFontAsset;
        }

        // 모서리 둥근 흰 사각형 (9-slice)
        private static Sprite RoundSprite()
        {
            if (roundSprite != null) return roundSprite;
            const int size = 32, r = 10;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, size - r), cy = Mathf.Clamp(y + 0.5f, r, size - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
                }
            tex.Apply();
            roundSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                        SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            return roundSprite;
        }

        // 위를 가리키는 삼각형 화살표
        private static Sprite ArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float py = (y + 0.5f) / size;                   // 0 아래 ~ 1 위
                    float half = (1f - py) * 0.5f;                  // 위로 갈수록 좁아짐
                    float dx = Mathf.Abs((x + 0.5f) / size - 0.5f);
                    float a = Mathf.Clamp01((half - dx) * size + 0.5f) * Mathf.Clamp01(py * size);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return arrowSprite;
        }
    }
}
