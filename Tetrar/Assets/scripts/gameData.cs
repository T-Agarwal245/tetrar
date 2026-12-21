using UnityEngine;

public class gameData : MonoBehaviour
{
    public readonly bool[,] state = new bool[10, 20];

    // Only landed pieces belong in the grid. The scene's large wall and
    // backdrop objects also have "Cube" in their names.
    public void addStopped()
    {
        System.Array.Clear(state, 0, state.Length);
        foreach (var piece in FindObjectsByType<lockInPlace>(FindObjectsSortMode.None))
        {
            if (!piece.CompareTag("Stuck")) continue;
            foreach (Transform cube in piece.transform)
            {
                int column = Mathf.RoundToInt(cube.position.x + 4.5f);
                int row = Mathf.RoundToInt(cube.position.y);
                if (column >= 0 && column < state.GetLength(0) && row >= 0 && row < state.GetLength(1))
                    state[column, row] = true;
            }
        }
    }
}
