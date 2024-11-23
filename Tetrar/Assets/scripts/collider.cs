using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class collider : MonoBehaviour
{
    public Mesh meshToCollide;

    void Start()
    {
        MeshCollider meshCollider = gameObject.AddComponent<MeshCollider>();
        meshCollider.sharedMesh = meshToCollide;  // Assign your mesh here
        meshCollider.convex = true;  // Set to true if you need a convex collider
        meshCollider.isTrigger = false;  // Set to true if it should be a trigger
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
