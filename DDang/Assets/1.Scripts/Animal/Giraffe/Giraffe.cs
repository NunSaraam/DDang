using System.Collections;
using System.Collections.Generic;
using Online;
using UnityEngine;

namespace Animal
{
    // 기린: 맵 위쪽 끝 가운데에 서서, 점수가 높은 플레이어 화면 앞으로 굵은 목을 쑥 휘둘러 넣어 화면을 가림.
    //       목은 그 플레이어를 따라다니며 바로 위를 가리고(살짝 늦게 따라옴), 몇 초마다 좌우를 바꾸며
    //       얼굴을 화면 쪽으로 쑥 들이밈. 1등이 바뀌면 빠져나갔다가 새 1등 화면으로. 끝나기 직전 목을 빼고 퇴장
    // 목: neckModel(GiraffeNeck 모델)을 대상 카메라의 자식으로 카메라 바로 앞에 띄움.
    //     전용 레이어(overlayLayer)에 두고 다른 카메라의 Culling Mask에서 그 레이어를 잠깐 빼서 대상 화면에만 보이게 함
    // 프리팹: 루트에 이 스크립트 + OnlineAnimal + NetworkObject, 맵 위 기린 모델은 첫 번째 자식. 콜라이더 불필요
    // 온라인: 방장이 대상(1등)을 정해 1초마다 신호로 보냄(늦게 생긴 상대 PC도 받도록).
    //         각 PC는 "내 토끼가 그 1등일 때만" 자기 화면에 목을 띄움
    public class Giraffe : AnimalBase
    {
        [Header("목 가리기")]
        [SerializeField] private GameObject neckModel;              // GiraffeNeck 모델 (화면 앞에 띄울 목 + 머리)
        [SerializeField] private float neckDistance = 1f;           // 카메라 앞 거리
        [SerializeField] private float neckLengthScreens = 1.1f;    // 목 길이 = 화면 높이 × 이 값
        [SerializeField, Range(0f, 0.3f)] private float baseOffset = 0.1f;   // 목 밑동을 플레이어 옆 이만큼(화면 비율)에 둠
        [SerializeField] private float followSharpness = 3f;        // 플레이어를 따라오는 빠르기 (작을수록 굼뜸)
        [SerializeField] private float switchInterval = 2.2f;       // 이 간격마다 좌우를 바꾸고 얼굴을 들이밈
        [SerializeField] private float lungeTime = 0.9f;            // 들이밀었다 돌아가는 시간
        [SerializeField, Range(0f, 0.6f)] private float lungeAmount = 0.35f;   // 들이밀 때 가까워지는 정도 (클수록 크게 보임)
        [SerializeField] private float swingInTime = 0.75f;         // 화면 밖에서 휘둘러 들어오는 시간
        [SerializeField] private float swingOutTime = 0.5f;
        [SerializeField] private float swayAngle = 5f;              // 살랑살랑 흔들리는 각도
        [SerializeField] private float swaySpeed = 1.7f;
        [SerializeField] private float retargetInterval = 3f;       // 이 간격마다 1등이 바뀌었는지 확인
        [SerializeField] private float resendInterval = 1f;         // 온라인: 대상 신호를 다시 보내는 간격
        [SerializeField, Range(8, 31)] private int overlayLayer = 31;   // 목 전용 레이어 (비어 있는 번호)

        [Header("맵 위 기린")]
        [SerializeField] private bool standAtCenter = true;         // 맵 가운데에 섬 (사용자 요청. 끄면 아래 설정대로)
        [SerializeField] private bool standAtFarEdge = true;        // 화면 위쪽(카메라에서 먼 쪽) 끝 가운데에 섬
        [SerializeField, Min(0)] private int edgeInset = 2;
        [SerializeField] private float chewSpeed = 6f;              // 오물오물 + 살랑
        [SerializeField] private float idleSwayAngle = 4f;

        private const byte EventTarget = 1, EventHide = 2;

        private Transform model;
        private Vector3 modelPos;
        private Quaternion modelRot;

