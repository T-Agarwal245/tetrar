using UnityEngine;

public class counter : MonoBehaviour
{
    public int count;
    private gameData board;

    private void Start()
    {
        board = FindFirstObjectByType<gameData>();
        Recount();
    }

    public void Recount()
    {
        count = 0;
        foreach (var piece in FindObjectsByType<lockInPlace>(FindObjectsSortMode.None))
            if (piece.CompareTag("Stuck")) count++;
        if (board) board.addStopped();
    }
}
