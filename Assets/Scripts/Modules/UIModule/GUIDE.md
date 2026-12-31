# UIModule — Руководство по использованию

**Namespace:** `com.Modules.UIModule`  
**DI:** нет (синглтоны, как `SoundManager.Instance`) | **Анимации:** DOTween

---

## Структура модуля

```
UIModule/
├── Config/
│   └── UIConfig.cs             — константы (имена объектов, время анимации, sort order)
├── Enum/
│   └── UIEnums.cs              — UIType, UIPositionType, UITransitionType
├── InputActions/
│   ├── InputActionIconConfig.cs — конфиг иконок действий (ScriptableObject)
│   └── InputActionIconProvider.cs — синглтон-провайдер конфига для навигации/ReturnManager
├── Managers/
│   ├── EventSystemGuard.cs     — держит ровно одну EventSystem на все загруженные сцены
│   ├── MouseInputManager.cs    — прячет курсор/мышь, когда управление идёт с геймпада
│   ├── ReturnManager.cs        — история навигации, кнопка «Назад»
│   └── UIModalRegistry.cs      — реестр модальных окон вне очереди UIViewer
├── Model/
│   └── UIInfo.cs               — статический реестр HUD и UICamera
├── Signals/
│   └── UIMSignals.cs           — вспомогательные типы данных модуля
├── Transition/
│   ├── TransitionBase.cs       — базовый класс анимации
│   ├── PanelTransition.cs      — fade для полноэкранных панелей
│   ├── PopUpTransition.cs      — slide снизу + fade (попапы)
│   ├── PopUpTopToCenterTransition.cs — slide сверху
│   ├── ElementTransition.cs    — slide + fade для элементов
│   └── NoAnimationTransition.cs — без анимации
├── Utils/
│   └── EnumUtils.cs            — GetAttributeOfType, EnumFromString, EnumToList
├── Viewer/
│   ├── Interfaces/
│   │   └── IUIEvents.cs        — события жизненного цикла экрана
│   ├── TypeViewer/
│   │   ├── BasePopUp.cs        — попап с подложкой и X-кнопкой
│   │   ├── FullScreenPanel.cs  — полноэкранная панель
│   │   ├── NoAnimationPopUp.cs — попап без анимации
│   │   └── BaseElement.cs      — UI-элемент (не панель, не попап)
│   ├── IUIViewer.cs            — публичный контракт экрана
│   ├── UISubstrate.cs          — полупрозрачная подложка под попапом
│   └── UIViewer.cs             — базовый MonoBehaviour для всех экранов
├── IUIManager.cs               — публичный контракт менеджера
├── StaticUIPanel.cs            — база для постоянных HUD-панелей
├── ThrottleButtonManager.cs    — защита от двойного клика
├── UIManager.cs                — главный менеджер UI (синглтон, UIManager.Instance)
└── UIManagerQuee.cs            — очередь последовательного показа экранов (UIManagerQueue.Instance)
```

Все менеджеры модуля — синглтоны, поднимающие себя сами при первом обращении к `.Instance`
(`DontDestroyOnLoad`), без контейнера и без ручной регистрации — как `SoundManager.Instance`.
`EventSystemGuard` идёт ещё дальше и поднимается сам при старте игры (`RuntimeInitializeOnLoadMethod`),
трогать его руками не нужно вовсе.

---

## 1. Настройка сцены

В каждой сцене, где работает UI, должны существовать два объекта с именами из `UIConfig`:

| GameObject | По умолчанию | Назначение |
|---|---|---|
| **HUD** | `"HUD"` | Корневой Transform, куда крепятся все экраны |
| **UICamera** | `"UICamera"` | Camera для ScreenSpaceCamera рендера |

`UIManager.Instance.Reinstall()` автоматически находит их по имени через `GameObject.Find` — первое
обращение к `UIManager.Instance` уже вызывает его сам.

Изменить имена можно в `UIConfig` до первого обращения к `UIManager.Instance`:

```csharp
UIConfig.HUD = "MyHUD";
UIConfig.CAMERA_NAME = "MyUICamera";
```

Для `ReturnManager` (кнопка «Назад») и `UINavigationController` (Tab/Group/Item-навигация) нужен ещё
объект с `InputActionIconProvider` (обычно на HUD), с назначенным в инспекторе ассетом
`InputActionIconConfig`, у которого поле `inputActionsAsset` указывает на
`Assets/InputSystem_Actions.inputactions`.

---

## 2. Создание экрана

### 2.1 Выбор базового класса

| Класс | Тип | Анимация | Подложка | X-кнопка |
|---|---|---|---|---|
| `FullScreenPanel` | `FullScreenPanel` | Fade | Опционально | — |
| `BasePopUp` | `BasePopUp` | Slide снизу + Fade | Опционально | Опционально |
| `NoAnimationPopUp` | `NoAnimationPopUp` | Мгновенно | Опционально | Опционально |
| `BaseElement` | `BaseElement` | Slide сверху + Fade | — | — |

