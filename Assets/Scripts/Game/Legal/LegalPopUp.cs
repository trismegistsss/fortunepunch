using System;
using com.Modules.UIModule;
using UnityEngine;
using UnityEngine.UI;

namespace com.FortunePunch.Legal
{
    // Окно "реклама и данные": две ссылки и два ответа. Первый раз его показывает заставка (обычный Instantiate),
    // позже его можно открыть кнопкой PRIVACY через UIManager.Instance.AddItem(prefab). Без ответа не закрывается.
    public sealed class LegalPopUp : BasePopUp
    {
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button declineButton;
        [SerializeField] private Button privacyButton;
        [SerializeField] private Button adConsentButton;

        private bool _managed;

        public override bool IsCloseByReturn => false;

        public override void Initialize(int id, object[] param = null, Action[] actions = null)
        {
            _managed = true;
            base.Initialize(id, param, actions);
        }

        private void Start()
        {
            acceptButton.onClick.AddListener(() => Answer(true));
            declineButton.onClick.AddListener(() => Answer(false));
            privacyButton.onClick.AddListener(() => Application.OpenURL(LegalLinks.PrivacyPolicy));
            adConsentButton.onClick.AddListener(() => Application.OpenURL(LegalLinks.AdConsentText));
        }

        private void Answer(bool granted)
        {
            AdConsent.Set(granted);
            // в ЕС повторный выбор открывает и окно Google
            if (_managed) AdPrivacy.ShowOptionsIfRequired();

            if (_managed) UIManager.Instance.DestroyItem(this);
            else UnityEngine.Object.Destroy(gameObject);   // просто Destroy здесь попал бы в UIViewer.Destroy(bool)
        }
    }
}
