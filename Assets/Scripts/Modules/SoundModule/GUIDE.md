# SoundModule — Руководство по использованию

**Namespace:** `com.Modules.SoundModule`

---

## Структура модуля

```
SoundModule/
├── Config/
│   ├── SoundBank.cs            — ScriptableObject: клипы, общие для всех сцен
│   ├── UISoundKeys.cs          — имена клипов интерфейса
│   └── SoundConfig.cs          — глобальные константы (громкость, пути, флаги mute)
├── Controllers/
│   └── SoundController.cs      — MonoBehaviour для регистрации клипов в сцене
├── Enums/
│   ├── InterruptionType.cs     — enum прерывания (зарезервирован)
│   └── SongType.cs             — Music / SFX
├── Pool/
│   └── SoundAudioPool.cs       — пул AudioSource'ов (переиспользование вместо Create/Destroy)
├── Tasks/
│   ├── PlayClip.cs             — обёртка для управления одиночным звуком
│   └── PlayList.cs             — список AudioClip'ов с поиском по имени
├── IPlayList.cs                — интерфейс плейлиста
├── ISoundManager.cs            — публичный контракт менеджера
├── SoundEntry.cs               — struct трекинга активного звука
└── SoundManager.cs             — главный менеджер (Singleton)
```

Интерфейс зовёт звуки по именам из `Config/UISoundKeys.cs` — см. раздел 12.

---

## 1. Установка в сцену

### Вариант A — автоматический (рекомендуется)

`SoundManager` создаётся автоматически при первом обращении к `SoundManager.Instance`.  
Объект помечается `DontDestroyOnLoad`.

### Вариант B — ручной

