using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Animal
{
    // 코끼리: 2×2 칸을 차지하고 맵을 쿵쿵 자유롭게 돌아다니며(2~6칸씩 걷고 방향을 바꿈) 밟은 칸을 흰색(주인 없음)으로 되돌림.
    //         장애물·맵 끝 앞에서 멈추고 "뿌우~" 한 뒤 다른 방향으로. 최근 지나간 자리는 피해서 왔다 갔다 하지 않음.
    //         플레이어가 부딪히면 코끼리 반대쪽(앞에 있으면 진행 방향)으로 2칸 밀어냄 (장애물 앞에서 멈춤)
    // 프리팹: 루트에 이 스크립트 + OnlineAnimal + NetworkObject, 모델은 첫 번째 자식. 콜라이더 불필요(거리 판정)
    // 온라인: 이동·칠하기·밀기는 방장. 상대 PC는 "뿌우" 신호로 자세만 재생. 걸음 흔들림·먼지·흰 칸 반짝임은
    //         각 PC가 위치 변화를 보고 알아서 그림 (위치·방향은 OnlineAnimal이 전달)
    public class Elephant : AnimalBase
    {
        [Header("이동")]
        [SerializeField] private float walkSpeed = 2.5f;            // 칸/초 (플레이어 5)
        [SerializeField] private Vector2Int segmentCells = new Vector2Int(2, 6);   // 한 번에 곧게 걷는 칸 수 (그다음 방향을 바꿈)
        [SerializeField, Range(0f, 1f)] private float straightChance = 0.25f;  // 다음에도 같은 방향으로 갈 확률
        [SerializeField, Range(0f, 1f)] private float trumpetChance = 0.3f;    // 평범하게 방향 틀 때 "뿌우~" 할 확률 (벽에 막히면 항상)
        [SerializeField, Min(1)] private int memoryCells = 24;      // 최근에 지나간 자리는 피함 (왔다 갔다 방지)
        [SerializeField] private float turnTime = 0.3f;             // 방향 트는 시간
        [SerializeField] private Vector2 pauseTime = new Vector2(0.1f, 0.5f);  // 방향 바꾸기 전 잠깐 멈춤

        [Header("밀기")]
        [SerializeField, Min(1)] private int pushCells = 2;
        [SerializeField] private float hitReach = 0.35f;            // 2×2 몸 가장자리에서 이만큼 안이면 부딪힘
        [SerializeField] private float pushCooldown = 0.5f;         // 같은 사람을 다시 밀기까지

        [Header("연출")]
        [SerializeField] private Material fxMaterial;               // 비우면 코드로 만듦
        [SerializeField] private Color dustColor = new Color(0.86f, 0.80f, 0.70f, 0.9f);
        [SerializeField] private Color flashColor = new Color(1f, 1f, 1f, 0.9f);
        [SerializeField] private float tileTop = 0.5f;
        [SerializeField] private float trumpetTime = 0.9f;          // "뿌우~" 자세 시간 (출발 예고)
        [SerializeField] private float exitTime = 0.6f;             // 퇴장 연출 (지속 시간 끝나기 직전)

        private const byte EventTrumpet = 1;

        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        private Transform model;
        private Vector3 modelPos, modelScale;
        private Quaternion modelRot;
        private Transform fxRoot;
        private Material runtimeMaterial;
        private float baseY, spawnTime;
        private bool posing, leaving;
        private Vector2Int moveDir;                                 // 걷는 중인 방향 (멈춰 있으면 zero)
        private readonly Dictionary<PlayerMovement, float> nextPush = new();
        private readonly Queue<Vector2Int> recent = new();          // 최근에 지나간 자리

        // 모든 PC에서 위치 변화를 보고 그리는 걸음 연출용
        private Vector3 lastPos;
        private float walkPhase, walkBlend;
        private Vector2Int lastAnchor;

        // ───────── 등장 ─────────

        protected override void OnSpawn()
        {
            baseY = transform.position.y;
            Vector2Int anchor = PickStart();
            Vector3 pos = AnchorToWorld(anchor);
            TeleportTo(pos);
            transform.rotation = Quaternion.LookRotation(AnimalFx.DirectionToCamera());
            Setup();
            PushPlayersOut();
            StartCoroutine(HostLoop());
        }

        protected override void OnRemoteSpawn()
        {
            baseY = transform.position.y;
            Setup();
        }

        protected override void OnRemoteEvent(byte id, int a, int b)
        {
            if (id == EventTrumpet) StartCoroutine(TrumpetPose());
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
            fxRoot = new GameObject("ElephantFx").transform;
            if (fxMaterial == null) fxMaterial = runtimeMaterial = AnimalFx.CreateTransparentMaterial();
            spawnTime = Time.time;
            lastPos = transform.position;
            lastAnchor = AnchorOf(transform.position);
            StartCoroutine(LandRoutine());
        }

        protected override void OnDespawn()
        {
            if (fxRoot != null) Destroy(fxRoot.gameObject);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        // ───────── 2×2 칸 계산 ─────────
        // anchor = 차지한 4칸 중 왼쪽 아래(x, z가 작은) 칸. 몸 가운데 = 네 칸이 만나는 꼭짓점

        private Vector3 AnchorToWorld(Vector2Int anchor) =>
            Grid.CellToWorld(anchor, baseY) + new Vector3(0.5f, 0f, 0.5f);

        private Vector2Int AnchorOf(Vector3 world) =>
            Grid.WorldToGridPosition(world - new Vector3(0.5f, 0f, 0.5f));

        private static IEnumerable<Vector2Int> Footprint(Vector2Int anchor)
        {
            yield return anchor;
            yield return anchor + Vector2Int.right;
            yield return anchor + Vector2Int.up;
            yield return anchor + Vector2Int.one;
        }

        private bool FootprintFree(Vector2Int anchor)
        {
            foreach (Vector2Int c in Footprint(anchor))
                if (!Grid.IsWalkable(c)) return false;
            return true;
        }

        // 이 방향으로 막히기 전까지 몇 칸 갈 수 있는지
        private int RunLength(Vector2Int anchor, Vector2Int dir)
        {
            int n = 0;
            while (n < 64 && FootprintFree(anchor + dir * (n + 1))) n++;
            return n;
        }

        // 그 길에 칠해진 칸이 몇 개인지 (흰색으로 되돌릴 게 많은 쪽을 좋아함)
        private int PaintedAlong(Vector2Int anchor, Vector2Int dir, int run)
        {
            int count = 0;
            for (int i = 1; i <= run; i++)
                foreach (Vector2Int c in Footprint(anchor + dir * i))
                {
                    PlacedObj block = Grid.GetBlock(c);
                    if (block != null && block.owner != PlayerType.None) count++;
                }
            return count;
        }

        // 처음 설 자리: 2×2가 다 바닥이고, 한 방향으로 길게 달릴 수 있는 곳 (소환 위치 근처 우선)
        // 처음 설 자리: 맵 한가운데 (2×2가 다 바닥인 자리 중 가운데에서 가장 가까운 곳. 장애물이 있으면 그 옆)
        private Vector2Int PickStart()
        {
            Vector2 center = new Vector2(Grid.gridSizeX * 0.5f, Grid.gridSizeZ * 0.5f);   // 맵 가운데 꼭짓점
            Vector2Int best = new Vector2Int(Grid.gridSizeX / 2 - 1, Grid.gridSizeZ / 2 - 1);
            float bestDist = float.MaxValue;
            foreach (Vector2Int c in Grid.FloorCells)
            {
                if (!FootprintFree(c)) continue;
                float dist = Vector2.Distance(new Vector2(c.x + 1, c.y + 1), center);    // 2×2의 가운데 꼭짓점
                if (dist < bestDist - 0.001f) { bestDist = dist; best = c; }
            }
            return best;
        }

        // 자유롭게 돌아다니기: 갈 수 있는 방향 중 랜덤. 최근에 지나간 자리·왔던 길은 피하고, 칠해진 칸이 있는 쪽을 조금 더 좋아함
        private Vector2Int ChooseDirection(Vector2Int anchor, Vector2Int previous, out int steps)
        {
            Vector2Int best = Vector2Int.zero;
            float bestScore = float.MinValue;
            steps = 0;
            int want = Random.Range(segmentCells.x, segmentCells.y + 1);
            bool keepStraight = previous != Vector2Int.zero && Random.value < straightChance;
            foreach (Vector2Int d in Directions)
            {
                int run = RunLength(anchor, d);
                if (run == 0) continue;
                int len = Mathf.Min(run, Mathf.Max(1, want));
                int seen = 0;
                for (int i = 1; i <= len; i++) if (recent.Contains(anchor + d * i)) seen++;

                float score = Random.value * 6f + len * 0.6f + PaintedAlong(anchor, d, len) * 0.15f - seen * 1.5f;
                if (d == previous) score += keepStraight ? 4f : -2f;           // 보통은 방향을 바꿈
                else if (d == -previous) score -= 8f;                          // 되돌아가기는 막다른 길일 때만
                else score += 1.5f;                                            // 옆으로 꺾기
                if (score > bestScore) { bestScore = score; best = d; steps = len; }
            }
            return best;
        }

        private void Remember(Vector2Int anchor)
        {
            recent.Enqueue(anchor);
            while (recent.Count > memoryCells) recent.Dequeue();
        }

        // ───────── 방장: 쿵쿵 가로지르기 ─────────

        private IEnumerator HostLoop()
        {
            yield return new WaitForSeconds(0.6f);                  // 착지 연출
            Vector2Int previous = Vector2Int.zero;
            bool blocked = true;                                    // 처음 출발도 뿌우~
            while (IsActive && !leaving)
            {
                Vector2Int anchor = AnchorOf(transform.position);
                Remember(anchor);
                Vector2Int dir = ChooseDirection(anchor, previous, out int steps);
                if (dir == Vector2Int.zero) { yield return new WaitForSeconds(0.5f); continue; }   // 사방이 막힘 (뱀 벽 등)

                if (dir != previous) yield return TurnTo(AnimalFx.ToWorldDir(dir));
                if (blocked || (dir != previous && Random.value < trumpetChance))
                {
                    SendEvent(EventTrumpet);
                    yield return TrumpetPose();                     // 뿌우~
                }

                moveDir = dir;
                for (int i = 0; i < steps && IsActive && !leaving; i++)
                {
                    Vector2Int next = anchor + dir;
                    if (!FootprintFree(next)) break;                // 가는 중에 길이 막힘 (뱀 벽 등)
                    Vector3 from = AnchorToWorld(anchor), to = AnchorToWorld(next);
                    float stepTime = 1f / Mathf.Max(0.1f, walkSpeed);
                    for (float t = 0f; t < stepTime; t += Time.deltaTime)
                    {
                        transform.position = Vector3.Lerp(from, to, t / stepTime);
                        yield return null;
                    }
                    transform.position = to;
                    anchor = next;
                    Remember(anchor);
                    foreach (Vector2Int c in Footprint(anchor)) PaintCell(c, PlayerType.None);   // 밟은 칸 흰색으로
                }
                blocked = !FootprintFree(anchor + dir);             // 벽·맵 끝에 닿았으면 다음 출발 때 뿌우~
                previous = dir;
                moveDir = Vector2Int.zero;
                yield return new WaitForSeconds(Random.Range(pauseTime.x, pauseTime.y));
            }
        }

        private IEnumerator TurnTo(Vector3 forward)
        {
            Quaternion from = transform.rotation, to = Quaternion.LookRotation(forward);
            for (float t = 0f; t < turnTime; t += Time.deltaTime)
            {
                transform.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / turnTime));
                yield return null;
            }
            transform.rotation = to;
        }

        // 방장: 부딪힌 플레이어 밀기
        private void Update()
        {
            if (!IsActive || !IsHost || leaving || Time.time - spawnTime < 0.4f) return;   // 내려앉는 중엔 PushPlayersOut이 처리
            Vector3 center = transform.position;
            float reach = 1f + hitReach;                             // 몸 반쪽 폭 1칸 + 여유
            foreach (PlayerMovement p in Players)
            {
                if (p == null || p.state == PlayerState.Stunned) continue;
                Vector3 rel = p.transform.position - center;
                if (Mathf.Abs(rel.x) > reach || Mathf.Abs(rel.z) > reach) continue;
                if (nextPush.TryGetValue(p, out float until) && Time.time < until) continue;
                nextPush[p] = Time.time + pushCooldown;
                PushPlayer(p, AnimalFx.ToWorldDir(PushDirection(p, rel)), pushCells, 0.25f);
            }
        }

        // 앞에서 부딪히면 진행 방향으로, 옆·뒤면 코끼리 반대쪽으로. 그쪽이 바로 막혀 있으면 옆으로 비켜 밀기
        private Vector2Int PushDirection(PlayerMovement p, Vector3 rel)
        {
            Vector2Int dir;
            Vector3 fwd = AnimalFx.ToWorldDir(moveDir);
            if (moveDir != Vector2Int.zero && Vector3.Dot(rel, fwd) > 0.4f) dir = moveDir;
            else
            {
                Vector3 away = rel;
                if (moveDir != Vector2Int.zero) away -= fwd * Vector3.Dot(rel, fwd);   // 옆에서 부딪히면 옆으로
                if (away.sqrMagnitude < 0.01f) away = rel.sqrMagnitude > 0.01f ? rel : Vector3.right;
                dir = AnimalFx.SnapToCellDir(away);
            }

            Vector2Int cell = Grid.WorldToGridPosition(p.transform.position);
            if (Grid.GetPushDestination(cell, dir, pushCells) != cell) return dir;
            Vector2Int side = new Vector2Int(-dir.y, dir.x);
            if (Vector3.Dot(rel, AnimalFx.ToWorldDir(side)) < 0f) side = -side;      // 몸에서 먼 옆쪽 먼저
            if (Grid.GetPushDestination(cell, side, pushCells) != cell) return side;
            if (Grid.GetPushDestination(cell, -side, pushCells) != cell) return -side;
            return dir;
        }

        // 내려앉을 때 그 자리에 있던 플레이어는 밖으로
        private void PushPlayersOut()
        {
            foreach (PlayerMovement p in Players)
            {
                if (p == null) continue;
                Vector3 rel = p.transform.position - transform.position;
                if (Mathf.Abs(rel.x) > 1.2f || Mathf.Abs(rel.z) > 1.2f) continue;
                nextPush[p] = Time.time + pushCooldown;
                PushPlayer(p, AnimalFx.ToWorldDir(PushDirection(p, rel)), pushCells, 0.25f);
            }
        }

        // ───────── 연출 (방장·상대 공통) ─────────

        // 위에서 쿵! 내려앉기 + 먼지
        private IEnumerator LandRoutine()
        {
            posing = true;
            const float drop = 0.35f;
            for (float t = 0f; t < drop; t += Time.deltaTime)
            {
                float k = t / drop;
                SetPose(Mathf.Lerp(3f, 0f, k * k), -0.1f * k, 0f);
                yield return null;
            }
            DustRing(transform.position, 18, 1.4f);
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                SetPose(0f, 0.22f * Mathf.Sin(t / 0.25f * Mathf.PI), 0f);
                yield return null;
            }
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // 앞발 들고 코를 치켜들며 뿌우~ → 쿵 내려찍기
        private IEnumerator TrumpetPose()
        {
            posing = true;
            float rise = trumpetTime * 0.55f, hold = trumpetTime * 0.2f, slam = trumpetTime * 0.25f;
            for (float t = 0f; t < rise; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / rise);
                SetPose(0.15f * k, -0.06f * k, -18f * k);            // 뒤로 젖히며 앞발 들기
                yield return null;
            }
            for (float t = 0f; t < hold; t += Time.deltaTime)
            {
                SetPose(0.15f, -0.06f, -18f + Mathf.Sin(t * 60f) * 1.5f);
                yield return null;
            }
            for (float t = 0f; t < slam; t += Time.deltaTime)
            {
                float k = t / slam;
                SetPose(0.15f * (1f - k * k), -0.06f * (1f - k), -18f * (1f - k * k));
                yield return null;
            }
            DustRing(transform.position + transform.forward * 0.8f, 12, 1.1f);
            for (float t = 0f; t < 0.15f; t += Time.deltaTime)
            {
                SetPose(0f, 0.15f * Mathf.Sin(t / 0.15f * Mathf.PI), 0f);
                yield return null;
            }
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // 퇴장: 살짝 뛰었다가 먼지 구름 속으로 펑
        private IEnumerator ExitRoutine()
        {
            posing = true;
            for (float t = 0f; t < exitTime; t += Time.deltaTime)
            {
                float k = t / exitTime;
                if (model != null)
                {
                    model.localPosition = modelPos + Vector3.up * (0.6f * Mathf.Sin(k * Mathf.PI));
                    model.localScale = modelScale * Mathf.Lerp(1f, 0.05f, k * k);
                }
                yield return null;
            }
            DustRing(transform.position + Vector3.up * 0.5f, 20, 1.3f);
            if (model != null) model.gameObject.SetActive(false);
            Finish();                                                   // 위 StopAllCoroutines가 수명 타이머도 멈췄으므로 직접 퇴장 (상대 PC에선 무시됨)
        }

        // 쿵쿵 걸음: 위치 변화로 걷는지 판단 (방장·상대 모두 같은 그림)
        private void LateUpdate()
        {
            if (!IsActive || model == null) return;

            if (!leaving && Data != null && Time.time - spawnTime > Data.duration - exitTime)
            {
                leaving = true;
                StopAllCoroutines();
                moveDir = Vector2Int.zero;
                StartCoroutine(ExitRoutine());
                return;
            }

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            lastPos = transform.position;
            float speed = delta.magnitude / dt;
            walkBlend = Mathf.MoveTowards(walkBlend, speed > 0.5f ? 1f : 0f, dt * 5f);
            walkPhase += dt * Mathf.Min(speed, 6f) * Mathf.PI;      // 한 칸에 한 걸음

            Vector2Int anchor = AnchorOf(transform.position);
            if (anchor != lastAnchor)                                // 새 칸에 발 디딤: 먼지 + 칸 반짝
            {
                Vector2Int step = anchor - lastAnchor;
                lastAnchor = anchor;
                OnStep(anchor, step);
            }

            if (posing) return;
            float t = Time.time;
            float breathe = Mathf.Sin(t * 1.8f) * 0.025f * (1f - walkBlend);
            float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.12f * walkBlend;
            float sway = Mathf.Sin(walkPhase) * 6f * walkBlend;
            model.localPosition = modelPos + Vector3.up * bob;
            model.localRotation = modelRot * Quaternion.Euler(0f, Mathf.Sin(t * 1.2f) * 3f * (1f - walkBlend), sway);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + breathe, 1f - breathe, 1f + breathe));
        }

        private void OnStep(Vector2Int anchor, Vector2Int step)
        {
            Vector3 fwd = AnimalFx.ToWorldDir(new Vector2Int(Mathf.Clamp(step.x, -1, 1), Mathf.Clamp(step.y, -1, 1)));
            Vector3 front = transform.position + fwd * 0.9f;
            Dust(front + transform.right * 0.5f, 3);
            Dust(front - transform.right * 0.5f, 3);
            foreach (Vector2Int c in Footprint(anchor))
                if (Grid.IsFloor(c)) StartCoroutine(FlashCell(c));
        }

        // 하얗게 되돌아간 칸 위로 흰 판이 톡 떴다 사라짐
        private IEnumerator FlashCell(Vector2Int cell)
        {
            GameObject plate = AnimalFx.CreateCube("Flash", fxRoot, fxMaterial, flashColor);
            Renderer rend = plate.GetComponent<Renderer>();
            Vector3 pos = Grid.CellToWorld(cell, tileTop + 0.02f);
            const float life = 0.4f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                plate.transform.position = pos + Vector3.up * (0.08f * Mathf.Sin(k * Mathf.PI));
                plate.transform.localScale = new Vector3(0.95f, 0.04f, 0.95f);
                AnimalFx.Tint(rend, fxMaterial, new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * (1f - k)));
                yield return null;
            }
            Destroy(plate);
        }

        private void Dust(Vector3 at, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 vel = new Vector3(Random.Range(-1f, 1f), Random.Range(0.8f, 1.6f), Random.Range(-1f, 1f));
                StartCoroutine(Particle(at + Vector3.up * 0.05f, vel, dustColor, Random.Range(0.12f, 0.22f), 0.45f, 3f));
            }
        }

        private void DustRing(Vector3 at, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(angle) * 2.5f, Random.Range(0.6f, 1.2f), Mathf.Sin(angle) * 2.5f) * power;
                StartCoroutine(Particle(at + Vector3.up * 0.1f, vel, dustColor, Random.Range(0.18f, 0.3f), 0.6f, 4f));
            }
        }

        private IEnumerator Particle(Vector3 from, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            GameObject p = AnimalFx.CreateCube("Dust", fxRoot, fxMaterial, color);
            Vector3 pos = from;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                velocity += Vector3.down * gravity * Time.deltaTime;
                velocity *= 1f - 1.5f * Time.deltaTime;
                pos += velocity * Time.deltaTime;
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * size * (1f - t / life);
                yield return null;
            }
            Destroy(p);
        }

        // height: 띄울 높이, squash: 양수면 납작 / 음수면 길쭉, pitch: 음수면 뒤로 젖힘(앞발 듦)
        private void SetPose(float height, float squash, float pitch)
        {
            if (model == null) return;
            model.localPosition = modelPos + Vector3.up * height;
            model.localRotation = modelRot * Quaternion.Euler(pitch, 0f, 0f);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
        }
    }
}
