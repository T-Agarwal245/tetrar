using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class lockInPlace : MonoBehaviour
{
    public Rigidbody rb;

    private void Awake() => rb = GetComponent<Rigidbody>();

    private void OnCollisionStay(Collision collision)
    {
        if (rb.isKinematic || !collision.gameObject.CompareTag("Stuck")) return;

        // Keep the original narrow tolerances. Crooked pieces stay loose and
        // continue to tumble until the player lines them up.
        Vector3 position = rb.position;
        float x = Mathf.Floor(position.x) + 0.5f;
        float angle = rb.rotation.eulerAngles.z;
        float snapped = Mathf.Round(angle / 90f) * 90f;
        if (Mathf.Abs(position.x - x) > 0.1f || Mathf.Abs(angle - snapped) > 4f) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            if (contact.normal.y < 0.9f) continue;

            // The scene floor is offset from world zero, and a piece's pivot
            // can be several cubes away from the actual supporting contact.
            Quaternion rotation = Quaternion.Euler(0, 0, snapped);
            Vector3 local = contact.thisCollider.transform.localPosition;
            float y = contact.otherCollider.bounds.max.y + 0.5f - Mathf.Round((rotation * local).y);
            if (Mathf.Abs(position.y - y) > 0.25f) continue;

            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            rb.isKinematic = true;
            rb.constraints = RigidbodyConstraints.FreezeAll;
            transform.SetPositionAndRotation(new Vector3(x, y, position.z), rotation);
            gameObject.tag = "Stuck";
            if (TryGetComponent(out move_blocks movement)) movement.enabled = false;
            FindFirstObjectByType<counter>()?.Recount();
            return;
        }
    }
}