        private PlayerType target = PlayerType.None;
        private Transform targetPlayer;
        private Camera neckCam;
        private Transform neck;
        private float nativeLength = 1f;
        private float baseX = 0.5f, tilt;                           // 지금 목 밑동 위치(화면 비율)와 기울기
        private float side = -1f;                                   // 플레이어의 어느 쪽에 밑동을 둘지
        private float swing;                                        // 0 = 화면 밖, 1 = 다 들어옴
        private float lunge;                                        // 0 ~ 1 들이밀기
        private Coroutine switchRoutine, behaviourRoutine;
        private readonly Dictionary<Camera, int> savedMasks = new();

        // ───────── 등장 ─────────

        protected override void OnSpawn()
        {
            SetupBody();
            StartCoroutine(HostRoutine());
        }

        protected override void OnRemoteSpawn() => SetupBody();

        protected override void OnRemoteEvent(byte id, int a, int b)
        {
            if (id == EventTarget) ShowOn((PlayerType)a);
            else if (id == EventHide) HideNeck();
        }

        protected override void OnDespawn() => DestroyNeck();
        private void OnDestroy() => DestroyNeck();

        private void SetupBody()
        {
            Vector3 toCamera = AnimalFx.DirectionToCamera();
            if (standAtCenter)
                transform.position = Grid.CellToWorld(Grid.GetNearestFloor(new Vector2Int(Grid.gridSizeX / 2, Grid.gridSizeZ / 2)), transform.position.y);
            else if (standAtFarEdge)
                transform.position = Grid.CellToWorld(AnimalFx.FarEdgeCell(Grid, -toCamera, edgeInset), transform.position.y);
            transform.rotation = Quaternion.LookRotation(toCamera);

            model = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (model != null)
            {
                modelPos = model.localPosition;
                modelRot = model.localRotation;
            }
            if (neckModel == null) Debug.LogWarning("Giraffe: Neck Model 칸이 비어 있어서 화면을 가릴 수 없습니다.", this);
        }

        // 방장: 1등을 정해 목을 보내고(신호는 주기적으로 다시), 바뀌면 옮기고, 끝나기 직전 목을 뺌
        private IEnumerator HostRoutine()
        {
            float start = Time.time;
            float hideAt = Data.duration - swingOutTime - 0.1f;
            float nextCheck = retargetInterval;

            PlayerType leader = LeaderType(PlayerType.None);
            ShowOn(leader);

            while (Time.time - start < hideAt)
            {
                SendEvent(EventTarget, (int)target);                // 상대 PC가 늦게 생겨도 받게 계속 보냄 (같은 값이면 무시됨)
                float wait = Mathf.Min(resendInterval, hideAt - (Time.time - start));
                if (wait > 0f) yield return new WaitForSeconds(wait);

                if (Time.time - start >= nextCheck)
                {
                    nextCheck += retargetInterval;
                    PlayerType now = LeaderType(target);
                    if (now != target) ShowOn(now);
                }
            }

            SendEvent(EventHide);
            HideNeck();
        }

        // 점수가 더 높은 쪽. 같으면 지금 대상을 유지 (처음엔 랜덤)
        private PlayerType LeaderType(PlayerType current)
        {
            int p1 = Grid.CountScore(PlayerType.Player1);
            int p2 = Grid.CountScore(PlayerType.Player2);
            if (p1 > p2) return PlayerType.Player1;
            if (p2 > p1) return PlayerType.Player2;
            if (current != PlayerType.None) return current;
            return Random.value < 0.5f ? PlayerType.Player1 : PlayerType.Player2;
        }

        // ───────── 목 (방장·상대 공통, 각 PC 자기 화면에서) ─────────

        private void ShowOn(PlayerType type)
        {
            if (type == target && (neck != null || switchRoutine != null)) return;
            target = type;
            if (switchRoutine != null) StopCoroutine(switchRoutine);
            switchRoutine = StartCoroutine(SwitchRoutine(type));
        }

