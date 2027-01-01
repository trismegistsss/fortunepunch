using com.Modules.LocalizationModule;

namespace com.FortunePunch.Legal
{
    // Адреса публичных юридических страниц (те же, что отдаются в Google Play), по одному на язык игры.
    // Для языка без своей страницы (сейчас таких нет, кроме английского, у него она основная) открывается английская. Если у игры появятся другие страницы, замените адреса здесь.
    public static class LegalLinks
    {
        const string PrivacyBase = "https://game2dev.com/privacy-policy-";
        const string ConsentBase = "https://game2dev.com/ad-consent-";

        // языки, для которых есть своя страница; остальные идут на английскую
        static readonly string[] Localized = { LocalizationManager.Ukrainian, LocalizationManager.German, LocalizationManager.French, LocalizationManager.Italian, LocalizationManager.Spanish, LocalizationManager.Polish };

        public static string PrivacyPolicy { get { return PrivacyBase + suffix() + "/"; } }
        public static string AdConsentText { get { return ConsentBase + suffix() + "/"; } }

        static string suffix()
        {
            string code = LocalizationManager.Instance.CurrentLanguageCode;
            return System.Array.IndexOf(Localized, code) >= 0 ? code : LocalizationManager.English;
        }
    }
}
