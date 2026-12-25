using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using ArenaSurvival.Gameplay.Contacts;
using ArenaSurvival.Gameplay.Debugging;
using ArenaSurvival.Gameplay.PhysicsLab;
using ArenaSurvival.Player;

public sealed class Lab6OfficialContactsTests
{
    private const string ArenaPath = "Assets/_Project/Scenes/Arena_01.unity";

    [UnityTest]
    public IEnumerator OfficialLab6Setup_PassesCollisionLabChecks()
    {
        yield return LoadArena();
        yield return new WaitForSeconds(1.2f);

        GameObject checksGo = GameObject.Find("Gameplay/Lab6Official/Checks");
        Assert.NotNull(checksGo, "Checks не найден в Gameplay/Lab6Official/Checks");
        var checks = checksGo.GetComponent<CollisionLabChecks>();
        Assert.NotNull(checks, "CollisionLabChecks не найден");
        checks.RunChecks();

        Assert.IsNull(GameObject.Find("Gameplay/Lab6Official/Lab6OfficialPad"), "Отдельная площадка Lab6OfficialPad должна быть удалена");
        Assert.IsNull(GameObject.Find("Gameplay/Lab6Official/Lab6OfficialWalkway"), "Отдельная дорожка Lab6OfficialWalkway должна быть удалена");
        Assert.NotNull(GameObject.Find("Gameplay/Lab6Official/Decor/ZoneFloor_Devices"), "Декоративная зона устройств не найдена");
        Assert.NotNull(GameObject.Find("Gameplay/Lab6Official/Decor/ZoneFloor_Balls"), "Декоративная зона шаров не найдена");

        GameObject outpostObject = GameObject.Find("Environment/ModularStructures/ModularOutpost_Variant");
        Assert.NotNull(outpostObject, "Коричневая арена ModularOutpost_Variant не найдена");
        Transform outpost = outpostObject.transform;
        Assert.Less(Quaternion.Angle(outpost.rotation, Quaternion.identity), 0.5f, "Коричневая арена должна быть развёрнута входом к основной арене");
        Assert.GreaterOrEqual(outpost.lossyScale.x, 1.3f, "Коричневая арена должна быть увеличена для размещения Lab 6");
        float halfInterior = (4f - 0.15f) * outpost.lossyScale.x;

        GameObject plateObject = GameObject.Find("Gameplay/Lab6Official/BallImpactTarget_01");
        GameObject collectorObject = GameObject.Find("Gameplay/Lab6Official/BallCollector_01");
        GameObject zoneObject = GameObject.Find("Gameplay/Lab6Official/PlayerZone_01");
        Assert.NotNull(plateObject);
        Assert.NotNull(collectorObject);
        Assert.NotNull(zoneObject);
        foreach (GameObject device in new[] { plateObject, collectorObject, zoneObject })
        {
            Vector3 rel = device.transform.position - outpost.position;
            Assert.IsTrue(Mathf.Abs(rel.x) + 1.5f <= halfInterior + 0.02f, device.name + " должен находиться внутри коричневой арены по X: " + rel);
            Assert.IsTrue(Mathf.Abs(rel.z) + 1.5f <= halfInterior + 0.02f, device.name + " должен находиться внутри коричневой арены по Z: " + rel);
        }
        Assert.AreEqual(3.6f, Vector3.Distance(plateObject.transform.position, collectorObject.transform.position), 0.05f, "Плита и приёмник должны стоять в 3.6 м друг от друга");
        Assert.AreEqual(3.6f, Vector3.Distance(collectorObject.transform.position, zoneObject.transform.position), 0.05f, "Приёмник и зона игрока должны стоять в 3.6 м друг от друга");

        PhysicsBall[] balls = Object.FindObjectsByType<PhysicsBall>(FindObjectsSortMode.None);
        Assert.AreEqual(9, balls.Length, "Для официальной проверки ЛР6 нужно 9 активных PhysicsBall");
        foreach (PhysicsBall ball in balls)
        {
            Vector3 rel = ball.transform.position - outpost.position;
            Assert.IsTrue(Mathf.Abs(rel.x) + 0.35f <= halfInterior + 0.02f, ball.name + " должен находиться внутри коричневой арены по X: " + rel);
            Assert.IsTrue(Mathf.Abs(rel.z) + 0.35f <= halfInterior + 0.02f, ball.name + " должен находиться внутри коричневой арены по Z: " + rel);
        }
        int pb = LayerMask.NameToLayer("PhysicsBall");
        int bz = LayerMask.NameToLayer("BallZone");
        int pz = LayerMask.NameToLayer("PlayerZone");
        int playerLayer = LayerMask.NameToLayer("Player");
        Assert.GreaterOrEqual(pb, 0, "Слой PhysicsBall не найден");
        Assert.GreaterOrEqual(bz, 0, "Слой BallZone не найден");
        Assert.GreaterOrEqual(pz, 0, "Слой PlayerZone не найден");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(pb, 0), "PhysicsBall / Default должен быть ON");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(pb, playerLayer), "PhysicsBall / Player должен быть ON");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(pb, bz), "PhysicsBall / BallZone должен быть ON");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(pb, pz), "PhysicsBall / PlayerZone должен быть OFF");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(bz, playerLayer), "BallZone / Player должен быть OFF");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(pz, 0), "PlayerZone / Default должен быть OFF");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(pz, playerLayer), "PlayerZone / Player должен быть ON");
        Debug.Log("[Lab6OfficialTest] CONFIG + COLLISION LAB CHECKS OK");
    }

    [UnityTest]
    public IEnumerator BallImpactTarget_FlashesOnFastPhysicsBallHit()
    {
        yield return LoadArena();
        yield return new WaitForSeconds(1.0f);
        GameObject plateGo = GameObject.Find("Gameplay/Lab6Official/BallImpactTarget_01");
        Assert.NotNull(plateGo, "BallImpactTarget_01 не найден");
        var target = plateGo.GetComponent<BallImpactTarget>();
        Assert.NotNull(target, "BallImpactTarget не найден");
        Renderer indicator = plateGo.transform.Find("Visual").GetComponent<Renderer>();

        GameObject ballGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballGo.name = "TestBall_Impact";
        ballGo.layer = LayerMask.NameToLayer("PhysicsBall");
        ballGo.transform.position = plateGo.transform.position + Vector3.up * 2.5f;
        var body = ballGo.GetComponent<Rigidbody>();
        if (body == null) body = ballGo.AddComponent<Rigidbody>();
        body.useGravity = true;
        body.isKinematic = false;
        ballGo.AddComponent<PhysicsBall>();

        float elapsed = 0f;
        while (target.HitCount == 0 && elapsed < 2.5f)
        {
            yield return new WaitForSeconds(0.05f);
            elapsed += 0.05f;
        }

        int hits = target.HitCount;
        Object.Destroy(ballGo);
        Assert.GreaterOrEqual(hits, 1, "Плита не зафиксировала удар PhysicsBall");
        Assert.AreEqual("M_Lab6_Active", indicator.sharedMaterial.name, "Плита не стала Active после удара");
        yield return new WaitForSeconds(0.65f);
        Assert.AreEqual("M_Lab6_Idle", indicator.sharedMaterial.name, "Плита не вернулась в Idle после вспышки");
        Debug.Log("[Lab6OfficialTest] BALL IMPACT TARGET OK hits=" + hits);
    }

    [UnityTest]
    public IEnumerator BallCollector_CollectsThreeDistinctPhysicsBalls()
    {
        yield return LoadArena();
        yield return new WaitForSeconds(1.0f);
        GameObject collectorGo = GameObject.Find("Gameplay/Lab6Official/BallCollector_01");
        Assert.NotNull(collectorGo, "BallCollector_01 не найден");
        var collector = collectorGo.GetComponent<BallCollector>();
        Assert.NotNull(collector, "BallCollector не найден");
        Assert.AreEqual(3, collector.RequiredBalls);
        Assert.AreEqual(0, collector.CollectedCount);

        PhysicsBall[] balls = Object.FindObjectsByType<PhysicsBall>(FindObjectsSortMode.None);
        Assert.GreaterOrEqual(balls.Length, 3);
        Vector3 center = collectorGo.transform.position + Vector3.up * 0.8f;
        for (int i = 0; i < 3; i++)
        {
            Rigidbody rb = balls[i].GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.position = center + new Vector3((i - 1) * 0.2f, 0f, 0f);
            balls[i].transform.position = rb.position;
            Physics.SyncTransforms();
            yield return new WaitForSeconds(0.25f);
        }

        Assert.AreEqual(3, collector.CollectedCount, "Приёмник должен принять 3 разных PhysicsBall");
        Assert.IsTrue(collector.IsComplete, "Приёмник должен быть заполнен");
        Renderer indicator = collectorGo.transform.Find("Visual").GetComponent<Renderer>();
        Assert.AreEqual("M_Lab6_Active", indicator.sharedMaterial.name, "Приёмник не переключился в Active");
        foreach (PhysicsBall ball in balls)
        {
            if (ball != null) Object.Destroy(ball.gameObject);
        }
        Debug.Log("[Lab6OfficialTest] BALL COLLECTOR OK count=" + collector.CollectedCount);
    }

    [UnityTest]
    public IEnumerator PlayerPresenceZone_DetectsPlayerEnterAndExit()
    {
        yield return LoadArena();
        yield return new WaitForSeconds(1.0f);
        GameObject zoneGo = GameObject.Find("Gameplay/Lab6Official/PlayerZone_01");
        Assert.NotNull(zoneGo, "PlayerZone_01 не найден");
        var zone = zoneGo.GetComponent<PlayerPresenceZone>();
        Assert.NotNull(zone, "PlayerPresenceZone не найден");
        Assert.IsFalse(zone.IsOccupied, "Зона должна стартовать пустой");

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        Assert.NotNull(player, "Player не найден");
        var movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        var look = player.GetComponent<PlayerLook>();
        if (look != null) look.enabled = false;
        var cc = player.GetComponent<CharacterController>();
        Assert.NotNull(cc, "CharacterController не найден");

        Vector3 zonePos = zoneGo.transform.position;
        cc.enabled = false;
        player.transform.position = new Vector3(zonePos.x, zonePos.y + 0.08f, zonePos.z);
        cc.enabled = true;
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(zone.IsOccupied, "PlayerPresenceZone не зафиксировала Player");
        Assert.AreEqual("M_Lab6_Active", zoneGo.transform.Find("Visual").GetComponent<Renderer>().sharedMaterial.name);

        cc.enabled = false;
        player.transform.position = new Vector3(zonePos.x - 4f, zonePos.y + 0.08f, zonePos.z);
        cc.enabled = true;
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.35f);
        Assert.IsFalse(zone.IsOccupied, "PlayerPresenceZone не зафиксировала выход Player");
        Assert.AreEqual("M_Lab6_Idle", zoneGo.transform.Find("Visual").GetComponent<Renderer>().sharedMaterial.name);
        Debug.Log("[Lab6OfficialTest] PLAYER PRESENCE ZONE OK");
    }

    private static IEnumerator LoadArena()
    {
#if UNITY_EDITOR
        AsyncOperation op = EditorSceneManager.LoadSceneAsyncInPlayMode(
            ArenaPath,
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!op.isDone) yield return null;
#else
        SceneManager.LoadScene("Arena_01");
        yield return null;
#endif
    }
}
