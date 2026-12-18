# TASK 026 — Подбор PBR-текстур для Forgotten Shore

Дата: 2026-12-18. Unity 6000.3.30f1, URP 17.3.0. Ветка `feature/fallen-guard`, HEAD `6586822`. Commit не делался.

Сцена берега, её геометрия, координаты, коллайдеры, NavMesh, камера, свет, Volume, бой и Build Settings не менялись. Существующие материалы берега не удалялись и на сцену не назначались. `Prototype_Arena` не открывался. Незакоммиченные маяк и горизонт не трогались.

Коллекция лежит в `Assets/_Project/Art/Textures/Environment/OnlineLibrary/`. Реестр лицензий: `ASSET_LICENSES.md` в той же папке. Сравнение — отдельная сцена `Assets/_Project/Scenes/TextureLibrary_Preview.unity`. В Build Settings её нет. Единственная включённая сцена по-прежнему `Assets/Scenes/Prototype_Arena.unity`.

## Откуда бралось

Смотрел Poly Haven, ambientCG, Share Textures и 3dtextures.me.

Скачаны только материалы Poly Haven. Лицензия всего каталога — CC0: коммерция разрешена, атрибуция не обязательна, правку можно, подписка не нужна. Текст: https://polyhaven.com/license

Отбор шёл по превью, не по названию. Отсекались тёплый каньон, белёсая «кладка», плоский красный камень и меловые плиты. Брался холодный или хотя бы нейтральный камень с живым рельефом. Ярких и стилизованных карт в отобранном наборе нет.

Разрешение скачивания — 2K. Так уже лежат текстуры берега, и тестовые площадки 2×2 м больше не требуют. У источника те же материалы есть в 4K и выше без аккаунта. 4K имеет смысл добрать позже только для героя скалы, не для каждого набора.

У каждого скачанного материала карты одного размера, 2048×2048: albedo, normal (`nor_gl`, OpenGL — тот вариант, который ждёт Unity), roughness, AO, height. Metallic нет: камень диэлектрик, отдельная карта металла не нужна.

## 1. Найденные материалы

Девять наборов. Папки `Rocks/`, `Ground/`, `Stone/`, `Misc/` оставлены пустыми: подходящие карты легли в `Cliffs/`, `Gravel/`, `Ruins/` и `Moss/`.

| Материал | Зачем | Папка |
| --- | --- | --- |
| Dark Rock | тёмная трещиноватая скала, ближе всего к базальту | `Cliffs/DarkRock/` |
| Rock Face 03 | грубый слоистый утёс, самый сильный рельеф | `Cliffs/RockFace03/` |
| Seaside Rock | мелкое зерно прибрежного камня | `Cliffs/SeasideRock/` |
| Lichen Rock | слоистый камень с лишайником | `Cliffs/LichenRock/` |
| Gray Rocks | серая осыпь и каменистая тропа | `Gravel/GrayRocks/` |
| Rocky Trail | гравий с землёй, теплее берега | `Gravel/RockyTrail/` |
| Dry Riverbed Rock | крупные трещиноватые блоки | `Ruins/DryRiverbedRock/` |
| Stone Wall 02 | тёсаная кладка, плоский рельеф | `Ruins/StoneWall02/` |
| Mossy Rock | камень со мхом | `Moss/MossyRock/` |

Уже на берегу и повторно не качались: Rock Boulder Dry, Rock Boulder Cracked, Dry River Pebbles. У них нет AO и height.

## 2. Страницы источников

- Dark Rock — Amal Kumar — https://polyhaven.com/a/dark_rock
- Rock Face 03 — Dario Barresi, Rico Cilliers — https://polyhaven.com/a/rock_face_03
- Seaside Rock — Dimitrios Savva — https://polyhaven.com/a/seaside_rock
- Lichen Rock — Rico Cilliers — https://polyhaven.com/a/lichen_rock
- Gray Rocks — Dimitrios Savva — https://polyhaven.com/a/gray_rocks
- Rocky Trail — Amal Kumar — https://polyhaven.com/a/rocky_trail
- Stone Wall 02 — Charlotte Baglioni, Dario Barresi — https://polyhaven.com/a/stone_wall_02
- Dry Riverbed Rock — Amal Kumar — https://polyhaven.com/a/dry_riverbed_rock
- Mossy Rock — Rob Tuytel — https://polyhaven.com/a/mossy_rock

## 3. Лицензии

Все девять: CC0. Коммерческое использование в игре разрешено. Атрибуция не требуется. Изменение разрешено. Подробности и авторы — в `ASSET_LICENSES.md`.

