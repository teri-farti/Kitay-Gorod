using UnityEngine;
using TMPro;

public class StreetBlock : MonoBehaviour
{
    public TMP_Text addressText;

    [HideInInspector] public string street;
    [HideInInspector] public string house;
    [HideInInspector] public string fullAddress;

    public void Setup(BlockData data)
    {
        street = data.street;
        house = data.house;
        fullAddress = data.address;

        if (addressText != null)
        {
            addressText.text = $"{data.street}\n{data.house}";
        }
    }
}
