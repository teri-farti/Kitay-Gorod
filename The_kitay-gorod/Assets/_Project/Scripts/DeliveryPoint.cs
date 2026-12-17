using UnityEngine;
using UnityEngine.InputSystem;

public class DeliveryPoint : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float interactDistance = 3.8f;

    private bool isNear = false;
    private bool dialogOpen = false;
    private string greetRu = "";
    private string greetEn = "";
    private HumanoidProceduralAnim humanAnim;

    void Awake()
    {
        // Interaction is distance-based. Ignore the imported skeleton in player
        // and camera collision queries, keeping the recipient fixed on the pavement.
        foreach (var mesh in GetComponentsInChildren<MeshCollider>(true)) mesh.enabled = false;
    }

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
                GameManager.ClaimDialog(this);
                SoundFX.PlayTalk();
                StartCoroutine(DialogDatabase.FetchRandomLine("client", "greet", (ru, en) =>
                {
                    greetRu = ru;
                    greetEn = en;
                }));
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
        using var viewport = UITheme.BeginViewport();
        if (gameManager == null || !gameManager.HasActiveOrder() || gameManager.IsDayEnded() || gameManager.IsInMenu())
            return;
        if (!GameManager.CanInteract(this)) return;

        ClientDialogPack pack = DialogDatabase.Current != null ? DialogDatabase.Current.client : null;

        if (isNear && !dialogOpen)
        {
            string hint = pack != null
                ? UITheme.Tr(pack.hintRu, pack.hintEn)
                : UITheme.Tr("Нажмите [E] : вручить заказ Клиенту", "Press [E] : hand over parcel to Client");
            UITheme.DrawHintPill(hint, UITheme.AccentGreen);
            return;
        }

        if (!dialogOpen) return;

        float w = 660f;
        float h = 180f;
        Rect box = new Rect((UITheme.Width - w) * 0.5f, UITheme.Height - h - 26f, w, h);

        string title = pack != null
            ? UITheme.Tr(pack.titleRu, pack.titleEn)
            : UITheme.Tr("КЛИЕНТ  •  ПОЛУЧЕНИЕ ДОСТАВКИ", "CLIENT  •  PARCEL DELIVERY");

        string line = UITheme.IsEnglish ? greetEn : greetRu;
        if (string.IsNullOrEmpty(line)) line = "...";

        UITheme.DrawPanel(box, title, UITheme.AccentGreen);
        UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 72f), line);

        string handoverTxt = pack != null
            ? UITheme.Tr(pack.handoverBtnRu, pack.handoverBtnEn)
            : UITheme.Tr("ОТДАТЬ КОРОБКУ И ЗАБРАТЬ ₽ [E]", "HAND OVER PARCEL & COLLECT RUB [E]");

        if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 290f, 38f), handoverTxt, UITheme.AccentGreen))
        {
            HandOverPackage();
        }

        string waitTxt = pack != null ? UITheme.Tr(pack.waitBtnRu, pack.waitBtnEn) : UITheme.Tr("Подождать", "Wait");
        if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f), waitTxt))
        {
            CloseDialog();
        }
    }
}
