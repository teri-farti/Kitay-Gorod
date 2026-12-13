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
    private int speechCategory = 0;
    private int speechIndex = 0;
    private HumanoidProceduralAnim humanAnim;

    private readonly string[] greetRu = new string[]
    {
        "О, явился не запылился. Снова шины стёр по столичной брусчатке? Чего душа желает: поболтать или промочить горло?",
        "Гляжу, ты ещё на ногах. Это ненадолго. Зашёл пофилософствовать или заправиться топливом?",
        "Привет, гонщик. Куратор опять жилы тянет? Выбирай: травим байки или открываю барную карту."
    };

    private readonly string[] greetEn = new string[]
    {
        "Look who rolled in. Wore your tires thin on the cobblestones again? Want to chat or wet your whistle?",
        "Still standing, I see. Not for long. Here to philosophize or fuel up?",
        "Hey there, rider. Curator breathing down your neck again? Tell stories or open the bar menu?"
    };

    private readonly string[] talkRu = new string[]
    {
        "Говорят, если пить только «Флэш», можно обогнать собственную тень. Правда, сердце потом стучит как отбойный молоток.",
        "Куратор наш сегодня с утра в ударе. Если начнёт дымить прямо в лицо, просто кивай и бери коробку, так быстрее.",
        "В Китай-городе переулки кривые, как моя судьба. Поглядывай на карту на стене, чтобы не нарезать лишние круги.",
        "Клиенты нынче нервные: опоздаешь на минуту и заплатят копейки. Так что не экономь на напитках, они окупаются."
    };

    private readonly string[] talkEn = new string[]
    {
        "They say if you only drink Flash, you can outrun your own shadow. Though your heart pounds like a jackhammer.",
        "Our Curator is in a mood since morning. If he blows smoke in your face, just nod and grab the box.",
        "Kitay-Gorod alleys are as twisted as my fate. Check the wall map so you don't ride in circles.",
        "Clients are jumpy lately: arrive a minute late and they pay pennies. Don't skimp on drinks, they pay off."
    };

    private readonly string[] buyOkRu = new string[]
    {
        "Классика жанра! Батарейка теперь заряжена по полной.",
        "Тропический рай посреди суеты. Дыхалка восстанавливается мигом.",
        "Для храбрости и разгона. Смотри не снеси фонарный столб!",
        "Настоящий эликсир на травах! Теперь ты вообще не устаёшь."
    };

    private readonly string[] buyOkEn = new string[]
    {
        "A true classic! Your battery is fully charged now.",
        "Tropical paradise amid the rush. Your breath recovers in an instant.",
        "For courage and top speed. Try not to knock over a lamppost!",
        "Authentic herbal elixir! You won't get tired at all now."
    };

    void Start()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        humanAnim = GetComponent<HumanoidProceduralAnim>();
        if (humanAnim == null) humanAnim = gameObject.AddComponent<HumanoidProceduralAnim>();
        humanAnim.mode = HumanoidProceduralAnim.AnimMode.IdleNPC;
    }

    void CloseMenu()
    {
        menuState = 0;
        GameManager.ReleaseDialog(this);
        if (humanAnim != null) humanAnim.SetTalking(false);
    }

    void Update()
    {
        if (playerTransform == null || gameManager == null) return;

        if (gameManager.IsInMenu() || gameManager.IsDayEnded())
        {
            if (menuState != 0) CloseMenu();
            return;
        }

        isNear = Vector3.Distance(transform.position, playerTransform.position) <= talkDistance;
        if (!isNear && menuState != 0) CloseMenu();

        if (!GameManager.CanInteract(this))
        {
            if (menuState != 0) CloseMenu();
            return;
        }

        if (humanAnim != null) humanAnim.SetTalking(menuState > 0);

        if (isNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (menuState == 0)
            {
                menuState = 1;
                speechCategory = 0;
                speechIndex = Random.Range(0, greetRu.Length);
                GameManager.ClaimDialog(this);
                SoundFX.PlayTalk();
            }
            else
            {
                CloseMenu();
            }
        }
    }
    string GetCurrentSpeech()
    {
        if (speechCategory == 0)
            return UITheme.IsEnglish ? greetEn[speechIndex % greetEn.Length] : greetRu[speechIndex % greetRu.Length];
        if (speechCategory == 1)
            return UITheme.IsEnglish ? talkEn[speechIndex % talkEn.Length] : talkRu[speechIndex % talkRu.Length];
        if (speechCategory == 2)
            return UITheme.Tr("Выбирай, всё холодное и свежее. Баффы сохраняются навсегда:",
                              "Take your pick, cold and fresh. Buffs stay permanently:");
        if (speechCategory == 3)
            return UITheme.IsEnglish ? buyOkEn[speechIndex % buyOkEn.Length] : buyOkRu[speechIndex % buyOkRu.Length];
        if (speechCategory == 4)
            return UITheme.Tr("Иронично, но на это у тебя пока пусто в кармане. Развези ещё пару коробок!",
                              "Ironically, your pockets are too light for that. Deliver a couple more boxes!");
        return UITheme.Tr("Ещё чего-нибудь налить или просто постоим?", "Pour you something else or just hanging out?");
    }

    void OnGUI()
    {
        if (gameManager == null || gameManager.IsDayEnded() || gameManager.IsInMenu()) return;
        if (!GameManager.CanInteract(this)) return;

        if (isNear && menuState == 0)
        {
            UITheme.DrawHintPill(
                UITheme.Tr("Нажмите [E] : подойти к Бармену", "Press [E] : talk to Bartender"),
                UITheme.AccentCyan);
            return;
        }

        if (menuState == 0) return;

        if (menuState == 1)
        {
            float w = 720f;
            float h = 185f;
            Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 26f, w, h);

            UITheme.DrawPanel(box, UITheme.Tr("БАРМЕН", "BARTENDER"), UITheme.AccentCyan);
            UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 75f), GetCurrentSpeech());

            if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 240f, 38f),
                UITheme.Tr("ОТКРЫТЬ БАРНУЮ КАРТУ", "OPEN BAR MENU"), UITheme.AccentCyan))
            {
                SoundFX.PlayTalk();
                menuState = 2;
                speechCategory = 2;
            }

            if (UITheme.SecondaryButton(new Rect(box.x + 276f, box.y + h - 52f, 210f, 38f),
                UITheme.Tr("Поболтать по душам", "Small talk")))
            {
                SoundFX.PlayTalk();
                speechCategory = 1;
                speechIndex = Random.Range(0, talkRu.Length);
            }

            if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f),
                UITheme.Tr("Уйти [E]", "Leave [E]")))
            {
                CloseMenu();
            }
        }
        else if (menuState == 2)
        {
            float w = 760f;
            float h = 305f;
            Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 26f, w, h);

            UITheme.DrawPanel(box,
                UITheme.Tr($"БАРНАЯ КАРТА ПРОКАЧКИ  •  КАССА: {gameManager.rubles} ₽",
                           $"BAR UPGRADES  •  CASH: {gameManager.rubles} RUB"),
                UITheme.AccentGold);
            UITheme.LabelBody(new Rect(box.x + 22f, box.y + 46f, w - 44f, 28f), GetCurrentSpeech());

            DrawDrinkButton(new Rect(box.x + 22f, box.y + 80f, w - 44f, 36f),
                UITheme.Tr($"ФЛЭШ [Ур.{gameManager.flashLevel}] : +25 к макс. выносливости",
                           $"FLASH ENERGY [Lv.{gameManager.flashLevel}] : +25 Max Stamina"), 150, 0);

            DrawDrinkButton(new Rect(box.x + 22f, box.y + 122f, w - 44f, 36f),
                UITheme.Tr($"ПИНА КОЛАДА [Ур.{gameManager.pinaLevel}] : +5 к восстановлению дыхания/сек",
                           $"PINA COLADA [Lv.{gameManager.pinaLevel}] : +5 Stamina Regen/sec"), 200, 1);

            DrawDrinkButton(new Rect(box.x + 22f, box.y + 164f, w - 44f, 36f),
                UITheme.Tr($"ВИСКИ [Ур.{gameManager.whiskeyLevel}] : +2.5 к скорости езды",
                           $"WHISKEY [Lv.{gameManager.whiskeyLevel}] : +2.5 Riding Speed"), 250, 2);

            DrawDrinkButton(new Rect(box.x + 22f, box.y + 206f, w - 44f, 36f),
                UITheme.Tr($"ЕГЕРМЕЙСТЕР [Ур.{gameManager.jagerLevel}] : -20% расхода сил и +1.2 к скорости",
                           $"JAGERMEISTER [Lv.{gameManager.jagerLevel}] : -20% Stamina Drain & +1.2 Speed"), 350, 3);

            if (UITheme.SecondaryButton(new Rect(box.x + 22f, box.y + h - 48f, 190f, 34f),
                UITheme.Tr("Назад к разговору", "Back to talk")))
            {
                SoundFX.PlayTalk();
                menuState = 1;
                speechCategory = 5;
            }

            if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 48f, 130f, 34f),
                UITheme.Tr("Закрыть [E]", "Close [E]")))
            {
                CloseMenu();
            }
        }
    }

    void DrawDrinkButton(Rect r, string title, int price, int drinkIdx)
    {
        bool canAfford = gameManager.rubles >= price;
        string priceUnit = UITheme.Tr($"{price} ₽", $"{price} RUB");
        string fullLabel = $"{title}   •   {priceUnit}";

        bool clicked = canAfford
            ? UITheme.PrimaryButton(r, fullLabel, UITheme.AccentGreen)
            : UITheme.SecondaryButton(r, fullLabel + UITheme.Tr(" (не хватает)", " (not enough)"));

        if (clicked)
        {
            if (gameManager.TryBuyDrinkUpgrade(price, drinkIdx))
            {
                speechCategory = 3;
                speechIndex = drinkIdx;
            }
            else
            {
                SoundFX.PlayTalk();
                speechCategory = 4;
            }
        }
    }
}