1. Создай пустой GameObject на сцене.
2. Добавь компонент `SoundManager`.
3. В поле **AudioMixer** назначь свой `AudioMixer` (или оставь пустым — загрузится `Resources/GameAM`).
4. Настрой **PoolSize** (сколько AudioSource'ов создаётся заранее, по умолчанию 16).

---

## 2. Регистрация клипов (`SoundController`)

Клипы должны быть добавлены в плейлист до вызова `PlayMusic`/`PlaySFX` по имени.
`SoundController` делает это автоматически при старте своей сцены.

```
GameObject (в сцене)
└── SoundController
     ├── Sound Manager   → необязательно; пусто = SoundManager.Instance
     ├── Клипы этой сцены
     │    ├── Sfx Clips    → перетащи AudioClip'ы SFX
     │    └── Music Clips  → перетащи AudioClip'ы музыки
     ├── Shared Banks    → SoundBank'и с общими на всю игру клипами (раздел 2.2)
     └── Load Once       → клипы сцены не привязываются к ней и переживают её выгрузку
```

У компонента execution order **-100**: клипы попадают в плейлист раньше, чем отработают
`Start()` тех, кто просит звук по имени (`StartGameController`, `LevelController`).
Без этого порядок `Start()` не определён и трек через раз не находился бы.

> **Дубликат `SoundManager` в сцене — это нормально.** Объект `SoundManager` обычно копируют
> из сцены в сцену вместе с висящим на нём `SoundController`. Переживший сцены синглтон один,
> поэтому лишний менеджер убирает сам себя — но **только свой компонент**, а не объект: иначе
> вместе с объектом уходил бы и `SoundController`, его `Start()` не выполнялся бы, и клипы
> сцены никогда не попадали бы в плейлист (играло бы то, что осталось от предыдущей сцены).
> Настройки лишнего менеджера (`AudioMixer`, `PoolSize`) при этом игнорируются — работают
> настройки того менеджера, который поднялся первым.

### 2.1. Клипы принадлежат сцене

Плейлист один на всю игру, а сцены грузятся аддитивно и накладываются друг на друга:
уровень + текущая комната, а на переходах ещё и Preloader либо сразу две комнаты. Поэтому
у каждой сцены свой набор звуков, и наборы могут пересекаться по именам — у каждого уровня
спокойно может быть своя `name_2`.

Правила разрешения имени:

1. **Клипы регистрируются от имени своей сцены** (`Add(clip, scene)`), и поиск идёт от самой
   свежей регистрации к самой старой. Значит клип только что загруженной сцены **перекрывает**
   одноимённый клип предыдущей.
2. **Клипы уходят вместе со сценой** — двумя путями сразу: `OnDisable` своего
   `SoundController` снимает ровно свои регистрации, а `SoundManager` по `sceneUnloaded`
   вычищает всё, что осталось от выгруженной сцены (страховка на случай, если объект
   контроллера выключили или уничтожили раньше).
3. Одну и ту же `AudioClip` могут зарегистрировать несколько сцен — записи раздельные,
   и выгрузка одной не забирает клип у другой, которая ещё жива.
4. **Два слоя приоритета.** Клипы без владельца — общие банки (раздел 2.2), `Load Once`,
   регистрация из кода — образуют нижний слой. Их смотрят только если ни одна загруженная
   сцена не принесла клип с таким именем. Порядок регистрации между слоями роли не играет:
   звук сцены перекрывает общий всегда.

> Из-за пункта 1 имена клипов **не уникальны**. Тот, кто держится за конкретную дорожку
> (например `LevelController` — за текущую тему), должен хранить `AudioClip`, а не строку:
> разрешать имя заново нужно после каждой смены сцены. Внутри `SoundManager` проверка
> «этот трек уже играет?» тоже идёт по ассету, иначе новый уровень продолжил бы играть
> одноимённую дорожку предыдущего.


### 2.2. Общие клипы: `SoundBank`

Звуки и музыка, нужные не одной сцене, а везде (щелчки интерфейса, универсальные удары,
сквозная тема), выносятся в ассет **`SoundBank`**:

**Create → Sound Module → Sound Bank**

```
SoundBank (ScriptableObject)
├── Music Clips → музыка, доступная на всех сценах
└── Sfx Clips   → звуки, доступные на всех сценах
```

Готовый банк кладётся в поле **Shared Banks** сценового `SoundController`. Его клипы:

- регистрируются **навсегда** — выгрузка сцены их не забирает, `OnDisable` их не снимает,
  галка `Load Once` на них не влияет;
- **не дублируются** при повторной регистрации, поэтому один и тот же банк можно спокойно
  прописать сразу в нескольких сценах (и это рекомендуемый способ: тогда сцену можно
  запустить из редактора в одиночку и звук на месте);
- лежат в **нижнем слое приоритета**: при совпадении имён играет клип загруженной сцены,
  а банк остаётся запасным вариантом.

Внутри одного банка имена должны быть уникальны — поиск идёт по имени, и до второго
одноимённого клипа он не дойдёт никогда. `SoundBank` предупреждает об этом в редакторе.

Из кода то же самое:

```csharp
SoundManager.Instance.RegisterSharedBank(myBank);
```

Что выбрать:

| Клип нужен... | Куда класть |
|---|---|
| только на этой сцене | Sfx Clips / Music Clips контроллера сцены |
| на всех сценах | `SoundBank` → Shared Banks |
| на всех сценах, но набор собирается прямо в сцене | Load Once (тот же нижний слой, но без переиспользуемого ассета) |

---

## 3. Музыка

```csharp
using com.Modules.SoundModule;

var sm = SoundManager.Instance;

// Играть по имени (клип должен быть в MusicPlaylist через SoundController)
sm.PlayMusic("MainTheme");
sm.PlayMusic("MainTheme", loop: true, persistent: true); // не останавливать при смене сцены
sm.PlayMusic("MainTheme", volume: 0.5f, loop: true);

// Играть напрямую по AudioClip
sm.PlayMusic(myAudioClip, volume: 0.8f, loop: true);

// Пауза / возобновление конкретного трека
sm.PauseMusic("MainTheme");
sm.ResumeMusic("MainTheme");

// Остановка
sm.StopMusic("MainTheme");
sm.StopAllMusic();

// Плавное изменение громкости (DOTween)
sm.FadeMusicVolume("MainTheme", targetVolume: 0f, duration: 2f);

// Завести трек с нуля громкости и плавно вывести на MusicVolume.
// Если трек уже играет (в том числе затухает) — вернёт его на полную громкость, не перезапуская.
sm.PlayMusicFadeIn("MainTheme", duration: 0.75f, loop: true, persistent: true);

// Увести в тишину и освободить источник
sm.FadeOutMusic("MainTheme", duration: 0.75f);
sm.FadeOutAllMusic(duration: 0.75f);          // всю играющую музыку разом

// Проверка
bool playing = sm.IsMusicPlaying("MainTheme");
```

### Адресация по ассету, а не по имени

Имена клипов между сценами повторяются, и версия по имени снимет/найдёт первый попавшийся
одноимённый. Там, где на руках есть сам ассет, надёжнее адресоваться им:

```csharp
sm.StopMusic(myAudioClip);
sm.FadeOutMusic(myAudioClip, duration: 0.75f);
bool playing = sm.IsMusicPlaying(myAudioClip);
```

### Снимок музыки: подменить тему и вернуть как было

`CaptureMusic()` отдаёт то, что играет прямо сейчас (клип + `loop` + `persistent`) — ровно
столько, чтобы позже завести всё заново тем же самым. Нужно тем, кто подменяет музыку
временно: катсцена, бой, фидбек.

```csharp
List<MusicState> before = sm.CaptureMusic();   // запомнили

sm.FadeOutAllMusic(0.5f);
sm.PlayMusicFadeIn("BattleTheme", 0.5f);

// ... бой закончился — возвращаем ровно то, что играло
sm.FadeOutMusic(battleClip, 0.5f);
foreach (MusicState state in before)
    if (state.Clip != null)   // клип мог уехать вместе с выгруженной сценой
        sm.PlayMusicFadeIn(state.Clip, 0.5f, state.Loop, state.Persistent);
```

Готовый фидбек на этом же механизме — `MFeedbackMusic` (меню `Audio/Music` у `MFeedback`):
играет свою тему на `Play()` и возвращает предыдущую на `Stop()`.

> Фейды идут по unscaled-времени: музыка корректно переключается и на `Time.timeScale == 0`
> (пауза, экран смерти).

### Смена темы одной парой вызовов

```csharp
sm.FadeOutAllMusic(0.75f);                                  // старая тема уходит
sm.PlayMusicFadeIn("BattleTheme", 0.75f, persistent: true); // новая поднимается
```

Где в игре стоят такие переключения — см. раздел 11.

> **Примечание.** Если трек с таким именем уже играет — `PlayMusic` его не перезапустит.  
> Чтобы перезапустить — сначала вызови `StopMusic`, потом `PlayMusic`.

---

## 4. SFX

```csharp
// Играть по имени (клип должен быть в SFXPlaylist)
AudioSource src = sm.PlaySFX("Explosion");
AudioSource src = sm.PlaySFX("Explosion", volume: 0.7f);
AudioSource src = sm.PlaySFX("Loop_Engine", loop: true);

// Играть по AudioClip напрямую
AudioSource src = sm.PlaySFX(myClip);
AudioSource src = sm.PlaySFX(myClip, volume: 1f, loop: false);

// One-shot — не возвращает AudioSource, автоматически возвращается в пул
sm.PlaySFXOneShot("ButtonClick");

// Остановить конкретный SFX (через AudioSource, полученный при воспроизведении)
sm.StopSFX(src);
```

> `PlaySFX` возвращает `AudioSource` из пула. Сохрани его, если нужно остановить звук вручную (актуально для зациклённых SFX).

---

## 5. Глобальное управление

```csharp
// Стоп / пауза / возобновление всего
sm.StopAllSounds();
sm.PauseAllSounds();
sm.ResumeAllSounds();

// Mute отдельных треков
sm.MuteMusic(true);
sm.MuteSound(true);
sm.MuteAll(muteMusic: true, muteSound: true);

// Громкость (применяется ко всем активным источникам)
sm.SetMusicVolume(0.3f);
sm.SetSoundVolume(0.6f);

// Текущая громкость
float mv = sm.MusicVolume;
float sv = sm.SFXVolume;

// Состояние mute
bool musicMuted = sm.IsMuteMusic;
bool sfxMuted   = sm.IsMuteSfx;
```

### 5.1. Тишина на время катсцены

У видео своя звуковая дорожка, поэтому музыка и эффекты игры на время катсцены замолкают.
Делает это `SilenceScope()` — ref-counted область по образцу `HudVisibilityManager.HideScope()`:

```csharp
using (_hudVisibility.HideScope())
using (SoundManager.Instance.SilenceScope())
{
    // ... проигрывание видео ...
}
```

Пока область жива:

| | Поведение |
|---|---|
| Всё играющее | ставится на паузу и продолжится с того же места |
| Новые SFX (`PlaySFX`, `PlaySFXOneShot`) | **не запускаются** — это разовые события, копить их незачем |
| Новая музыка (`PlayMusic*`) | заводится, но сразу на паузе, и зазвучит после снятия |

Музыка не отбрасывается намеренно: это состояние, а не событие. Если под катсцену случится
смена темы (добили последнего врага, умер игрок), после неё должна играть уже новая тема,
а не тишина.

`ResumeAllSounds()` при активной тишине ничего не делает — включая тот вызов, что делает сам
`SoundManager` на возврате фокуса окна. Иначе alt-tab посреди катсцены вернул бы музыку
поверх видео.

Область именно `using`, а не пара вызовов: катсцену могут оборвать (скип, выгрузка сцены,
остановка корутины), Unity диспозит итератор — и звук вернётся сам, без утечки тишины.
Вложенные области считаются: снимает тишину только закрытие последней.

Сейчас область стоит в `CutsceneController.PlayCutscene()` — это весь путь видео-катсцены
(сцена `Cutscene`, `TaskCutscene`). Сюжетные проезды камеры (`ColumnCutscene`) идут внутри
уровня и звук не глушат — там он как раз нужен.

---

## 6. Ручная регистрация клипов (без SoundController)

```csharp
// Без владельца — клип живёт до конца сессии
sm.SFXPlaylist.Add(myClip);
sm.MusicPlaylist.Add(myMusicClip);

// От имени сцены — уйдёт вместе с её выгрузкой и перекроет одноимённые клипы,
// зарегистрированные раньше
sm.SFXPlaylist.Add(myClip, gameObject.scene);

// Поиск по точному имени: из одноимённых вернётся клип самой свежей сцены
AudioClip found = sm.SFXPlaylist.FindByName("Explosion");

// Поиск по ближайшему имени (расстояние Левенштейна — fallback)
AudioClip closest = sm.SFXPlaylist.FindClosestByName("xplosion");

// Удаление
sm.SFXPlaylist.Remove(myClip);                      // все регистрации этого клипа
sm.SFXPlaylist.Remove(myClip, gameObject.scene);    // только регистрацию этой сцены
sm.SFXPlaylist.RemoveScene(gameObject.scene);       // все клипы сцены
```

---

## 7. Настройки по умолчанию (`SoundConfig`)

Изменяй до инициализации `SoundManager` (например, в `Awake` стартового загрузчика):

```csharp
SoundConfig.MUSIC_VOLUME = 0.4f;   // громкость музыки по умолчанию
SoundConfig.SFX_VOLUME   = 0.6f;   // громкость SFX по умолчанию
SoundConfig.FADE_TIME    = 0.5f;   // время фейда (используется в FadeMusicVolume)
SoundConfig.POOL_SIZE    = 24;     // размер пула (читается в Awake менеджера)
SoundConfig.MUTE_MUSIC   = false;
SoundConfig.MUTE_SFX     = false;
```

---

## 8. Пул AudioSource'ов (SoundAudioPool)

Пул создаётся автоматически в `Awake` менеджера.  
Все звуки берут `AudioSource` из пула, а не создают новый GameObject.  
После окончания звука `AudioSource` деактивируется и возвращается в пул.

**Параметры на компоненте `SoundManager`:**

| Поле | По умолчанию | Описание |
|---|---|---|
| `PoolSize` | 16 | Количество AudioSource'ов при старте |
| `PoolCanExpand` | true | Создавать новые источники, если пул исчерпан |

Если `PoolCanExpand = false` и пул заполнен — звук не воспроизведётся, в консоль придёт `LogError`.

---

## 9. Поведение при смене сцены

**Плейлисты**

- Клипы выгруженной сцены удаляются из плейлиста — и по `OnDisable` её `SoundController`,
  и по `sceneUnloaded` в `SoundManager`. Так поиск по имени всегда отдаёт звук загруженной
  сцены, а не оставшийся от предыдущей.
- Клипы с `Load Once` (зарегистрированные без владельца) остаются.
- Пока две сцены загружены одновременно (переход между комнатами, аддитивная загрузка
  уровня поверх Preloader), одноимённые клипы обеих лежат в плейлисте — выигрывает та
  регистрация, что свежее, то есть только что загруженная сцена.

**Играющие звуки**

- Non-persistent звуки, которые завершились или потеряли источник, очищаются автоматически.
- Persistent звуки (`PlayMusic(..., persistent: true)`) продолжают играть. Музыка уровня
  переживает смену комнат именно так.
- Уже играющий трек продолжает звучать, даже если его клип ушёл из плейлиста вместе со
  сценой: `AudioSource` держит ассет. Остановить его можно как обычно — по имени
  (`StopMusic`) или разом (`StopAllMusic` / `FadeOutAllMusic`).

---

## 10. Пауза приложения

`SoundManager` автоматически реагирует на `OnApplicationPause` и `OnApplicationFocus`:  
- Потеря фокуса / пауза → `PauseAllSounds()`  
- Возврат → `ResumeAllSounds()`

Переопределять это поведение не нужно.

---

## 11. Музыка игры: где стоят вызовы

Отдельного менеджера музыки нет — темы переключают те классы, которые и так владеют
соответствующей фазой игры, вызывая `SoundManager` напрямую.

| Тема | Клип (заглушка) | Кто заводит |
|---|---|---|
| Главное меню | `name_1` | `StartGameController.PlayMenuMusic()` (поле **Menu Music**) |
| Обычная игра, луп | `name_2` | `LevelController.PlayLevelMusic()` (поле **Gameplay Music**) |
| Боёвка | `name_3` | там же, поле **Combat Music** |
| Смерть игрока | `name_4` | там же, поле **Death Music** |
| Затухание в 0 перед `Preloader` | — | `SaveManager.OnSaveSlotSelected()` |
| Пауза на время видео-катсцены | — | `CutsceneController.PlayCutscene()`, см. раздел 5.1 |

Имена клипов сериализованы в инспекторе этих компонентов — код при замене треков
трогать не нужно. Пустое поле = тему не переключать.

**Как узнаётся боёвка.** Точки спавна (`RoomEnemySpawnPoint`, `RoomEnemyWavePoint`)
шлют `CombatStateSignal { SourceId, InCombat }` из
`BaseSpawnPoint.ReportCombatStarted/ReportCombatEnded`; боссы — штатные
`BossSpawnSignal` / `BossDestroyedSignal`. `LevelController` держит список открытых
источников: боевая тема играет, пока он не пуст; закрылся последний — возвращается
обычная тема уровня.

**Смена темы** — той самой парой из раздела 3:

```csharp
var sound = SoundManager.Instance;

// Имя разрешаем в клип текущего плейлиста и сравниваем именно клипы (см. раздел 2)
AudioClip clip = sound.MusicPlaylist.FindByName(clipName);
if (clip == null || clip == _currentMusic) return;
_currentMusic = clip;

sound.FadeOutAllMusic(SoundConfig.FADE_TIME);
sound.PlayMusicFadeIn(clip, SoundConfig.FADE_TIME, loop: true, persistent: true);
```

`LevelController` переспрашивает тему после каждой смены комнаты: если у новой комнаты
своя дорожка под тем же именем — она подхватится, если клип разрешился в тот же самый —
музыка играет дальше без разрыва.

Клипы обязаны лежать в **Music Clips** сценового `SoundController`. Его execution order
`-100`: клипы попадают в плейлист раньше, чем `Start()` тех, кто просит музыку по имени.

---

## 12. Звуки интерфейса (`UISoundKeys`)

Отдельной обёртки нет — интерфейс зовёт менеджер напрямую, как и весь остальной код:

```csharp
SoundManager.Instance.PlaySFXOneShot(UISoundKeys.Submit);
```

`PlaySFXOneShot` молча выходит при пустом имени (`""`/`null` — это штатная настройка
«без звука») и при отсутствии клипа в `SFXPlaylist`. Поэтому расставленные вызовы не шумят
в консоль, пока клипы не назначены. Выключить интерфейсные звуки целиком — общим
`sm.MuteSound(true)` из раздела 5.

Где вызовы уже стоят:

| Действие | Клип |
|---|---|
| Перевод выделения на кнопку | `ui_focus` (поле Focus Sound на `NavigableButton`) |
| Нажатие кнопки | `ui_submit` (поле Submit Sound на `NavigableButton`) |
| Открытие / закрытие окна | `ui_panel_open` / `ui_panel_close` (`UIViewer`) |
| Переключение вкладки | `ui_tab_switch` (`UINavigationController`) |
| Слайдер настроек | `ui_slider_change` (`SliderItem`) |
| Переключение значения ◀ ▶ | `ui_value_change` (`EnumItem`) |
| Удаление слота сохранения | `ui_delete` (`UILoadPanel`) |
| Действие недоступно / дроп отклонён | `ui_denied` |
| Взять / положить предмет в инвентаре | `ui_item_pick` / `ui_item_drop` |

У `NavigableButton` звуки сериализованы: конкретной кнопке можно поставить свой клип,
очистить поле (тишина) или снять галку **Use Sounds**. Окну — переопределить
`ShowSound` / `HideSound` (так сделано в `UICutscenePanel`: катсцена открывается молча).

---

## Быстрый пример: кнопка со звуком

```csharp
using com.Modules.SoundModule;
using UnityEngine;
using UnityEngine.UI;

public class SoundButton : MonoBehaviour
{
    [SerializeField] private Button _button;

    private void Awake()
    {
        _button.onClick.AddListener(() =>
            SoundManager.Instance.PlaySFXOneShot(SoundConfig.DEFAULT_BTN_CLICK));
    }
}
```

## Быстрый пример: менеджер уровня

```csharp
using com.Modules.SoundModule;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    private AudioSource _ambienceSource;

    private void Start()
    {
        var sm = SoundManager.Instance;
        sm.PlayMusic("Level1_Theme", loop: true);
        _ambienceSource = sm.PlaySFX("Ambience_Wind", loop: true);
    }

    public void OnLevelComplete()
    {
        var sm = SoundManager.Instance;
        sm.StopAllMusic();
        sm.StopSFX(_ambienceSource);
        sm.PlaySFX("Victory_Jingle");
    }
}
```
