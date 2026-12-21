using UnityEngine;

public class LineCode : MonoBehaviour
{
    public Transform origin;
    public Transform destination;
    private LineRenderer line;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.startWidth = line.endWidth = 0.1f;

        // The line endpoints move, but the prefab's box stays at the world origin.
        if (TryGetComponent(out BoxCollider box)) box.enabled = false;
    }

    private void LateUpdate()
    {
        line.SetPosition(0, origin.position);
        line.SetPosition(1, destination.position);
    }
}
