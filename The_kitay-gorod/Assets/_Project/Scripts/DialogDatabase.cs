using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class DrinkItemData
{
    public int id;
    public int price;
    public string nameRu;
    public string nameEn;
    public string descRu;
    public string descEn;
    public string okRu;
    public string okEn;
}

[Serializable]
public class CuratorDialogPack
{
    public string titleRu, titleEn;
    public string hintRu, hintEn;
    public string[] askRu, askEn;
    public string[] busyRu, busyEn;
    public string takeBtnRu, takeBtnEn;
    public string againBtnRu, againBtnEn;
    public string leaveBtnRu, leaveBtnEn;
}

[Serializable]
public class BartenderDialogPack
{
    public string titleRu, titleEn;
    public string shopTitleRu, shopTitleEn;
    public string hintRu, hintEn;
    public string openShopBtnRu, openShopBtnEn;
    public string talkBtnRu, talkBtnEn;
    public string leaveBtnRu, leaveBtnEn;
    public string backBtnRu, backBtnEn;
    public string closeBtnRu, closeBtnEn;
    public string shopIntroRu, shopIntroEn;
    public string noMoneyRu, noMoneyEn;
    public string afterBackRu, afterBackEn;
    public string[] greetRu, greetEn;
    public string[] talkRu, talkEn;
    public DrinkItemData[] drinks;
}

[Serializable]
public class ClientDialogPack
{
    public string titleRu, titleEn;
    public string hintRu, hintEn;
    public string handoverBtnRu, handoverBtnEn;
    public string waitBtnRu, waitBtnEn;
    public string[] greetRu, greetEn;
}

[Serializable]
public class AllDialogsPack
{
    public CuratorDialogPack curator;
    public BartenderDialogPack bartender;
    public ClientDialogPack client;
}

[Serializable]
public class ServerDialogResponse
{
    public string ru;
    public string en;
}
public static class DialogDatabase
{
    const string Preference = "CourierSettings_OriginalDialogs";
    public static bool HasChoice { get; private set; }
    public static bool Original { get; private set; }
    public static string Mode => Original ? "orig" : "school";
    static AllDialogsPack originalPack, schoolPack;
    public static AllDialogsPack Current => Original ? originalPack : schoolPack;
    public static string ServerBaseUrl = "http://127.0.0.1:5000";

    public static void Initialize()
    {
        HasChoice = PlayerPrefs.HasKey(Preference);
        Original = PlayerPrefs.GetInt(Preference,0) == 1;
        // A server can be unavailable or still running the older /dialog API.
        originalPack = JsonUtility.FromJson<AllDialogsPack>(Resources.Load<TextAsset>("Dialogs_orig").text);
        schoolPack = JsonUtility.FromJson<AllDialogsPack>(Resources.Load<TextAsset>("Dialogs_school").text);
    }

    public static void SetPack(string mode, AllDialogsPack pack)
    {
        if (pack?.curator == null || pack.bartender == null || pack.client == null) return;
        if (mode == "orig") originalPack = pack;
        if (mode == "school") schoolPack = pack;
    }

    public static IEnumerator Choose(bool original)
    {
        Original = original;
        HasChoice = true;
        PlayerPrefs.SetInt(Preference,original ? 1 : 0);
        PlayerPrefs.Save();
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        yield break;
#else
        string mode = Mode;
        using var request = UnityWebRequest.Get($"{ServerBaseUrl}/dialogs?mode={mode}");
        request.timeout = 3;
        yield return request.SendWebRequest();
        if (request.result == UnityWebRequest.Result.Success)
            SetPack(mode,JsonUtility.FromJson<AllDialogsPack>(request.downloadHandler.text));
#endif
    }

    public static IEnumerator FetchRandomLine(string npc, string kind, Action<string, string> onResult)
    {
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        yield return null;
#else
        string mode = Mode;
        onResult?.Invoke("...", "...");
        string url = $"{ServerBaseUrl}/dialog?mode={mode}&npc={UnityWebRequest.EscapeURL(npc)}&kind={UnityWebRequest.EscapeURL(kind)}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 2;
            yield return req.SendWebRequest();
            if (Mode != mode) yield break;

            if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrEmpty(req.downloadHandler.text))
            {
                ServerDialogResponse resp = JsonUtility.FromJson<ServerDialogResponse>(req.downloadHandler.text);
                if (resp != null && (!string.IsNullOrEmpty(resp.ru) || !string.IsNullOrEmpty(resp.en)))
                {
                    onResult?.Invoke(resp.ru, resp.en);
                    yield break;
                }
            }
        }

#endif
        GetFallbackLine(npc, kind, out string fbRu, out string fbEn);
        onResult?.Invoke(fbRu, fbEn);
    }

    static void GetFallbackLine(string npc, string kind, out string ru, out string en)
    {
        ru = "...";
        en = "...";
        if (Current == null) return;

        string[] rArr = null;
        string[] eArr = null;

        if (npc == "curator" && Current.curator != null)
        {
            rArr = kind == "busy" ? Current.curator.busyRu : Current.curator.askRu;
            eArr = kind == "busy" ? Current.curator.busyEn : Current.curator.askEn;
        }
        else if (npc == "bartender" && Current.bartender != null)
        {
            rArr = kind == "talk" ? Current.bartender.talkRu : Current.bartender.greetRu;
            eArr = kind == "talk" ? Current.bartender.talkEn : Current.bartender.greetEn;
        }
        else if (npc == "client" && Current.client != null)
        {
            rArr = Current.client.greetRu;
            eArr = Current.client.greetEn;
        }

        if (rArr != null && rArr.Length > 0)
        {
            int idx = UnityEngine.Random.Range(0, rArr.Length);
            ru = rArr[idx];
            en = (eArr != null && idx < eArr.Length) ? eArr[idx] : ru;
        }
    }
}
