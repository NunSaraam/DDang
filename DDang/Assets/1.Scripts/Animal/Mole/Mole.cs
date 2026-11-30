using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Animal
{
    // 두더지: 구멍에서 상반신만 내밀고 두리번거림. 맞으면 쏙 숨었다가, 랜덤 위치에 흙더미가 먼저 부풀고(예고)
    //         그 자리에서 뿅 튀어나오며 나온 칸 중심 3×3을 때린 사람 색으로 칠함. 숨어 있는 동안은 맞지 않음
    // 프리팹: 루트에 이 스크립트 + 트리거 콜라이더(Animal 레이어) + OnlineAnimal + NetworkObject, 모델은 첫 번째 자식
    // 온라인: 나올 칸·칠하기는 방장이 정함. 상대 PC는 숨기·흙더미·튀어나오기 신호로 연출만 재생 (위치는 순간이동으로 전달)
    public class Mole : AnimalBase
    {
        [Header("숨었다 나오기")]
        [SerializeField] private float hideTime = 0.25f;            // 쏙 들어가는 시간
        [SerializeField] private float undergroundTime = 0.4f;      // 들어간 뒤 흙더미가 생기기까지
        [SerializeField] private float moundWarnTime = 0.7f;        // 흙더미가 부푸는 시간 (나올 곳 예고)
        [SerializeField] private float popTime = 0.25f;             // 튀어나오는 시간
        [SerializeField, Min(1)] private int minDistance = 3;       // 지금 자리에서 이 칸 수 이상 떨어진 곳에 나옴
        [SerializeField, Min(0)] private int paintRadius = 1;       // 1 = 3×3
        [SerializeField] private float sinkDepth = 2.2f;            // 숨을 때 모델을 내리는 깊이 (모델 높이 약 1.9보다 깊게)

        [Header("타격 연출")]
        [SerializeField] private float hitFlashTime = 0.1f;         // 맞는 순간 하얗게 번쩍
        [SerializeField, Range(0f, 0.7f)] private float hitSquash = 0.45f;   // 뿅망치 맞은 듯 납작해지는 정도
        [SerializeField] private float dizzyTime = 0.35f;           // 납작 → 튕겨 오른 뒤 어질어질 (별이 머리 위를 돔)
        [SerializeField] private float headHeight = 1.3f;           // 별이 터지는 높이 (머리 쯤)
        [SerializeField] private Color starColor = new Color(1f, 0.88f, 0.2f, 1f);
        [SerializeField, Min(0)] private int starCount = 8;
        [SerializeField, Min(0)] private int splashCount = 14;      // 튀어나올 때 때린 사람 색 물방울 수

        [Header("평소")]
        [SerializeField] private float lookAngle = 35f;             // 두리번 각도
        [SerializeField] private float lookInterval = 0.9f;
        [SerializeField, Range(0f, 1f)] private float sniffChance = 0.35f;   // 두리번 대신 코 킁킁

        [Header("흙 연출")]
        [SerializeField] private Material fxMaterial;               // 비우면 코드로 만듦
        [SerializeField] private Color dirtColor = new Color(0.45f, 0.30f, 0.18f, 1f);
        [SerializeField] private Color holeColor = new Color(0.16f, 0.10f, 0.07f, 1f);
        [SerializeField] private float tileTop = 0.5f;              // 바닥 블럭 윗면 높이
        [SerializeField, Min(0)] private int dirtCount = 8;

        private const byte EventHide = 1, EventMound = 2, EventPop = 3;

        private Transform model;
        private Vector3 modelPos, modelScale;
        private Quaternion modelRot;
        private Collider hitBox;
        private Transform fxRoot;
        private Material runtimeMaterial;
        private bool busy;                                          // 숨기·나오기 중 (맞지 않고 두리번도 멈춤)
        private bool hidden;                                        // 땅속에 있음

        // ───────── 등장 ─────────

        protected override void OnSpawn()
        {
            Setup();
            Vector2Int cell = Grid.IsWalkable(CurrentCell) ? CurrentCell : Grid.GetNearestFloor(CurrentCell);
            transform.SetPositionAndRotation(Grid.CellToWorld(cell, transform.position.y),
                Quaternion.LookRotation(AnimalFx.DirectionToCamera()));
            StartCoroutine(Intro());
            StartCoroutine(HideBeforeEnd());
        }

        // 온라인 상대 PC: 모델·연출 준비 + 첫 등장 연출 (위치·방향은 방장이 정해서 OnlineAnimal이 전달)
        protected override void OnRemoteSpawn()
        {
            Setup();
            StartCoroutine(Intro());
        }

        protected override void OnRemoteEvent(byte id, int a, int b)
        {
            switch (id)
            {
                case EventHide: busy = true; StartCoroutine(HideModel(Unpack(a), b == 1)); break;   // b = 맞아서 숨는지
                case EventMound: StartCoroutine(MoundFx(new Vector2Int(a, b))); break;
                case EventPop: StartCoroutine(PopModel(Unpack(a), () => busy = false, (PlayerType)b)); break;   // b = 칠한 색
            }
        }

        // 신호 값 하나에 칸 x, z를 함께 담음
        private static int Pack(Vector2Int c) => (c.x & 0xFF) | ((c.y & 0xFF) << 8);
        private static Vector2Int Unpack(int v) => new Vector2Int(v & 0xFF, (v >> 8) & 0xFF);

        private void Setup()
        {
            model = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (model != null)
            {
                modelPos = model.localPosition;
                modelScale = model.localScale;
                modelRot = model.localRotation;
            }
            hitBox = GetComponent<Collider>();
            if (hitBox == null)
                Debug.LogWarning("Mole: 콜라이더가 없어서 맞지 않습니다. 루트에 Box Collider(Is Trigger)를 붙이고 레이어를 Animal로.", this);

            fxRoot = new GameObject("MoleFx").transform;
            if (fxMaterial == null) fxMaterial = runtimeMaterial = AnimalFx.CreateTransparentMaterial();
        }

        protected override void OnDespawn()
        {
            if (fxRoot != null) Destroy(fxRoot.gameObject);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        // 땅속에서 시작해 흙더미 → 뿅 (칠하지 않음)
        private IEnumerator Intro()
        {
            busy = true;
            SetHidden(true);
            SetPose(-sinkDepth, 0f, 0f);
            ShowModel(false);
            yield return MoundFx(CurrentCell);
            yield return PopModel(CurrentCell, null, PlayerType.None);
            busy = false;
            StartCoroutine(IdleRoutine());
        }

        // 지속 시간이 끝나기 직전에 쏙 들어감 (방장이 정하고 상대 PC에도 신호)
        private IEnumerator HideBeforeEnd()
        {
            float wait = Data.duration - hideTime - 0.1f;
            if (wait > 0f) yield return new WaitForSeconds(wait);
            while (busy) yield return null;                         // 숨었다 나오는 중이면 끝날 때까지
            busy = true;
            SendEvent(EventHide, Pack(CurrentCell), 0);
            yield return HideModel(CurrentCell, false);
        }

        // ───────── 맞았을 때 (방장) ─────────

        protected override void OnHit(PlayerMovement attacker)
        {
            if (busy || hidden || attacker == null) return;
            StartCoroutine(HitRoutine(attacker.playerType));
        }

        private IEnumerator HitRoutine(PlayerType color)
        {
            busy = true;
            Vector2Int from = CurrentCell;

            SendEvent(EventHide, Pack(from), 1);
            yield return HideModel(from, true);
            yield return new WaitForSeconds(undergroundTime);

            Vector2Int to = PickCell(from);
            TeleportTo(Grid.CellToWorld(to, transform.position.y));   // 숨어 있을 때 미리 이동 (온라인: 위치가 튀어나오기 신호보다 먼저 도착)
            transform.rotation = Quaternion.LookRotation(AnimalFx.DirectionToCamera());
            SendEvent(EventMound, to.x, to.y);
            yield return MoundFx(to);

            SendEvent(EventPop, Pack(to), (int)color);
            yield return PopModel(to, () => PaintArea(to, paintRadius, color), color);   // 튀어나오는 순간 3×3 칠하기

            busy = false;
        }

        // 지금 자리에서 minDistance 이상 떨어진, 플레이어가 없는 걸을 수 있는 칸 중 랜덤
        private Vector2Int PickCell(Vector2Int from)
        {
            var occupied = new HashSet<Vector2Int>();
            foreach (PlayerMovement p in Players)
                if (p != null) occupied.Add(Grid.WorldToGridPosition(p.transform.position));

            var far = new List<Vector2Int>();
            var any = new List<Vector2Int>();
            foreach (Vector2Int c in Grid.FloorCells)
            {
                if (c == from || !Grid.IsWalkable(c) || occupied.Contains(c)) continue;
                any.Add(c);
                if (Mathf.Max(Mathf.Abs(c.x - from.x), Mathf.Abs(c.y - from.y)) >= minDistance) far.Add(c);
            }
            List<Vector2Int> pool = far.Count > 0 ? far : any;
            return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : from;
        }

        // ───────── 연출 (방장·상대 공통) ─────────

        // (맞았으면) 번쩍 + 별 팡 + 납작 → 튕겨 오르며 어질어질 → 깜짝 놀라 쏙 들어감 + 흙 튐 + 남은 구멍
        private IEnumerator HideModel(Vector2Int cell, bool hit)
        {
            SetHidden(true);
            if (hit)
            {
                StartCoroutine(Flash());
                StarBurst(transform.position + Vector3.up * headHeight);

                const float squashTime = 0.07f;                     // 뿅망치에 납작
                for (float t = 0f; t < squashTime; t += Time.deltaTime)
                {
                    SetPose(0f, 0f, hitSquash * (t / squashTime));
                    yield return null;
                }
                StartCoroutine(DizzyStars(transform.position + Vector3.up * (headHeight + 0.35f), dizzyTime + hideTime));
                for (float t = 0f; t < dizzyTime; t += Time.deltaTime)   // 튕겨 오른 뒤 좌우로 어질어질
                {
                    float k = t / dizzyTime;
                    float spring = hitSquash * Mathf.Cos(k * Mathf.PI * 3f) * (1f - k);
                    SetPose(0f, Mathf.Sin(k * Mathf.PI * 4f) * 20f * (1f - k), spring);
                    yield return null;
                }
            }

            SpawnDirt(cell);
            StartCoroutine(HoleRoutine(cell, 1.2f));

            const float jolt = 0.08f;
            for (float t = 0f; t < jolt; t += Time.deltaTime)
            {
                SetPose(0.25f * (t / jolt), 0f, -0.15f);            // 깜짝! 위로 늘어남
                yield return null;
            }
            for (float t = 0f; t < hideTime; t += Time.deltaTime)
            {
                float k = t / hideTime;
                SetPose(Mathf.Lerp(0.25f, -sinkDepth, k * k), 0f, 0f);
                yield return null;
            }
            SetPose(-sinkDepth, 0f, 0f);
            ShowModel(false);                                       // 땅속에서는 아예 안 보이게 (맵 가장자리에서 비치지 않게)
        }

        // 나올 칸에 흙더미가 점점 부풀며 부르르 (예고)
        private IEnumerator MoundFx(Vector2Int cell)
        {
            GameObject mound = AnimalFx.CreateCube("Mound", fxRoot, fxMaterial, dirtColor);
            Vector3 basePos = Grid.CellToWorld(cell, tileTop);
            for (float t = 0f; t < moundWarnTime; t += Time.deltaTime)
            {
                float k = t / moundWarnTime;
                float h = Mathf.Lerp(0.05f, 0.35f, k);
                mound.transform.localScale = new Vector3(Mathf.Lerp(0.4f, 0.9f, k), h, Mathf.Lerp(0.4f, 0.9f, k));
                mound.transform.position = basePos + Vector3.up * (h * 0.5f) +
                    new Vector3(Random.Range(-0.03f, 0.03f), 0f, Random.Range(-0.03f, 0.03f)) * k;
                yield return null;
            }
            Destroy(mound);
        }

        // 뿅! 튀어나옴 (살짝 넘쳤다가 납작 → 원래대로) + 흙 튐 + (칠했으면) 그 색 물감 팡. onPop은 튀어나오는 순간 한 번
        private IEnumerator PopModel(Vector2Int cell, System.Action onPop, PlayerType color)
        {
            SpawnDirt(cell);
            onPop?.Invoke();
            if (color != PlayerType.None) PaintSplash(cell, TeamColor(color));
            SetHidden(false);
            ShowModel(true);

            for (float t = 0f; t < popTime; t += Time.deltaTime)
            {
                float k = t / popTime;
                float overshoot = Mathf.Sin(k * Mathf.PI) * 0.3f;
                SetPose(Mathf.Lerp(-sinkDepth, 0f, k) + overshoot, 0f, -0.2f * (1f - k));
                yield return null;
            }
            for (float t = 0f; t < 0.12f; t += Time.deltaTime)
            {
                SetPose(0f, 0f, 0.15f * Mathf.Sin(t / 0.12f * Mathf.PI));   // 착지하며 납작
                yield return null;
            }
            SetPose(0f, 0f, 0f);
        }

        // 고개를 홱 돌리거나 코를 킁킁 (각 PC에서 따로 재생하는 꾸밈 연출)
        private IEnumerator IdleRoutine()
        {
            float yaw = 0f;
            while (IsActive)
            {
                if (busy) { yield return null; continue; }

                if (Random.value < sniffChance)
                {
                    for (float t = 0f; t < 0.5f && !busy; t += Time.deltaTime)
                    {
                        SetPose(Mathf.Abs(Mathf.Sin(t * 25f)) * 0.04f, yaw, 0f);   // 킁킁
                        yield return null;
                    }
                }
                else
                {
                    float target = Random.Range(-lookAngle, lookAngle);
                    const float turn = 0.12f;
                    for (float t = 0f; t < turn && !busy; t += Time.deltaTime)
                    {
                        SetPose(0f, Mathf.Lerp(yaw, target, t / turn), 0f);
                        yield return null;
                    }
                    yaw = target;
                }
                if (!busy) SetPose(0f, yaw, 0f);

                for (float t = 0f; t < lookInterval * Random.Range(0.7f, 1.3f) && !busy; t += Time.deltaTime) yield return null;
                if (busy) yaw = 0f;
            }
        }

        // ───────── 타격·칠하기 효과 ─────────

        // 모델 전체를 잠깐 하얗게
        private IEnumerator Flash()
        {
            if (model == null) yield break;
            Renderer[] rends = model.GetComponentsInChildren<Renderer>(true);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", Color.white);
            block.SetColor("_Color", Color.white);
            block.SetColor("_EmissionColor", Color.white);
            foreach (Renderer r in rends) r.SetPropertyBlock(block);
            yield return new WaitForSeconds(hitFlashTime);
            foreach (Renderer r in rends) if (r != null) r.SetPropertyBlock(null);
        }

        // 머리 쯤에서 노란·흰 별 조각이 사방으로 팡 + 흰 충격 큐브가 커지며 사라짐
        private void StarBurst(Vector3 at)
        {
            StartCoroutine(PowRoutine(at));
            for (int i = 0; i < starCount; i++)
            {
                float angle = (i + Random.Range(-0.3f, 0.3f)) / Mathf.Max(1, starCount) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.3f, 0.9f), Mathf.Sin(angle));
                StartCoroutine(Particle(at, dir * Random.Range(3f, 4.5f), i % 2 == 0 ? starColor : Color.white,
                    Random.Range(0.14f, 0.22f), 0.45f, 6f));
            }
        }

        private IEnumerator PowRoutine(Vector3 at)
        {
            GameObject pow = AnimalFx.CreateCube("Pow", fxRoot, fxMaterial, Color.white);
            Renderer rend = pow.GetComponent<Renderer>();
            pow.transform.position = at;
            const float life = 0.15f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                pow.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.1f, k);
                pow.transform.rotation = Quaternion.Euler(45f, 45f + k * 90f, 0f);
                AnimalFx.Tint(rend, fxMaterial, new Color(1f, 1f, 1f, 0.9f * (1f - k)));
                yield return null;
            }
            Destroy(pow);
        }

        // 머리 위를 빙글빙글 도는 노란 별 3개 (모델과 함께 내려가지 않고 그 자리에서 돌다 사라짐)
        private IEnumerator DizzyStars(Vector3 center, float life)
        {
            var stars = new GameObject[3];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = AnimalFx.CreateCube("DizzyStar", fxRoot, fxMaterial, starColor);
                stars[i].transform.localScale = Vector3.one * 0.16f;
            }
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    float a = t * 9f + i * Mathf.PI * 2f / stars.Length;
                    stars[i].transform.position = center + new Vector3(Mathf.Cos(a) * 0.45f, Mathf.Sin(a * 2f) * 0.05f, Mathf.Sin(a) * 0.45f);
                    stars[i].transform.rotation = Quaternion.Euler(0f, t * 400f, 45f);
                }
                yield return null;
            }
            foreach (GameObject s in stars) Destroy(s);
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

        // 공용 작은 조각: 날아가며 중력으로 떨어지고 작아짐
        private IEnumerator Particle(Vector3 from, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            GameObject p = AnimalFx.CreateCube("Particle", fxRoot, fxMaterial, color);
            Vector3 pos = from;
            Vector3 spin = Random.onUnitSphere * 600f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                velocity += Vector3.down * gravity * Time.deltaTime;
                pos += velocity * Time.deltaTime;
                p.transform.position = pos;
                p.transform.localScale = Vector3.one * size * (1f - t / life);
                p.transform.Rotate(spin * Time.deltaTime, Space.World);
                yield return null;
            }
            Destroy(p);
        }

        // 플레이어 색 = 바닥을 칠하는 머티리얼 색
        private Color TeamColor(PlayerType type)
        {
            Material m = type == PlayerType.Player1 ? Grid.p1Mat : type == PlayerType.Player2 ? Grid.p2Mat : null;
            if (m == null) return Color.white;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
            c.a = 1f;
            return c;
        }

        private void SpawnDirt(Vector2Int cell)
        {
            for (int i = 0; i < dirtCount; i++) StartCoroutine(DirtRoutine(Grid.CellToWorld(cell, tileTop + 0.1f)));
        }

        private IEnumerator DirtRoutine(Vector3 from)
        {
            GameObject dirt = AnimalFx.CreateCube("Dirt", fxRoot, fxMaterial, dirtColor);
            dirt.transform.localScale = Vector3.one * Random.Range(0.08f, 0.15f);
            Vector3 pos = from;
            Vector3 velocity = new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(2.5f, 4f), Random.Range(-1.8f, 1.8f));
            Vector3 spin = Random.onUnitSphere * 400f;
            for (float t = 0f; t < 0.7f && pos.y > tileTop - 0.05f; t += Time.deltaTime)
            {
                velocity += Vector3.down * 12f * Time.deltaTime;
                pos += velocity * Time.deltaTime;
                dirt.transform.position = pos;
                dirt.transform.Rotate(spin * Time.deltaTime, Space.World);
                yield return null;
            }
            Destroy(dirt);
        }

        // 떠난 자리에 잠깐 남는 어두운 구멍
        private IEnumerator HoleRoutine(Vector2Int cell, float life)
        {
            GameObject hole = AnimalFx.CreateCube("Hole", fxRoot, fxMaterial, holeColor);
            hole.transform.position = Grid.CellToWorld(cell, tileTop + 0.01f);
            hole.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f);
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                if (t > life * 0.6f) hole.transform.localScale = new Vector3(0.7f, 0.02f, 0.7f) * (1f - (t - life * 0.6f) / (life * 0.4f));
                yield return null;
            }
            Destroy(hole);
        }

        private void SetHidden(bool value)
        {
            hidden = value;
            if (hitBox != null) hitBox.enabled = !value;           // 숨어 있으면 맞지 않음
        }

        private void ShowModel(bool visible)
        {
            if (model != null) model.gameObject.SetActive(visible);
        }

        // height: 모델 높이(음수면 땅속), yaw: 두리번 각도, squash: 양수면 납작
        private void SetPose(float height, float yaw, float squash)
        {
            if (model == null) return;
            model.localPosition = modelPos + Vector3.up * height;
            model.localRotation = modelRot * Quaternion.Euler(0f, yaw, 0f);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
        }
    }
}
