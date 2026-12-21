using System.Collections;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameTests
{
    private spawn_blocks spawner;
    private HandTracking tracking;

    [UnitySetUp]
    public IEnumerator OpenScene()
    {
        TrackerPreview.AutoStart = false;
        yield return SceneManager.LoadSceneAsync("SampleScene");
        yield return null;
        spawner = GameObject.Find("blockSpawner").GetComponent<spawn_blocks>();
        tracking = Object.FindFirstObjectByType<HandTracking>();
        Assert.IsNotNull(tracking.udpReciever);
        Assert.IsNotNull(spawner._currentBlock);
        Assert.IsFalse(Camera.main.orthographic);
        Assert.AreEqual(0, Object.FindFirstObjectByType<counter>().count);
    }

    [TearDown]
    public void RestoreCameraSetting() => TrackerPreview.AutoStart = true;

    [UnityTest]
    public IEnumerator NoTrackerStillAllowsGravityAndTimedSpawns()
    {
        var first = spawner._currentBlock.GetComponent<Rigidbody>();
        Assert.IsTrue(first.useGravity);
        Assert.IsFalse(first.isKinematic);
        Assert.AreEqual(4, spawner.spawnDelay);
        yield return new WaitForSeconds(0.4f);
        Assert.Less(first.position.y, 20);
        Assert.Less(first.velocity.y, 0);
        yield return new WaitForSeconds(3.8f);
        Assert.IsTrue(first);
        Assert.AreNotEqual(first.gameObject, spawner._currentBlock);
        Assert.AreEqual(2, Object.FindObjectsByType<lockInPlace>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator ResetClearsTheBoardAndRestartsOneSpawnTimer()
    {
        var score = Object.FindFirstObjectByType<counter>();
        var board = Object.FindFirstObjectByType<gameData>();
        var falling = spawner._currentBlock;
        var landed = Object.Instantiate(Resources.Load<GameObject>("Square piece"),
            new Vector3(-1.5f, 1, 0), Quaternion.identity);
        yield return new WaitForSeconds(1.2f);
        Assert.AreEqual(1, score.count);
        Assert.IsTrue(board.state[3, 0]);

        spawner.ResetGame();
        Assert.AreEqual(0, score.count);
        foreach (bool occupied in board.state) Assert.IsFalse(occupied);
        Assert.IsFalse(falling.activeSelf);
        Assert.IsFalse(landed.activeSelf);
        var fresh = spawner._currentBlock;
        Assert.IsTrue(fresh.GetComponent<Rigidbody>().useGravity);
        Assert.AreEqual(20f, fresh.transform.position.y);

        spawner.ResetGame();
        yield return new WaitForSeconds(3.2f); // Past the original spawn deadline.
        Assert.IsFalse(fresh);
        Assert.AreEqual(1, Object.FindObjectsByType<lockInPlace>(FindObjectsSortMode.None).Length);
        yield return new WaitForSeconds(1f);
        Assert.AreEqual(2, Object.FindObjectsByType<lockInPlace>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator ResetReleasesHeldBlockAndKeepsTracking()
    {
        var receiver = tracking.udpReciever;
        var target = new Vector3(0, 4, 0);
        Object.Instantiate(Resources.Load<GameObject>("line piece"), target, Quaternion.identity);
        using var sender = new UdpClient();
        byte[] bytes = Encoding.UTF8.GetBytes(PinchPacket(target));
        sender.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Loopback, receiver.port));
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(tracking.Holding);

        spawner.ResetGame();
        Assert.IsFalse(tracking.Holding);
        Assert.IsTrue(tracking.Tracking);
        Assert.IsTrue(receiver.Listening);
        Assert.AreEqual(1, Object.FindObjectsByType<lockInPlace>(FindObjectsSortMode.None).Length);
    }

    [UnityTest]
    public IEnumerator AllSevenPiecesHaveDynamicCompoundColliders()
    {
        Assert.AreEqual(7, spawner._blocks.Length);
        foreach (string name in spawner._blocks)
        {
            Object.Destroy(spawner._currentBlock);
            spawner._nextBlock = name;
            spawner.SpawnBlock();
            yield return null;
            var piece = spawner._currentBlock;
            Assert.IsTrue(piece, name);
            Assert.AreEqual(4, piece.GetComponentsInChildren<BoxCollider>().Length);
            Assert.AreEqual(1, piece.GetComponents<MeshCollider>().Length);
            Assert.IsFalse(piece.GetComponent<Rigidbody>().isKinematic);
            Assert.AreEqual(RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX |
                RigidbodyConstraints.FreezeRotationY, piece.GetComponent<Rigidbody>().constraints);
        }
    }

    [UnityTest]
    public IEnumerator OnlyAlignedPiecesLockAndScoreOnTheActualFloor()
    {
        Object.Destroy(spawner._currentBlock);
        var prefab = Resources.Load<GameObject>("Square piece");
        var straight = Object.Instantiate(prefab, new Vector3(-1.5f, 1, 0), Quaternion.identity);
        var loose = Object.Instantiate(prefab, new Vector3(3, 1, 0), Quaternion.identity);
        yield return new WaitForSeconds(1.2f);

        Assert.IsTrue(straight.CompareTag("Stuck"));
        Assert.IsTrue(straight.GetComponent<Rigidbody>().isKinematic);
        Assert.IsFalse(loose.GetComponent<Rigidbody>().isKinematic);
        float floor = GameObject.Find("Plane").GetComponent<Collider>().bounds.max.y;
        Assert.AreEqual(floor + 0.5f, straight.transform.position.y, 0.001f);
        Assert.AreEqual(1, Object.FindFirstObjectByType<counter>().count);
        Assert.IsTrue(Object.FindFirstObjectByType<gameData>().state[3, 0]);

        // This pivot sits above both of its supporting cubes after a half turn.
        var upper = Object.Instantiate(prefab, new Vector3(-2.5f, 4, 0), Quaternion.Euler(0, 0, 180));
        yield return new WaitForSeconds(1.2f);
        Assert.IsTrue(upper.CompareTag("Stuck"));
        Assert.AreEqual(floor + 3.5f, upper.transform.position.y, 0.001f);
        Assert.AreEqual(2, Object.FindFirstObjectByType<counter>().count);
    }

    [UnityTest]
    public IEnumerator DisablingTheReceiverReleasesItsPort()
    {
        var receiver = tracking.udpReciever;
        receiver.enabled = false;
        using (var probe = new UdpClient(new IPEndPoint(IPAddress.Loopback, receiver.port)))
            Assert.IsTrue(probe.Client.IsBound);
        receiver.enabled = true;
        yield return null;
        Assert.IsFalse(receiver.TryRead(out _));
    }

    [Test]
    public void IgnoreBadPacketsAndKeepTheLastCoordinate()
    {
        var pose = new Vector3[22];
        Assert.IsFalse(HandTracking.TryParse(null, pose));
        Assert.IsFalse(HandTracking.TryParse("", pose));
        Assert.IsFalse(HandTracking.TryParse("1,2,3", pose));
        string packet = PinchPacket(Vector2.zero);
        Assert.IsFalse(HandTracking.TryParse("NaN" + packet.Substring(1), pose));
        Assert.IsFalse(HandTracking.TryParse("Infinity" + packet.Substring(1), pose));
        Assert.IsFalse(HandTracking.TryParse(packet + ",0", pose));
        Assert.IsTrue(HandTracking.TryParse(packet + ",", pose));
        Assert.AreEqual(0.125f, pose[21].z);
    }

    // Project a synthetic pinch onto a known point on the blocks' z=0 plane.
    private string PinchPacket(Vector2 target, bool twist = false, bool open = false)
    {
        Transform parent = tracking.handPoints[0].transform.parent;
        Vector3 camera = Camera.main.transform.position;
        Vector3 pinch = Vector3.Lerp(camera, target, (parent.position.z - camera.z) / -camera.z);
        Vector3 wrist = parent.InverseTransformPoint(pinch - (twist ? Vector3.left : Vector3.up) * 2);
        var values = new float[66];
        float spread = open ? 0.06f : 0.008f;
        values[12] = (twist ? -0.1f : 0) - spread;
        values[24] = (twist ? -0.1f : 0) + spread;
        values[13] = values[25] = twist ? 0 : -0.1f;
        values[63] = wrist.x / tracking.speedMultiplier;
        values[64] = -wrist.y / tracking.speedMultiplier;
        values[65] = 0.125f;
        return string.Join(",", System.Array.ConvertAll(values, v => v.ToString(CultureInfo.InvariantCulture)));
    }

    [UnityTest]
    public IEnumerator PinchMovesTwistsAndReleasesOnOpenOrLostTracking()
    {
        Object.Destroy(spawner._currentBlock);
        var prefab = Resources.Load<GameObject>("line piece");
        var body = Object.Instantiate(prefab, new Vector3(0, 4, 0), Quaternion.identity).GetComponent<Rigidbody>();
        using var sender = new UdpClient();
        var destination = new IPEndPoint(IPAddress.Loopback, tracking.udpReciever.port);
        void Send(string packet)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(packet);
            sender.Send(bytes, bytes.Length, destination);
        }

        Send(PinchPacket(new Vector2(0, 4)));
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(tracking.Tracking);
        Assert.IsTrue(tracking.Pinching);
        Assert.IsTrue(tracking.Holding);
        Assert.IsFalse(body.useGravity);
        Send(PinchPacket(new Vector2(1, 4), twist: true));
        yield return new WaitForSeconds(0.2f);
        Assert.Greater(body.position.x, 0.5f);
        Assert.Greater(Quaternion.Angle(body.rotation, Quaternion.identity), 5);
        Send(PinchPacket(body.position, open: true));
        yield return new WaitForSeconds(0.08f);
        Assert.IsTrue(tracking.Tracking);
        Assert.IsFalse(tracking.Pinching);
        Assert.IsFalse(tracking.Holding);
        Assert.IsTrue(body.useGravity);
        Send(PinchPacket(body.position));
        yield return new WaitForSeconds(0.08f);
        Assert.IsFalse(body.useGravity);
        Send("broken");
        yield return new WaitForSecondsRealtime(0.45f);
        Assert.IsTrue(body.useGravity);
        Assert.IsFalse(tracking.Tracking);
        Assert.IsFalse(tracking.Holding);
        Assert.IsFalse(tracking.handPoints[0].activeInHierarchy);
    }
}
