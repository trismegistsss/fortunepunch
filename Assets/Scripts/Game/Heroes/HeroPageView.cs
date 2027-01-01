using System.Collections.Generic;
using UnityEngine;

namespace com.FortunePunch.Heroes
{
    // Страница героев: только создаёт карточки в списке.
    public sealed class HeroPageView : MonoBehaviour
    {
        [SerializeField] private HeroCardView cardPrefab;
        [SerializeField] private RectTransform content;

        private readonly List<HeroCardView> _cards = new();

        public IReadOnlyList<HeroCardView> Cards => _cards;

        public IReadOnlyList<HeroCardView> Build(int count)
        {
            for (var i = _cards.Count; i < count; i++)
                _cards.Add(Instantiate(cardPrefab, content));
            return _cards;
        }
    }
}
