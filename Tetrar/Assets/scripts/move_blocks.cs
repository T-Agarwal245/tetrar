using UnityEngine;

public class move_blocks : MonoBehaviour {
    public float speed = 5.0f; // The force applied downwards

    private Rigidbody rb;

    void Start() {
        rb = GetComponent<Rigidbody>();
        if (rb == null) {
            Debug.LogError("Rigidbody component not found on the block prefab!");
        }
    }

    void FixedUpdate() {
        ApplyDownwardForce();
    }

    void ApplyDownwardForce() {
        if (rb != null) {
            // Applying a downward force instead of moving position
            rb.AddForce(new Vector3(0, -speed, 0), ForceMode.Acceleration);
        }
    }
}
