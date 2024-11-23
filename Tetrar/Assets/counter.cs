using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class counter : MonoBehaviour
{
    public int count;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {

            // Find all GameObjects with the tag "Stuck"
            GameObject[] stuckObjects = GameObject.FindGameObjectsWithTag("Stuck");

            // Update the counter based on the number of found objects
            count = stuckObjects.Length-1;

        
    
}
}
