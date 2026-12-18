# Online Library — лицензии

Дата сбора: 2026-12-18. Все скачанные карты — Poly Haven, лицензия CC0 1.0.

Страница лицензии: https://polyhaven.com/license

- Коммерческое использование: да, включая игру.
- Атрибуция: не обязательна. Имена авторов записаны ниже.
- Изменение: разрешено.
- Подписка для скачивания: не нужна. На странице материала есть 1K–8K или 16K. В проект взято 2K.

Скачаны карты одного материала и одного размера, 2048×2048: `diff` (albedo), `nor_gl` (normal, OpenGL), `rough`, `ao`, `disp` (height). Имена файлов оставлены как у источника, чтобы карты одного материала не разъехались.

Файл `*_smooth_2k.png` — не скачанная карта. Это локальная производная: в альфу записана гладкость `1 − roughness`, в RGB ноль (диэлектрик). Она нужна URP Lit, который читает smoothness, а не roughness. Исходный `*_rough_2k.jpg` сохранён рядом.

Рендеры-примеры на сайте Poly Haven лицензией CC0 не покрываются. В документации лежат собственные кадры из Unity, не эти рендеры.

## Скачанные материалы

| Материал | Автор | Страница | Папка | Разрешение |
| --- | --- | --- | --- | --- |
| Dark Rock | Amal Kumar | https://polyhaven.com/a/dark_rock | `Cliffs/DarkRock/` | 2K (на сайте до 8K) |
| Rock Face 03 | Dario Barresi (съёмка), Rico Cilliers (обработка) | https://polyhaven.com/a/rock_face_03 | `Cliffs/RockFace03/` | 2K (на сайте до 16K) |
| Seaside Rock | Dimitrios Savva | https://polyhaven.com/a/seaside_rock | `Cliffs/SeasideRock/` | 2K (на сайте до 8K) |
| Lichen Rock | Rico Cilliers | https://polyhaven.com/a/lichen_rock | `Cliffs/LichenRock/` | 2K (на сайте до 8K) |
| Gray Rocks | Dimitrios Savva | https://polyhaven.com/a/gray_rocks | `Gravel/GrayRocks/` | 2K (на сайте до 8K) |
| Rocky Trail | Amal Kumar | https://polyhaven.com/a/rocky_trail | `Gravel/RockyTrail/` | 2K (на сайте до 8K) |
| Stone Wall 02 | Charlotte Baglioni (съёмка), Dario Barresi (обработка) | https://polyhaven.com/a/stone_wall_02 | `Ruins/StoneWall02/` | 2K (на сайте до 8K) |
| Dry Riverbed Rock | Amal Kumar | https://polyhaven.com/a/dry_riverbed_rock | `Ruins/DryRiverbedRock/` | 2K (на сайте до 16K) |
| Mossy Rock | Rob Tuytel | https://polyhaven.com/a/mossy_rock | `Moss/MossyRock/` | 2K (на сайте до 8K) |

У каждого из девяти есть карты: albedo, normal, roughness, AO, height, плюс производная smoothness.

## Небо, 2026-12-18

HDR 2K, только небо, без земли в кадре. Средняя яркость кадра как у прежнего градиента: exposure 0.26, tint прежний. Слои читаются шейдером `LayeredSky`. Прежний безоблачный Kloofendal Overcast (Pure Sky) остаётся в папке, на материал больше не назначен.

| Материал | Автор | Страница | Файл |
| --- | --- | --- | --- |
| Snow Field (Pure Sky) | Sergej Majboroda (съёмка), Jarod Guest (правка неба) | https://polyhaven.com/a/snow_field_puresky | `ForgottenShore/Textures/Sky/snow_field_puresky_2k.hdr` |

## Уже были в проекте, повторно не скачивались

Эти три набора уже стоят на Forgotten Shore. У них albedo, normal и roughness 2K. AO и height нет. Лицензия та же, CC0, Poly Haven.