ambientCG тоже CC0 (https://docs.ambientcg.com/license/), но файлы оттуда не брались: без аккаунта отдаётся 1K, а 2K и 4K просят отдельный доступ. Дубли в 1K не качал.

## 4. Разрешение и карты

Скачано 2K JPG. На сайте у Dark Rock, Seaside, Lichen, Gray Rocks, Rocky Trail, Stone Wall и Mossy Rock потолок 8K. У Rock Face 03 и Dry Riverbed Rock потолок 16K.

Карты в папке материала:

- `*_diff_2k.jpg` — albedo, sRGB
- `*_nor_gl_2k.jpg` — normal, импорт как Normal Map
- `*_rough_2k.jpg` — roughness, linear
- `*_ao_2k.jpg` — AO, linear
- `*_disp_2k.jpg` — height, linear, в материал не подключена
- `*_smooth_2k.png` — производная для URP, не из библиотеки

Размеры карт одного материала совпадают: все 2048×2048. Это проверялось при сборке материалов.

## 5. Превью

Один и тот же свет на всех площадках: направленный, 5600 K, интенсивность 1.05, поворот (28°, 148°, 0), сила тени 0.82, трёхцветный ambient как у берега. Туман выключен, чтобы сравнение не замыливалось. Это копия чисел света, не правка света берега. Грейд берега на эту сцену не переносился.

Площадка 2×2 м, тайлинг 1: один тайл равен 2 м. Вертикаль — стена, плита перед ней — тот же материал на горизонтали.

Скалы:

![Скалы](Shots/task026-tex-cliffs.png)

Тропа и осыпь:

![Тропа](Shots/task026-tex-path.png)

Руины:

![Руины](Shots/task026-tex-ruins.png)

Мох:

![Мох](Shots/task026-tex-moss.png)

Смотреть в редакторе: открыть `TextureLibrary_Preview`. Объекты подписаны. Берег при этом не меняется.

## 6. Что брать на скалы

**Dark Rock** — основной кандидат. Тёмный, трещины читаются, блик не пластиковый. На горизонтали он почти чёрный: на плоском полу берега уйдёт в дыру, на утёсе и шпиле нормаль его вытащит. Не заменять им всю землю.

**Seaside Rock** — холодное мелкое зерно, ближе всего по цвету к текущему туману. Рельеф слабый и ровный, как шум. Годится вторым слоем или дальней скалой, не героем.

**Rock Face 03** — лучший рельеф в наборе: слои, сколы, неоднородность. Цвет заметно теплее берега, рыжий. На весь утёс его класть не стоит, иначе склон станет другим биомом. Имеет смысл на освещённом южном скате или как редкая вставка.

**Lichen Rock** — слои есть, лишайник холодный, но в альбедо много ржавого. Только пятнами, не сплошняком.

Отдельной карты «размытого морем утёса» с крупными выемками в отобранном нет. Seaside Rock — зерно, не эрозия.

## 7. Что брать на тропу

**Gray Rocks** — основной кандидат на осыпь и обочину. Серый, камни разного размера, на тайле 2 м читаются как щебень под ногой, не как валуны. Мелкие зелёные точки есть, они не спорят с берегом. Если растянуть тем же тайлом, что утёс (около 4.6 м), камни станут булыжниками. Для тропы держать около 1.5–2 м на тайл.

**Rocky Trail** — гравий в земле, масштаб хороший, но цвет песочный. На холодной тропе даст тёплую ленту. Оставить в библиотеке как вариант грунта, не как замену нынешней гальки, пока цвет не согласован.

Галька `dry_river_pebbles` уже в проекте. Второй такой набор не качал.

## 8. Что брать на руины

**Dry Riverbed Rock** — основные блоки. Крупные швы, сколы, серо-коричневый, не белый. На тайле 2 м блок примерно полметра: для стен у костра это правдоподобный курс. Не растягивать один тайл на всю стену.

**Stone Wall 02** — ровная тёсаная кладка, светлее и площе. На кадре пол темнее стены из-за угла солнца, сам камень бежевый. Для тёмных руин слаб. Годится, если позже понадобится более ровная кладка, не как первый выбор.

По-настоящему тёмного «средневекового» камня в отобранном нет. Оба руинных набора теплее тумана.

**Mossy Rock** — мох оливковый, не кислотный, трещины на месте, блика нет. Класть на основание стен и северные пятна, не на весь утёс.

## 9. Что не подошло

Смотрел превью и не скачивал:

- **Cliff Side** — слоистый, но это оранжевый каньон. Для берега слишком тёплый и насыщенный. https://polyhaven.com/a/cliff_side
- **Medieval Blocks 06** — по имени кладка, по виду белая крошка, почти штукатурка. https://polyhaven.com/a/medieval_blocks_06
- **Rock Face** — плоский красно-коричневый, рельеф слабее, чем у Rock Face 03. https://polyhaven.com/a/rock_face
- **Rocks Ground 06** — меловые плиты и крупный масштаб, не тропа. https://polyhaven.com/a/rocks_ground_06
- **Rock Wall 02** — мутный лишайник. Ту же роль чище закрывают Lichen Rock и Mossy Rock. https://polyhaven.com/a/rock_wall_02

Влажного камня с настоящим глянцем не брал: у отобранных roughness высокий, на площадке поверхности матовые. Отдельной сухой почвы и отдельной тёмной земли тоже нет. Ближе всего к земле Rocky Trail, и он тёплый.

Share Textures и 3dtextures.me в работу не шли: лицензия не подтверждена. Список в `ASSET_LICENSES.md`, раздел «Не использовать до проверки».

## 10. Скачанные файлы

45 JPG с Poly Haven и 9 производных PNG. Оригинальные имена сохранены.

- `Cliffs/DarkRock/` — `dark_rock_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `dark_rock_smooth_2k.png`
- `Cliffs/RockFace03/` — `rock_face_03_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `rock_face_03_smooth_2k.png`
- `Cliffs/SeasideRock/` — `seaside_rock_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `seaside_rock_smooth_2k.png`
- `Cliffs/LichenRock/` — `lichen_rock_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `lichen_rock_smooth_2k.png`
- `Gravel/GrayRocks/` — `gray_rocks_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `gray_rocks_smooth_2k.png`
- `Gravel/RockyTrail/` — `rocky_trail_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `rocky_trail_smooth_2k.png`
- `Ruins/DryRiverbedRock/` — `dry_riverbed_rock_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `dry_riverbed_rock_smooth_2k.png`
- `Ruins/StoneWall02/` — `stone_wall_02_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `stone_wall_02_smooth_2k.png`
- `Moss/MossyRock/` — `mossy_rock_{diff,nor_gl,rough,ao,disp}_2k.jpg`, `mossy_rock_smooth_2k.png`

## 11. Материалы Unity

URP Lit, по одному на набор, без дублей. Папка `OnlineLibrary/Materials/`:

- `M_DarkRock`
- `M_RockFace03`
- `M_SeasideRock`
- `M_LichenRock`
- `M_GrayRocks`
- `M_RockyTrail`
- `M_DryRiverbedRock`
- `M_StoneWall02`
- `M_MossyRock`

Как подключено:

- Base Map — albedo, sRGB.
- Normal Map — `nor_gl`, тип импорта Normal Map, не фиолетовый шум.
- Smoothness — альфа производной карты. В RGB ноль, поэтому металл не появляется. Канал smoothness — metallic alpha. Множитель `_Smoothness` равен 1, карта не делится пополам. На кадрах блика-пластика нет.
- AO — карта occlusion, сила 1.
- Height в материал не входит. У URP Lit нет displacement. Файлы лежат для следующего шейдера, поверхность ими сейчас не выдавливается.
- Тайлинг 1 на всех картах материала.

Шейдер берега `ShoreTriplanar` на этих материалах не используется.

## 12. Как внедрять дальше

На берег пока не назначать. Сначала выбрать из пятёрки ниже.

Когда будет согласие, пробовать на копии материала и на куске поверхности, не заменой всей локации:

- Утёс и шпили: Dark Rock, тайл около 3–4 м, чтобы трещины не стали мелкой сеткой. Seaside Rock — только дальняя или вторая скала.
- Тропа и осыпь: Gray Rocks, тайл 1.5–2 м. Текущую гальку арены не трогать, пока эта не сравнена рядом с ней.
- Стены у костра: Dry Riverbed Rock, тайл около 2 м, по размеру курса.
- Мох: Mossy Rock пятнами у основания, не на весь склон.
- Rock Face 03 и Rocky Trail держать в резерве из-за тёплого цвета.
- 4K качать только если Dark Rock станет героем крупного плана. Остальным 2K хватает.
- Height подключать только в шейдере, который умеет displacement. В Lit её нет.
- Свет, Volume, геометрию и текущие материалы берега в том шаге по-прежнему не переписывать разом.

## ТОП-5 для Forgotten Shore

1. **Dark Rock** — тёмная скала утёса и шпилей.
2. **Gray Rocks** — осыпь и каменная тропа.
3. **Dry Riverbed Rock** — блоки руин.
4. **Seaside Rock** — холодное зерно, чтобы рядом с нынешним валуном был второй серый, не рыжий.
5. **Mossy Rock** — мох на камне, локально.

Rock Face 03 в пятёрку не вошёл: рельеф сильнее всех, цвет для этого берега слишком тёплый.
