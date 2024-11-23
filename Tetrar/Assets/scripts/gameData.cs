using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class gameData : MonoBehaviour
{
    // Start is called before the first frame update
    public bool[,] state;
    List<GameObject> cubeObjects;
    GameObject[,] cubes;
    void Start()
    {
        state = new bool[10,20];
    }

    // Update is called once per frame
    void Update()
    {
        
        int count = 0;
        for(int i = 0; i < state.GetLength(0); i++){
            for(int j = 0; j < state.GetLength(1); j++){
                if (state[i,j]){
                    count++;
                }

                if (count == state.GetLength(0)){
                    Destroy(cubes[i,j]);
                }


            }
        }
    }

    public void addStopped(){
    {
        // Fetch all GameObjects with "Cube" in their name
        cubeObjects = FindAllGameObjectsWithCube();
        
        // Process each cube object to check its position
        foreach (GameObject cube in cubeObjects)
        {
            Vector3 position = cube.transform.position;
            float x = position.x;
            float y = position.y;

            // Check if the x-coordinate and y-coordinate is a whole number
            if (x % 1 == 0)
            {
                int row = (int) x;
                int col = (int) y;
                state[row,col] = true;
                cubes[row,col] = cube;
            }
        }
    }

    
}
    List<GameObject> FindAllGameObjectsWithCube()
    {
        GameObject[] allObjects = GameObject.FindObjectsOfType<GameObject>();
        List<GameObject> cubeObjects = new List<GameObject>();

        // Check if the name contains "Cube"
        foreach (GameObject obj in allObjects)
        {
            if (obj.name.Contains("Cube"))
            {
                cubeObjects.Add(obj);
            }
        }
        return cubeObjects;
    }
}
