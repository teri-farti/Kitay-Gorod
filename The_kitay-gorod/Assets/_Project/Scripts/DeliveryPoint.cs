using UnityEngine;
using UnityEngine.InputSystem;

public class DeliveryPoint : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float talkDistance = 3.5f;

    private bool isNear = false;
    private bool dialogOpen = false;
    private string clientPhrase = "";

    private readonly string[] clientPhrases = new string[]
    {
        "О, наконец-то! Думал, с голоду помру. Давай сюда коробку!",
        "Привет! Всё целое? Не растряс по дороге? Спасибо, выручил!",
        "А вот и мой заказ! Быстро ты добрался, держи оплату.",
        "Здрасьте! Оставьте пакет у меня, спасибо за доставку!"
    };

    void Start()
    {
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
    }

    void Update()
    {
        if (gameManager == null || !gameManager.HasActiveOrder() || playerTransform == null) return;

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        isNear = dist <= talkDistance;

        if (!isNear)
        {
            dialogOpen = false;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!dialogOpen)
            {
                dialogOpen = true;
                clientPhrase = clientPhrases[Random.Range(0, clientPhrases.Length)];
            }
            else
            {
                HandOverOrder();
            }
        }
    }

    void HandOverOrder()
    {
        dialogOpen = false;
        isNear = false;
        gameManager.CompleteOrderDelivery();
    }

    void OnGUI()
    {
        if (gameManager == null || !gameManager.HasActiveOrder() || gameManager.IsDayEnded()) return;

        if (isNear && !dialogOpen)
        {
            GUI.Box(new Rect(Screen.width / 2 - 140, Screen.height - 70, 280, 35), "Нажмите [E] — поговорить с клиентом");
        }

        if (!dialogOpen) return;

        float w = 680f;
        float h = 140f;
        float x = (Screen.width - w) / 2f;
        float y = Screen.height - h - 20f;

        GUI.Box(new Rect(x, y, w, h), "КЛИЕНТ");
        GUI.Label(new Rect(x + 20, y + 35, w - 40, 55), clientPhrase);

        if (GUI.Button(new Rect(x + w - 180, y + h - 40, 160, 30), "Отдать заказ [E]"))
        {
            HandOverOrder();
        }
    }
}
