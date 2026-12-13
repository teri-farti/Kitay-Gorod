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
    public static AllDialogsPack Current { get; private set; }
    public static string ServerBaseUrl = "http://127.0.0.1:5000";

    public static void SetPack(AllDialogsPack pack)
    {
        if (pack != null) Current = pack;
    }

    public static IEnumerator FetchRandomLine(string npc, string kind, Action<string, string> onResult)
    {
        string url = $"{ServerBaseUrl}/dialog?npc={UnityWebRequest.EscapeURL(npc)}&kind={UnityWebRequest.EscapeURL(kind)}";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 2;
            yield return req.SendWebRequest();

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
