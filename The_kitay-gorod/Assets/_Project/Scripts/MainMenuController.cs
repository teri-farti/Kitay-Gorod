using UnityEngine; 
using UnityEngine.SceneManagement; 

public class MainMenuController : MonoBehaviour 
{
    void OnGUI() // Отображаем главное меню.
    {
        GUI.Box(new Rect(Screen.width / 2 - 150, Screen.height / 2 - 160, 300, 320), "СИМУЛЯТОР КИТАЙ-ГОРОДА"); 

        if (GUI.Button(new Rect(Screen.width / 2 - 100, Screen.height / 2 + 105, 200, 35), "Начать игру")) 
        {
            SceneManager.LoadScene("MainStreet"); 
        }
    }
}
