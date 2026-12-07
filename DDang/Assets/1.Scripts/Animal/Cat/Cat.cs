using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Animal
{
    // 고양이: 평소엔 앉아 쉬다가 가끔 어슬렁거림. 플레이어가 2칸 안으로 다가오면 "!" 하고 깜짝 놀라 펄쩍 뛰며
    //         다가온 사람의 "상대 색"으로 고양이 기준 3×3을 칠하고, 그 사람에게서 가장 멀어지는 쪽으로 도망감
    // 프리팹: 루트에 이 스크립트 + OnlineAnimal + NetworkObject, 모델은 첫 번째 자식. 콜라이더 불필요(거리 판정)
    // 온라인: 감지·칠하기·도망 경로는 방장이 정함. 상대 PC는 깜짝 신호로 "!"·점프·물감 연출만 (위치는 OnlineAnimal이 전달)
    public class Cat : AnimalBase
    {
        [Header("감지·칠하기")]
        [SerializeField, Min(1)] private int triggerCells = 2;      // 이 칸 수 안으로 들어오면 깜짝 (가로·세로·대각선 모두)
        [SerializeField, Min(0)] private int paintRadius = 1;       // 1 = 3×3
        [SerializeField] private float cooldown = 1.2f;             // 도망친 뒤 이 시간 동안은 다시 놀라지 않음

        [Header("도망")]
        [SerializeField, Min(1)] private int fleeCells = 5;         // 최대 이만큼 도망
        [SerializeField] private float fleeSpeed = 7f;              // 칸/초
        [SerializeField] private float fleeHop = 0.2f;              // 다다닥 뛸 때 통통 높이

        [Header("평소")]
        [SerializeField] private float walkSpeed = 2.2f;            // 걸어 다닐 때 칸/초
        [SerializeField] private Vector2 restTime = new Vector2(0.3f, 0.9f);   // 걷다가 잠깐 멈추는 시간
        [SerializeField, Range(0f, 1f)] private float walkChance = 1f;         // 멈춘 뒤 다시 걸을 확률
        [SerializeField] private Vector2Int walkSteps = new Vector2Int(3, 6);  // 한 번에 걷는 칸 수
        [SerializeField, Range(0f, 1f)] private float straightChance = 0.7f;   // 걷던 방향을 유지할 확률
        [SerializeField] private float walkHop = 0.1f;              // 걸을 때 통통 높이

        [Header("연출")]
        [SerializeField] private Material fxMaterial;               // 비우면 코드로 만듦
        [SerializeField] private float tileTop = 0.5f;
        [SerializeField] private float alertHeight = 1.45f;         // "!"가 뜨는 높이 (머리 위)
        [SerializeField, Min(0)] private int splashCount = 14;

        private const byte EventStartle = 1;

        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private Transform model;
        private Vector3 modelPos, modelScale;
        private Quaternion modelRot;
        private Transform fxRoot;
        private Material runtimeMaterial;
        private float baseY;
        private float nextTrigger;
        private bool posing;                                        // 놀람·도망 동작 중에는 숨쉬기 멈춤

        // ───────── 등장 ─────────

        protected override void OnSpawn()
        {
            Setup();
            baseY = transform.position.y;
            Vector2Int cell = Grid.IsWalkable(CurrentCell) ? CurrentCell : Grid.GetNearestFloor(CurrentCell);
            transform.SetPositionAndRotation(Grid.CellToWorld(cell, baseY), Quaternion.LookRotation(AnimalFx.DirectionToCamera()));
            nextTrigger = Time.time + 0.5f;
            StartCoroutine(HostLoop());
        }

        protected override void OnRemoteSpawn() => Setup();

        protected override void OnRemoteEvent(byte id, int a, int b)
        {
            if (id == EventStartle) StartCoroutine(StartleFx(Unpack(a), (PlayerType)b, null));
        }

        private void Setup()
        {
            model = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (model != null)
            {
                modelPos = model.localPosition;
                modelScale = model.localScale;
                modelRot = model.localRotation;
            }
            fxRoot = new GameObject("CatFx").transform;
            if (fxMaterial == null) fxMaterial = runtimeMaterial = AnimalFx.CreateTransparentMaterial();
        }

        protected override void OnDespawn()
        {
            if (fxRoot != null) Destroy(fxRoot.gameObject);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        // ───────── 방장: 쉬기·어슬렁·감지 ─────────

        private IEnumerator HostLoop()
        {
            while (IsActive)
            {
                // 쉬기 (매 프레임 감지)
                float rest = Random.Range(restTime.x, restTime.y);
                for (float t = 0f; t < rest; t += Time.deltaTime)
                {
                    if (TryFindIntruder(out PlayerMovement p)) { yield return StartleAndFlee(p); t = 0f; rest = Random.Range(restTime.x, restTime.y); }
                    yield return null;
                }

                // 몇 칸씩 통통 걸어 다님 (가던 방향을 주로 유지, 칸마다 감지)
                if (Random.value > walkChance) continue;
                int steps = Random.Range(walkSteps.x, walkSteps.y + 1);
                for (int i = 0; i < steps && IsActive; i++)
                {
                    if (TryFindIntruder(out PlayerMovement p)) { yield return StartleAndFlee(p); break; }
                    if (!TryPickStep(out Vector2Int next)) break;
                    yield return MoveTo(next, walkSpeed, walkHop);
                }
                if (Random.value < 0.4f) FaceCamera();              // 가끔 멈춰서 화면 쪽을 봄
            }
        }

        // 다음 걸음: 가던 방향이 열려 있으면 주로 직진, 아니면 뒤로 돌지 않는 쪽 중 랜덤 (막다른 길이면 되돌아감)
        private bool TryPickStep(out Vector2Int next)
        {
            Vector2Int cell = CurrentCell;
            Vector2Int forward = AnimalFx.SnapToCellDir(transform.forward);
            if (Random.value < straightChance && Grid.IsWalkable(cell + forward)) { next = cell + forward; return true; }

            var options = new List<Vector2Int>();
            foreach (Vector2Int d in Directions)
                if (d != -forward && Grid.IsWalkable(cell + d)) options.Add(cell + d);
            if (options.Count == 0 && Grid.IsWalkable(cell - forward)) options.Add(cell - forward);
            next = options.Count > 0 ? options[Random.Range(0, options.Count)] : cell;
            return options.Count > 0;
        }

        // 2칸 안(체비쇼프)에 들어온 가장 가까운 플레이어
        private bool TryFindIntruder(out PlayerMovement intruder)
        {
            intruder = null;
            if (Time.time < nextTrigger) return false;
            Vector2Int me = CurrentCell;
            int best = int.MaxValue;
            foreach (PlayerMovement p in Players)
            {
                if (p == null) continue;
                Vector2Int c = Grid.WorldToGridPosition(p.transform.position);
                int d = Mathf.Max(Mathf.Abs(c.x - me.x), Mathf.Abs(c.y - me.y));
                if (d <= triggerCells && d < best) { best = d; intruder = p; }
            }
            return intruder != null;
        }

        private IEnumerator StartleAndFlee(PlayerMovement intruder)
        {
            Vector2Int cell = CurrentCell;
            PlayerType color = Opponent(intruder.playerType);       // 다가온 사람의 상대 색
            transform.rotation = Quaternion.LookRotation(Flat(intruder.transform.position - transform.position));

            SendEvent(EventStartle, Pack(cell), (int)color);
            yield return StartleFx(cell, color, () => PaintArea(cell, paintRadius, color));

            List<Vector2Int> path = FindFleePath(cell, Grid.WorldToGridPosition(intruder.transform.position));
            foreach (Vector2Int next in path)
                yield return MoveTo(next, fleeSpeed, fleeHop);
            FaceCamera();
            nextTrigger = Time.time + cooldown;
        }

        // fleeCells 안에서 다가온 사람에게서 가장 먼 칸까지의 경로 (BFS, 상하좌우)
        private List<Vector2Int> FindFleePath(Vector2Int from, Vector2Int threat)
        {
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [from] = from };
            var depth = new Dictionary<Vector2Int, int> { [from] = 0 };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            Vector2Int best = from;
            float bestScore = float.MinValue;

            while (queue.Count > 0)
            {
                Vector2Int c = queue.Dequeue();
                if (depth[c] >= 2)
                {
                    float score = Vector2.Distance(c, threat) + Random.value * 0.3f;
                    if (score > bestScore) { bestScore = score; best = c; }
                }
                if (depth[c] >= fleeCells) continue;
                foreach (Vector2Int d in Directions)
                {
                    Vector2Int n = c + d;
                    if (cameFrom.ContainsKey(n) || !Grid.IsWalkable(n)) continue;
                    cameFrom[n] = c;
                    depth[n] = depth[c] + 1;
                    queue.Enqueue(n);
                }
            }

            var path = new List<Vector2Int>();
            for (Vector2Int c = best; c != from; c = cameFrom[c]) path.Add(c);
            path.Reverse();
            return path;
        }

        private IEnumerator MoveTo(Vector2Int cell, float speed, float hop)
        {
            posing = true;
            Vector3 start = transform.position;
            Vector3 end = Grid.CellToWorld(cell, baseY);
            transform.rotation = Quaternion.LookRotation(Flat(end - start));
            float duration = 1f / speed;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.position = Vector3.Lerp(start, end, k);
                SetPose(Mathf.Sin(k * Mathf.PI) * hop, 0f, -0.08f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            transform.position = end;
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // ───────── 연출 (방장·상대 공통) ─────────

        // "!" 뿅 + 털 곤두서며 펄쩍 → 가장 높을 때 3×3 칠하기(onPaint) + 그 색 물감 팡
        private IEnumerator StartleFx(Vector2Int cell, PlayerType color, System.Action onPaint)
        {
            posing = true;
            StartCoroutine(AlertMark());

            for (float t = 0f; t < 0.12f; t += Time.deltaTime)     // 움찔 웅크림
            {
                SetPose(0f, 0.2f * (t / 0.12f), 0f);
                yield return null;
            }
            const float jump = 0.35f;
            bool painted = false;
            for (float t = 0f; t < jump; t += Time.deltaTime)       // 펄쩍 (털 부풀어 커짐)
            {
                float k = t / jump;
                SetPose(Mathf.Sin(k * Mathf.PI) * 0.6f, -0.15f, 0f, 1f + 0.18f * Mathf.Sin(k * Mathf.PI));
                if (!painted && k >= 0.5f)
                {
                    painted = true;
                    onPaint?.Invoke();
                    PaintSplash(cell, TeamColor(color));
                }
                yield return null;
            }
            if (!painted) { onPaint?.Invoke(); PaintSplash(cell, TeamColor(color)); }
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // 머리 위 "!" (빨간 세로 막대 + 점), 튀어올랐다 사라짐
        private IEnumerator AlertMark()
        {
            Color red = new Color(1f, 0.25f, 0.25f, 1f);
            GameObject bar = AnimalFx.CreateCube("AlertBar", fxRoot, fxMaterial, red);
            GameObject dot = AnimalFx.CreateCube("AlertDot", fxRoot, fxMaterial, red);
            const float life = 0.7f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                float pop = k < 0.15f ? k / 0.15f * 1.3f : Mathf.Lerp(1.3f, 1f, (k - 0.15f) * 4f);
                Vector3 top = transform.position + Vector3.up * (alertHeight + 0.15f * Mathf.Min(1f, k * 5f));
                bar.transform.position = top + Vector3.up * 0.22f * pop;
                bar.transform.localScale = new Vector3(0.12f, 0.32f, 0.12f) * pop;
                dot.transform.position = top - Vector3.up * 0.04f * pop;
                dot.transform.localScale = Vector3.one * 0.12f * pop;
                yield return null;
            }
            Destroy(bar);
            Destroy(dot);
        }

        // 칠한 3×3 칸마다 그 색 판이 톡 솟았다 꺼지고 + 물감 방울이 사방으로
        private void PaintSplash(Vector2Int center, Color color)
        {
            for (int x = -paintRadius; x <= paintRadius; x++)
                for (int z = -paintRadius; z <= paintRadius; z++)
                {
                    Vector2Int c = center + new Vector2Int(x, z);
                    if (Grid.IsFloor(c)) StartCoroutine(TilePop(c, color, 0.04f * (Mathf.Abs(x) + Mathf.Abs(z))));
                }
            Vector3 at = Grid.CellToWorld(center, tileTop + 0.2f);
            for (int i = 0; i < splashCount; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.8f, 1.6f), Mathf.Sin(angle));
                StartCoroutine(Particle(at, dir * Random.Range(2f, 3.5f), color, Random.Range(0.1f, 0.18f), 0.6f, 10f));
            }
        }

        private IEnumerator TilePop(Vector2Int cell, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            GameObject tile = AnimalFx.CreateCube("PaintPop", fxRoot, fxMaterial, color);
            Renderer rend = tile.GetComponent<Renderer>();
            Vector3 basePos = Grid.CellToWorld(cell, tileTop + 0.03f);
            const float life = 0.35f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                float s = Mathf.Lerp(0.5f, 1.05f, Mathf.Sin(Mathf.Min(1f, k * 1.6f) * Mathf.PI * 0.5f));
                tile.transform.localScale = new Vector3(s, 0.06f, s);
                tile.transform.position = basePos + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f);
                AnimalFx.Tint(rend, fxMaterial, new Color(color.r, color.g, color.b, 0.85f * (1f - k * k)));
                yield return null;
            }
            Destroy(tile);
        }

        private IEnumerator Particle(Vector3 from, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            GameObject p = AnimalFx.CreateCube("Particle", fxRoot, fxMaterial, color);
            Vector3 pos = from;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                velocity += Vector3.down * gravity * Time.deltaTime;
                pos += velocity * Time.deltaTime;
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * size * (1f - t / life);
                yield return null;
            }
            Destroy(p);
        }

        private Color TeamColor(PlayerType type)
        {
            Material m = type == PlayerType.Player1 ? Grid.p1Mat : type == PlayerType.Player2 ? Grid.p2Mat : null;
            if (m == null) return Color.white;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            c.a = 1f;
            return c;
        }

        // ───────── 모델 ─────────

        // 평소: 숨쉬기 + 살짝 갸웃
        private void LateUpdate()
        {
            if (!IsActive || posing || model == null) return;
            float t = Time.time;
            float breathe = Mathf.Sin(t * 2.4f) * 0.03f;
            model.localPosition = modelPos;
            model.localRotation = modelRot * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 4f);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + breathe, 1f - breathe, 1f + breathe));
        }

        // height: 띄울 높이, squash: 양수면 납작 / 음수면 길쭉, lean: 앞으로 숙이기, puff: 전체 크기 배율
        private void SetPose(float height, float squash, float lean, float puff = 1f)
        {
            if (model == null) return;
            model.localPosition = modelPos + Vector3.up * height;
            model.localRotation = modelRot * Quaternion.Euler(lean * 100f, 0f, 0f);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + squash, 1f - squash, 1f + squash)) * puff;
        }

        private void FaceCamera() => transform.rotation = Quaternion.LookRotation(AnimalFx.DirectionToCamera());

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }

        private static int Pack(Vector2Int c) => (c.x & 0xFF) | ((c.y & 0xFF) << 8);
        private static Vector2Int Unpack(int v) => new Vector2Int(v & 0xFF, (v >> 8) & 0xFF);
    }
}
