using UnityEngine;
using System.Threading;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System;

public class UDPReciever : MonoBehaviour
{
    Thread recieveThread;
    UdpClient client;
    public int port = 5052;
    public bool startRecieving = true;
    public bool printToConsole = false;
    public string data;
    
    // Start is called before the first frame update
    void Start()
    {
        recieveThread = new Thread(
            new ThreadStart(ReceiveData));
        recieveThread.IsBackground = true;
        recieveThread.Start();
    }

    // Update is called once per frame
    private void ReceiveData()
    {
        client = new UdpClient(port);
        while(startRecieving)
        {
            try
            {
                IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, 0);
                byte[] dataByte = client.Receive(ref anyIP);

                data = Encoding.UTF8.GetString(dataByte);
                if(printToConsole) { print(data); }
            }
            catch (Exception err)
            {
                print(err.ToString());
            }
        }
    }
}
