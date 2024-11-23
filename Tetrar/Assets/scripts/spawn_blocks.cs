using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spawn_blocks : MonoBehaviour {
    public string _nextBlock;
    public GameObject _currentBlock ;
    public float spawnDelay = 4.0f;

    Quaternion rotation = Quaternion.Euler(0, 0, 0);

    public string[] _blocks = new string[]
    {
        "line piece",
        "left L piece",
        "right L piece",
        "square piece",
        "T piece",
        "S piece",
        "Z piece"
    };


    void Start () {
        _nextBlock = "";
        _currentBlock = null;
    }

    void Update() {
        if (_currentBlock == null) {
            StartCoroutine(ChooseAndSpawnNext());
        }
    }

    IEnumerator ChooseAndSpawnNext() {
        ChooseNext();
        yield return new WaitForSeconds(spawnDelay); // Wait for spawnDelay seconds before continuing
        _currentBlock = null;
    }

    private void ChooseNext() {
        _nextBlock = _blocks[Random.Range(0, _blocks.Length)];
        SpawnBlock();
        
    
    }

    public void SpawnBlock(){
        Vector3 spawnPoint = new Vector3(0,20,0);


        // allows for a script to be added to the instantiated block
        // GameObject blockprefab = Resources.Load<GameObject>(_nextBlock);

        // if(blockprefab != null) {
        //     _currentBlock = Instantiate(blockprefab, spawnPoint, rotation);
        //     _currentBlock.AddComponent<move_blocks>();
        // }


        Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));

        _currentBlock = Instantiate(Resources.Load<GameObject>(_nextBlock), spawnPoint, rotation);
        // _currentBlock.AddComponent<move_blocks>();
        
        

        // if (_nextBlock == "line"){
        //     _currentBlock = Instantiate(Resources.Load("line"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "left L"){
        //     _currentBlock = Instantiate(Resources.Load("left L"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "right L"){
        //     _currentBlock = Instantiate(Resources.Load("right L"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "square"){
        //     _currentBlock = Instantiate(Resources.Load("square"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "T"){
        //     _currentBlock = Instantiate(Resources.Load("T"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "S"){
        //     _currentBlock = Instantiate(Resources.Load("S"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        // if (_nextBlock == "Z"){
        //     _currentBlock = Instantiate(Resources.Load("Z"),
        //     spawnPoint, rotation)
        //     as GameObject;
        // }
        
    }
}