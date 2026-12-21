using UnityEngine;

public class collider : MonoBehaviour
{
    public Mesh meshToCollide;

    private void Start()
    {
        // These pieces already have a BoxCollider per cube. Don't add a second
        // empty MeshCollider when no custom mesh was supplied.
        if (!meshToCollide) return;
        if (!TryGetComponent(out MeshCollider meshCollider))
            meshCollider = gameObject.AddComponent<MeshCollider>();
        meshCollider.convex = true;
        meshCollider.sharedMesh = meshToCollide;
    }
}
