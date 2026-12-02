using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Animal
{
    // 고래: 맵 가운데에 쿵 내려앉아 3×3을 차지하는 장애물이 됨. 일정 간격으로 3번 숨구멍에서 물을 뿜고,
    //       물방울이 장애물을 뺀 "이미 칠해진 칸" 중 랜덤 15칸에 떨어져 흰색(주인 없음)으로 되돌림
    // 프리팹: 루트에 이 스크립트 + Box Collider(트리거 아님, Default 레이어 → 플레이어가 못 지나감)
    //         + OnlineAnimal + NetworkObject, 모델은 첫 번째 자식
    // 온라인: 칸 고르기·칠하기는 방장이 함. 상대 PC는 물 뿜기·물방울 신호로 연출만 재생. 칸 막기는 양쪽 다 (각자 자기 토끼를 움직이므로)
    public class Whale : AnimalBase
    {
        [Header("자리")]
        [SerializeField, Min(0)] private int blockRadius = 1;       // 1 = 가운데 3×3을 막음
        [SerializeField] private int pushCells = 2;                 // 등장할 때 그 안에 있던 플레이어를 밀어내는 칸 수

        [Header("물 뿜기")]
        [SerializeField, Min(1)] private int spoutCount = 3;
        [SerializeField] private float firstSpoutDelay = 2f;        // 등장 후 첫 물 뿜기까지
        [SerializeField] private float spoutInterval = 4.5f;
        [SerializeField, Min(1)] private int cellsPerSpout = 15;
        [SerializeField] private float windupTime = 0.7f;           // 숨을 들이마시며 부풀기 (예고)
        [SerializeField] private float dropStagger = 0.04f;         // 물방울을 하나씩 보내는 간격
        [SerializeField] private float dropSpeed = 7f;              // 물방울 속도 (칸/초)
        [SerializeField] private float dropArc = 2.2f;              // 포물선 높이
        [SerializeField] private float blowholeHeight = 1.25f;      // 물이 나오는 높이 (머리 위)
        [SerializeField] private float blowholeForward = 0.8f;      // 몸 가운데에서 머리 쪽으로 이만큼 앞 (숨구멍이 머리에 있음)

        [Header("연출")]
        [SerializeField] private Material fxMaterial;               // 비우면 코드로 만듦
        [SerializeField] private Color waterColor = new Color(0.45f, 0.78f, 1f, 0.9f);
        [SerializeField] private Color foamColor = new Color(0.92f, 0.98f, 1f, 0.95f);
        [SerializeField] private float tileTop = 0.5f;
        [SerializeField] private float landTime = 0.35f;            // 위에서 쿵 내려앉는 시간

        private const byte EventSpout = 1, EventDrop = 2;

        private Transform model;
        private Vector3 modelPos, modelScale;
        private Quaternion modelRot;
        private Transform fxRoot;
        private Material runtimeMaterial;
        private readonly List<Vector2Int> blocked = new();
        private bool posing;                                        // 물 뿜기 동작 중에는 숨쉬기 멈춤

        // ───────── 등장 ─────────

        protected override void OnSpawn()
        {
            Vector2Int center = Grid.GetNearestFloor(new Vector2Int(Grid.gridSizeX / 2, Grid.gridSizeZ / 2));
            // 옆모습(긴 몸·입선·꼬리)이 화면에 보이게 카메라 방향과 직각으로 세움
            Vector3 sideways = Vector3.Cross(Vector3.up, AnimalFx.DirectionToCamera());
            transform.SetPositionAndRotation(Grid.CellToWorld(center, transform.position.y), Quaternion.LookRotation(sideways));
            Setup();
            PushPlayersOut(center);
            StartCoroutine(HostRoutine());
        }

        protected override void OnRemoteSpawn() => Setup();        // 위치·방향은 방장이 정해서 OnlineAnimal이 전달

        protected override void OnRemoteEvent(byte id, int a, int b)
        {
            if (id == EventSpout) StartCoroutine(SpoutPose());
            else if (id == EventDrop) StartCoroutine(DropFx(new Vector2Int(a, b), null));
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
            fxRoot = new GameObject("WhaleFx").transform;
            if (fxMaterial == null) fxMaterial = runtimeMaterial = AnimalFx.CreateTransparentMaterial();

            // 차지한 칸 막기 (동물 이동·넉백용. 플레이어는 콜라이더로 막힘)
            Vector2Int center = Grid.WorldToGridPosition(transform.position);
            for (int x = -blockRadius; x <= blockRadius; x++)
                for (int z = -blockRadius; z <= blockRadius; z++)
                {
                    Vector2Int c = center + new Vector2Int(x, z);
                    if (!Grid.IsWalkable(c)) continue;
                    Grid.SetBlocked(c, true);
                    blocked.Add(c);
                }

            StartCoroutine(LandRoutine());
        }

        protected override void OnDespawn()
        {
            foreach (Vector2Int c in blocked) Grid.SetBlocked(c, false);
            blocked.Clear();
            if (fxRoot != null) Destroy(fxRoot.gameObject);
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }

        // 고래 자리에 서 있던 플레이어는 가운데에서 먼 쪽으로 밀어냄 (콜라이더에 끼이지 않게)
        private void PushPlayersOut(Vector2Int center)
        {
            foreach (PlayerMovement p in Players)
            {
                if (p == null) continue;
                Vector2Int c = Grid.WorldToGridPosition(p.transform.position);
                if (Mathf.Abs(c.x - center.x) > blockRadius || Mathf.Abs(c.y - center.y) > blockRadius) continue;
                Vector3 away = p.transform.position - transform.position;
                if (away.sqrMagnitude < 0.01f) away = Vector3.right;
                PushPlayer(p, away, blockRadius + pushCells);
            }
        }

        // ───────── 방장: 물 뿜기 ─────────

        private IEnumerator HostRoutine()
        {
            yield return new WaitForSeconds(firstSpoutDelay);
            for (int i = 0; i < spoutCount; i++)
            {
                SendEvent(EventSpout);
                yield return SpoutPose();                            // 부풀었다가 푸우!

                List<Vector2Int> targets = PickPaintedCells(cellsPerSpout);
                foreach (Vector2Int cell in targets)
                {
                    SendEvent(EventDrop, cell.x, cell.y);
                    StartCoroutine(DropFx(cell, () => PaintCell(cell, PlayerType.None)));   // 떨어지는 순간 흰색으로
                    if (dropStagger > 0f) yield return new WaitForSeconds(dropStagger);
                }

                if (i < spoutCount - 1) yield return new WaitForSeconds(Mathf.Max(0f, spoutInterval - windupTime - dropStagger * targets.Count));
            }
        }

        // 장애물(바닥 아님)·막힌 칸·얼린 칸을 빼고, 누군가 칠한 칸 중 랜덤
        private List<Vector2Int> PickPaintedCells(int count)
        {
            var painted = new List<Vector2Int>();
            foreach (Vector2Int c in Grid.FloorCells)
            {
                if (!Grid.IsWalkable(c) || Grid.IsLocked(c)) continue;
                PlacedObj block = Grid.GetBlock(c);
                if (block != null && block.owner != PlayerType.None) painted.Add(c);
            }
            count = Mathf.Min(count, painted.Count);
            for (int i = 0; i < count; i++)
            {
                int j = Random.Range(i, painted.Count);
                (painted[i], painted[j]) = (painted[j], painted[i]);
            }
            return painted.GetRange(0, count);
        }

        // ───────── 연출 (방장·상대 공통) ─────────

        // 위에서 쿵 내려앉기 + 물 튐
        private IEnumerator LandRoutine()
        {
            posing = true;
            for (float t = 0f; t < landTime; t += Time.deltaTime)
            {
                float k = t / landTime;
                SetPose(Mathf.Lerp(3f, 0f, k * k), 0f, 0f);
                yield return null;
            }
            Splash(transform.position, 14, 1.6f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                SetPose(0f, 0.25f * Mathf.Sin(t / 0.2f * Mathf.PI), 0f);   // 쿵 하고 납작
                yield return null;
            }
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // 숨 들이마시며 부풀기(예고) → 푸우! 위로 늘어나며 물기둥
        private IEnumerator SpoutPose()
        {
            posing = true;
            for (float t = 0f; t < windupTime; t += Time.deltaTime)
            {
                float k = t / windupTime;
                SetPose(0f, -0.12f * k, Random.Range(-1f, 1f) * 1.5f * k);   // 부풀며 부르르
                yield return null;
            }
            StartCoroutine(FountainRoutine());
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                SetPose(0f, Mathf.Lerp(-0.2f, 0.12f, t / 0.25f), 0f);         // 푸우! 늘어났다가 납작
                yield return null;
            }
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                SetPose(0f, Mathf.Lerp(0.12f, 0f, t / 0.2f), 0f);
                yield return null;
            }
            SetPose(0f, 0f, 0f);
            posing = false;
        }

        // 숨구멍 위로 솟는 물기둥
        private IEnumerator FountainRoutine()
        {
            Vector3 top = Blowhole();
            const float life = 0.9f;
            for (float t = 0f; t < life; t += 0.03f)
            {
                Vector3 vel = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(5f, 7f), Random.Range(-0.4f, 0.4f));
                StartCoroutine(Particle(top, vel, Random.value < 0.5f ? waterColor : foamColor, Random.Range(0.15f, 0.25f), 0.7f, 12f));
                yield return new WaitForSeconds(0.03f);
            }
        }

        // 숨구멍에서 칸까지 포물선으로 날아가는 물방울. 떨어지면 onLand(칠하기) + 물 튐
        private IEnumerator DropFx(Vector2Int cell, System.Action onLand)
        {
            GameObject drop = AnimalFx.CreateCube("WaterDrop", fxRoot, fxMaterial, waterColor);
            drop.transform.localScale = Vector3.one * 0.28f;
            Vector3 start = Blowhole() + Vector3.up * 1.2f;
            Vector3 end = Grid.CellToWorld(cell, tileTop + 0.1f);
            float dist = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
            float duration = Mathf.Clamp(dist / dropSpeed, 0.3f, 1.3f);
            float arc = dropArc + dist * 0.12f;

            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                drop.transform.position = Vector3.Lerp(start, end, k) + Vector3.up * (arc * 4f * k * (1f - k));
                float stretch = 1f + 0.5f * k;                       // 떨어질수록 길쭉
                drop.transform.localScale = new Vector3(0.26f, 0.26f * stretch, 0.26f);
                yield return null;
            }
            Destroy(drop);
            onLand?.Invoke();
            Splash(end, 6, 1f);
            StartCoroutine(PuddleRoutine(cell));
        }

        // 칸 위에 잠깐 퍼졌다 사라지는 물웅덩이
        private IEnumerator PuddleRoutine(Vector2Int cell)
        {
            GameObject puddle = AnimalFx.CreateCube("Puddle", fxRoot, fxMaterial, waterColor);
            Renderer rend = puddle.GetComponent<Renderer>();
            Vector3 pos = Grid.CellToWorld(cell, tileTop + 0.02f);
            const float life = 0.6f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                float s = Mathf.Lerp(0.4f, 1f, Mathf.Sqrt(k));
                puddle.transform.position = pos;
                puddle.transform.localScale = new Vector3(s, 0.03f, s);
                AnimalFx.Tint(rend, fxMaterial, new Color(waterColor.r, waterColor.g, waterColor.b, 0.8f * (1f - k)));
                yield return null;
            }
            Destroy(puddle);
        }

        private void Splash(Vector3 at, int count, float power)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(angle), Random.Range(1f, 1.8f), Mathf.Sin(angle)) * Random.Range(1.5f, 2.5f) * power;
                StartCoroutine(Particle(at + Vector3.up * 0.1f, vel, Random.value < 0.5f ? waterColor : foamColor, Random.Range(0.08f, 0.15f), 0.5f, 12f));
            }
        }

        private IEnumerator Particle(Vector3 from, Vector3 velocity, Color color, float size, float life, float gravity)
        {
            GameObject p = AnimalFx.CreateCube("Water", fxRoot, fxMaterial, color);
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

        private Vector3 Blowhole() => transform.position + transform.forward * blowholeForward + Vector3.up * blowholeHeight;

        // ───────── 모델 ─────────

        // 평소: 천천히 숨쉬며 들썩 + 살짝 좌우로 꼬리 흔들기
        private void LateUpdate()
        {
            if (!IsActive || posing || model == null) return;
            float t = Time.time;
            float breathe = Mathf.Sin(t * 2f) * 0.04f;
            model.localPosition = modelPos;
            model.localRotation = modelRot * Quaternion.Euler(0f, Mathf.Sin(t * 1.4f) * 4f, 0f);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + breathe, 1f - breathe, 1f + breathe));
        }

        // height: 띄울 높이, squash: 양수면 납작 / 음수면 길쭉, roll: 좌우 흔들기 각도
        private void SetPose(float height, float squash, float roll)
        {
            if (model == null) return;
            model.localPosition = modelPos + Vector3.up * height;
            model.localRotation = modelRot * Quaternion.Euler(0f, 0f, roll);
            model.localScale = Vector3.Scale(modelScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
        }
    }
}
