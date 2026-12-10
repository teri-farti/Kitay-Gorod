using UnityEngine; 

public class GameManager : MonoBehaviour 
{
    public float remainingTime = 120f; 
    public float collisionPenalty = 5f;
    public int deliveryReward = 100; 

    private string cityName = ""; 
    private string deliveryPoint = ""; 
    private int score = 0; 

    private bool orderReceived = false; 
    private bool gameOver = false; 
    private bool deliveryCompleted = false; 

    public void SetOrder(OrderData order) 
    {
        if (order == null) 
        {
            Debug.LogError("Информация о заказе отсутствует."); 
            return; 
        }

        cityName = order.city; 
        deliveryPoint = order.delivery_point; 
        remainingTime = order.time; 

        orderReceived = true; 

        Debug.Log("Заказ получен: " + deliveryPoint); 
    }

    void Update() 
    {
        if (!orderReceived || gameOver)
        {
            return; 
        }

        remainingTime -= Time.deltaTime; 

        if (remainingTime <= 0f)
        {
            remainingTime = 0f; 
            EndGame(false); 
        }
    }

    public void ApplyPenalty() 
    {
        if (gameOver) 
        {
            return; 
        }

        remainingTime -= collisionPenalty; 

        Debug.Log("Столкновение! Потеряно " + collisionPenalty + " секунд."); 

        if (remainingTime <= 0f) 
        {
            remainingTime = 0f;
            EndGame(false); 
        }
    }

    public void CompleteDelivery() 
    {
        if (gameOver || !orderReceived)
        {
            return; 
        }

        deliveryCompleted = true; 
        score += deliveryReward; 

        EndGame(true); 
    }

    void EndGame(bool success) 
    {
        gameOver = true; 

        if (success) 
        {
            Debug.Log("Заказ успешно доставлен!"); 
        }
        else 
        {
            Debug.Log("Время закончилось! Заказ не доставлен."); 
        }
    }

    void OnGUI() 
    {
        GUI.Box(new Rect(10, 10, 350, 125), "СИМУЛЯТОР ДОСТАВЩИКА");

        GUI.Label(new Rect(25, 40, 320, 25), "Город: " + cityName); 

        GUI.Label(new Rect(25, 65, 320, 25), "Доставка: " + deliveryPoint); 

        GUI.Label(new Rect(25, 90, 320, 25), "Время: " + Mathf.CeilToInt(remainingTime) + " сек."); 

        GUI.Label(new Rect(25, 115, 320, 25), "Очки: " + score); 

        if (gameOver) 
        {
            GUI.Box(new Rect(Screen.width / 2 - 150, Screen.height / 2 - 60, 300, 120), "Игра завершена"); 

            string result = deliveryCompleted ? "Заказ успешно доставлен!" : "Заказ не доставлен."; 

            GUI.Label(new Rect(Screen.width / 2 - 125, Screen.height / 2 - 20, 250, 30), result); 

            GUI.Label(new Rect(Screen.width / 2 - 125, Screen.height / 2 + 10, 250, 30), "Ваш результат: " + score); 
        }
    }
}