### 2.2 Скрипт экрана

```csharp
using com.Modules.UIModule;
using UnityEngine;

public class ShopPopUp : BasePopUp
{
    // Вызывается ПОСЛЕ завершения анимации показа
    private void Start()
    {
        OnShowCompleteEvent += OnShown;
        OnHideStartEvent += OnHiding;
    }

    private void OnShown()
    {
        // Подписать кнопки, загрузить данные
    }

    private void OnHiding()
    {
        // Отписки до уничтожения
    }
}
```

### 2.3 Prefab экрана

Структура prefab:
```
ShopPopUp (Canvas + ShopPopUp-script)
└── Content (RectTransform) ← назначить в поле "Content" инспектора
    └── ... (кнопки, тексты)
```

Поля в инспекторе на корневом объекте:
- **Content** — дочерний GameObject с содержимым (анимируется)
- **UI Position Type** — `Default`, `UnderAll`, `OverPanels`, `OverAll`
- **Undestroy** — не уничтожать при `DestroyItems()`
- **Substrate Settings** (только у попапов) — `Is Substrate`, `Is Alpha Zero`, `Is Alpha Full`, `Is X Button`

Держи ссылку на сам prefab (`[SerializeField] private ShopPopUp _shopPopUpPrefab;`) в контроллере,
который его показывает — фабрик и биндингов не нужно, `UIManager.Instance.AddItem` сам инстанциирует
переданный prefab.

---

## 3. Показ и закрытие экранов

```csharp
using com.Modules.UIModule;
using UnityEngine;

public class UIController : MonoBehaviour
{
    [SerializeField] private ShopPopUp _shopPopUpPrefab;
    [SerializeField] private SettingsPanel _settingsPanelPrefab;

    // Показать попап
    public void OpenShop()
    {
        var viewer = UIManager.Instance.AddItem(_shopPopUpPrefab);
        viewer.Show();

        // Подписаться на события
        viewer.OnShowCompleteEvent += () => Debug.Log("Shop opened");
        viewer.OnHideCompleteEvent += () => Debug.Log("Shop closed");
    }

    // Показать панель с параметрами
    public void OpenSettings(object[] data)
    {
        var viewer = UIManager.Instance.AddItem(_settingsPanelPrefab, prms: data);
        viewer.Show();
    }

    // Закрыть конкретный экран
    public void CloseViewer(IUIViewer viewer)
    {
        UIManager.Instance.DestroyItem(viewer);
    }

    // Закрыть с анимацией мгновенно (без анимации скрытия)
    public void CloseViewerInstant(IUIViewer viewer)
    {
        UIManager.Instance.DestroyItem(viewer, quick: true);
    }

    // Закрыть все кроме Undestroy
    public void CloseAll()
    {
        UIManager.Instance.DestroyItems();
    }

    // Закрыть абсолютно все (включая Undestroy)
    public void CloseEverything()
    {
        UIManager.Instance.DestroyAllItems();
    }
}
```

---

## 4. Очередь экранов (UIManagerQueue)

Используй, когда несколько экранов должны показываться последовательно (например, стартовые промо-попапы), а не все сразу.

```csharp
[SerializeField] private PromoPopUp _promoPopUpPrefab;
[SerializeField] private RewardPopUp _rewardPopUpPrefab;

public void ShowPromoSequence()
{
    // Добавить в очередь — они покажутся по одному
    UIManagerQueue.Instance.AddItemToQueue(_promoPopUpPrefab);
    UIManagerQueue.Instance.AddItemToQueue(_rewardPopUpPrefab);
    // UIManagerQueue сам запускает следующий в Update(), когда UIManager готов
}
```

Каждый следующий экран в очереди появляется только после того, как предыдущий был уничтожен (`DestroyView` вызывается автоматически через `OnApproveDestroy`).

---

## 5. Навигация назад (ReturnManager)

`ReturnManager` отслеживает историю открытых экранов.
`LoadPrevious()` закрывает последний открытый экран.

На Android и PC кнопка **Escape** вызывает `LoadPrevious()` автоматически каждый кадр (`Update()`).

```csharp
public void GoBack()
{
    ReturnManager.Instance.LoadPrevious();
}
```

---

## 6. Позиции экранов (UIPositionType)

Sort order управляется автоматически:

| Тип | Sort Order | Применение |
|---|---|---|
| `UnderAll` | 0, 1, 2… | Фоновые декоративные слои |
| `Default` | 100, 101… | Обычные панели и попапы |
| `OverPanels` | выше Default | Уведомления поверх панелей |
| `OverAll` | самый верхний | Системные сообщения, лоадеры |

Устанавливается в инспекторе prefab → поле **UI Position Type**.

