using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class lockInPlace : MonoBehaviour
{
    // Start is called before the first frame update
    private bool isFlush;
    private float decimalVal;
    public float half = 0.5f;
    public Rigidbody rb;
    private (float,float) [] indices;
    float snappedX;
    float snappedY;
    float endingZ;
    Quaternion finalQuart;
    void Start()
    {
        string name = gameObject.name;
        GameObject gameData = GameObject.Find("gameData");
        rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        if(gameObject.tag == "Stuck")
        {
            transform.position = new Vector3(snappedX, snappedY, transform.position.z);
            finalQuart = Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, Mathf.Round(transform.rotation.eulerAngles.z / 90) * 90);
            transform.rotation = finalQuart;
        }
        
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.tag == "Stuck")
        {
            Vector3 currentPosition = transform.position;

            // Check if the rotation angle and position conditions are met
            float rotationZ = transform.rotation.eulerAngles.z;
            rotationZ = (rotationZ + 180f) % 360f - 180f;
            print(Mathf.Abs(rotationZ));
            if (Mathf.Abs(rotationZ) >= 80 && Mathf.Abs(rotationZ) <= 100
                && Mathf.Abs(currentPosition.x) % 1 >= 0.4 && Mathf.Abs(currentPosition.x) % 1 <= 0.6)
            {
                // Reset rotation to identity (no rotation)
                finalQuart = Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, Mathf.Round(transform.rotation.eulerAngles.z / 90) * 90);
                transform.rotation = finalQuart;

                // Snap position to nearest integer values
                snappedX = Mathf.Round(currentPosition.x);
                 snappedY = Mathf.Round(currentPosition.y);

                transform.position = new Vector3(snappedX, snappedY, currentPosition.z);

                // Output message to console
                print("Snap!!");

                // Call method to make object immovable
                MakeImmovable();
            }
        }
    }

    void MakeImmovable()
    {
        gameObject.tag = "Stuck";
        // Option 1: Make the Rigidbody kinematic
        rb.isKinematic = true;

        // Option 2: Freeze position and rotation
        rb.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ |
                         RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;

        // Optionally, disable any script that moves the cube
        var move_blocks = GetComponent<move_blocks>(); // Assuming the script that moves the cube is called MoveScript
        if (move_blocks != null)
        {
            move_blocks.enabled = false;
        }

    }
}
