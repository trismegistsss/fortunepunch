# Задача для Codex: недостающая графика FortunePunch

## Роль и результат
Ты рисуешь UI-графику для мобильной портретной игры FortunePunch (слот-дуэли героев, референс 1080×1920)
через `image_gen` с `transparent_background=true`. Нужны отдельные PNG по списку ниже.
Код, сцены, префабы и существующие картинки не меняй. Ничего не коммить.

## Стиль
Рисованный комикс из книги сказок: толстый тёмный контур, диагональная штриховка, матовая бумажная фактура,
медовые золотые ободки; основные цвета — фиолетовый, лайм, пергамент, тёмное дерево.
Без глянцевого 3D, фотореализма и неона. Оригинальный дизайн, без чужих персонажей и логотипов.

Перед генерацией посмотри и прикладывай как референсы:
- `Assets/Art/FortunePunch/UIWindows/daily/owl.png` (персонаж и штриховка)
- `Assets/Art/FortunePunch/UIWindows/shop/royal-coin-chest.png` (предметы)
- `Assets/Art/FortunePunch/UIWindows/common/*` (кнопки, рамки)
- `Assets/Art/FortunePunch/BattleUI/*` и `BattleUI/prompts.json`
- `Captures/InkRedesign/ink-battle-active.png`, `ink-lobby-final.png` (общий вид)

## Правила файлов
- Никаких букв, цифр и подписей в картинках: тексты добавляет игра.
- Прозрачный фон, объект по центру, поля около 4%, без тени на подложке.
- Иконки 512×512; крупные предметы и сундуки 768×768; баннеры 1024×512; полосы и плашки 1024×256.
- Одна серия — один ракурс, свет слева сверху и одинаковый масштаб объекта.
- Имена в kebab-case, как в списке. Папка: `Assets/Art/FortunePunch/UIWindows/<группа>/`.
- В каждой папке `README.md` (что где используется) и `prompts.json` (точные запросы).

## Уже есть, не рисовать
Монеты и паки монет, закрытый сундук, дневной и недельный сундуки, зелье (`daily/potion.png`), песочные часы,
рамки редкостей, звёзды, значки лиг bronze/silver/gold/diamond/legend, медали, кнопки, лента заголовка,
бумажный фон попапа, кружки шагов и квадраты раундов, символы барабана.

## Приоритет 1. Валюты и бой
**gems/** (`gem.png` из `tasks` плоский и не совпадает по стилю, поэтому рисуем заново)
- `gem-icon` — фиолетовый огранённый кристалл для счётчиков, читается в 48 px
- `gem-pack-1` … `gem-pack-6` — горсть, кучка, мешочек, шкатулка, сундучок, гора кристаллов
- `gem-exchange` — монета и кристалл с круговой стрелкой
- `gem-ad-reward` — кристалл и значок видео

**recovery/**
- `tired-badge` — значок «герой отдыхает» (спящий колпак и подушка, без букв)
- `ring-empty`, `ring-fill` — круговой индикатор восстановления (одинаковая геометрия)
- `instant-heal` — зелье с искрой и кристаллом
- `potion-bundle` — три зелья

**boosters/** — 12 круглых иконок
`hummer-down`, `precision-strike`, `shockwave`, `teleport`, `multiplier`, `twin-blast`, `chaos-sweep`,
`lightning-strike`, `color-cascade`, `power-spark`, `gem-forge`, `power-crystal`
- плюс `meter-empty`, `meter-fill`, `activate-button-off`, `activate-button-on`

**perks/** — 10 квадратных иконок
`hammer`, `shuffle`, `strength-boost`, `lucky-strike`, `hold-reel`, `shield`, `power-surge`,
`double-damage`, `color-merge`, `instant-recharge`
- `card-common`, `card-rare`, `card-epic`, `card-legendary` — рамки карточек перков
- `slot-empty`, `slot-locked` — ячейки выбора

**reels/**
- `reel-hold-overlay`, `reel-target-highlight`, `reel-wild-glow`, `reroll-arrow`

**stats/**
- `attack`, `armor`, `crit`, `trophy-delta-up`, `trophy-delta-down`

## Приоритет 2. Награды и герои
**chests/**
- `hero-closed`, `hero-open` (сине-золотой); `gladiator-closed`, `gladiator-open` (красно-золотой);
  `champion-closed`, `champion-open` (фиолетово-золотой)
- `champion-fragment-1`, `-2`, `-3` — три части, складывающиеся в сундук
- `open-burst` — вспышка открытия

**cards/**
- `hero-card-bronze`, `-silver`, `-gold`, `-diamond`, `-legend` — рубашка карты с силуэтом героя
- `xp-basic`, `xp-advanced`, `xp-premium` — материалы опыта (свиток, книга, фолиант)

**leagues/** — в стиле имеющихся значков лиг
- `league-rookie`, `league-platinum`, `league-master`, `league-champion`

**trophyroad/**
- `path-segment-empty`, `path-segment-fill` (стыкуются по вертикали)
- `node-locked`, `node-current`, `node-claimed`, `league-gate`, `you-marker`

**wheel/**
- `wheel-disc` — 12 равных пустых секторов фиолетового и лаймового цвета (награды накладывает игра)
- `wheel-rim`, `wheel-pointer`, `wheel-hub`

**offers/** — баннеры без текста, слева свободное место под надпись
- `welcome-pack`, `new-player`, `league-bronze`, `league-silver`, `league-gold`, `league-platinum`

## Приоритет 3. Интерфейс и обучение
**settings/** — `sound-on`, `sound-off`, `music-on`, `music-off`, `language`, `privacy`, `restore`, `help`

**emotes/** — 8 эмоций совы: `laugh`, `angry`, `cry`, `wow`, `cool`, `sleepy`, `gg`, `taunt`

**tutorial/**
- `owl-greet`, `owl-point-left`, `owl-point-down`, `owl-cheer`, `owl-think` — та же сова, что в `daily/owl.png`
- `finger-pointer`, `speech-bubble` (растягиваемый, 9-slice)

**common/**
- `notification-dot`, `new-ribbon`, `info-button`, `plus-button`

## Проверка перед сдачей
1. Все файлы из списка созданы, имена совпадают.
2. У каждого прозрачные углы (альфа 0), нет букв и цифр, нет обрезанных краёв.
3. Иконки различимы в размере 96 px; `gem-icon` — в 48 px.
4. Парные состояния (empty/fill, off/on, closed/open) совпадают по геометрии.
5. Сделай `contact-sheet.png` по каждой группе в `Captures/ArtReview/` и напиши, что не получилось.
