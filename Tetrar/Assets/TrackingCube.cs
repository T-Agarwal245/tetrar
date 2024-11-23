using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TrackingCube : MonoBehaviour
{
    public GameObject thumb;
    public GameObject finger;
    float width = 1; 
    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        width = Vector3.Distance(thumb.transform.position, finger.transform.position);
        transform.localScale = new Vector3(transform.localScale.x, transform.localScale.y, width);

        Vector3 direction = thumb.transform.position - finger.transform.position;
        direction.Normalize();

        // Calculate the target rotation
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

        // Apply the rotation to the object
        transform.rotation = targetRotation;

        transform.position = (thumb.transform.position + finger.transform.position) / 2;
    }
}
