using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Characters
{
    // Площадка боя. Какую арену показать, решает BattleInstaller по выбору игрока в поиске соперника.
    [RequireComponent(typeof(Image))]
    public sealed class CharacterArenaBackground : MonoBehaviour
    {
        public void Show(Sprite sprite)
        {
            if (sprite != null) GetComponent<Image>().sprite = sprite;
        }
    }
}
