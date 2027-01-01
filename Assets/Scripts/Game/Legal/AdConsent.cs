using System;
using UnityEngine;

namespace com.FortunePunch.Legal
{
    // Ответ игрока на вопрос про рекламу и данные. Хранится в PlayerPrefs. Пока игрок не ответил, ничего не разрешено.
    // Ответ читает код рекламы (согласие пользователя / запрет продажи данных).
    public static class AdConsent
    {
        const string Key = "ads_consent";
        const int Unknown = 0;
        const int Granted = 1;
        const int Denied = 2;

        // после того, как игрок изменил ответ
        public static event Action Changed;

        // игрок ответил (принял или отказался) хотя бы раз
        public static bool IsDecided { get { return PlayerPrefs.GetInt(Key, Unknown) != Unknown; } }

        // игрок принял персонализированную рекламу
        public static bool IsGranted { get { return PlayerPrefs.GetInt(Key, Unknown) == Granted; } }

        public static void Set(bool granted)
        {
            PlayerPrefs.SetInt(Key, granted ? Granted : Denied);
            PlayerPrefs.Save();

            if (Changed != null)
                Changed();
        }
    }
}
