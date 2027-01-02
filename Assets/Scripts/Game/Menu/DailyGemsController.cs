using com.FortunePunch.Balance;
using com.FortunePunch.Core;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace com.FortunePunch.MainMenu
{
    // Бесплатные кристаллы раз в сутки: выдаём при входе в меню и показываем плашку.
    public sealed class DailyGemsController : IInitializable
    {
        private readonly PlayerBalance _balance;
        private readonly GameObject _notice;

        public DailyGemsController(PlayerBalance balance, GameObject notice)
        {
            _balance = balance;
            _notice = notice;
        }

        public void Initialize()
        {
            var gems = _balance.ClaimDailyGems();
            if (gems <= 0) return;

            _notice.SetActive(true);
            _notice.transform.Find("Title").GetComponent<TMP_Text>().text = $"+{gems} КРИСТАЛЛОВ";
            _notice.transform.localScale = Vector3.zero;
            DOTween.Sequence()
                .Append(_notice.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
                .AppendInterval(1.6f)
                .Append(_notice.transform.DOScale(0f, 0.2f))
                .OnComplete(() => _notice.SetActive(false))
                .SetLink(_notice);
        }
    }
}
