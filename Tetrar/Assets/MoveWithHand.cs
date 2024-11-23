using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MoveWithHand : MonoBehaviour
{
    public GameObject thumb;
    public GameObject index;
    bool isThumbTouching;
    bool isFingerTouching;
    Vector3 offsetVector;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(isThumbTouching && isFingerTouching)
        {
            print("connected");
            offsetVector = thumb.transform.position - transform.position;
            transform.position = thumb.transform.position - offsetVector;
        }
        else
        {
            print("disconnected");
        }
    }

    void OnTriggerEnter(Collider col)
    {
        if(col.gameObject == thumb)
        {
            isThumbTouching = true;
            
        }
        if(col.gameObject == index)
        {
            isFingerTouching = true;
        }
        if (col.gameObject == index && col.gameObject == thumb)
        {
            print("wooo");
            offsetVector = thumb.transform.position - transform.position;

        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.gameObject == index)
        {
            isFingerTouching = false;
        }
        if (other.gameObject == thumb)
        {
            isThumbTouching = false;
        }
    }
}