---

## 7. Статическая HUD-панель

Панель, которая всегда видна поверх всего и управляет постоянными элементами (монеты, жизни и т.д.):

```csharp
// Добавить статическую панель (только одна на менеджер)
public class HUDPanel : StaticUIPanel
{
    public override Transform MoneyTarget => _moneyIcon.transform;
}

// Зарегистрировать и получить ссылку
UIManager.Instance.AddStaticPanel(_hudPanelPrefab);
var panel = UIManager.Instance.GetStaticPanel as HUDPanel;
```

---

## 8. События жизненного цикла экрана

```csharp
var viewer = UIManager.Instance.AddItem(_shopPopUpPrefab);

viewer.OnInitializeCompleteEvent += () => { /* экран инициализирован */ };
viewer.OnShowCompleteEvent       += () => { /* анимация показа завершена */ };
viewer.OnHideStartEvent          += () => { /* начало анимации скрытия */ };
viewer.OnHideCompleteEvent       += () => { /* экран уничтожен */ };
viewer.OnFocusEvent              += hasFocus => { /* фокус изменился */ };

viewer.Show();
```

---

## 9. ThrottleButtonManager (защита от двойного клика)

Статический класс. Уже используется X-кнопкой подложки в `UIViewer`. Блокирует повторные клики на
`ThrottleDelay` секунд (по умолчанию 0.5) — ключом служит вызывающий объект, а не общий на все кнопки
флаг, так что клик по одной кнопке не блокирует остальные.

```csharp
void OnButtonClick()
{
    if (ThrottleButtonManager.IsBusyFor(this)) return;
    ThrottleButtonManager.SetBusy(this);
    // ... обработка клика
}
```

Изменить задержку:
```csharp
ThrottleButtonManager.ThrottleDelay = 1.0f;
```

---

## 10. UIConfig — настройка

Изменяй до первого обращения к `UIManager.Instance`:

```csharp
UIConfig.HUD                 = "HUD";          // имя GameObject с HUD
UIConfig.CAMERA_NAME         = "UICamera";     // имя Camera объекта
UIConfig.IS_CAMERA_SPACE     = true;           // ScreenSpaceCamera режим
UIConfig.VISUALISATION_TIME  = 0.5f;           // длительность переходов
UIConfig.MIN_DEFAULT_SORT_ORDER = 100;         // базовый sort order
UIConfig.MIN_UNDER_SORT_ORDER   = 0;           // sort order для UnderAll
```

---

## 11. Создание кастомной анимации перехода

```csharp
using com.Modules.UIModule;
using DG.Tweening;
using UnityEngine;

public class ScaleTransition : TransitionBase
{
    public override void Init(GameObject content)
    {
        base.Init(content);
        SetScalePosition(Vector3.zero, Vector3.zero);
        SetSizeDelta(Vector2.one);
        SetOffset(Vector2.zero, Vector2.zero);
        InsertCGroup(0f);
    }

    public override Tweener DOTransition(UITransitionType trType)
    {
        switch (trType)
        {
            case UITransitionType.Show:
                CGroup.DOFade(1f, UIConfig.VISUALISATION_TIME).Play();
                return Content.transform.DOScale(Vector3.one, UIConfig.VISUALISATION_TIME)
                              .SetEase(Ease.OutBack).Play();

            case UITransitionType.Hide:
                CGroup.DOFade(0f, UIConfig.VISUALISATION_TIME).Play();
                return Content.transform.DOScale(Vector3.zero, UIConfig.VISUALISATION_TIME)
                              .SetEase(Ease.InBack).Play();

            default:
                return null;
        }
    }
}

// Подключить к экрану
public class MyPopUp : BasePopUp
{
    protected override Type TransitionType => typeof(ScaleTransition);
}
```

---

## Быстрый пример: полный попап

```csharp
using com.Modules.UIModule;
using System;
using UnityEngine;
using UnityEngine.UI;

public class ConfirmPopUp : BasePopUp
{
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;

    private Action _onConfirm;

    public ConfirmPopUp SetCallback(Action onConfirm)
    {
        _onConfirm = onConfirm;
        return this;
    }

    private void Start()
    {
        _confirmButton.onClick.AddListener(() =>
        {
            _onConfirm?.Invoke();
            UIManager.Instance.DestroyItem(this);
        });

        _cancelButton.onClick.AddListener(() => UIManager.Instance.DestroyItem(this));
    }
}

// Использование:
public class SomeController : MonoBehaviour
{
    [SerializeField] private ConfirmPopUp _confirmPopUpPrefab;

    public void AskConfirm()
    {
        var popup = UIManager.Instance.AddItem(_confirmPopUpPrefab) as ConfirmPopUp;
        popup?.SetCallback(() => Debug.Log("Confirmed!"));
        popup?.Show();
    }
}
```
