using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using com.FortunePunch.UI;
using DG.Tweening;

namespace com.FortunePunch.MainMenu
{
    // Бесплатные кристаллы раз в сутки: выдаём при входе в меню и показываем плашку.
    public sealed class DailyGemsController : IInitializable
    {
        private readonly PlayerBalance _balance;
        private readonly Window<NoticeView> _window;

        public DailyGemsController(PlayerBalance balance, NoticeView notice)
        {
            _balance = balance;
            _window = new Window<NoticeView>(notice);
        }

        public void Initialize()
        {
            var gems = _balance.ClaimDailyGems();
            if (gems <= 0) return;

            var view = _window.Open();
            view.SetText($"+{gems} КРИСТАЛЛОВ");
            DOVirtual.DelayedCall(2.4f, _window.Close).SetLink(view.gameObject);
        }
    }
}
