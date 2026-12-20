using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using ArenaSurvival.Gameplay.Interaction;
using ArenaSurvival.Gameplay.Menu;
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
    public IEnumerator MainMenu_StartButton_LoadsArena_AndPlayerHasRaycastInteractor()
    {
        yield return LoadScene(MainMenuPath, "MainMenu");
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);

        GameObject buttonGo = GameObject.Find("StartButton");
        Assert.NotNull(buttonGo, "StartButton не найдена");
        var button = buttonGo.GetComponent<Button>();
        Assert.NotNull(button, "На StartButton нет компонента Button");
        Assert.GreaterOrEqual(button.onClick.GetPersistentEventCount(), 1, "У кнопки Start нет persistent listener");
        Assert.AreEqual("StartGame", button.onClick.GetPersistentMethodName(0));

        MainMenuController controller = Object.FindFirstObjectByType<MainMenuController>();
        Assert.NotNull(controller, "MainMenuController не найден");

        button.onClick.Invoke();
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual("Arena_01", SceneManager.GetActiveScene().name, "Кнопка Start не загрузила Arena_01");

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        Assert.NotNull(player, "Player не создан в Arena_01");
        var interactor = player.GetComponent<PlayerRaycastInteractor>();
        Assert.NotNull(interactor, "На Player нет PlayerRaycastInteractor");
        Assert.NotNull(interactor.InteractionCamera, "Камера не назначена в PlayerRaycastInteractor");
        int interactable = LayerMask.NameToLayer("Interactable");
        Assert.GreaterOrEqual(interactable, 0, "Слой Interactable не найден");
        Assert.AreEqual(1 << interactable, interactor.InteractionMask.value, "LayerMask должен содержать только Interactable");
        Debug.Log("[Lab7Test] MAINMENU -> ARENA_01 OK mask=" + interactor.InteractionMask.value);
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
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        PlayerLook look = player.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;

        GameObject doorGo = GameObject.Find("Gameplay/Lab7RaycastZone/InteractiveDoor");
        Assert.NotNull(doorGo, "InteractiveDoor не найден");
        Assert.AreEqual(LayerMask.NameToLayer("Interactable"), doorGo.layer, "InteractiveDoor должен быть на слое Interactable");
        var door = doorGo.GetComponent<RaycastDoor>();
        Assert.NotNull(door, "На InteractiveDoor нет RaycastDoor");
        Assert.NotNull(door.DoorPanel, "У двери не назначена DoorPanel");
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
        Debug.Log($"[Lab7Test] DOOR OPEN OK angle={openedAngle:F1}");

        Assert.IsTrue(interactor.TryInteract(), "Повторный TryInteract не закрыл дверь");
        Assert.IsFalse(door.IsOpen, "Дверь не закрылась");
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
