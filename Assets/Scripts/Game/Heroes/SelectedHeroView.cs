using com.FortunePunch.Characters;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Heroes
{
    // Картинка выбранного героя: фигура на главной странице или аватар в верхней панели.
    public sealed class SelectedHeroView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private bool icon;          // аватар вместо фигуры в полный рост

        public void Show(CharacterConfig hero)
        {
            image.sprite = icon ? hero.icon : hero.image;
            image.preserveAspect = true;
        }
    }
}