        private void HideNeck()
        {
            target = PlayerType.None;
            if (switchRoutine != null) StopCoroutine(switchRoutine);
            switchRoutine = StartCoroutine(SwitchRoutine(PlayerType.None));
        }

        private IEnumerator SwitchRoutine(PlayerType type)
        {
            if (behaviourRoutine != null) { StopCoroutine(behaviourRoutine); behaviourRoutine = null; }

            if (neck != null)                                       // 지금 화면에서 휘둘러 빠져나감
            {
                float from = swing;
                for (float t = 0f; t < swingOutTime; t += Time.deltaTime)
                {
                    swing = from * (1f - EaseIn(t / swingOutTime));
                    yield return null;
                }
                DestroyNeck();
            }
            if (type == PlayerType.None) yield break;

            Camera cam = FindCameraFor(type, out targetPlayer);
            if (cam == null) yield break;                           // 내 화면이 1등 화면이 아니면 여기서 끝 (온라인 상대 PC 등)
            CreateNeck(cam);

            Vector3 pv = cam.WorldToViewportPoint(targetPlayer.position);
            side = pv.x < 0.5f ? 1f : -1f;                          // 화면 가장자리가 아닌 쪽에 밑동
            baseX = pv.x + side * baseOffset;
            tilt = DesiredTilt(pv.x, baseX, cam);
            for (float t = 0f; t < swingInTime; t += Time.deltaTime)  // 쑥! 휘둘러 들어오며 살짝 넘침
            {
                swing = EaseOutBack(t / swingInTime);
                yield return null;
            }
            swing = 1f;
            behaviourRoutine = StartCoroutine(BehaviourLoop());
            switchRoutine = null;
        }

        // 몇 초마다 플레이어의 반대쪽으로 밑동을 옮기고, 얼굴을 화면 쪽으로 쑥 들이밈
        private IEnumerator BehaviourLoop()
        {
            while (neck != null)
            {
                yield return new WaitForSeconds(switchInterval * Random.Range(0.8f, 1.2f));
                side = -side;
                for (float t = 0f; t < lungeTime; t += Time.deltaTime)
                {
                    lunge = Mathf.Sin(t / lungeTime * Mathf.PI);    // 0 → 1 → 0
                    yield return null;
                }
                lunge = 0f;
            }
        }

