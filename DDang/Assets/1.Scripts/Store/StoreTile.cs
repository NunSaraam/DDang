using UnityEngine;
using UnityEngine.UI;

namespace Store
{
    public class StoreTile : MonoBehaviour
    {
        [SerializeField] private Image tileImage;
        [SerializeField] private Image border;                                  // 타일 테두리 (비우면 생략)

        [Header("테두리 무지개 (프리즘 증강과 같은 효과, 톤다운)")]
        [SerializeField] private float hueSpeed = 0.2f;                         // 프리즘 카드(0.35)보다 느리게
        [SerializeField, Range(0f, 1f)] private float saturation = 0.35f;       // 카드(0.5)보다 연하게
        [SerializeField, Range(0f, 1f)] private float brightness = 0.9f;        // 카드(1.0)보다 살짝 어둡게
        [SerializeField, Range(0f, 1f)] private float alpha = 0.85f;

        private float hueOffset;

        public PlayerType Owner { get; private set; }
        public StoreTileType Type { get; private set; }

        public void Setup(PlayerType owner, StoreTileType type, Sprite icon)
        {
            Owner = owner;
            Type = type;
            name = $"{owner}_{type}Tile";
            if (tileImage != null && icon != null) tileImage.sprite = icon;
            hueOffset = (int)type * 0.33f;          // 타일마다 색이 조금씩 어긋나서 셋이 똑같이 깜빡이지 않음
        }

        private void Update()
        {
            if (border == null) return;
            Color c = Color.HSVToRGB((Time.unscaledTime * hueSpeed + hueOffset) % 1f, saturation, brightness);
            c.a = alpha;
            border.color = c;
        }

        // 타일 위에서 공격키
        public void Interact(PlayerMovement player)
        {
            if (StoreManager.Current != null) StoreManager.Current.Interact(player, this);
        }
    }
}
