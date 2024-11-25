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
        // Check if the object colliding is tagged as "Stuck" and is not already "stuck"
        if (collision.gameObject.tag == "Stuck" && this.tag != "Stuck")
        {
            Vector3 currentPosition = transform.position;
            Vector3 collisionPosition = collision.transform.position;

            // Check if the colliding object is below the current object (compare Y position)
            if (collisionPosition.y < currentPosition.y)
            {
                // Check if the rotation angle and position conditions are met
                float rotationZ = transform.rotation.eulerAngles.z;
                rotationZ = (rotationZ + 180f) % 90f;
                print(Mathf.Abs(rotationZ));
                print(Mathf.Abs(currentPosition.x));

                if ((Mathf.Abs(rotationZ) <= 4 || Mathf.Abs(rotationZ) >= 86)
                    && Mathf.Abs(currentPosition.x) % 1 >= 0.4 && Mathf.Abs(currentPosition.x) % 1 <= 0.6)
                {
                    // Reset rotation to the nearest multiple of 90
                    finalQuart = Quaternion.Euler(transform.rotation.eulerAngles.x, transform.rotation.eulerAngles.y, Mathf.Round(transform.rotation.eulerAngles.z / 90) * 90);
                    transform.rotation = finalQuart;

                    // Snap position to the nearest half integer values
                    snappedX = Mathf.Round(currentPosition.x * 2) / 2;
                    snappedY = Mathf.Round(currentPosition.y);

                    transform.position = new Vector3(snappedX, snappedY, currentPosition.z);

                    // Output message to console
                    print("Snap!!");

                    // Call method to make object immovable
                    MakeImmovable();
                }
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
