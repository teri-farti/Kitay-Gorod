using UnityEngine;
using TMPro;

public class StreetBlock : MonoBehaviour
{
    public TMP_Text signText;

    private string rawStreet = "";
    private string rawHouse = "";
    private bool lastLangState = false;
    private bool initialized = false;

    public void Setup(BlockData data)
    {
        if (data == null) return;

        // Only the nested plaques own text. The street root dispatches to them.
        if (signText == null)
        {
            foreach (var plaque in GetComponentsInChildren<StreetBlock>(true))
                if (plaque.signText != null) plaque.Setup(data);
            return;
        }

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
        string hTxt = UITheme.TrAddress(rawHouse);

        if (!string.IsNullOrEmpty(sTxt) && !string.IsNullOrEmpty(hTxt))
            signText.text = $"{sTxt}\n{hTxt}";
        else
            signText.text = sTxt + hTxt;
    }
}
