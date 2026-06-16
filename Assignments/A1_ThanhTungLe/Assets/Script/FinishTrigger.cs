using UnityEngine;

public class FinishTrigger : MonoBehaviour
{
    public GameManager gameManager;

    void OnTriggerEnter(Collider other)
    {
        // Check if the object entering the trigger is the player
        if (other.CompareTag("Player"))
        {
            
            gameManager.ReachFinishLine();
        }
    }
}