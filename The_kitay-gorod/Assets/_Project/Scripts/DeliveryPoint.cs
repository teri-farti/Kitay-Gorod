using UnityEngine; 

public class DeliveryPoint : MonoBehaviour 
{
    public GameManager gameManager; 

    void OnTriggerEnter(Collider other) 
    {
        if (other.CompareTag("Player")) 
        {
            gameManager.CompleteDelivery(); 
        }
    }
}
