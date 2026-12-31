namespace com.Modules.SoundModule
{
    /// <summary>
    /// Имена SFX-клипов интерфейса в <see cref="SoundManager.SFXPlaylist"/>.
    /// Зовутся напрямую: <c>SoundManager.Instance.PlaySFXOneShot(UISoundKeys.Submit)</c>.
    /// Клипы кладутся в плейлист сценовым <see cref="Controllers.SoundController"/>
    /// (Sfx Clips) — имя AudioClip'а должно совпадать с константой отсюда.
    /// Пока клипа с таким именем в плейлисте нет, звук просто не играет.
    /// </summary>
    public static class UISoundKeys
    {
        // Навигация
        /// <summary>Перевод выделения на другую кнопку (клавиатура/геймпад/мышь).</summary>
        public const string Focus = "ui_focus";
        /// <summary>Нажатие кнопки (Submit).</summary>
        public const string Submit = "ui_submit";
        /// <summary>Отмена / шаг назад.</summary>
        public const string Cancel = "ui_cancel";
        /// <summary>Переключение вкладки.</summary>
        public const string TabSwitch = "ui_tab_switch";

        // Окна
        /// <summary>Окно открылось.</summary>
        public const string PanelOpen = "ui_panel_open";
        /// <summary>Окно закрылось.</summary>
        public const string PanelClose = "Menu-SFX-Item-Back";

        // Настройки
        /// <summary>Сдвиг слайдера (громкость и т.п.).</summary>
        public const string SliderChange = "ui_slider_change";
        /// <summary>Переключение значения списком (влево/вправо).</summary>
        public const string ValueChange = "ui_value_change";

        // Слоты сохранений
        /// <summary>Запрос на удаление слота.</summary>
        public const string Delete = "ui_delete";
        /// <summary>Действие недоступно (нечего удалять, кнопка не активна).</summary>
        public const string Denied = "ui_denied";

        // Инвентарь
        /// <summary>Предмет взят перетаскиванием.</summary>
        public const string ItemPick = "ui_item_pick";
        /// <summary>Предмет положен в ячейку/слот.</summary>
        public const string ItemDrop = "ui_item_drop";
    }
}
