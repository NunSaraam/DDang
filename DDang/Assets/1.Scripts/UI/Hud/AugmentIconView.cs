using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    // HUD 증강 아이콘 한 칸 (보여 주기만): 아이콘 + 등급 테두리 + ×개수. 프리즘은 테두리가 무지개
    public class AugmentIconView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Image frame;
        [SerializeField] private TextMeshProUGUI countText;        // ×2 (1개면 숨김)
        [SerializeField] private float prismHueSpeed = 0.35f;

        private bool prism;

        public void Show(Sprite sprite, Color frameColor, int count, bool prism)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            frame.color = frameColor;
            this.prism = prism;
            countText.gameObject.SetActive(count > 1);
            countText.text = $"×{count}";
        }

        private void Update()
        {
            if (prism) frame.color = Color.HSVToRGB(Time.unscaledTime * prismHueSpeed % 1f, 0.5f, 1f);
        }
    }
}
