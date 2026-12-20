# Источники ассетов

Все ассеты проекта созданы автором самостоятельно в учебных проектах ArenaSurvival. Сторонние ассеты из Asset Store и материалы других студентов не использовались. Лицензия: собственная работа автора, ограничений на использование и распространение нет.

## Базовое окружение Laboratory_2

Процедурные текстуры (Base Color и Normal Map), собственные mesh-ассеты, URP-материалы, Terrain Layers и префабы окружения созданы скриптом `Assets/Editor/Lab2Setup.cs` в проекте-основе `ArenaSurvival-Lab2` и используются в Laboratory_3.

- Материалы: `M_Rock`, `M_Crate`, `M_ModularWall`, `M_Pillar`, `M_Rock_Mossy`, `M_Terrain`, `M_DecorGrass`, `M_DecorLeaf`.
- Terrain: `TD_Arena_Main.asset`, `TL_Grass`, `TL_Dirt`, `TL_Rock`, `TL_Path`.
- Префабы: `PF_ModularWall_Straight`, `PF_ModularWall_Corner`, `PF_ModularPillar`, `PF_ModularArch`, `PF_ModularOutpost`, `PF_ModularOutpost_Variant`, `PF_Rock_Base`, `PF_Rock_Large`, `PF_Crate_Base`, `PF_Rock_Mossy`, `PF_GrassSmall`, `PF_SmallRock_Decor`.

## Laboratory_3 — интерактивные объекты

Префабы `PF_StatefulDoor` и `PF_StatefulBeacon` собраны из стандартных Unity-примитивов (Cube, Sphere, Cylinder, Point Light) и собственных URP-материалов.

- Материалы: `M_DoorFrame`, `M_DoorLeaf`, `M_DoorAccent`, `M_DoorLockedIndicator`, `M_BeaconBase`, `M_BeaconActive`, `M_BeaconBroken`, `M_ZoneGuide`.
- Визуальные и интерактивные элементы размещены в сцене `Assets/_Project/Scenes/Arena_01.unity`.
