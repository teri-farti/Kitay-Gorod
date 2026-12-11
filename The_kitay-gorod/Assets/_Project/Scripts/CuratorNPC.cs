using UnityEngine;
using UnityEngine.InputSystem;

public class CuratorNPC : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float talkDistance = 3.5f;

    private bool isNear = false;
    private int dialogStep = 0;
    private string currentReplica = "";

    private readonly string[] greetingQuestions = new string[]
    {
        "*Кхе-кхе...* Чё встал, салага? Чего надо-то? Закурить есть? Нет? Ну так выкладывай, зачем припёрся.",
        "*Ик!* Опять ты? Лицо знакомое... Чё надо от меня?",
        "*Выдыхает дым в сторону* Ну, и чё ты на меня уставился? Говори, чё надо.",
        "*Потирает виски* Голова раскалывается... Давай быстрее, чё тебе надо?"
    };

    private readonly string[] orderGiveIntros = new string[]
    {
        "Работы захотел? На, держи коробку, клиент уже обзвонился. Тащи по адресу:",
        "Заказ? Ну наконец-то хоть кто-то шевелится. Ноги в руки и дуй сюда:",
        "Есть один пакет, только не разбей по дороге, а то из твоих копеек вычту. Адрес:",
        "Ладно, хватай сумку. Времени в обрез, адрес такой:"
    };

    private readonly string[] alreadyBusyReplicas = new string[]
    {
        "*Кхе...* Ты чё дурака включаешь?! У тебя уже заказ висит! Вали доставляй!",
        "*Ик!* Глаза протри, ты ещё прошлый пакет не отнёс! Марш отсюда!"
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
        if (playerTransform == null || gameManager == null) return;

        float dist = Vector3.Distance(transform.position, playerTransform.position);
        isNear = dist <= talkDistance;

        if (!isNear)
        {
            dialogStep = 0;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (dialogStep == 0)
            {
                dialogStep = 1;
                currentReplica = greetingQuestions[Random.Range(0, greetingQuestions.Length)];
            }
            else if (dialogStep == 1)
            {
                AskForOrder();
            }
            else
            {
                dialogStep = 0;
            }
        }
    }

    void AskForOrder()
    {
        dialogStep = 2;
        if (gameManager.HasActiveOrder())
        {
            currentReplica = alreadyBusyReplicas[Random.Range(0, alreadyBusyReplicas.Length)];
        }
        else
        {
            OrderData order = gameManager.GetPendingOrder();
            string intro = orderGiveIntros[Random.Range(0, orderGiveIntros.Length)];
            string addr = order != null ? order.delivery_point : "ул. Маросейка, д. 8";
            gameManager.AssignOrderFromCurator();
            currentReplica = $"{intro}\n>>> {addr} <<<\n(Доставить до {gameManager.FormatTime(gameManager.GetDeadlineHour())})";
        }
    }

    void OnGUI()
    {
        if (gameManager != null && gameManager.IsDayEnded()) return;

        if (isNear && dialogStep == 0)
        {
            GUI.Box(new Rect(Screen.width / 2 - 140, Screen.height - 70, 280, 35), "Нажмите [E] — поговорить с Куратором");
        }

        if (dialogStep == 0) return;

        float w = 720f;
        float h = 160f;
        float x = (Screen.width - w) / 2f;
        float y = Screen.height - h - 20f;

        GUI.Box(new Rect(x, y, w, h), "КУРАТОР");
        GUI.Label(new Rect(x + 20, y + 35, w - 40, 75), currentReplica);

        if (dialogStep == 1)
        {
            if (GUI.Button(new Rect(x + 20, y + h - 40, 240, 30), "Я за заказом [E]"))
            {
                AskForOrder();
            }
            if (GUI.Button(new Rect(x + w - 160, y + h - 40, 140, 30), "Ничего, ухожу"))
            {
                dialogStep = 0;
            }
        }
        else if (dialogStep == 2)
        {
            if (GUI.Button(new Rect(x + w - 180, y + h - 40, 160, 30), "Понял, погнал [E]"))
            {
                dialogStep = 0;
            }
        }
    }
}
