using UnityEngine;
using UnityEngine.InputSystem;

public class CuratorNPC : MonoBehaviour
{
    public GameManager gameManager;
    public Transform playerTransform;
    public float talkDistance = 3.5f;

    private bool isNear = false;
    private bool dialogOpen = false;
    private string currentLineRu = "";
    private string currentLineEn = "";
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
                RequestLineFromPython();
            }
            else
            {
                CloseDialog();
            }
        }
    }

    void RequestLineFromPython()
    {
        string kind = gameManager.HasActiveOrder() ? "busy" : "ask";
        StartCoroutine(DialogDatabase.FetchRandomLine("curator", kind, (ru, en) =>
        {
            currentLineRu = ru;
            currentLineEn = en;
        }));
    }
    string BuildFormattedLine()
    {
        string tpl = UITheme.IsEnglish ? currentLineEn : currentLineRu;
        if (string.IsNullOrEmpty(tpl)) return "...";
        if (gameManager.HasActiveOrder() || !tpl.Contains("{0}")) return tpl;

        OrderData pending = gameManager.GetPendingOrder();
        string rawAddr = pending != null && !string.IsNullOrEmpty(pending.delivery_point)
            ? pending.delivery_point
            : UITheme.Tr("соседний переулок", "nearby alley");
        string addr = UITheme.IsEnglish ? UITheme.TrAddress(rawAddr) : rawAddr;
        return string.Format(tpl, $"<b>{addr}</b>");
    }

    void OnGUI()
    {
        using var viewport = UITheme.BeginViewport();
        if (gameManager == null || gameManager.IsDayEnded() || gameManager.IsInMenu()) return;
        if (!GameManager.CanInteract(this)) return;

        CuratorDialogPack pack = DialogDatabase.Current != null ? DialogDatabase.Current.curator : null;

        if (isNear && !dialogOpen)
        {
            string hint = pack != null
                ? UITheme.Tr(pack.hintRu, pack.hintEn)
                : UITheme.Tr("Нажмите [E] : поговорить с Куратором", "Press [E] : talk to Curator");
            UITheme.DrawHintPill(hint, UITheme.AccentGold);
            return;
        }

        if (!dialogOpen) return;

        float w = 700f;
        float h = 185f;
        Rect box = new Rect((UITheme.Width - w) * 0.5f, UITheme.Height - h - 26f, w, h);

        string title = pack != null
            ? UITheme.Tr(pack.titleRu, pack.titleEn)
            : UITheme.Tr("КУРАТОР СМЕНЫ  •  ВЫДАЧА ЗАКАЗОВ", "SHIFT CURATOR  •  DISPATCH");

        UITheme.DrawPanel(box, title, UITheme.AccentGold);
        UITheme.LabelBody(new Rect(box.x + 22f, box.y + 48f, w - 44f, 75f), BuildFormattedLine());

        if (!gameManager.HasActiveOrder())
        {
            string takeTxt = pack != null
                ? UITheme.Tr(pack.takeBtnRu, pack.takeBtnEn)
                : UITheme.Tr("ВЗЯТЬ КОРОБКУ И ЕХАТЬ", "TAKE PARCEL & RIDE");

            if (UITheme.PrimaryButton(new Rect(box.x + 22f, box.y + h - 52f, 260f, 38f), takeTxt, UITheme.AccentGreen))
            {
                SoundFX.PlayTalk();
                gameManager.AssignOrderFromCurator();
                CloseDialog();
            }

            string againTxt = pack != null
                ? UITheme.Tr(pack.againBtnRu, pack.againBtnEn)
                : UITheme.Tr("Другой разговор", "Ask again");

            if (UITheme.SecondaryButton(new Rect(box.x + 296f, box.y + h - 52f, 180f, 38f), againTxt))
            {
                SoundFX.PlayTalk();
                RequestLineFromPython();
            }
        }

        string leaveTxt = pack != null
            ? UITheme.Tr(pack.leaveBtnRu, pack.leaveBtnEn)
            : UITheme.Tr("Отойти [E]", "Leave [E]");

        if (UITheme.SecondaryButton(new Rect(box.x + w - 152f, box.y + h - 52f, 130f, 38f), leaveTxt))
        {
            CloseDialog();
        }
    }
}