| Материал | Автор | Страница |
| --- | --- | --- |
| Rock Boulder Dry | Dimitrios Savva (съёмка), Rico Cilliers (обработка) | https://polyhaven.com/a/rock_boulder_dry |
| Rock Boulder Cracked | Dimitrios Savva (съёмка), Dario Barresi (обработка) | https://polyhaven.com/a/rock_boulder_cracked |
| Dry River Pebbles | Amal Kumar | https://polyhaven.com/a/dry_river_pebbles |

## Не использовать до проверки

Лицензия не подтверждена отдельным текстом на материал. Файлы не скачивались.

- **Share Textures** (https://www.sharetextures.com/). На главной написано, что контент copyright-free и годится для коммерческих работ. Страница `/license` отвечает 404. Именованной лицензии (CC0 или иной) и лицензии на конкретный материал нет.
- **3dtextures.me** (https://3dtextures.me/). В записях материалы названы бесплатными, юридического текста лицензии и условий коммерческого использования на просмотренных страницах нет.

## Лагерь у костра, 2026-12-18

Тоже Poly Haven, CC0. Модели скачаны в 1K glTF, текстуры палатки и коры — jpg 1K. Полные сосны Pine Tree 01 и Fir Tree 01 не брались: сырой буфер одной модели больше 400 МБ.

| Материал | Автор | Страница | Папка |
| --- | --- | --- | --- |
| Stone Fire Pit | Sebastian Platen | https://polyhaven.com/a/stone_fire_pit | `Camp/stone_fire_pit/` |
| Grass Medium 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/grass_medium_01 | `Camp/grass_medium_01/` |
| Grass Medium 02 | Rico Cilliers | https://polyhaven.com/a/grass_medium_02 | `Camp/grass_medium_02/` |
| Fern 02 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fern_02 | `Camp/fern_02/` |
| Pine Sapling Small | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/pine_sapling_small | `Camp/pine_sapling_small/` |
| Fir Sapling | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fir_sapling | `Camp/fir_sapling/` |
| Shrub 01 | Rico Cilliers | https://polyhaven.com/a/shrub_01 | `Camp/shrub_01/` |
| Rough Linen | colormass, Rico Cilliers | https://polyhaven.com/a/rough_linen | `Camp/Textures/rough_linen/` |
| Pine Bark | Dimitrios Savva | https://polyhaven.com/a/pine_bark | `Camp/Textures/pine_bark/` |

Огонь — своя карта `Camp/Flame/flame.png` и шейдер `CampfireFlame`. У Poly Haven нет анимации пламени. Утварь у точки спавна — отдельные модели 1K, не атласы.

Палатки — сетки Kenney Nature Kit 2.1 (CC0), не плоскости. Ткань на них — Cotton Jersey, жерди — Rough Wood. Файлы: `Camp/Kenney/`. Дрова в кольце — скан Dead Tree Trunk, два экземпляра. Цилиндры Log_A и Log_B скрыты.

| Материал | Автор | Страница | Папка |
| --- | --- | --- | --- |
| Cotton Jersey | colormass, Rico Cilliers | https://polyhaven.com/a/cotton_jersey | `Camp/Textures/cotton_jersey/` |
| Rough Wood | Rob Tuytel | https://polyhaven.com/a/rough_wood | `Camp/Textures/rough_wood/` |
| Wooden Crate 01 | James Ray Cock | https://polyhaven.com/a/wooden_crate_01 | `Camp/wooden_crate_01/` |
| Wooden Bucket 02 | James Ray Cock | https://polyhaven.com/a/wooden_bucket_02 | `Camp/wooden_bucket_02/` |
| Wooden Axe | Ulan Cabanilla | https://polyhaven.com/a/wooden_axe | `Camp/wooden_axe/` |
| Wooden Stool 01 | Kuutti Siitonen | https://polyhaven.com/a/wooden_stool_01 | `Camp/wooden_stool_01/` |
| Wicker Basket 01 | Kuutti Siitonen | https://polyhaven.com/a/wicker_basket_01 | `Camp/wicker_basket_01/` |
| Wooden Bowl 01 | Oliver Harries | https://polyhaven.com/a/wooden_bowl_01 | `Camp/wooden_bowl_01/` |
| Folding Wooden Stool | Ulan Cabanilla | https://polyhaven.com/a/folding_wooden_stool | `Camp/folding_wooden_stool/` |
| Wooden Lantern 01 | James Ray Cock | https://polyhaven.com/a/wooden_lantern_01 | `Camp/wooden_lantern_01/` |
| Brass Pot 01 | Rico Cilliers | https://polyhaven.com/a/brass_pot_01 | `Camp/brass_pot_01/` |
| Dead Tree Trunk | Rob Tuytel | https://polyhaven.com/a/dead_tree_trunk | `Camp/dead_tree_trunk/` |
| Tent Detailed Open, Tent Detailed Closed, Tent Small Open | Kenney | https://kenney.nl/assets/nature-kit | `Camp/Kenney/` |

Сканированные валуны на склоне, 2026-12-18. Только картинка, без коллайдера. 1K glTF.

| Материал | Автор | Страница | Папка |
| --- | --- | --- | --- |
| Boulder 01 | Rico Cilliers | https://polyhaven.com/a/boulder_01 | `Rocks/Scanned/boulder_01/` |
| Rock 09 | Jenelle van Heerden | https://polyhaven.com/a/rock_09 | `Rocks/Scanned/rock_09/` |
| Namaqualand Boulder 02 | Greg Zaal, Rico Cilliers | https://polyhaven.com/a/namaqualand_boulder_02 | `Rocks/Scanned/namaqualand_boulder_02/` |
| Stone 01 | Dario Barresi, Rico Cilliers | https://polyhaven.com/a/stone_01 | `Rocks/Scanned/stone_01/` |

## Нижний берег, 2026-12-18

Poly Haven, CC0. 1K glTF в `ForgottenShore/Wilds/`. Только картинка, без коллайдеров, группа `Thickets` вне `Environment`.

| Материал | Автор | Страница | Папка |
| --- | --- | --- | --- |
| Shrub 02 | Rico Cilliers | https://polyhaven.com/a/shrub_02 | `Wilds/shrub_02/` |
| Dead Tree Trunk 02 | Jenelle van Heerden, Rico Cilliers | https://polyhaven.com/a/dead_tree_trunk_02 | `Wilds/dead_tree_trunk_02/` |
| Tree Stump 01 | Rob Tuytel | https://polyhaven.com/a/tree_stump_01 | `Wilds/tree_stump_01/` |
| Dry Branches Medium 01 | Rico Cilliers | https://polyhaven.com/a/dry_branches_medium_01 | `Wilds/dry_branches_medium_01/` |
| Rock Moss Set 01 | Kless Gyzen | https://polyhaven.com/a/rock_moss_set_01 | `Wilds/rock_moss_set_01/` |
| Rock Moss Set 02 | Kless Gyzen | https://polyhaven.com/a/rock_moss_set_02 | `Wilds/rock_moss_set_02/` |
| Coast Rocks 01 | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/coast_rocks_01 | `Wilds/coast_rocks_01/` |
| Mountainside | Dario Barresi, Rico Cilliers | https://polyhaven.com/a/mountainside | `Wilds/mountainside/` |

Mountainside стоит сегментами вдоль четырёх стенок острова (группа `CoastCliffs`, без коллайдеров).

## ambientCG

Лицензия подтверждена: все ассеты CC0, коммерция разрешена, атрибуция не нужна, изменение разрешено. Текст: https://docs.ambientcg.com/license/

Ничего не скачано. Свободная выдача без аккаунта ограничена 1K, более высокие разрешения просят активацию доступа. 1K-дубли уже отобранных скал не брались. Конкретные материалы ambientCG по превью не отбирались.
