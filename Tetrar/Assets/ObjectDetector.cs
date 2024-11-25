using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObjectDetector : MonoBehaviour
{
    public GameObject thumb;
    public GameObject finger;
    public GameObject wrist;
    private float distance;
    Ray thumbRay;
    Ray fingerRay;
    Vector3 offsetVector;
    Vector3 initialAngle;
    Quaternion initialRotation;
    Vector3 thumbToFingerVector;
    GameObject collidingObject = null;
    float thumbToFingerDistance;
    Plane handGrabPlane;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void FixedUpdate()
    {
        handGrabPlane = new Plane(thumb.transform.position, finger.transform.position, wrist.transform.position);

        if (collidingObject == null)
        {
            if(findObject())
            {
         
                thumbToFingerDistance = Vector3.Distance(thumb.transform.position, finger.transform.position);
                print(collidingObject);
                collidingObject.GetComponent<Rigidbody>().useGravity = false;
                
                offsetVector = (thumb.transform.position - collidingObject.transform.position);
                initialRotation = collidingObject.transform.rotation;

                distance = Vector3.Distance(thumb.transform.position, finger.transform.position);
            }
        }
        else
        {
            
            Vector3 thumbPositionWithOffset = thumb.transform.position - offsetVector;
            Rigidbody rb = collidingObject.GetComponent<Rigidbody>();

            // Calculate the direction to rotate the object towards
            // Calculate the direction to rotate the object towards
            Vector3 targetDirection =  handGrabPlane.normal - initialAngle;
            targetDirection.z = 0; // Ensure z-axis is aligned with the plane
            Quaternion targetRotation = Quaternion.LookRotation(Vector3.forward, targetDirection);

            // Calculate the angular difference
            Quaternion relativeRotation = Quaternion.Inverse(initialRotation) * targetRotation;

            // Apply the relative rotation smoothly
            float angleDifference = Quaternion.Angle(rb.rotation, relativeRotation);


            // Define a threshold for substantial rotation
            float rotationThreshold = 10f; // Adjust this threshold as needed

            if (angleDifference > rotationThreshold)
            {
                // Smoothly rotate the object towards the target rotation
                float maxRotationSpeed = 150f; // Maximum rotation speed
                float minRotationSpeed = 150f; // Minimum rotation speed
                float normalizedAngleDifference = Mathf.Clamp01(angleDifference / rotationThreshold);

                // Dynamically adjust rotation speed based on angle difference
                float rotationSpeed = Mathf.Lerp(minRotationSpeed, maxRotationSpeed, normalizedAngleDifference);

                // Interpolate the current rotation towards the target rotation
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, targetRotation, rotationSpeed * Time.deltaTime));
            }


            float distanceToThumb = Vector3.Distance(thumbPositionWithOffset, collidingObject.transform.position);
            Vector3 directionToThumb = (thumbPositionWithOffset - collidingObject.transform.position).normalized;

            // Calculate force to apply (you can adjust the force magnitude as needed)
            float forceMagnitude = 10f; // Example force magnitude

            if(collidingObject.tag == "Stuck")
            {
                collidingObject = null;
            }

            if (distanceToThumb > 0.1)
            {
                Vector3 force = directionToThumb * forceMagnitude;
                if (rb != null)
                {
                    Vector3 velocity = directionToThumb * forceMagnitude;

                    // Apply the velocity to the Rigidbody
                    rb.velocity = velocity;
                }
            }
            else
            {
                rb.velocity = new Vector3(0,0,0);
            }

            // Apply force to the Rigidbody of collidingObject
            
            
            if (distanceToThumb > distance*1.20 || Vector3.Distance(thumb.transform.position, finger.transform.position) > thumbToFingerDistance*1.1)
            {
                collidingObject.GetComponent<Rigidbody>().useGravity = true;
                collidingObject = null;
            }
        }
    }

    bool findObject()
    {
        // Create rays from thumb and finger towards otherThumb and otherFinger
        thumbRay = new Ray(thumb.transform.position, (finger.transform.position - thumb.transform.position).normalized);
        
        // Perform raycasting and check for hits
        if (Physics.Raycast(thumbRay, out RaycastHit hitThumb))
        {

            // Check if the collider hit by thumb and finger rays is the same
            
            //Your gameObject has a parent
            if ((hitThumb.collider.gameObject.name.Contains("Cube") || hitThumb.collider.gameObject.name.Contains("piece")) && Vector3.Distance(thumb.transform.position, finger.transform.position) < 1.5
                )
            {
                if(hitThumb.collider.gameObject.transform.parent.gameObject != null)
                {
                    if(hitThumb.collider.gameObject.transform.parent.gameObject.GetComponent<Rigidbody>().isKinematic == true)
                    {
                        return false;
                    }
                    collidingObject = hitThumb.collider.gameObject.transform.parent.gameObject;
                }
                else
                {

                    collidingObject = hitThumb.collider.gameObject;
                }
                print("hit");
                
                return true;
                // Add FixedJoint component to the hit object if it doesn't already have one

            }
            
        }
        return false;
    }
}
