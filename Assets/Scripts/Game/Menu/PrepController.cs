using System;
using System.Collections.Generic;
using com.FortunePunch.Balance;
using com.FortunePunch.Characters;
using com.FortunePunch.Core;
using com.FortunePunch.Skills;

namespace com.FortunePunch.MainMenu
{
    // Перед поиском соперника: выбор усилителя героя, выбор и покупка перков.
    public sealed class PrepController : IInitializable, IDisposable
    {
        private static readonly string[] Leagues =
            { "Новичок", "Бронза", "Серебро", "Золото", "Платина", "Алмаз", "Мастер", "Чемпион" };

        private readonly PrepView _view;
        private readonly SkillInventory _skills;
        private readonly HeroRoster _roster;
        private readonly PlayerBalance _balance;
        private readonly List<string> _perks = new();       // перки, которые можно выбирать (без бесплатных)
        private string _focus;                              // перк, о котором написано в подсказке
        private Action _next;

        public PrepController(PrepView view, SkillInventory skills, HeroRoster roster, PlayerBalance balance)
        {
            _view = view;
            _skills = skills;
            _roster = roster;
            _balance = balance;
        }

        public void Initialize()
        {
            foreach (var perk in _skills.Catalog.perks)
                if (!SkillInventory.IsFree(perk.id)) _perks.Add(perk.id);

            _view.BoosterClicked += ChooseBooster;
            _view.PerkClicked += ChoosePerk;
            _view.BuyClicked += Buy;
            _view.FightClicked += Fight;
            _view.CloseClicked += Close;
        }

        public void Dispose()
        {
            _view.BoosterClicked -= ChooseBooster;
            _view.PerkClicked -= ChoosePerk;
            _view.BuyClicked -= Buy;
            _view.FightClicked -= Fight;
            _view.CloseClicked -= Close;
        }

        public void Open(Action next)
        {
            _next = next;
            _focus = null;
            _skills.OpenCards();
            _view.SetOpen(true);
            _view.ShowInfo("Молот и перемешивание всегда с собой.\nВыберите ещё два перка.");
            Refresh();
        }

        private void ChooseBooster(int index)
        {
            var hero = _roster.Selected;
            var id = _skills.Catalog.BoostersOf(hero.id)[index];
            var skill = _skills.Catalog.Booster(id);
            var need = SkillCatalog.BoosterLevels[index];
            var open = _roster.Level(hero) >= need;
            if (open) _skills.ChooseBooster(hero.id, id);
            _focus = null;
            _view.ShowInfo($"{skill.title}: {skill.hint}" + (open ? "" : $"\nОткроется на {need} уровне героя"));
            Refresh();
        }

        private void ChoosePerk(int index)
        {
            _focus = _perks[index];
            var skill = _skills.Catalog.Perk(_focus);
            var text = $"{skill.title}: {skill.hint}";
            if (!_skills.IsOpen(_focus)) text += $"\nОткроется с лиги «{Leagues[_skills.RequiredLeague(_focus)]}»";
            else if (_skills.Count(_focus) > 0) _skills.Toggle(_focus);
            _view.ShowInfo(text);
            Refresh();
        }

        private void Buy()
        {
            if (_focus == null || !_skills.TryBuy(_focus)) return;
            if (!Contains(_skills.Selected, _focus) && _skills.Selected.Count < SkillInventory.SelectedLimit)
                _skills.Toggle(_focus);
            Refresh();
        }

        private void Fight()
        {
            _view.SetOpen(false);
            _next?.Invoke();
        }

        private void Close() => _view.SetOpen(false);

        private static bool Contains(IReadOnlyList<string> list, string value)
        {
            foreach (var item in list)
                if (item == value) return true;
            return false;
        }

        private void Refresh()
        {
            var hero = _roster.Selected;
            var level = _roster.Level(hero);
            var boosters = _skills.Catalog.BoostersOf(hero.id);
            var chosen = _skills.Booster(hero.id, level);
            for (var i = 0; i < boosters.Length; i++)
            {
                var skill = _skills.Catalog.Booster(boosters[i]);
                var need = SkillCatalog.BoosterLevels[i];
                _view.ShowBooster(i, skill.icon, level >= need ? skill.title : $"ур. {need}", level >= need,
                    boosters[i] == chosen);
            }

            for (var i = 0; i < _view.PerkCells && i < _perks.Count; i++)
            {
                var id = _perks[i];
                var open = _skills.IsOpen(id);
                var count = _skills.Count(id);
                _view.ShowPerk(i, _skills.Catalog.Perk(id).icon, open ? $"x{count}" : Leagues[_skills.RequiredLeague(id)],
                    open && count > 0, Contains(_skills.Selected, id));
            }

            var canBuy = _focus != null && _skills.IsOpen(_focus);
            _view.ShowBuy(canBuy ? $"КУПИТЬ: {_skills.Price(_focus)}" : "",
                canBuy && _balance.Gems >= _skills.Price(_focus));
        }
    }
}
