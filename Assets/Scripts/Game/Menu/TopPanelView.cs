using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.MainMenu
{
    // Верхняя панель: уровень и опыт игрока, монеты и кристаллы. Только отрисовка.
    public sealed class TopPanelView : MonoBehaviour
    {
        [SerializeField] private TMP_Text level;
        [SerializeField] private RectTransform experienceFill;
        [SerializeField] private TMP_Text coins;
        [SerializeField] private TMP_Text gems;
        [SerializeField] private Button addGems;

        public Button AddGemsButton => addGems;

        public void ShowLevel(int value, float progress)
        {
            level.text = value.ToString();
            experienceFill.anchorMax = new Vector2(Mathf.Clamp01(progress), experienceFill.anchorMax.y);
        }

        public void ShowCoins(int value) => coins.text = value.ToString();

        public void ShowGems(int value) => gems.text = value.ToString();
    }
}
