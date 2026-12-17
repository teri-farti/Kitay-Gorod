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
    private string speechRu = "";
    private string speechEn = "";
    private HumanoidProceduralAnim humanAnim;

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
                GameManager.ClaimDialog(this);
                SoundFX.PlayTalk();
                RequestLineFromPython("greet");
            }
            else
            {
                CloseMenu();
            }
        }
    }

    void RequestLineFromPython(string kind)
    {
        StartCoroutine(DialogDatabase.FetchRandomLine("bartender", kind, (ru, en) =>
        {
            speechRu = ru;
            speechEn = en;
        }));
    }
    int GetDrinkLevel(int drinkId)
    {
        if (drinkId == 0) return gameManager.flashLevel;
        if (drinkId == 1) return gameManager.pinaLevel;
        if (drinkId == 2) return gameManager.whiskeyLevel;
        if (drinkId == 3) return gameManager.jagerLevel;
        return 0;
    }

    void OnGUI()
    {
        using var viewport = UITheme.BeginViewport();
        if (gameManager == null || gameManager.IsDayEnded() || gameManager.IsInMenu()) return;
        if (!GameManager.CanInteract(this)) return;

        BartenderDialogPack pack = DialogDatabase.Current != null ? DialogDatabase.Current.bartender : null;

        if (isNear && menuState == 0)
        {
            string hint = pack != null
                ? UITheme.Tr(pack.hintRu, pack.hintEn)
                : UITheme.Tr("Нажмите [E] : подойти к Бармену", "Press [E] : talk to Bartender");
            UITheme.DrawHintPill(hint, UITheme.AccentCyan);
            return;
        }

        if (menuState == 0) return;

        string activeSpeech = UITheme.IsEnglish ? speechEn : speechRu;

        if (menuState == 1)
        {
            float w = 720f;
            float h = 185f;
            Rect box = new Rect((UITheme.Width - w) * 0.5f, UITheme.Height - h - 26f, w, h);

            string title = pack != null ? UITheme.Tr(pack.titleRu, pack.titleEn) : UITheme.Tr("БАРМЕН", "BARTENDER");
            UITheme.DrawPanel(box, title, UITheme.AccentCyan);
            UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 75f), activeSpeech);

            string openBtn = pack != null
                ? UITheme.Tr(pack.openShopBtnRu, pack.openShopBtnEn)
                : UITheme.Tr("ОТКРЫТЬ БАРНУЮ КАРТУ", "OPEN BAR MENU");

            if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 240f, 38f), openBtn, UITheme.AccentCyan))
            {
                SoundFX.PlayTalk();
                menuState = 2;
                speechRu = pack != null ? pack.shopIntroRu : "Выбирай напиток:";
                speechEn = pack != null ? pack.shopIntroEn : "Choose a drink:";
            }

            string talkBtn = pack != null
                ? UITheme.Tr(pack.talkBtnRu, pack.talkBtnEn)
                : UITheme.Tr("Поболтать по душам", "Small talk");

            if (UITheme.SecondaryButton(new Rect(box.x + 276f, box.y + h - 52f, 210f, 38f), talkBtn))
            {
                SoundFX.PlayTalk();
                RequestLineFromPython("talk");
            }

            string leaveBtn = pack != null
                ? UITheme.Tr(pack.leaveBtnRu, pack.leaveBtnEn)
                : UITheme.Tr("Уйти [E]", "Leave [E]");

            if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f), leaveBtn))
            {
                CloseMenu();
            }
        }
        else if (menuState == 2)
        {
            float w = 760f;
            float h = 305f;
            Rect box = new Rect((UITheme.Width - w) * 0.5f, UITheme.Height - h - 26f, w, h);

            string shopTitle = pack != null
                ? UITheme.Tr(pack.shopTitleRu, pack.shopTitleEn)
                : UITheme.Tr("БАРНАЯ КАРТА ПРОКАЧКИ", "BAR UPGRADES");
            string cashTxt = UITheme.Tr($"КАССА: {gameManager.rubles} ₽", $"CASH: {gameManager.rubles} RUB");

            UITheme.DrawPanel(box, $"{shopTitle}  •  {cashTxt}", UITheme.AccentGold);
            UITheme.LabelBody(new Rect(box.x + 22f, box.y + 46f, w - 44f, 28f), activeSpeech);

            if (pack != null && pack.drinks != null)
            {
                for (int i = 0; i < pack.drinks.Length && i < 4; i++)
                {
                    DrinkItemData d = pack.drinks[i];
                    int lvl = GetDrinkLevel(d.id);
                    string dName = UITheme.Tr(d.nameRu, d.nameEn);
                    string dDesc = UITheme.Tr(d.descRu, d.descEn);
                    string lvlTag = UITheme.Tr($"Ур.{lvl}", $"Lv.{lvl}");
                    DrawDrinkButton(new Rect(box.x + 22f, box.y + 80f + i * 42f, w - 44f, 36f),
                        $"{dName} [{lvlTag}] : {dDesc}", d.price, d.id, d.okRu, d.okEn, pack);
                }
            }

            string backBtn = pack != null
                ? UITheme.Tr(pack.backBtnRu, pack.backBtnEn)
                : UITheme.Tr("Назад к разговору", "Back to talk");

            if (UITheme.SecondaryButton(new Rect(box.x + 22f, box.y + h - 48f, 190f, 34f), backBtn))
            {
                SoundFX.PlayTalk();
                menuState = 1;
                speechRu = pack != null ? pack.afterBackRu : "Что ещё подсказать?";
                speechEn = pack != null ? pack.afterBackEn : "Anything else?";
            }

            string closeBtn = pack != null
                ? UITheme.Tr(pack.closeBtnRu, pack.closeBtnEn)
                : UITheme.Tr("Закрыть [E]", "Close [E]");

            if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 48f, 130f, 34f), closeBtn))
            {
                CloseMenu();
            }
        }
    }

    void DrawDrinkButton(Rect r, string title, int price, int drinkIdx, string okRu, string okEn, BartenderDialogPack pack)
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
                speechRu = okRu;
                speechEn = okEn;
            }
            else
            {
                SoundFX.PlayTalk();
                speechRu = pack != null ? pack.noMoneyRu : "Не хватает рублей.";
                speechEn = pack != null ? pack.noMoneyEn : "Not enough rubles.";
            }
        }
    }
}
