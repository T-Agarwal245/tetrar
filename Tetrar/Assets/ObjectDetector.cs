using UnityEngine;

public class ObjectDetector : MonoBehaviour
{
    public GameObject thumb;
    public GameObject finger;
    public GameObject wrist;

    private Camera view;
    private Rigidbody held;
    private Vector3 localGrab;
    private Quaternion initialRotation;
    private float initialAngle;
    private bool wasPinching;
    public bool Pinching => wasPinching;
    public bool Holding => held != null;

    private void Awake() => view = Camera.main;

    private void FixedUpdate()
    {
        if (!thumb || !finger || !wrist || !view)
        {
            Release();
            return;
        }

        Vector3 a = thumb.transform.position;
        Vector3 b = finger.transform.position;
        // A wider release threshold prevents noisy landmarks from dropping the piece.
        float span = Vector3.Distance(a, b);
        if (span > (wasPinching ? 1.5f : 1.1f))
        {
            Release();
            return;
        }
        wasPinching = true;

        // The hand is in front of the blocks. Follow the camera ray through the
        // pinch to the playing plane, so grabs line up with the visible fingers.
        Vector3 pinch = (a + b) * 0.5f;
        Vector3 direction = pinch - view.transform.position;
        if (direction.z <= 0.001f)
        {
            Release();
            return;
        }
        Ray ray = new Ray(view.transform.position, direction);
        float distance = -ray.origin.z / ray.direction.z;
        Vector3 target = ray.GetPoint(distance);
        Vector2 axis = pinch - wrist.transform.position;
        float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;

        if (!held)
        {
            if (axis.sqrMagnitude < 0.01f ||
                !Physics.Raycast(ray, out RaycastHit hit, distance + 1f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return;

            Rigidbody body = hit.rigidbody;
            if (!body || body.isKinematic || body.CompareTag("Stuck") || !body.GetComponent<lockInPlace>()) return;
            held = body;
            initialRotation = body.rotation;
            initialAngle = angle;
            localGrab = Quaternion.Inverse(initialRotation) * (target - body.position);
            held.useGravity = false;
        }

        if (held.isKinematic || held.CompareTag("Stuck"))
        {
            held = null;
            return;
        }

        // Retain the original free rotation and speed limits. Drive the dynamic
        // body without teleporting it through other pieces or the walls.
        Quaternion rotation = held.rotation;
        if (axis.sqrMagnitude >= 0.01f)
        {
            float twist = Mathf.DeltaAngle(initialAngle, angle);
            Quaternion desired = Quaternion.AngleAxis(twist, Vector3.forward) * initialRotation;
            rotation = Quaternion.RotateTowards(rotation, desired, 150f * Time.fixedDeltaTime);
            held.MoveRotation(rotation);
        }
        Vector3 error = target - rotation * localGrab - held.position;
        error.z = 0;
        held.velocity = Vector3.ClampMagnitude(error / Time.fixedDeltaTime, 10f);
    }

    private void OnDisable() => Release();

    internal void Release()
    {
        wasPinching = false;
        if (held && !held.isKinematic) held.useGravity = true;
        held = null;
    }
}
