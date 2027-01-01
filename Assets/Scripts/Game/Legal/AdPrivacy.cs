using System;
using AppodealStack.Cmp;
using UnityEngine;
using com.FortunePunch.MetaSdk;

namespace com.FortunePunch.Legal
{
    // Повторный выбор согласия в ЕС / Великобритании / Швейцарии: окно настроек Google (CMP). Открывается после нашего окна,
    // когда игрок нажал PRIVACY в паузе главного меню. Вне этих регионов и в редакторе ничего не делает.
    public static class AdPrivacy
    {
        public static void ShowOptionsIfRequired()
        {
            if (Application.isEditor) return;

            try
            {
                IConsentManager manager = ConsentManager.Instance;
                if (manager.PrivacyOptionsStatus != PrivacyOptionsStatus.Required) return;

                manager.OnConsentFormDismissed -= onDismissed;
                manager.OnConsentFormDismissed += onDismissed;
                manager.ShowPrivacyOptionsForm();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Ads] CMP: окно настроек согласия не открылось: " + e.Message);
            }
        }

        // приходит не из основного потока Unity: Facebook только помечает, что согласие надо перечитать
        static void onDismissed(object sender, EventArgs e)
        {
            FacebookService.Refresh();
        }
    }
}
