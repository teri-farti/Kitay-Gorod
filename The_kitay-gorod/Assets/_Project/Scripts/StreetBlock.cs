using UnityEngine;
using TMPro;

public class StreetBlock : MonoBehaviour
{
    public TMP_Text signText;

    private string rawStreet = "";
    private string rawHouse = "";
    private bool lastLangState = false;
    private bool initialized = false;

    void Awake()
    {
        if (signText == null)
            signText = GetComponentInChildren<TMP_Text>(true);
    }

    public void Setup(BlockData data)
    {
        if (data == null) return;

        if (signText == null)
            signText = GetComponentInChildren<TMP_Text>(true);

        rawStreet = data.street ?? "";
        rawHouse = data.house ?? "";
        initialized = true;
        RefreshSign();
    }

    void Update()
    {
        if (initialized && lastLangState != UITheme.IsEnglish)
        {
            RefreshSign();
        }
    }

    void RefreshSign()
    {
        lastLangState = UITheme.IsEnglish;
        if (signText == null) return;

        string sTxt = UITheme.IsEnglish ? UITheme.TrStreet(rawStreet) : rawStreet;
        string hTxt = UITheme.IsEnglish ? rawHouse.Replace("д. ", "No. ").Replace("д.", "No. ") : rawHouse;

        if (!string.IsNullOrEmpty(sTxt) && !string.IsNullOrEmpty(hTxt))
            signText.text = $"{sTxt}, {hTxt}";
        else
            signText.text = sTxt + hTxt;
    }
}
