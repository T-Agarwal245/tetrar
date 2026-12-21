using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// Keep the original script asset and serialized field names used by both hand prefabs.
public class UDPRecieve : MonoBehaviour
{
    public int port = 5052;
    public bool startRecieving = true;
    public bool printToConsole;
    private UdpClient client;
    public bool Listening => client != null && startRecieving;

    private void OnEnable()
    {
        if (!startRecieving) return;
        try
        {
            client = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
            client.Client.Blocking = false;
        }
        catch (SocketException ex)
        {
            Debug.LogWarning($"Cannot start hand tracking on localhost:{port}. {ex.Message}");
            Close();
        }
    }

    // Poll instead of leaving a thread blocked in Receive after exiting Play Mode.
    public bool TryRead(out string packet)
    {
        packet = null;
        if (client == null || !startRecieving) return false;

        try
        {
            byte[] latest = null;
            IPEndPoint sender = null;
            for (int i = 0; i < 32 && client.Client.Poll(0, SelectMode.SelectRead); i++)
            {
                byte[] bytes = client.Receive(ref sender);
                if (bytes.Length > 0 && bytes.Length <= 4096) latest = bytes;
            }
            if (latest != null) packet = Encoding.UTF8.GetString(latest);
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock) { }
        catch (SocketException ex)
        {
            Debug.LogWarning($"Hand tracking stopped. {ex.Message}");
            Close();
        }
        if (printToConsole && packet != null) Debug.Log(packet);
        return packet != null;
    }

    private void OnDisable() => Close();

    private void Close()
    {
        client?.Close();
        client = null;
    }
}
