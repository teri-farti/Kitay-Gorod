using UnityEngine;
using TMPro;

public class StreetBlock : MonoBehaviour
{
    public TMP_Text signText;
    static TMP_FontAsset addressFont;

    [SerializeField, HideInInspector] private string rawStreet = "";
    [SerializeField, HideInInspector] private string rawHouse = "";
    [SerializeField, HideInInspector] private bool lastLangState = false;
    [SerializeField, HideInInspector] private bool initialized = false;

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
        if (!initialized) MountPlaque();
        initialized = true;
        RefreshSign();
    }

    void MountPlaque()
    {
        // Use the Cyrillic-capable font directly when reactivating a plaque.
        if (!addressFont)
            addressFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF - Fallback");
        if (addressFont) signText.font = addressFont;
        transform.Find("EnamelRule")?.gameObject.SetActive(false);
        var house = transform.parent;
        if (house == null) return;
        if (house.Find("WallMapMount") != null)
        {
            // Solid fascia to the right of the shop canopy.
            transform.localPosition = new Vector3(4.1f,3.29f,-2.899f);
            return;
        }
        Vector3 outside = -transform.forward;
        Transform facade = null;
        float best = float.MaxValue;
        // A single row collider can span several independent model bays.
        foreach (var filter in house.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.name != "default") continue;
            var bay = filter.transform;
            var point = bay.InverseTransformPoint(transform.position);
            point.x = Mathf.Clamp(point.x,-.32f,.32f);
            point.z = Mathf.Clamp(point.z,-.46f,.46f);
            float distance = (bay.TransformPoint(point)-transform.position).sqrMagnitude;
            if (distance < best) { best = distance; facade = bay; }
        }
        if (!facade) return;
        var local = facade.InverseTransformDirection(outside);
        bool side = Mathf.Abs(local.x) > Mathf.Abs(local.z);
        var normal = side ? Vector3.right*Mathf.Sign(local.x) : Vector3.forward*Mathf.Sign(local.z);
        var tangent = Vector3.Cross(Vector3.up, normal);
        float width = facade.TransformVector(tangent).magnitude;
        string style = facade.parent.name;
        // The historic OBJ files have sloping frontage in model space.
        // Anchor to the actual stone band, not the axis-aligned mesh bounds.
        Vector3 pointOnWall;
        float size = Mathf.Min(1,width/5);
        if (style == "PokrovkaHouse")
        {
            pointOnWall = side ? new Vector3(-.1866f,.26f,-.0715f) : new Vector3(-.27f,.254f,-.437f);
            normal = side ? new Vector3(-1,0,.632f) : new Vector3(-.258f,0,-1);
            size = side ? .72f : .89f;
        }
        else if (style == "ZabelinaEstate")
        {
            pointOnWall = new Vector3(-.02f,.21f,-.34206f);
            normal = new Vector3(-1.083f,0,-1);
            size = Mathf.Min(.9f,facade.lossyScale.y*.085f);
        }
        else
        {
            // Centre the backplate on the projecting continuous moulding.
            // Its depth is different on the end wall and the street facade.
            float band = style == "Brick" ? .249f : style == "Corner" ? .244f :
                         style == "Courtyard" ? .327f : .313f;
            float offset = Mathf.Min(.28f, Mathf.Max(1.48f/width,.18f));
            size = Mathf.Min(size,facade.lossyScale.y*.091f);
            pointOnWall = normal*(side ? .494375f : .4925f) + tangent*offset + Vector3.up*band;
        }
        var outward = facade.worldToLocalMatrix.transpose.MultiplyVector(normal).normalized;
        // Keep exactly the original 76 mm frame. A unit-scale parent avoids
        // shearing the plaque when its wall is oblique to a scaled building.
        var mount = house.GetComponent<DistrictBuildingFootprint>() ? house.parent : house;
        transform.SetParent(mount,false);
        transform.localScale = Vector3.one * size;
        transform.SetPositionAndRotation(facade.TransformPoint(pointOnWall) + outward*(.036f*size),
            Quaternion.LookRotation(-outward));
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
        if (!UITheme.IsEnglish) sTxt = sTxt.Replace("Большой Спасоглинищевский пер.", "Б. Спасоглин. пер.");
        string hTxt = UITheme.TrAddress(rawHouse);

        if (!string.IsNullOrEmpty(sTxt) && !string.IsNullOrEmpty(hTxt))
            signText.text = $"{sTxt}\n{hTxt}";
        else
            signText.text = sTxt + hTxt;
    }
}
