using UnityEngine;
using UnityEngine.InputSystem;

public class DeliveryPoint : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float interactDistance = 3.8f;

    private bool isNear = false;
    private bool dialogOpen = false;
    private int greetIdx = 0;
    private HumanoidProceduralAnim humanAnim;

    private readonly string[] onTimeRu = new string[]
    {
        "О, курьер! Ничего себе скорость, коробка даже остыть не успела. Давайте сюда, вот ваша оплата!",
        "Как раз вовремя! Я уже думал выглядывать в окно. Отличная работа, держите полную ставку.",
        "Супер, доехали быстрее навигатора! Забираю посылку, хорошего вам вечера!"
    };

    private readonly string[] onTimeEn = new string[]
    {
        "Oh, courier! Incredible speed, the box didn't even cool down. Hand it over, here is your pay!",
        "Right on time! I was just about to look out the window. Great job, here's the full rate.",
        "Awesome, faster than GPS! Taking the parcel, have a great night!"
    };

    void Start() { EnsureReferences(); }

    void OnEnable()
    {
        dialogOpen = false;
        isNear = false;
        EnsureReferences();
    }

    void OnDisable() { GameManager.ReleaseDialog(this); }

    void EnsureReferences()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (humanAnim == null)
        {
            humanAnim = GetComponent<HumanoidProceduralAnim>();
            if (humanAnim == null) humanAnim = gameObject.AddComponent<HumanoidProceduralAnim>();
            humanAnim.mode = HumanoidProceduralAnim.AnimMode.IdleNPC;
        }
    }

    void CloseDialog()
    {
        dialogOpen = false;
        GameManager.ReleaseDialog(this);
        if (humanAnim != null) humanAnim.SetTalking(false);
    }

    void Update()
    {
        if (gameManager == null || playerTransform == null) EnsureReferences();
        if (gameManager == null || playerTransform == null) return;

        if (!gameManager.HasActiveOrder() || gameManager.IsInMenu() || gameManager.IsDayEnded())
        {
            if (dialogOpen) CloseDialog();
            return;
        }

        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        isNear = toPlayer.magnitude <= interactDistance;

        if (isNear && toPlayer.sqrMagnitude > 0.05f)
        {
            Quaternion lookRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 6f);
        }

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
                greetIdx = Random.Range(0, onTimeRu.Length);
                GameManager.ClaimDialog(this);
                SoundFX.PlayTalk();
            }
            else
            {
                HandOverPackage();
            }
        }
    }

    void HandOverPackage()
    {
        CloseDialog();
        gameManager.CompleteOrderDelivery();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (gameManager == null || !gameManager.HasActiveOrder()) return;
        isNear = true;
    }

    void OnGUI()
    {
        if (gameManager == null || !gameManager.HasActiveOrder() || gameManager.IsDayEnded() || gameManager.IsInMenu())
            return;
        if (!GameManager.CanInteract(this)) return;

        if (isNear && !dialogOpen)
        {
            UITheme.DrawHintPill(
                UITheme.Tr("Нажмите [E] : вручить заказ Клиенту", "Press [E] : hand over parcel to Client"),
                UITheme.AccentGreen);
            return;
        }

        if (!dialogOpen) return;

        float w = 660f;
        float h = 180f;
        Rect box = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 26f, w, h);

        string line = UITheme.IsEnglish ? onTimeEn[greetIdx % onTimeEn.Length] : onTimeRu[greetIdx % onTimeRu.Length];

        UITheme.DrawPanel(box,
            UITheme.Tr("КЛИЕНТ  •  ПОЛУЧЕНИЕ ДОСТАВКИ", "CLIENT  •  PARCEL DELIVERY"),
            UITheme.AccentGreen);
        UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 72f), line);

        if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 290f, 38f),
            UITheme.Tr("ОТДАТЬ КОРОБКУ И ЗАБРАТЬ ₽ [E]", "HAND OVER PARCEL & COLLECT RUB [E]"),
            UITheme.AccentGreen))
        {
            HandOverPackage();
        }

        if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f),
            UITheme.Tr("Подождать", "Wait")))
        {
            CloseDialog();
        }
    }
}
