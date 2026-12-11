using UnityEngine;
using UnityEngine.InputSystem;

public class BartenderNPC : MonoBehaviour
{
    public GameManager gameManager;
    public PlayerController playerController;
    public Transform playerTransform;
    public float talkDistance = 3.5f;

    private bool isNear = false;
    private int menuState = 0;
    private string bartenderSpeech = "";

    private readonly string[] ironicGreetings = new string[]
    {
        "О, явился не запылился. Снова ноги стёр по столичной брусчатке? Чего душа желает — поболтать или промочить горло?",
        "Гляжу, ты ещё на ногах. Это ненадолго. Зашёл пофилософствовать или заправиться топливом?",
        "Привет, спринтер. Куратор опять жилы тянет? Выбирай: травим байки или открываю барную карту."
    };

    private readonly string[] smallTalkReplies = new string[]
    {
        "Говорят, если пить только «Флэш», можно обогнать собственную тень. Правда, сердце потом стучит как отбойный молоток.",
        "Куратор наш сегодня с утра в ударе. Если начнёт дымить прямо в лицо — просто кивай и бери коробку, так быстрее.",
        "В Китай-городе переулки кривые, как моя судьба. Поглядывай на 3D-карту на столе, чтобы не нарезать лишние круги.",
        "Клиенты нынче нервные: опоздаешь на минуту — заплатят копейки. Так что не экономь на напитках, они окупаются."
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
            menuState = 0;
            return;
        }

        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (menuState == 0)
            {
                menuState = 1;
                bartenderSpeech = ironicGreetings[Random.Range(0, ironicGreetings.Length)];
            }
            else
            {
                menuState = 0;
            }
        }
    }

    void OnGUI()
    {
        if (gameManager != null && gameManager.IsDayEnded()) return;

        if (isNear && menuState == 0)
        {
            GUI.Box(new Rect(Screen.width / 2 - 140, Screen.height - 70, 280, 35), "Нажмите [E] — подойти к Бармену");
        }

        if (menuState == 0) return;

        if (menuState == 1)
        {
            float w = 720f;
            float h = 160f;
            float x = (Screen.width - w) / 2f;
            float y = Screen.height - h - 20f;

            GUI.Box(new Rect(x, y, w, h), "БАРМЕН");
            GUI.Label(new Rect(x + 20, y + 35, w - 40, 70), bartenderSpeech);

            if (GUI.Button(new Rect(x + 20, y + h - 40, 210, 30), "Поговорить с барменом"))
            {
                bartenderSpeech = smallTalkReplies[Random.Range(0, smallTalkReplies.Length)];
            }

            if (GUI.Button(new Rect(x + 245, y + h - 40, 210, 30), "Зайти в магазин напитков"))
            {
                menuState = 2;
                bartenderSpeech = "Выбирай, всё свежее. Эффект держится на всю смену и дальше:";
            }

            if (GUI.Button(new Rect(x + w - 140, y + h - 40, 120, 30), "Уйти [E]"))
            {
                menuState = 0;
            }
        }
        else if (menuState == 2)
        {
            float w = 740f;
            float h = 250f;
            float x = (Screen.width - w) / 2f;
            float y = Screen.height - h - 20f;

            GUI.Box(new Rect(x, y, w, h), $"БАР — МАГАЗИН НАПИТКОВ (Баланс: {gameManager.rubles} руб.)");
            GUI.Label(new Rect(x + 20, y + 30, w - 40, 35), bartenderSpeech);

            if (GUI.Button(new Rect(x + 20, y + 70, w - 40, 30), "1. Флэш — 150 руб. (+25 к макс. стамине)"))
            {
                TryBuyDrink(150, () => {
                    playerController.maxStamina += 25f;
                    bartenderSpeech = "Классика жанра! Батарейка теперь заряжена по полной.";
                });
            }

            if (GUI.Button(new Rect(x + 20, y + 105, w - 40, 30), "2. Пина Колада — 200 руб. (+5 к восстановлению стамины в сек.)"))
            {
                TryBuyDrink(200, () => {
                    playerController.staminaRegenRate += 5f;
                    bartenderSpeech = "Тропический рай посреди суеты. Дыхалка будет восстанавливаться мгновенно.";
                });
            }

            if (GUI.Button(new Rect(x + 20, y + 140, w - 40, 30), "3. Виски — 250 руб. (+2.5 к скорости бега)"))
            {
                TryBuyDrink(250, () => {
                    playerController.forwardSpeed += 2.5f;
                    bartenderSpeech = "Для храбрости и разгона. Смотри не снеси фонарный столб!";
                });
            }

            if (GUI.Button(new Rect(x + 20, y + 175, w - 40, 30), "4. Егермейстер — 350 руб. (+4 к скорости рывка и -20% расхода стамины)"))
            {
                TryBuyDrink(350, () => {
                    playerController.dashSpeed += 4f;
                    playerController.staminaDrainRate = Mathf.Max(1.5f, playerController.staminaDrainRate * 0.8f);
                    bartenderSpeech = "Настоящий эликсир на травах! Теперь ты неудержим.";
                });
            }

            if (GUI.Button(new Rect(x + 20, y + h - 35, 160, 26), "← Назад к диалогу"))
            {
                menuState = 1;
                bartenderSpeech = "Ещё чего-нибудь или поболтать решил?";
            }

            if (GUI.Button(new Rect(x + w - 140, y + h - 35, 120, 26), "Выйти [E]"))
            {
                menuState = 0;
            }
        }
    }

    void TryBuyDrink(int price, System.Action onPurchase)
    {
        if (gameManager.rubles >= price)
        {
            gameManager.rubles -= price;
            onPurchase?.Invoke();
        }
        else
        {
            bartenderSpeech = "Иронично, но на это у тебя не хватает. Сбегай ещё за парой заказов!";
        }
    }
}
