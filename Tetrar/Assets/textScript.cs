using UnityEngine;
using UnityEngine.UI; // Don't forget this line

public class Script : MonoBehaviour
{
    public Text counterText;

    // Update is called once per frame
    void Update()
    {
        // Find all GameObjects with the tag "Stuck"
        GameObject[] stuckObjects = GameObject.FindGameObjectsWithTag("Stuck");

        // Update the counter based on the number of found objects
        int count = stuckObjects.Length;

        // Update the UI text to display the count
        counterText.text = "Score: " + count;
    }
}