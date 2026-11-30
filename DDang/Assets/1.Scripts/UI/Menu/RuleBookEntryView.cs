using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    // 룰 북 목록 한 칸 (보여 주기만): 아이콘 + 제목 + 설명
    public class RuleBookEntryView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI bodyText;

        public void Show(Sprite sprite, string title, string body)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            titleText.text = title;
            bodyText.text = body;
        }
    }
}
