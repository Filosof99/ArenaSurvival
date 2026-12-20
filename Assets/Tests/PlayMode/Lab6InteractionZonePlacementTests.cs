using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using ArenaSurvival.Player;
using ArenaSurvival.Gameplay.Interaction;

public sealed class Lab6InteractionZonePlacementTests
{
    [UnityTest]
    public IEnumerator InteractionZone_OutsideArena_AllStationsWork()
    {
#if UNITY_EDITOR
        var op = EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/_Project/Scenes/Arena_01.unity",
            new LoadSceneParameters(LoadSceneMode.Single));
        while (!op.isDone)
        {
            yield return null;
        }
#else
        SceneManager.LoadScene("Arena_01");
        yield return null;
#endif
        yield return new WaitForSeconds(1.0f);

        GameObject player = GameObject.Find("PF_FirstPersonPlayer");
        GameObject zone = GameObject.Find("Gameplay/InteractionZone");
        Assert.NotNull(player, "Player не найден");
        Assert.NotNull(zone, "InteractionZone не найдена");

        Transform pickupT = zone.transform.Find("Pickup_01");
        Transform checkpointT = zone.transform.Find("Checkpoint_01");
        Transform damageT = zone.transform.Find("DamageZone_01");
        Transform activationT = zone.transform.Find("ActivationTrigger_01");
        Transform goalT = zone.transform.Find("GoalZone_01");
        Transform plazaT = zone.transform.Find("InteractionPlaza");
        Transform bridgeT = zone.transform.Find("ActivationBridge");

        Assert.NotNull(pickupT);
        Assert.NotNull(checkpointT);
        Assert.NotNull(damageT);
        Assert.NotNull(activationT);
        Assert.NotNull(goalT);
        Assert.NotNull(plazaT);
        Assert.NotNull(bridgeT);

        var pickup = pickupT.GetComponent<Pickup>();
        var checkpoint = checkpointT.GetComponent<Checkpoint>();
        var damage = damageT.GetComponent<DamageZoneController>();
        var activation = activationT.GetComponent<ActivationTrigger>();
        var goal = goalT.GetComponent<GoalZone>();
        var collector = player.GetComponent<PickupCollector>();
        var movement = player.GetComponent<PlayerMovement>();
        CharacterController cc = player.GetComponent<CharacterController>();
        Assert.NotNull(pickup);
        Assert.NotNull(checkpoint);
        Assert.NotNull(damage);
        Assert.NotNull(activation);
        Assert.NotNull(goal);
        Assert.NotNull(collector);
        Assert.NotNull(movement);
        Assert.NotNull(cc);

        Assert.AreEqual("Player", player.tag, "У Player должен быть тег Player");
        int playerLayer = LayerMask.NameToLayer("Player");
        int environmentLayer = LayerMask.NameToLayer("Environment");
        int interactableLayer = LayerMask.NameToLayer("Interactable");
        int triggerLayer = LayerMask.NameToLayer("Trigger");
        Assert.AreEqual(playerLayer, player.layer, "У Player неверный слой");
        Assert.AreEqual(interactableLayer, pickupT.gameObject.layer, "Pickup_01 должен быть на слое Interactable");
        Assert.AreEqual(triggerLayer, checkpointT.gameObject.layer, "Checkpoint_01 должен быть на слое Trigger");
        Assert.AreEqual(triggerLayer, damageT.gameObject.layer, "DamageZone_01 должен быть на слое Trigger");
        Assert.AreEqual(triggerLayer, activationT.gameObject.layer, "ActivationTrigger_01 должен быть на слое Trigger");
        Assert.AreEqual(triggerLayer, goalT.gameObject.layer, "GoalZone_01 должен быть на слое Trigger");

        foreach (Transform station in new[] { pickupT, checkpointT, damageT, activationT, goalT })
        {
            Collider stationCollider = station.GetComponent<Collider>();
            Rigidbody stationBody = station.GetComponent<Rigidbody>();
            Assert.NotNull(stationCollider, $"{station.name}: нет Collider");
            Assert.IsTrue(stationCollider.isTrigger, $"{station.name}: Collider должен быть Trigger");
            Assert.NotNull(stationBody, $"{station.name}: нет Rigidbody");
            Assert.IsTrue(stationBody.isKinematic, $"{station.name}: Rigidbody должен быть kinematic");
        }

