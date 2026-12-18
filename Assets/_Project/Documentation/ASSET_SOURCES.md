# Источники ассетов

## Environment Starter Pack (собственная процедурная генерация)

Автор: Таваров Рамазон Сафаралиевич
Источник: собственный учебный набор для лабораторной работы №2, сгенерирован скриптом `Assets/Editor/Lab2Setup.cs` в проекте ArenaSurvival-Lab2
Лицензия: собственная работа автора, ограничений на использование и распространение нет
Дата получения: 18.12.2026
Изменения: созданы процедурные текстуры (Base Color и Normal Map), собственные mesh-ассеты для скал, ящиков, колонн и стеновых модулей, URP-материалы и Terrain Layers

**Важно:** сторонние ассеты из Asset Store в работе не использовались. Поэтому лицензионных ограничений на распространение в открытом репозитории нет — весь набор создан в проекте и принадлежит автору.

## Текстуры Terrain

| Имя | Назначение | Тип | Источник |
|---|---|---|---|
| `T_Grass_BaseColor.png` | Основной цвет травы | Base Color | Собственная процедурная генерация |
| `T_Grass_Normal.png` | Неровности травы | Normal Map | Собственная процедурная генерация |
| `T_Dirt_BaseColor.png` | Основной цвет земли | Base Color | Собственная процедурная генерация |
| `T_Dirt_Normal.png` | Неровности земли | Normal Map | Собственная процедурная генерация |
| `T_Rock_BaseColor.png` | Основной цвет камня | Base Color | Собственная процедурная генерация |
| `T_Rock_Normal.png` | Неровности камня | Normal Map | Собственная процедурная генерация |
| `T_Path_BaseColor.png` | Основной цвет дороги | Base Color | Собственная процедурная генерация |
| `T_Path_Normal.png` | Неровности дороги | Normal Map | Собственная процедурная генерация |

## Текстуры окружения

| Имя | Назначение | Тип | Источник |
|---|---|---|---|
| `T_Crate_BaseColor.png` | Основной цвет ящика | Base Color | Собственная процедурная генерация |
| `T_Crate_Normal.png` | Неровности дерева | Normal Map | Собственная процедурная генерация |
| `T_Rock_BaseColor.png` | Основной цвет скал | Base Color | Собственная процедурная генерация |
| `T_Rock_Normal.png` | Неровности скал | Normal Map | Собственная процедурная генерация |

## Модели

| Имя | Назначение | Формат | Источник |
|---|---|---|---|
| `SM_Rock_01.asset`, `SM_Rock_02.asset`, `SM_Rock_03.asset` | Скалы разного размера | Mesh asset | Собственная процедурная генерация |
| `SM_Crate_01.asset` | Ящик 1×1×1 | Mesh asset | Собственная процедурная генерация |
| `SM_Pillar_01.asset` | Колонна 0,76×2,8 | Mesh asset | Собственная процедурная генерация |
| `SM_Wall_Module_01.asset`, `SM_Wall_Module_02.asset` | Стеновые модули | Mesh asset | Собственная процедурная генерация |
| `SM_TreeTrunk_01.asset` | Ствол для декораций | Mesh asset | Собственная процедурная генерация |

## Материалы

`M_Rock`, `M_Crate`, `M_ModularWall`, `M_Pillar`, `M_Rock_Mossy`, `M_Terrain`, `M_DecorGrass`, `M_DecorLeaf` — URP-материалы (Universal Render Pipeline/Lit, Terrain/Lit), созданы в проекте.

## Префабы

- Модульные: `PF_ModularWall_Straight`, `PF_ModularWall_Corner`, `PF_ModularPillar`, `PF_ModularArch`, `PF_ModularOutpost`, `PF_ModularOutpost_Variant`.
- Крупные объекты: `PF_Rock_Base`, `PF_Rock_Large`, `PF_Crate_Base`, `PF_Rock_Mossy` (Prefab Variant).
- Декорации: `PF_GrassSmall`, `PF_SmallRock_Decor`.

## Terrain

`TD_Arena_Main.asset`, `TL_Grass.terrainlayer`, `TL_Dirt.terrainlayer`, `TL_Rock.terrainlayer`, `TL_Path.terrainlayer` — созданы в проекте ArenaSurvival-Lab2.

## Нельзя использовать

- платные ассеты без разрешения правообладателя;
- модели с неизвестной лицензией;
- ресурсы, скачанные из случайных источников без указания автора;
- ассеты, распространение исходников которых запрещено;
- материалы из чужого студенческого проекта.

## Laboratory 3 — интерактивные объекты и состояния

Автор: Таваров Рамазон Сафаралиевич  
Источник: собственные процедурные визуальные элементы проекта `ArenaSurvival-Lab3`  
Лицензия: собственная работа автора, ограничений на использование и распространение нет  
Дата создания: 18.12.2026

Сторонние ассеты из Asset Store в Laboratory 3 не использовались. Префабы `PF_StatefulDoor` и `PF_StatefulBeacon` собраны из стандартных Unity-примитивов (Cube, Sphere, Cylinder, Point Light) и собственных URP-материалов.

### Материалы Laboratory 3

| Имя | Назначение | Источник |
|---|---|---|
| `M_DoorFrame` | Рама двери | Собственный URP-материал |
| `M_DoorLeaf` | Полотно двери (`ClosedVisual`, `OpenVisual`) | Собственный URP-материал |
| `M_DoorAccent` | Акцентные полосы двери | Собственный URP-материал |
| `M_DoorLockedIndicator` | Красный emissive-индикатор `LockedIndicator` | Собственный URP-материал |
| `M_BeaconBase` | Основание и стойка маяка | Собственный URP-материал |
| `M_BeaconActive` | Активное состояние маяка | Собственный URP-материал |
| `M_BeaconBroken` | Сломанное состояние маяка | Собственный URP-материал |
| `M_ZoneGuide` | Маршрутные полосы интерактивной зоны | Собственный URP-материал |

### Префабы Laboratory 3

- `PF_StatefulDoor` — дверь с состояниями `Locked`, `Closed`, `Open`.
- `PF_StatefulBeacon` — маяк с состояниями `Inactive`, `Active`, `Broken`.

Оба префаба созданы в проекте и используют только стандартные Unity-примитивы и собственные материалы. Ссылки на источники из Asset Store отсутствуют.
