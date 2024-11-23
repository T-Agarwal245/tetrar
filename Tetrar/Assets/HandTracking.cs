using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HandTracking : MonoBehaviour
{
    public float speedMultiplier = 200.0f;
    public UDPReciever udpReciever;
    public GameObject[] handPoints;
    public GameObject mainPoint;
    // Start is called before the first frame update

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        string data = udpReciever.data;
        data = data.Remove(data.Length - 1,1);
        string[] points = data.Split(',');
        

        for(int i = 0; i < 21; i++)
        {
            float x = (float.Parse(points[i * 3]) - float.Parse(points[0])) * 20 + float.Parse(points[21*3]) * speedMultiplier;
            float y = -(float.Parse(points[i * 3 + 1]) - float.Parse(points[1]) ) * 20 - float.Parse(points[21*3+1]) * speedMultiplier;
            float z = (float.Parse(points[i * 3 + 2]) - float.Parse(points[2])) * 20;   

            handPoints[i].transform.localPosition = new Vector3(x, y, z);
        }
        //mainPoint.transform.localPosition = new Vector3(float.Parse(points[21]) * speedMultiplier, float.Parse(points[22]) * speedMultiplier, mainPoint.transform.localPosition.z);
    }
}
