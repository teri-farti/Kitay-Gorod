using UnityEngine;
using UnityEngine.InputSystem;

public class CuratorNPC : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float talkDistance = 3.5f;

    private bool isNear = false;
    private bool dialogOpen = false;
    private int lineIdx = 0;
    private HumanoidProceduralAnim humanAnim;

    private readonly string[] askOrderRu = new string[]
    {
        "Ну чё встал как памятник? Затягивай ремни. Есть коробка до адреса: {0}. Хватаешь или дальше ворон считать будешь?",
        "Фух... *выдыхает дым* Слышь, курьер, руль в руки. Ждут посылку на {0}. Потащишь?",
        "Опять без дела шатаешься? Тут клиент с {0} уже телефон оборвал. Берёшь заказ?"
    };

    private readonly string[] askOrderEn = new string[]
    {
        "Why standing like a statue? Strap in. Got a box heading to {0}. Taking it or counting crows?",
        "Phew... *exhales smoke* Listen up, courier, grab the handlebars. Parcel waiting for {0}. You in?",
        "Slacking off again? The client at {0} won't stop calling. Taking the order?"
    };

    private readonly string[] busyRu = new string[]
    {
        "Ты чё, издеваешься?! У тебя коробка на багажнике! Езжай давай, пока я тебе штраф за простой не влепил!",
        "*Стряхивает пепел* Глаза разуй, у тебя заказ висит! Сначала этот сдай, потом за добавкой приходи."
    };

    private readonly string[] busyEn = new string[]
    {
        "Are you kidding me?! You already have a box on your rack! Ride out before I fine you for idling!",
        "*Flicks ash* Open your eyes, you have an active order! Deliver that one first, then come back."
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

    void CloseDialog()
    {
        dialogOpen = false;
        GameManager.ReleaseDialog(this);
        if (humanAnim != null) humanAnim.SetTalking(false);
    }
    void Update()
    {
        if (playerTransform == null || gameManager == null) return;
        if (gameManager.IsInMenu() || gameManager.IsDayEnded())
        {
            if (dialogOpen) CloseDialog();
            return;
        }

        isNear = Vector3.Distance(transform.position, playerTransform.position) <= talkDistance;
        if (!isNear && dialogOpen) CloseDialog();

        if (!GameManager.CanInteract(this))
        {
            if (dialogOpen) CloseDialog();
            return;
        }

        if (humanAnim != null) humanAnim.SetTalking(dialogOpen);

        if (isNear && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!dialogOpen)
            {
                dialogOpen = true;
                GameManager.ClaimDialog(this);
                SoundFX.PlayTalk();
                PickRandomLine();
            }
            else
            {
                CloseDialog();
            }
        }
    }

    void PickRandomLine()
    {
        int count = gameManager.HasActiveOrder() ? busyRu.Length : askOrderRu.Length;
        lineIdx = Random.Range(0, count);
    }

    string BuildCurrentLine()
    {
        if (gameManager.HasActiveOrder())
        {
            int idx = lineIdx % busyRu.Length;
            return UITheme.IsEnglish ? busyEn[idx] : busyRu[idx];
        }

        OrderData pending = gameManager.GetPendingOrder();
        string rawAddr = pending != null && !string.IsNullOrEmpty(pending.delivery_point)
            ? pending.delivery_point
            : UITheme.Tr("соседний переулок", "nearby alley");
        string addr = UITheme.IsEnglish ? UITheme.TrAddress(rawAddr) : rawAddr;

        int aIdx = lineIdx % askOrderRu.Length;
        string tpl = UITheme.IsEnglish ? askOrderEn[aIdx] : askOrderRu[aIdx];
        return string.Format(tpl, $"<b>{addr}</b>");
    }

    void OnGUI()
    {
        if (gameManager == null || gameManager.IsDayEnded() || gameManager.IsInMenu()) return;
        if (!GameManager.CanInteract(this)) return;

        if (isNear && !dialogOpen)
        {
            UITheme.DrawHintPill(
                UITheme.Tr("Нажмите [E] : поговорить с Куратором", "Press [E] : talk to Curator"),
                UITheme.AccentGold);
            return;
        }

        if (!dialogOpen) return;

        float w = 700f;
        float h = 185f;
        Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 26f, w, h);
        UITheme.DrawPanel(box,
            UITheme.Tr("КУРАТОР СМЕНЫ  •  ВЫДАЧА ЗАКАЗОВ", "SHIFT CURATOR  •  DISPATCH"),
            UITheme.AccentGold);
        UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 75f), BuildCurrentLine());

        if (!gameManager.HasActiveOrder())
        {
            if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 260f, 38f),
                UITheme.Tr("ВЗЯТЬ КОРОБКУ И ЕХАТЬ", "TAKE PARCEL & RIDE"), UITheme.AccentGreen))
            {
                SoundFX.PlayTalk();
                gameManager.AssignOrderFromCurator();
                CloseDialog();
            }

            if (UITheme.SecondaryButton(new Rect(box.x + 296f, box.y + h - 52f, 180f, 38f),
                UITheme.Tr("Другой разговор", "Ask again")))
            {
                SoundFX.PlayTalk();
                PickRandomLine();
            }
        }

        if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f),
            UITheme.Tr("Отойти [E]", "Leave [E]")))
        {
            CloseDialog();
        }
    }
}
