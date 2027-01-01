using System;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;

namespace com.FortunePunch.Heroes
{
    // Держит на экране того героя, который сейчас выбран.
    public sealed class SelectedHeroController : IInitializable, IDisposable
    {
        private readonly SelectedHeroView[] _views;
        private readonly HeroRoster _roster;
        private readonly EventBus _bus;
        private readonly DisposableBag _disposables = new();

        public SelectedHeroController(SelectedHeroView[] views, HeroRoster roster, EventBus bus)
        {
            _views = views;
            _roster = roster;
            _bus = bus;
        }

        public void Initialize()
        {
            _bus.Subscribe<HeroesChangedSignal>(_ => Refresh()).AddTo(_disposables);
            Refresh();
        }

        public void Dispose() => _disposables.Dispose();

        private void Refresh()
        {
            var hero = _roster.Selected;
            CharacterArenaBackground.Select(hero);
            foreach (var view in _views) view.Show(hero);
        }
    }
}
