using UnityEngine;

namespace Animal
{
    public enum AnimalType { TileControl, Obstacle, PlayerInterference, ScreenInterference }
    public enum AnimalSpawnArea { RandomFloor, Center }

    [CreateAssetMenu(fileName = "AnimalData", menuName = "DDang/Animal Data")]
    public class AnimalData : ScriptableObject
    {
        public string displayName;
        [TextArea] public string description;                   // 인게임 경고 패널용 짧은 설명
        [TextArea(4, 10)] public string codexDescription;       // 룰 북 도감 상세 설명 (비우면 description)
        public Sprite icon;                                     // 경고 UI에 표시
        public AnimalType category;
        public AnimalBase prefab;

        [Header("규칙")]
        [Range(1f, 30f)] public float duration = 15f;           // 지나면 자동 퇴장
        public AnimalSpawnArea spawnArea = AnimalSpawnArea.RandomFloor;
        public bool inRotation = true;                          // 끄면 랜덤 등장 목록에서 빠짐
        public bool onlineReady;                                // 온라인 동기화가 끝난 동물만 켬 (꺼져 있으면 온라인에서 안 나옴)
    }
}
