using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using ArenaSurvival.Gameplay.Contacts;
using ArenaSurvival.Gameplay.Interaction;
using ArenaSurvival.Gameplay.PhysicsLab;
using ArenaSurvival.Gameplay.Scenes;
using ArenaSurvival.Player;

public sealed class Lab7RaycastSceneFlowTests
{
    private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";
    private const string ArenaPath = "Assets/_Project/Scenes/Arena_01.unity";

    [UnityTest]
    public IEnumerator BuildProfiles_MainMenuFirst_ArenaSecond()
    {
#if UNITY_EDITOR
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        Assert.GreaterOrEqual(scenes.Length, 2, "В Build Profiles должно быть минимум 2 сцены");
        Assert.AreEqual(MainMenuPath, scenes[0].path, "MainMenu должна быть первой сценой");
        Assert.IsTrue(scenes[0].enabled, "MainMenu выключена в Build Profiles");
        Assert.AreEqual(ArenaPath, scenes[1].path, "Arena_01 должна быть второй сценой");
        Assert.IsTrue(scenes[1].enabled, "Arena_01 выключена в Build Profiles");
        Debug.Log("[Lab7Test] BUILD PROFILES OK");
#endif
        yield return null;
    }

    [UnityTest]
    public IEnumerator MainMenu_OfficialUI_AndSceneNavigationSetup()
    {
        yield return LoadScene(MainMenuPath, "MainMenu");
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

        Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, "В MainMenu должна быть одна камера");
        Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, "В MainMenu должен быть один AudioListener");
        Assert.AreEqual(1, Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, "В MainMenu должен быть один EventSystem");
        Assert.IsNull(GameObject.Find("PlayerSpawner"), "В MainMenu не должно быть PlayerSpawner");
        Assert.IsNull(GameObject.Find("PF_FirstPersonPlayer"), "В MainMenu не должно быть игрока");

        GameObject canvasGo = GameObject.Find("Canvas");
        Assert.NotNull(canvasGo, "Canvas не найден");
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        Assert.NotNull(canvas, "На Canvas нет компонента Canvas");
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode, "Canvas должен быть Screen Space - Overlay");
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        Assert.NotNull(scaler, "На Canvas нет CanvasScaler");
        Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
        Assert.AreEqual(new Vector2(1280f, 720f), scaler.referenceResolution);
        Assert.AreEqual(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, scaler.screenMatchMode);
        Assert.AreEqual(0.5f, scaler.matchWidthOrHeight, 0.001f);
        Assert.NotNull(canvasGo.GetComponent<GraphicRaycaster>(), "На Canvas нет GraphicRaycaster");

        TextMeshProUGUI title = RequireTmp("Canvas/Title");
        Assert.AreEqual("ARENA SURVIVAL", title.text);
        Assert.AreEqual(42f, title.fontSize, 0.01f);
        AssertCenteredRect(title.rectTransform, new Vector2(0f, 105f), new Vector2(540f, 64f));

        TextMeshProUGUI subtitle = RequireTmp("Canvas/Subtitle");
        Assert.AreEqual("LAB 7", subtitle.text);
        Assert.IsNull(GameObject.Find("Canvas/TopStatus"), "Лишняя верхняя строка не должна оставаться в меню");
        Assert.IsNull(GameObject.Find("Canvas/Footer"), "Лишняя нижняя строка не должна оставаться в меню");
        Assert.IsNull(GameObject.Find("Canvas/PanelMetaLeft"), "Лишняя подпись LABORATORY 7 не должна оставаться в меню");
        Assert.IsNull(GameObject.Find("Canvas/PanelMetaRight"), "Лишняя подпись SECTOR 01 не должна оставаться в меню");

        GameObject mainContent = GameObject.Find("Canvas/MainMenuContent");
        Assert.NotNull(mainContent, "MainMenuContent не найден");
        Assert.IsTrue(mainContent.activeSelf, "Стартовый экран Main Menu должен быть активен");

        Button button = RequireButton("Canvas/MainMenuContent/StartButton");
        AssertCenteredRect(button.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(240f, 64f));
        TextMeshProUGUI buttonText = RequireTmp("Canvas/MainMenuContent/StartButton/Text");
        Assert.AreEqual("START", buttonText.text);
        Assert.AreEqual(24f, buttonText.fontSize, 0.01f);

        TextMeshProUGUI controls = RequireTmp("Canvas/Controls");
        Assert.AreEqual("E: levers\nF: signal panel\nM: main menu", controls.GetParsedText());
        Assert.AreEqual(17f, controls.fontSize, 0.01f);
        AssertCenteredRect(controls.rectTransform, new Vector2(6f, -103f), new Vector2(150f, 86f));
        Assert.IsNull(GameObject.Find("Canvas/Tab_MainMenu"));
        Assert.IsNull(GameObject.Find("Canvas/LevelsPanel"));
        Assert.IsNull(GameObject.Find("Canvas/SettingsPanel"));

        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        Assert.NotNull(eventSystem);
        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        Assert.NotNull(inputModule, "На EventSystem нет InputSystemUIInputModule");
        Assert.IsNull(eventSystem.GetComponent<StandaloneInputModule>(), "В MainMenu не должен использоваться StandaloneInputModule");
        Assert.NotNull(inputModule.actionsAsset, "У InputSystemUIInputModule не назначен Actions Asset");

        SceneNavigation navigation = Object.FindFirstObjectByType<SceneNavigation>();
        Assert.NotNull(navigation, "SceneNavigation не найден в MainMenu");
        Assert.AreEqual("SceneNavigation", navigation.gameObject.name);
        Assert.AreEqual("MainMenu", GetPrivateField<string>(navigation, "menuScene"));
        Assert.AreEqual("Arena_01", GetPrivateField<string>(navigation, "arenaScene"));
        Assert.IsFalse(GetPrivateField<bool>(navigation, "listenForMenuKey"));

        Assert.GreaterOrEqual(button.onClick.GetPersistentEventCount(), 1, "У StartButton нет persistent listener");
        Assert.AreSame(navigation, button.onClick.GetPersistentTarget(0), "StartButton должна вызывать сценовый SceneNavigation");
        Assert.AreEqual("StartGame", button.onClick.GetPersistentMethodName(0));

        Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "В меню курсор должен быть свободен");
        Assert.IsTrue(Cursor.visible, "В меню курсор должен быть виден");
        Debug.Log("[Lab7Test] OFFICIAL MAIN MENU OK");
    }

    [UnityTest]
    public IEnumerator MainMenu_Start_LoadsArena_AndSignalPanelToggles()
    {
        yield return LoadScene(MainMenuPath, "MainMenu");
        yield return new WaitForSeconds(0.5f);

        Button button = GameObject.Find("StartButton").GetComponent<Button>();
        button.onClick.Invoke();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("Arena_01", SceneManager.GetActiveScene().name, "Кнопка START не загрузила Arena_01");

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        Assert.NotNull(player, "Player не создан в Arena_01");
        Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, "Камера должна быть одна");
        Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, "AudioListener должен быть один");

        var legacyInteractor = player.GetComponent<PlayerRaycastInteractor>();
        Assert.NotNull(legacyInteractor, "На Player пропал старый PlayerRaycastInteractor для E");
        var aim = player.GetComponent<AimSignalInteractor>();
        Assert.NotNull(aim, "На Player нет AimSignalInteractor");
        Assert.IsTrue(aim.enabled, "AimSignalInteractor должен быть активен после Awake");
        Camera viewCamera = GetPrivateField<Camera>(aim, "viewCamera");
        Assert.NotNull(viewCamera, "В AimSignalInteractor не назначена камера");
        Assert.AreEqual(8f, GetPrivateField<float>(aim, "maxDistance"), 0.001f);

        GameObject panelGo = GameObject.Find("Gameplay/Lab7_Interactions/SignalPanel_01");
        Assert.NotNull(panelGo, "SignalPanel_01 не найден");
        Assert.AreEqual(0, panelGo.layer, "SignalPanel_01 должен быть на слое Default");
        BoxCollider panelBox = panelGo.GetComponent<BoxCollider>();
        Assert.NotNull(panelBox);
        Assert.IsFalse(panelBox.isTrigger, "BoxCollider панели должен быть обычным");
        Assert.IsNull(panelGo.GetComponent<Rigidbody>(), "На панели не должно быть Rigidbody");
        MeshRenderer panelRenderer = panelGo.GetComponent<MeshRenderer>();
        Assert.NotNull(panelRenderer);
        Assert.AreEqual("M_Lab6_Idle", panelRenderer.sharedMaterial.name);

        SignalPanel panel = panelGo.GetComponent<SignalPanel>();
        Assert.NotNull(panel, "На панели нет SignalPanel");
        Assert.IsFalse(panel.IsOn, "Панель должна стартовать выключенной");

        GameObject lightGo = panelGo.transform.Find("SignalLight")?.gameObject;
        Assert.NotNull(lightGo, "SignalLight не найден");
        Assert.IsTrue(lightGo.activeSelf, "GameObject SignalLight должен оставаться активным");
        Light signalLight = lightGo.GetComponent<Light>();
        Assert.NotNull(signalLight);
        Assert.AreEqual(LightType.Point, signalLight.type);
        Assert.AreEqual(3f, signalLight.range, 0.01f);
        Assert.AreEqual(2f, signalLight.intensity, 0.01f);
        Assert.AreEqual(LightShadows.None, signalLight.shadows);
        Assert.AreEqual(LightmapBakeType.Realtime, signalLight.lightmapBakeType);
        Assert.AreEqual(0x98 / 255f, signalLight.color.r, 0.01f);
        Assert.AreEqual(1f, signalLight.color.g, 0.01f);
        Assert.AreEqual(0xC4 / 255f, signalLight.color.b, 0.01f);
        Assert.IsFalse(signalLight.enabled, "SignalPanel.Awake должен выключать Light при старте");

        GameObject navigationGo = GameObject.Find("SceneNavigation");
        Assert.NotNull(navigationGo, "В Arena_01 нет SceneNavigation");
        SceneNavigation navigation = navigationGo.GetComponent<SceneNavigation>();
        Assert.NotNull(navigation);
        Assert.AreEqual("MainMenu", GetPrivateField<string>(navigation, "menuScene"));
        Assert.AreEqual("Arena_01", GetPrivateField<string>(navigation, "arenaScene"));
        Assert.IsTrue(GetPrivateField<bool>(navigation, "listenForMenuKey"));

        DisablePlayerControl(player);
        Vector3 panelPosition = panelGo.transform.position;
        Vector3 camPos = panelPosition + Vector3.back * 4f;
        viewCamera.transform.position = camPos;
        viewCamera.transform.rotation = Quaternion.LookRotation((panelPosition - camPos).normalized, Vector3.up);
        Physics.SyncTransforms();

        Assert.IsTrue(aim.TryActivate(), "F-луч не активировал панель с 4 м");
        Assert.IsTrue(panel.IsOn);
        Assert.AreEqual("M_Lab6_Active", panelRenderer.sharedMaterial.name);
        Assert.IsTrue(signalLight.enabled, "После включения Light должен быть включён");

        Assert.IsTrue(aim.TryActivate(), "Повторный F-луч не выключил панель");
        Assert.IsFalse(panel.IsOn);
        Assert.AreEqual("M_Lab6_Idle", panelRenderer.sharedMaterial.name);
        Assert.IsFalse(signalLight.enabled);

        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Test_RaycastWall";
        wall.layer = 0;
        wall.transform.position = panelPosition + Vector3.back * 2f;
        wall.transform.localScale = new Vector3(2f, 2f, 0.2f);
        Physics.SyncTransforms();

        Assert.IsFalse(aim.TryActivate(), "Твёрдая стена должна блокировать панель");
        Assert.IsFalse(panel.IsOn, "За стеной панель не должна включаться");

        wall.GetComponent<BoxCollider>().isTrigger = true;
        wall.GetComponent<MeshRenderer>().enabled = false;
        Physics.SyncTransforms();
        Assert.IsTrue(aim.TryActivate(), "Невидимый триггер не должен блокировать луч панели");
        Assert.IsTrue(panel.IsOn);
        aim.TryActivate();
        Object.Destroy(wall);

        Debug.Log("[Lab7Test] START -> ARENA + SIGNAL PANEL WALL/TRIGGER TOGGLE OK");
    }

    [UnityTest]
    public IEnumerator Arena_SignalPanel_RespectsMaximumDistance()
    {
        yield return LoadScene(ArenaPath, "Arena_01");
        yield return new WaitForSeconds(1.0f);

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        Assert.NotNull(player);
        AimSignalInteractor aim = player.GetComponent<AimSignalInteractor>();
        Assert.NotNull(aim);
        Camera viewCamera = GetPrivateField<Camera>(aim, "viewCamera");
        DisablePlayerControl(player);

        GameObject panelGo = GameObject.Find("Gameplay/Lab7_Interactions/SignalPanel_01");
        Assert.NotNull(panelGo);
        SignalPanel panel = panelGo.GetComponent<SignalPanel>();
        Vector3 panelPosition = panelGo.transform.position;

        Vector3 farPos = panelPosition + Vector3.back * 9f;
        viewCamera.transform.position = farPos;
        viewCamera.transform.rotation = Quaternion.LookRotation((panelPosition - farPos).normalized, Vector3.up);
        Physics.SyncTransforms();
        Assert.IsFalse(aim.TryActivate(), "Панель не должна переключаться с 9 м при Max Distance = 8");
        Assert.IsFalse(panel.IsOn);

        Vector3 nearPos = panelPosition + Vector3.back * 4f;
        viewCamera.transform.position = nearPos;
        viewCamera.transform.rotation = Quaternion.LookRotation((panelPosition - nearPos).normalized, Vector3.up);
        Physics.SyncTransforms();
        Assert.IsTrue(aim.TryActivate(), "Панель должна переключаться с 4 м");
        Assert.IsTrue(panel.IsOn);
        aim.TryActivate();
        Debug.Log("[Lab7Test] SIGNAL PANEL RANGE 8m OK");
    }

    [UnityTest]
    public IEnumerator Arena_ReturnToMenu_AndReenter_ResetsPanelAndCollector()
    {
        yield return LoadScene(MainMenuPath, "MainMenu");
        yield return new WaitForSeconds(0.5f);
        Button startButton = GameObject.Find("StartButton").GetComponent<Button>();
        startButton.onClick.Invoke();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("Arena_01", SceneManager.GetActiveScene().name);

        SignalPanel panel = GameObject.Find("Gameplay/Lab7_Interactions/SignalPanel_01").GetComponent<SignalPanel>();
        AimSignalInteractor aim = GameObject.Find("PF_FirstPersonPlayer").GetComponent<AimSignalInteractor>();
        Camera viewCamera = GetPrivateField<Camera>(aim, "viewCamera");
        DisablePlayerControl(GameObject.Find("PF_FirstPersonPlayer"));
        Vector3 panelPos = panel.transform.position;
        Vector3 camPos = panelPos + Vector3.back * 4f;
        viewCamera.transform.position = camPos;
        viewCamera.transform.rotation = Quaternion.LookRotation((panelPos - camPos).normalized, Vector3.up);
        Physics.SyncTransforms();
        Assert.IsTrue(aim.TryActivate());
        Assert.IsTrue(panel.IsOn);

        GameObject collectorGo = GameObject.Find("Gameplay/Lab6Official/BallCollector_01");
        Assert.NotNull(collectorGo, "Приёмник Lab 6 не найден");
        BallCollector collector = collectorGo.GetComponent<BallCollector>();
        Assert.NotNull(collector);
        Assert.AreEqual(0, collector.CollectedCount);
        PhysicsBall[] balls = Object.FindObjectsByType<PhysicsBall>(FindObjectsSortMode.None);
        Assert.AreEqual(9, balls.Length);
        Rigidbody ballBody = balls[0].GetComponent<Rigidbody>();
        ballBody.isKinematic = true;
        ballBody.useGravity = false;
        Vector3 collectorPoint = collectorGo.transform.position + Vector3.up * 0.8f;
        ballBody.position = collectorPoint;
        balls[0].transform.position = collectorPoint;
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.3f);
        Assert.GreaterOrEqual(collector.CollectedCount, 1, "Шар не попал в приёмник Lab 6");

        SceneNavigation navigation = GameObject.Find("SceneNavigation").GetComponent<SceneNavigation>();
        navigation.ReturnToMenu();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "SceneNavigation не вернул MainMenu");

        Button menuStart = GameObject.Find("StartButton").GetComponent<Button>();
        menuStart.onClick.Invoke();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("Arena_01", SceneManager.GetActiveScene().name, "Повторный START не загрузил Arena_01");

        SignalPanel reloadedPanel = GameObject.Find("Gameplay/Lab7_Interactions/SignalPanel_01").GetComponent<SignalPanel>();
        Assert.IsFalse(reloadedPanel.IsOn, "После повторного входа панель должна быть выключена");
        BallCollector reloadedCollector = GameObject.Find("Gameplay/Lab6Official/BallCollector_01").GetComponent<BallCollector>();
        Assert.AreEqual(0, reloadedCollector.CollectedCount, "После повторного входа приёмник должен быть пуст");
        Assert.AreEqual(9, Object.FindObjectsByType<PhysicsBall>(FindObjectsSortMode.None).Length, "После повторного входа должно быть 9 шаров");
        Assert.AreEqual(1, Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, "Камеры не должны дублироваться");
        Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length, "AudioListener не должен дублироваться");
        Assert.AreEqual(1, Object.FindObjectsByType<SceneNavigation>(FindObjectsSortMode.None).Length, "SceneNavigation не должен дублироваться");
        Debug.Log("[Lab7Test] ARENA -> M/MENU -> REENTER RESET OK");
    }

    [UnityTest]
    public IEnumerator Arena_RaycastDoor_OpensCloses_AndReturnToMenu_LoadsMenu()
    {
        yield return LoadScene(ArenaPath, "Arena_01");
        yield return new WaitForSeconds(1.0f);
        Assert.AreEqual("Arena_01", SceneManager.GetActiveScene().name);

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        Assert.NotNull(player, "Player не создан");
        var interactor = player.GetComponent<PlayerRaycastInteractor>();
        Assert.NotNull(interactor, "PlayerRaycastInteractor не найден");
        DisablePlayerControl(player);

        GameObject doorGo = GameObject.Find("Gameplay/Lab7RaycastZone/InteractiveDoor");
        Assert.NotNull(doorGo, "InteractiveDoor не найден");
        Assert.AreEqual(LayerMask.NameToLayer("Interactable"), doorGo.layer, "InteractiveDoor должен быть на слое Interactable");

        GameObject outpostGo = GameObject.Find("Environment/ModularStructures/ModularOutpost_Variant");
        Assert.NotNull(outpostGo, "Коричневая арена для двери не найдена");
        Transform outpost = outpostGo.transform;
        float outpostScale = outpost.lossyScale.x;
        Vector3 entrance = outpost.position + outpost.forward * (-4f * outpost.lossyScale.z);
        Assert.AreEqual(entrance.x, doorGo.transform.position.x, 0.15f, "Дверь должна стоять во входе коричневой арены по X");
        Assert.AreEqual(entrance.z, doorGo.transform.position.z, 0.15f, "Дверь должна стоять во входе коричневой арены по Z");
        Assert.Less(Quaternion.Angle(outpost.rotation, doorGo.transform.rotation), 1f, "Дверь должна быть ориентирована по коричневой арене");
        Assert.AreEqual(outpostScale * 1.25f, doorGo.transform.lossyScale.x, 0.02f, "Дверь должна быть соразмерна увеличенной коричневой арене");
        Assert.IsTrue(
            Physics.Raycast(
                new Vector3(outpost.position.x, outpost.position.y + 5f, outpost.position.z),
                Vector3.down,
                out RaycastHit outpostFloorHit,
                15f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore),
            "Не найден пол коричневой арены");
        Assert.AreEqual(outpostFloorHit.point.y, doorGo.transform.position.y, 0.1f, "Дверь должна стоять на полу коричневой арены");
        Bounds doorBounds = doorGo.GetComponent<Collider>().bounds;
        float archClearWidth = (1.65f - 0.35f) * 2f * outpostScale;
        Assert.Less(doorBounds.size.x, archClearWidth + 0.05f, "Дверь должна помещаться между стойками арки");
        Assert.Less(doorBounds.max.y, outpostFloorHit.point.y + 4.45f, "Дверь должна помещаться под перекладиной арки");

        var door = doorGo.GetComponent<RaycastDoor>();
        Assert.NotNull(door, "На InteractiveDoor нет RaycastDoor");
        Assert.NotNull(door.DoorPanel, "У двери не назначена DoorPanel");
        BoxCollider doorRootCollider = doorGo.GetComponent<BoxCollider>();
        Assert.NotNull(doorRootCollider, "У двери нет корневого BoxCollider");
        Assert.IsTrue(doorRootCollider.enabled, "Закрытая дверь должна перекрывать проход");
        Quaternion closedRotation = door.DoorPanel.localRotation;

        Camera camera = interactor.InteractionCamera;
        Assert.NotNull(camera, "Камера не назначена");
        Vector3 doorPoint = doorGo.GetComponent<Collider>().bounds.center;
        Vector3 doorCamPos = doorPoint + doorGo.transform.forward * 2.5f + Vector3.up * 0.25f;
        camera.transform.position = doorCamPos;
        camera.transform.rotation = Quaternion.LookRotation((doorPoint - doorCamPos).normalized, Vector3.up);
        Physics.SyncTransforms();

        interactor.UpdateTarget();
        Assert.AreEqual(door, interactor.CurrentTarget, "Raycast не выбрал InteractiveDoor");
        Assert.IsTrue(interactor.TryInteract(), "TryInteract не открыл дверь");
        Assert.IsTrue(door.IsOpen, "Дверь не открылась");
        float openedAngle = Quaternion.Angle(closedRotation, door.DoorPanel.localRotation);
        Assert.Greater(openedAngle, 45f, "Полотно двери не повернулось");
        Assert.IsFalse(doorRootCollider.enabled, "При открытой двери корневой коллайдер должен отключаться");
        Physics.SyncTransforms();
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        Vector3 passageOrigin = doorPoint + doorGo.transform.forward * 2f;
        bool doorwayBlocked = Physics.Raycast(
            passageOrigin,
            -doorGo.transform.forward,
            out RaycastHit passHit,
            4f,
            1 << interactableLayer,
            QueryTriggerInteraction.Ignore);
        Assert.IsFalse(doorwayBlocked, "Открытая дверь должна освобождать проход");
        Debug.Log($"[Lab7Test] DOOR OPEN OK angle={openedAngle:F1}");

        Vector3 openPanelPoint = door.DoorPanel.TransformPoint(new Vector3(0.7f, 0.05f, 0f));
        Vector3 panelCamPos = openPanelPoint + door.DoorPanel.TransformDirection(Vector3.forward) * 2f + Vector3.up * 0.2f;
        camera.transform.position = panelCamPos;
        camera.transform.rotation = Quaternion.LookRotation((openPanelPoint - panelCamPos).normalized, Vector3.up);
        Physics.SyncTransforms();
        interactor.UpdateTarget();
        Assert.AreEqual(door, interactor.CurrentTarget, "Raycast не выбрал открытое полотно двери");
        Assert.IsTrue(interactor.TryInteract(), "Повторный TryInteract не закрыл дверь");
        Assert.IsFalse(door.IsOpen, "Дверь не закрылась");
        Assert.IsTrue(doorRootCollider.enabled, "После закрытия корневой коллайдер должен снова блокировать проход");
        Assert.Less(Quaternion.Angle(closedRotation, door.DoorPanel.localRotation), 1f, "Дверь не вернулась в исходное положение");

        GameObject terminalGo = GameObject.Find("Gameplay/Lab7RaycastZone/ReturnToMenu");
        Assert.NotNull(terminalGo, "ReturnToMenu не найден");
        Assert.AreEqual(LayerMask.NameToLayer("Interactable"), terminalGo.layer, "ReturnToMenu должен быть на слое Interactable");
        var terminal = terminalGo.GetComponent<ReturnToMenuInteractable>();
        Assert.NotNull(terminal, "На ReturnToMenu нет ReturnToMenuInteractable");

        Vector3 terminalPoint = terminalGo.GetComponent<Collider>().bounds.center;
        Vector3 terminalCamPos = terminalPoint + terminalGo.transform.forward * 2.0f + Vector3.up * 0.25f;
        camera.transform.position = terminalCamPos;
        camera.transform.rotation = Quaternion.LookRotation((terminalPoint - terminalCamPos).normalized, Vector3.up);
        Physics.SyncTransforms();

        interactor.UpdateTarget();
        Assert.AreEqual(terminal, interactor.CurrentTarget, "Raycast не выбрал ReturnToMenu");
        Assert.IsTrue(interactor.TryInteract(), "TryInteract не выполнил возврат в меню");
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name, "ReturnToMenu не загрузил MainMenu");
        Debug.Log("[Lab7Test] ARENA -> RETURNTOMENU -> MAINMENU OK");
    }

    [UnityTest]
    public IEnumerator Arena_HasCenteredCrosshairHud()
    {
        yield return LoadScene(ArenaPath, "Arena_01");
        yield return new WaitForSeconds(0.5f);

        GameObject hudGo = GameObject.Find("ArenaHUD");
        Assert.NotNull(hudGo, "HUD прицела ArenaHUD не найден");
        Canvas canvas = hudGo.GetComponent<Canvas>();
        Assert.NotNull(canvas, "На ArenaHUD нет Canvas");
        Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode, "Прицел должен рисоваться поверх игры");
        CanvasScaler scaler = hudGo.GetComponent<CanvasScaler>();
        Assert.NotNull(scaler, "На ArenaHUD нет CanvasScaler");
        Assert.AreEqual(1280f, scaler.referenceResolution.x, 0.1f, "Reference Resolution X");
        Assert.AreEqual(720f, scaler.referenceResolution.y, 0.1f, "Reference Resolution Y");

        Transform crosshair = hudGo.transform.Find("Crosshair");
        Assert.NotNull(crosshair, "Crosshair не найден в ArenaHUD");
        RectTransform rt = crosshair.GetComponent<RectTransform>();
        Assert.NotNull(rt, "У Crosshair нет RectTransform");
        AssertCenteredRect(rt, Vector2.zero, new Vector2(28f, 28f));

        Image[] bars = crosshair.GetComponentsInChildren<Image>(true);
        Assert.GreaterOrEqual(bars.Length, 5, "В прицеле должно быть не менее 5 элементов");
        foreach (Image bar in bars)
        {
            Assert.IsTrue(bar.enabled, "Элемент прицела должен быть включён");
            Assert.IsFalse(bar.raycastTarget, "Прицел не должен перехватывать клики");
            Assert.Greater(bar.color.a, 0.5f, "Прицел должен быть видимым");
        }

        Debug.Log($"[Lab7Test] CROSSHAIR HUD OK bars={bars.Length}");
    }

    private static void DisablePlayerControl(GameObject player)
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        PlayerLook look = player.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;
    }

    private static GameObject FindHierarchy(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null)
        {
            return null;
        }

        Transform current = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            current = current.Find(parts[i]);
            if (current == null)
            {
                return null;
            }
        }

        return current.gameObject;
    }

    private static TextMeshProUGUI RequireTmp(string path)
    {
        GameObject go = FindHierarchy(path);
        Assert.NotNull(go, "Не найден TextMeshPro-объект: " + path);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        Assert.NotNull(tmp, "На объекте нет TextMeshProUGUI: " + path);
        return tmp;
    }

    private static Button RequireButton(string path)
    {
        GameObject go = FindHierarchy(path);
        Assert.NotNull(go, "Не найдена кнопка: " + path);
        Button button = go.GetComponent<Button>();
        Assert.NotNull(button, "На объекте нет Button: " + path);
        return button;
    }

    private static void AssertCenteredRect(RectTransform rt, Vector2 pos, Vector2 size)
    {
        Assert.AreEqual(0.5f, rt.anchorMin.x, 0.001f, "anchorMin.x");
        Assert.AreEqual(0.5f, rt.anchorMin.y, 0.001f, "anchorMin.y");
        Assert.AreEqual(0.5f, rt.anchorMax.x, 0.001f, "anchorMax.x");
        Assert.AreEqual(0.5f, rt.anchorMax.y, 0.001f, "anchorMax.y");
        Assert.AreEqual(0.5f, rt.pivot.x, 0.001f, "pivot.x");
        Assert.AreEqual(0.5f, rt.pivot.y, 0.001f, "pivot.y");
        Assert.AreEqual(pos.x, rt.anchoredPosition.x, 0.5f, "anchoredPosition.x");
        Assert.AreEqual(pos.y, rt.anchoredPosition.y, 0.5f, "anchoredPosition.y");
        Assert.AreEqual(size.x, rt.sizeDelta.x, 0.5f, "sizeDelta.x");
        Assert.AreEqual(size.y, rt.sizeDelta.y, 0.5f, "sizeDelta.y");
    }

    private static T GetPrivateField<T>(object target, string name)
    {
        FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field, "Поле не найдено: " + name);
        return (T)field.GetValue(target);
    }

    private static IEnumerator LoadScene(string path, string expectedName)
    {
#if UNITY_EDITOR
        AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
            path,
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!op.isDone)
        {
            yield return null;
        }
#else
        SceneManager.LoadScene(expectedName);
        yield return null;
#endif
    }
}
