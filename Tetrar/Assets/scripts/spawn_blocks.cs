using UnityEngine;

public class spawn_blocks : MonoBehaviour
{
    public string _nextBlock;
    public GameObject _currentBlock;
    public float spawnDelay = 4f;
    public string[] _blocks =
    {
        "line piece", "left L piece", "right L piece", "Square piece",
        "T piece", "S piece", "Z piece"
    };

    private float nextSpawnTime;

    private void Start() => SpawnNext();

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) ResetGame();
        else if (Time.time >= nextSpawnTime) SpawnNext();
    }

    public void ResetGame()
    {
        FindFirstObjectByType<ObjectDetector>()?.Release();
        foreach (var piece in FindObjectsByType<lockInPlace>(FindObjectsSortMode.None))
        {
            // Exclude old pieces from the recount before Destroy runs at frame end.
            piece.gameObject.SetActive(false);
            Destroy(piece.gameObject);
        }
        FindFirstObjectByType<counter>()?.Recount();
        SpawnNext();
    }

    private void SpawnNext()
    {
        _nextBlock = _blocks[Random.Range(0, _blocks.Length)];
        SpawnBlock();
        nextSpawnTime = Time.time + spawnDelay;
    }

    public void SpawnBlock()
    {
        // Older scene data uses "square piece", while the asset starts with a capital.
        string resource = _nextBlock == "square piece" ? "Square piece" : _nextBlock;
        GameObject prefab = Resources.Load<GameObject>(resource);
        if (!prefab)
        {
            Debug.LogWarning($"Missing block prefab '{resource}'.", this);
            return;
        }

        Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        _currentBlock = Instantiate(prefab, new Vector3(0, 20, 0), rotation);
    }
}