        Assert.IsTrue(Physics.GetIgnoreLayerCollision(playerLayer, playerLayer), "Player-Player должен быть отключён");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(environmentLayer, interactableLayer), "Environment-Interactable должен быть отключён");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(environmentLayer, triggerLayer), "Environment-Trigger должен быть отключён");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(interactableLayer, interactableLayer), "Interactable-Interactable должен быть отключён");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(interactableLayer, triggerLayer), "Interactable-Trigger должен быть отключён");
        Assert.IsTrue(Physics.GetIgnoreLayerCollision(triggerLayer, triggerLayer), "Trigger-Trigger должен быть отключён");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, environmentLayer), "Player-Environment должен работать");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, interactableLayer), "Player-Interactable должен работать");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(playerLayer, triggerLayer), "Player-Trigger должен работать");
        Assert.IsFalse(Physics.GetIgnoreLayerCollision(environmentLayer, environmentLayer), "Environment-Environment должен работать");
        Debug.Log("[Lab6PlacementTest] LAYERS/MATRIX OK");

        Bounds plazaBounds = plazaT.GetComponent<Collider>().bounds;
        float topY = plazaBounds.max.y;
        Debug.Log($"[Lab6PlacementTest] plaza bounds min={plazaBounds.min.ToString("F2")} max={plazaBounds.max.ToString("F2")} topY={topY:F2}");

        // Вся площадка и станции должны быть вне арены (вне стен x=±10, z=±10).
        Assert.Less(plazaBounds.max.z, -10f, "Площадка InteractionPlaza заходит внутрь арены");
        Assert.Less(plazaBounds.max.x, -10f, "Площадка InteractionPlaza заходит внутрь арены по X");
        foreach (Transform station in new[] { pickupT, checkpointT, damageT, activationT, goalT })
        {
            Assert.IsTrue(station.position.z < -10f || Mathf.Abs(station.position.x) > 10f,
                $"Станция {station.name} находится внутри арены: {station.position}");
        }

        movement.enabled = false;
        float py = topY + 0.08f;

        // 1. Pickup.
        Place(cc, new Vector3(-18f, py, -12.1f));
        yield return MoveCharacter(cc, Vector3.back, 0.9f, 4f);
        yield return new WaitForSeconds(0.2f);
        Assert.IsFalse(pickup.gameObject.activeSelf, "Pickup не деактивировался");
        Assert.GreaterOrEqual(collector.ResourceCount, 1, "PickupCollector не увеличил счётчик");
        Debug.Log($"[Lab6PlacementTest] PICKUP OK count={collector.ResourceCount}");

        // 2. Checkpoint.
        Place(cc, new Vector3(-19.7f, py, -15.2f));
        yield return MoveCharacter(cc, Vector3.left, 1.4f, 4f);
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(checkpoint, Checkpoint.Active, "Checkpoint не активировался");
        Debug.Log("[Lab6PlacementTest] CHECKPOINT OK");

        // 3. DamageZone -> возврат на Checkpoint.
        Place(cc, new Vector3(-18f, py, -15.1f));
        yield return MoveCharacter(cc, Vector3.back, 1.0f, 4f);
        yield return new WaitForSeconds(0.25f);
        Assert.AreEqual(1, damage.DamageCount, "DamageZone не сработала");
        float dist = Vector3.Distance(player.transform.position, checkpoint.RespawnPosition);
        Assert.Less(dist, 0.6f, "Player не вернулся на Checkpoint");
        Debug.Log($"[Lab6PlacementTest] DAMAGE OK count={damage.DamageCount} dist={dist:F2}");

        // 4. ActivationTrigger: вход включает мост, выход выключает.
        Place(cc, new Vector3(-15.2f, py, -15.1f));
        yield return MoveCharacter(cc, Vector3.back, 0.95f, 4f);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(activation.IsActivated && bridgeT.gameObject.activeSelf, "ActivationTrigger не включил мост");
        yield return MoveCharacter(cc, Vector3.back, 2.2f, 4f);
        yield return new WaitForSeconds(0.25f);
        Debug.Log($"[Lab6PlacementTest] ACTIVATION exit playerPos={player.transform.position.ToString("F2")} activated={activation.IsActivated} bridge={bridgeT.gameObject.activeSelf}");
        Assert.IsFalse(activation.IsActivated || bridgeT.gameObject.activeSelf, "ActivationTrigger не выключил мост при выходе");
        Debug.Log("[Lab6PlacementTest] ACTIVATION OK");

        // 5. GoalZone.
        Place(cc, new Vector3(-16.2f, py, -13.9f));
        yield return MoveCharacter(cc, Vector3.right, 2.0f, 4f);
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(goal.IsReached, "GoalZone не сработала");
        Debug.Log("[Lab6PlacementTest] GOAL OK");

        // 6. OnCollisionEnter: пробный куб с Rigidbody падает на пол арены.
        GameObject probeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        probeGo.name = "Lab6CollisionProbe";
        probeGo.transform.position = new Vector3(8f, 1.4f, 8f);
        Rigidbody probeBody = probeGo.AddComponent<Rigidbody>();
        probeBody.useGravity = true;
        Lab6CollisionProbe collisionProbe = probeGo.AddComponent<Lab6CollisionProbe>();
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(collisionProbe.HasCollision, "OnCollisionEnter не сработал");
        Debug.Log($"[Lab6PlacementTest] COLLISION OK collider={collisionProbe.ColliderName}");
        UnityEngine.Object.Destroy(probeGo);

        Debug.Log("[Lab6PlacementTest] COMPLETE PASS");
    }

    private static void Place(CharacterController cc, Vector3 pos)
    {
        cc.enabled = false;
        cc.transform.SetPositionAndRotation(pos, Quaternion.identity);
        cc.enabled = true;
        Physics.SyncTransforms();
    }

    private static IEnumerator MoveCharacter(CharacterController cc, Vector3 dir, float distance, float speed)
    {
        float moved = 0f;
        Vector3 n = dir.normalized;
        while (moved < distance)
        {
            float step = Mathf.Min(speed * Time.deltaTime, distance - moved);
            cc.Move(n * step);
            moved += step;
            yield return null;
        }
    }
}

public sealed class Lab6CollisionProbe : MonoBehaviour
{
    public bool HasCollision { get; private set; }
    public string ColliderName { get; private set; }

    private void OnCollisionEnter(Collision collision)
    {
        HasCollision = true;
        ColliderName = collision.collider.name;
    }
}
