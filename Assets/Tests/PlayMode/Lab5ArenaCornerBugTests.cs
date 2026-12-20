using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using ArenaSurvival.Player;

public sealed class Lab5ArenaCornerBugTests
{
    [UnityTest]
    public IEnumerator PushingBallIntoCorner_StaysInsideArena_AndPlayerCannotJumpOutFromBall()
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
        GameObject ball = GameObject.Find("Gameplay/PhysicsZone/RollingBall");
        Assert.NotNull(player, "Player РЅРµ РЅР°Р№РґРµРЅ РІ СЃС†РµРЅРµ Arena_01");
        Assert.NotNull(ball, "RollingBall РЅРµ РЅР°Р№РґРµРЅ РІ СЃС†РµРЅРµ Arena_01");

        CharacterController cc = player.GetComponent<CharacterController>();
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        Assert.NotNull(cc);
        Assert.NotNull(rb);
        Assert.NotNull(movement);

        FieldInfo speedField = typeof(PlayerMovement).GetField(
            "currentHorizontalSpeed",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(speedField, "РќРµ РЅР°Р№РґРµРЅРѕ РїРѕР»Рµ currentHorizontalSpeed Сѓ PlayerMovement");

        // РћС‚РєР»СЋС‡Р°РµРј Update РґРІРёР¶РµРЅРёСЏ, РЅРѕ РёСЃРїРѕР»СЊР·СѓРµРј С‚РѕС‚ Р¶Рµ CharacterController.Move
        // Рё С‚Рѕ Р¶Рµ РїРѕР»Рµ СЃРєРѕСЂРѕСЃС‚Рё, РєРѕС‚РѕСЂРѕРµ С‡РёС‚Р°РµС‚ ObstaclePusher.
        movement.enabled = false;

        Vector3 corner = new Vector3(10f, 0f, 10f);
        Vector3 inward = new Vector3(1f, 0f, 1f).normalized;
        float yaw = Mathf.Atan2(inward.x, inward.z) * Mathf.Rad2Deg;

        // 1. РРіСЂРѕРє СѓРїРёСЂР°РµС‚СЃСЏ РІ С€Р°СЂ Рё С‚РѕР»РєР°РµС‚ РµРіРѕ РІ СѓРіРѕР» Р°СЂРµРЅС‹.
        Vector3 ballStart = corner - inward * 1.3f;
        ballStart.y = 0.52f;
        Vector3 playerStart = ballStart - inward * 1.1f;
        playerStart.y = 0.08f;

        rb.position = ballStart;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();
        Physics.SyncTransforms();
        StagePlayer(player, cc, playerStart, yaw);
        yield return new WaitForSeconds(0.25f);

        Vector3 playerPosBefore = player.transform.position;
        Vector3 ballPosBefore = ball.transform.position;
        float maxAbsX = Mathf.Abs(playerPosBefore.x);
        float maxAbsZ = Mathf.Abs(playerPosBefore.z);
        float maxBallAbsX = Mathf.Abs(ballPosBefore.x);
        float maxBallAbsZ = Mathf.Abs(ballPosBefore.z);
        float time = 0f;
        while (time < 2.5f)
        {
            speedField.SetValue(movement, 5f);
            cc.Move(inward * 5f * Time.deltaTime);

            Vector3 p = player.transform.position;
            Vector3 b = ball.transform.position;
            maxAbsX = Mathf.Max(maxAbsX, Mathf.Abs(p.x));
            maxAbsZ = Mathf.Max(maxAbsZ, Mathf.Abs(p.z));
            maxBallAbsX = Mathf.Max(maxBallAbsX, Mathf.Abs(b.x));
            maxBallAbsZ = Mathf.Max(maxBallAbsZ, Mathf.Abs(b.z));

            time += Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(0.3f);

        Vector3 playerPosAfter = player.transform.position;
        Vector3 ballPosAfter = ball.transform.position;
        Debug.Log($"[CornerBugTest] after push: playerStart={playerPosBefore.ToString("F2")} playerEnd={playerPosAfter.ToString("F2")} maxAbs=({maxAbsX:F2},{maxAbsZ:F2}) ballStart={ballPosBefore.ToString("F2")} ballEnd={ballPosAfter.ToString("F2")} maxBallAbs=({maxBallAbsX:F2},{maxBallAbsZ:F2})");

        Assert.Greater(Vector3.Distance(playerPosBefore, playerPosAfter), 0.25f, "РРіСЂРѕРє РЅРµ СЃРґРІРёРЅСѓР»СЃСЏ вЂ” РїСЂРѕРІРµСЂРєР° С‚РѕР»РєР°РЅРёСЏ РЅРµ СЃСЂР°Р±РѕС‚Р°Р»Р°");
        Assert.Greater(Vector3.Distance(ballPosBefore, ballPosAfter), 0.05f, "РЁР°СЂ РЅРµ СЃРґРІРёРЅСѓР»СЃСЏ вЂ” РїСЂРѕРІРµСЂРєР° С‚РѕР»РєР°РЅРёСЏ РЅРµ СЃСЂР°Р±РѕС‚Р°Р»Р°");
        Assert.LessOrEqual(maxAbsX, 9.65f, "Player РІС‹С€РµР» Р·Р° РіСЂР°РЅРёС†Сѓ Р°СЂРµРЅС‹ РїСЂРё С‚РѕР»РєР°РЅРёРё С€Р°СЂР° РїРѕ X");
        Assert.LessOrEqual(maxAbsZ, 9.65f, "Player РІС‹С€РµР» Р·Р° РіСЂР°РЅРёС†Сѓ Р°СЂРµРЅС‹ РїСЂРё С‚РѕР»РєР°РЅРёРё С€Р°СЂР° РїРѕ Z");
        Assert.LessOrEqual(maxBallAbsX, 9.65f, "РЁР°СЂ РїСЂРѕРІР°Р»РёР»СЃСЏ/РІС‹Р»РµС‚РµР» Р·Р° СЃС‚РµРЅСѓ Р°СЂРµРЅС‹ РїРѕ X");
        Assert.LessOrEqual(maxBallAbsZ, 9.65f, "РЁР°СЂ РїСЂРѕРІР°Р»РёР»СЃСЏ/РІС‹Р»РµС‚РµР» Р·Р° СЃС‚РµРЅСѓ Р°СЂРµРЅС‹ РїРѕ Z");

        // 2. РЎС‚Р°РІРёРј Player РЅР° С€Р°СЂ РІ СѓРіР»Сѓ Рё РїСЂРѕР±СѓРµРј РІС‹РїСЂС‹РіРЅСѓС‚СЊ РЅР°СЂСѓР¶Сѓ (РґРІРёР¶РµРЅРёРµ Рє СѓРіР»Сѓ + РїСЂС‹Р¶РѕРє).
        Vector3 ballCorner = corner - inward * 1.15f;
        ballCorner.y = 0.5f;
        rb.position = ballCorner;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.Sleep();
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.2f);

        cc.enabled = false;
        player.transform.SetPositionAndRotation(
            ball.transform.position + Vector3.up * 1.04f,
            Quaternion.Euler(0f, yaw, 0f));
        cc.enabled = true;
        Physics.SyncTransforms();

        float verticalVelocity = 0f;
        float maxPlayerX = Mathf.Abs(player.transform.position.x);
        float maxPlayerZ = Mathf.Abs(player.transform.position.z);
        float maxPlayerY = player.transform.position.y;
        time = 0f;
        bool jumped = false;
        while (time < 2.5f)
        {
            float dt = Time.deltaTime;
            bool grounded = cc.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            if (!jumped && time >= 0.35f && grounded)
            {
                verticalVelocity = Mathf.Sqrt(1.5f * 2f * 20f);
                jumped = true;
            }
            verticalVelocity -= 20f * dt;

            speedField.SetValue(movement, 5f);
            cc.Move((inward * 5f + Vector3.up * verticalVelocity) * dt);

            Vector3 p = player.transform.position;
            maxPlayerX = Mathf.Max(maxPlayerX, Mathf.Abs(p.x));
            maxPlayerZ = Mathf.Max(maxPlayerZ, Mathf.Abs(p.z));
            maxPlayerY = Mathf.Max(maxPlayerY, p.y);
            time += dt;
            yield return null;
        }
        yield return new WaitForSeconds(0.2f);

        Vector3 finalPlayer = player.transform.position;
        Debug.Log($"[CornerBugTest] after ball jump: player={finalPlayer.ToString("F2")} maxAbs=({maxPlayerX:F2},{maxPlayerZ:F2}) maxY={maxPlayerY:F2} jumped={jumped} ball={ball.transform.position.ToString("F2")}");
        Assert.IsTrue(jumped, "РџСЂРѕРІРµСЂРєР° РїСЂС‹Р¶РєР° СЃ С€Р°СЂР° РЅРµ СЃСЂР°Р±РѕС‚Р°Р»Р° вЂ” РїСЂС‹Р¶РѕРє РЅРµ Р±С‹Р» РІС‹РїРѕР»РЅРµРЅ");
        Assert.LessOrEqual(maxPlayerX, 9.65f, "Player РІС‹РїСЂС‹РіРЅСѓР» Р·Р° Р°СЂРµРЅСѓ РёР· СѓРіР»Р° С‡РµСЂРµР· С€Р°СЂ РїРѕ X");
        Assert.LessOrEqual(maxPlayerZ, 9.65f, "Player РІС‹РїСЂС‹РіРЅСѓР» Р·Р° Р°СЂРµРЅСѓ РёР· СѓРіР»Р° С‡РµСЂРµР· С€Р°СЂ РїРѕ Z");
        Assert.LessOrEqual(maxPlayerY, 5.0f, "Player РІС‹Р»РµС‚РµР» СЃР»РёС€РєРѕРј РІС‹СЃРѕРєРѕ РёР· Р°СЂРµРЅС‹");
        Assert.LessOrEqual(Mathf.Abs(finalPlayer.x), 9.65f, "Player РѕСЃС‚Р°Р»СЃСЏ Р·Р° Р°СЂРµРЅРѕР№ РїРѕ X");
        Assert.LessOrEqual(Mathf.Abs(finalPlayer.z), 9.65f, "Player РѕСЃС‚Р°Р»СЃСЏ Р·Р° Р°СЂРµРЅРѕР№ РїРѕ Z");
    }

    private static void StagePlayer(GameObject player, CharacterController cc, Vector3 position, float yaw)
    {
        cc.enabled = false;
        player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        cc.enabled = true;
        Physics.SyncTransforms();
    }
}

