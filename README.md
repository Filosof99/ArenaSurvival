# Arena Survival — Laboratory 3

Учебный проект по дисциплине «Игровой движок Unity (C#)», лабораторная работа №3: C#-компоненты с ограниченной ответственностью, Assembly Definitions, enum-состояния, интерфейсы, C# events, подписка и отписка от событий.

## Environment

Unity Editor: 6000.3.24f1 LTS  
Render Pipeline: Universal Render Pipeline (17.3.0)  
Input: Input System (1.20.0)  
Target Platform: Windows x64

Проект создан копированием проекта Laboratory_2 (`D:\UnityProjects\ArenaSurvival-Lab2`) в новую папку `D:\UnityProjects\ArenaSurvival-Lab3` без изменения исходной папки Laboratory_2. Публикация в GitHub не выполнялась (по условию работы).

## Controls (учебное управление состояниями)

| Клавиша | Действие |
|---:|---|
| 1 | Unlock двери |
| 2 | Open / Close двери |
| 3 | Lock двери |
| 4 | Activate / Deactivate маяка |
| 5 | Break маяка |
| 6 | Repair маяка |

Основное управление Player: WASD — движение, Left Shift — ускорение, Space — прыжок, Mouse — осмотр, Escape — освободить курсор, Left Mouse Button — повторно захватить курсор.

## Состав Laboratory 3

### Assembly Definition

`Assets/_Project/Scripts/Gameplay/ArenaSurvival.Gameplay.asmdef` — сборка `ArenaSurvival.Gameplay` со ссылками на `ArenaSurvival.Core` и `Unity.InputSystem`.

### Скрипты

- `Assets/_Project/Scripts/Gameplay/Core/IStateful.cs` — общий интерфейс `IStateful` (свойство `CurrentStateName`).
- `Assets/_Project/Scripts/Gameplay/Door/DoorState.cs`, `StatefulDoor.cs` — enum `DoorState` (`Locked`, `Closed`, `Open`), компонент `StatefulDoor` с событием `StateChanged`, правилами переходов и обновлением визуально-логических объектов `ClosedVisual`, `OpenVisual`, `LockedIndicator`.
- `Assets/_Project/Scripts/Gameplay/Beacon/BeaconState.cs`, `StatefulBeacon.cs` — enum `BeaconState` (`Inactive`, `Active`, `Broken`), компонент `StatefulBeacon` с событием `StateChanged`, управлением `beaconLight` и объектами `ActiveVisual`, `BrokenVisual`.
- `Assets/_Project/Scripts/Gameplay/Views/DoorStateConsoleView.cs`, `BeaconStateConsoleView.cs` — диагностические подписчики: подписка в `OnEnable`, отписка в `OnDisable`, вывод изменений в Console.
- `Assets/_Project/Scripts/Gameplay/Debug/StateDemoController.cs` — временный учебный контроллер состояний клавиатурой через Input System.

### Префабы и сцена

- `Assets/_Project/Prefabs/Interactive/PF_StatefulDoor.prefab`
- `Assets/_Project/Prefabs/Interactive/PF_StatefulBeacon.prefab`
- Сцена `Assets/_Project/Scenes/Arena_01.unity`:
  - `Gameplay/InteractiveObjects/StatefulDoor_01` — установлена вместо декоративной арки `Arch_RouteEntry` (арка удалена из сцены) непосредственно в проёме западных ворот арены: позиция `-10; -0.04; -3`, разворот `Y=90°`. Рама двери расширена до 4 м и полностью заполняет проём; полотно полноразмерное (высота 3,2 м) и точно прилегает к стойкам и верхней балке — без щелей и зазоров. В состояниях `Locked` и `Closed` дверь перекрывает единственный вход в арену, при `Open` створка уходит внутрь арены, открывая проход.
  - `Gameplay/InteractiveObjects/StatefulBeacon_01` — сигнальный маяк у подхода к воротам арены (`-11.8; terrain; -5.9`), служит навигационным ориентиром и подсветкой зоны входа.
  - `Gameplay/StateDemoController` — временное управление состояниями клавишами 1–6.
  - `Environment/InteractiveZone` — 5 маршрутных полос к западным воротам арены и 2 источника подсветки ворот (`ZoneLight_Approach`, `ZoneLight_Gate`).

### Материалы

URP-материалы в `Assets/_Project/Art/Materials`: `M_DoorFrame`, `M_DoorLeaf`, `M_DoorAccent`, `M_DoorLockedIndicator`, `M_BeaconBase`, `M_BeaconActive`, `M_BeaconBroken`, `M_ZoneGuide`.

## Проверки

- Компиляция без ошибок; сборка `ArenaSurvival.Gameplay` ссылается только на `ArenaSurvival.Core` и `Unity.InputSystem`.
- Автоматическая проверка Play Mode: начальные состояния, все допустимые и запрещённые переходы `Door`/`Beacon`, визуал, событие `StateChanged`, `OnEnable`/`OnDisable` подписчиков и отсутствие ошибок Console — пройдены.
- Окружение Laboratory_2 (Terrain, Terrain Layers, модульные конструкции, Player и PlayerFallRespawner) сохранено.

## Author

ФИО: Таваров Рамазон Сафаралиевич  
Группа: VБДИ-302рки