        private void CreateNeck(Camera cam)
        {
            if (neckModel == null) return;
            neckCam = cam;
            GameObject obj = Instantiate(neckModel);
            obj.name = "GiraffeNeck";
            neck = obj.transform;

            foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true))   // 그림자 끄기
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            foreach (Transform t in obj.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = overlayLayer;

            Bounds b = new Bounds(neck.position, Vector3.zero);     // 모델 원래 길이 (기울이기 전)
            foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true)) b.Encapsulate(r.bounds);
            nativeLength = Mathf.Max(0.01f, b.size.y);

            neck.SetParent(cam.transform, false);

            RestoreMasks();                                         // 다른 카메라에서는 목이 안 보이게
            int bit = 1 << overlayLayer;
            foreach (Camera c in Camera.allCameras)
            {
                if (c == cam) { c.cullingMask |= bit; continue; }
                if ((c.cullingMask & bit) == 0) continue;
                savedMasks[c] = c.cullingMask;
                c.cullingMask &= ~bit;
            }
            swing = 0f;
            lunge = 0f;
        }

        private void DestroyNeck()
        {
            if (neck != null) Destroy(neck.gameObject);
            neck = null;
            neckCam = null;
            RestoreMasks();
        }

        private void RestoreMasks()
        {
            foreach (KeyValuePair<Camera, int> pair in savedMasks)
                if (pair.Key != null) pair.Key.cullingMask = pair.Value;
            savedMasks.Clear();
        }

        private void LateUpdate()
        {
            if (!IsActive) return;

            if (model != null)                                      // 맵 위 기린: 오물오물 + 살랑
            {
                float t = Time.time;
                model.localPosition = modelPos + Vector3.up * (Mathf.Abs(Mathf.Sin(t * chewSpeed)) * 0.02f);
                model.localRotation = modelRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f) * idleSwayAngle);
            }

            if (neck != null && neckCam != null) UpdateNeckPose();
        }

        // 플레이어를 살짝 늦게 따라가며, 밑동은 플레이어 옆·목은 플레이어 위로 기울어 가림
        private void UpdateNeckPose()
        {
            float dist = neckDistance * (1f - lungeAmount * lunge);  // 들이밀면 가까워져서 크게 보임
            float h = neckCam.orthographic
                ? neckCam.orthographicSize * 2f
                : 2f * dist * Mathf.Tan(neckCam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float w = h * neckCam.aspect;

            if (targetPlayer != null)
            {
                Vector3 pv = neckCam.WorldToViewportPoint(targetPlayer.position);
                float wantBase = Mathf.Clamp(pv.x + side * baseOffset, 0.08f, 0.92f);
                float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
                baseX = Mathf.Lerp(baseX, wantBase, k);
                tilt = Mathf.Lerp(tilt, DesiredTilt(pv.x, baseX, neckCam), k);
            }

            // 화면 높이 기준 크기는 들이밀기 전 거리로 고정 → 가까워진 만큼 크게 보임
            float hBase = neckCam.orthographic ? h : 2f * neckDistance * Mathf.Tan(neckCam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float scale = hBase * neckLengthScreens / nativeLength;
            neck.localScale = Vector3.one * scale;

            float sway = Mathf.Sin(Time.time * swaySpeed) * swayAngle + Mathf.Sin(Time.time * swaySpeed * 2.3f) * swayAngle * 0.3f;
            float s = Mathf.Clamp01(swing);
            float outAngle = -(1f - swing) * 70f * side;            // 화면 밖에서는 밑동 쪽 바깥으로 누워 있음 (+z 회전 = 위가 왼쪽으로)
            float vx = baseX + (1f - s) * 0.25f * side;
            float vy = -0.1f - (1f - s) * 0.35f;                    // 들어오며 아래에서 솟아오름
            neck.localPosition = new Vector3((vx - 0.5f) * w, (vy - 0.5f) * h, dist);
            // 얼굴이 카메라를 보게 180° 돌리고, 화면 안에서 기울임 (음수 = 위가 오른쪽으로)
            neck.localRotation = Quaternion.Euler(0f, 0f, tilt + sway + outAngle) * Quaternion.Euler(0f, 180f, 0f);
        }

        // 밑동(baseX)에서 목이 플레이어 쪽(playerX)으로 기울어 플레이어 위를 지나가게 하는 각도
        private float DesiredTilt(float playerX, float baseXNow, Camera cam)
        {
            float aspect = cam.aspect;
            float lean = (playerX - baseXNow) * aspect / (neckLengthScreens * 0.55f);   // 목 중간쯤이 플레이어 위
            return -Mathf.Asin(Mathf.Clamp(lean, -0.6f, 0.6f)) * Mathf.Rad2Deg;
        }

        // 이 플레이어의 화면이 내 PC에 켜져 있을 때만 그 카메라 (온라인: 내 토끼가 그 플레이어일 때만)
        private Camera FindCameraFor(PlayerType type, out Transform player)
        {
            player = null;
            if (OnlineSession.IsOnline && OnlineSession.Instance.MyPlayer != type) return null;

            PlayerMovement p = GetPlayer(type);
            if (p == null) return null;
            player = p.transform;

            foreach (var follow in FindObjectsByType<Cameras.PlayerDualCamera>(FindObjectsSortMode.None))
            {
                if (follow.target == null || follow.target.GetComponentInParent<PlayerMovement>() != p) continue;
                Camera cam = follow.GetComponent<Camera>();
                if (cam != null && cam.isActiveAndEnabled) return cam;
            }
            return null;
        }

        private static float EaseIn(float k) => k * k;

        private static float EaseOutBack(float k)
        {
            const float c1 = 1.7f, c3 = c1 + 1f;
            k = Mathf.Clamp01(k) - 1f;
            return 1f + c3 * k * k * k + c1 * k * k;
        }
    }
}
