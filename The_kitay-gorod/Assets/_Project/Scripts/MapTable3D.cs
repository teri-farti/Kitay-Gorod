using System.Collections.Generic;
using UnityEngine;

public class MapTable3D : MonoBehaviour
{
    public Transform mapOrigin;
    public float mapSize = 2.0f;
    public float heightOffset = 0.08f;
    public Material roadMaterial;

    private GameObject mapHolder;

    public void Build3DMap(SingleRouteData[] routes)
    {
        if (routes == null) return;

        Transform origin = mapOrigin != null ? mapOrigin : transform;

        if (mapHolder != null) Destroy(mapHolder);
        mapHolder = new GameObject("MiniMap3D_Container");
        mapHolder.transform.SetParent(origin, false);
        mapHolder.transform.localPosition = Vector3.up * heightOffset;

        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;
        bool hasBlocks = false;

        foreach (var route in routes)
        {
            if (route.blocks == null) continue;
            foreach (var block in route.blocks)
            {
                hasBlocks = true;
                if (block.x < minX) minX = block.x;
                if (block.x > maxX) maxX = block.x;
                if (block.z < minZ) minZ = block.z;
                if (block.z > maxZ) maxZ = block.z;
            }
        }

        if (!hasBlocks) return;

        float centerX = (minX + maxX) * 0.5f;
        float centerZ = (minZ + maxZ) * 0.5f;
        float span = Mathf.Max(maxX - minX, maxZ - minZ, 1f);
        float scale = mapSize / span;

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        Dictionary<string, List<Vector3>> streetPositions = new Dictionary<string, List<Vector3>>();

        foreach (var route in routes)
        {
            if (route.blocks == null) continue;

            foreach (var block in route.blocks)
            {
                Vector3 localPos = new Vector3((block.x - centerX) * scale, 0f, (block.z - centerZ) * scale);

                GameObject node = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(node.GetComponent<Collider>());
                node.transform.SetParent(mapHolder.transform, false);
                node.transform.localPosition = localPos;
                float blockScale = Mathf.Clamp(10f * scale, 0.03f, 0.25f);
                node.transform.localScale = new Vector3(blockScale, 0.025f, blockScale);

                if (roadMaterial != null)
                {
                    node.GetComponent<Renderer>().material = roadMaterial;
                }
                else
                {
                    Material mat = new Material(Shader.Find("Standard"));
                    mat.color = block.type == "end" ? Color.red : new Color(0.18f, 0.18f, 0.22f);
                    node.GetComponent<Renderer>().material = mat;
                }

                if (!string.IsNullOrEmpty(block.street))
                {
                    if (!streetPositions.ContainsKey(block.street))
                        streetPositions[block.street] = new List<Vector3>();
                    streetPositions[block.street].Add(localPos);
                }
            }
        }

        foreach (var kvp in streetPositions)
        {
            Vector3 avgPos = Vector3.zero;
            foreach (var p in kvp.Value) avgPos += p;
            avgPos /= kvp.Value.Count;

            CreateStreetLabel(kvp.Key, avgPos + Vector3.up * 0.06f, defaultFont);
        }
    }

    void CreateStreetLabel(string streetName, Vector3 localPos, Font font)
    {
        GameObject textObj = new GameObject("Label_" + streetName);
        textObj.transform.SetParent(mapHolder.transform, false);
        textObj.transform.localPosition = localPos;
        textObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        TextMesh tm = textObj.AddComponent<TextMesh>();
        tm.text = streetName;
        tm.font = font;
        tm.fontSize = 48;
        tm.characterSize = 0.012f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.yellow;

        if (font != null)
            textObj.GetComponent<MeshRenderer>().material = font.material;
    }
}
