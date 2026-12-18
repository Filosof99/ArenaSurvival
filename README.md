# Arena Survival

Учебный проект по дисциплине «Игровой движок Unity (C#)».

## Environment

Unity Editor: 6000.3.24f1 LTS  
Render Pipeline: Universal Render Pipeline  
Input: Input System  
Target Platform: Windows x64

## Controls

WASD — движение  
Left Shift — ускорение  
Space — прыжок  
Mouse — осмотр  
Escape — освободить курсор  
Left Mouse Button — повторно захватить курсор

## Лабораторная работа №2 — окружение уровня

Копия проекта после Laboratory_1, расширенная в рабочей ветке `lab/3d-02-environment`.

### Состав окружения

- `Environment/Terrain_Main` — ландшафт 100×100, высота 20, Terrain Collider, ассет `Settings/Terrain/TD_Arena_Main.asset`.
- `Terrain Layers`: `TL_Grass`, `TL_Dirt`, `TL_Rock`, `TL_Path` (Base Color и Normal Map, Tile Size).
- `Environment/Paths` — ориентиры и тропа от стартовой зоны к арене.
- `Environment/ModularStructures` — модульная конструкция `PF_ModularOutpost` и её вариант `PF_ModularOutpost_Variant`.
- `Environment/Props` — крупные скалы, `PF_Rock_Mossy` (Prefab Variant) и ящики с Rigidbody.
- `Environment/Decorations` — мелкие камни и кусты без коллайдеров.
- `PlayerFallRespawner` на `PF_FirstPersonPlayer`: Fall Threshold Y = -10, Safe Height Offset = 0.2.

### Материалы и модели

URP-материалы: `M_Rock`, `M_Crate`, `M_ModularWall`, `M_Pillar`, `M_Rock_Mossy`, `M_Terrain`, `M_DecorGrass`, `M_DecorLeaf`.  
Собственные mesh-ассеты и процедурные текстуры созданы скриптом `Assets/Editor/Lab2Setup.cs`; сторонние ассеты не использовались. Источники: `Assets/_Project/Documentation/ASSET_SOURCES.md`.

### Особенности сборки

- Тестовая сцена `Arena_Environment_Test` не требуется: сцена `Arena_01` проверена в Play Mode.
- Публикация в GitHub не выполнялась по условию задания; изменения зафиксированы локально.

## Author

ФИО: Таваров Рамазон Сафаралиевич  
Группа: VБДИ-302рки
