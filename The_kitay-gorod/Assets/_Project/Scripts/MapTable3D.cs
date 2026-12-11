using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MapTable3D : MonoBehaviour
{
    public Transform mapOrigin;
    public float mapSize = 4.8f;
    public float wallOffset = 0.06f;
    public bool invertFacing = false;
    public Material roadMaterial;

    private GameObject mapHolder;
    private bool facingLocked = false;
    private Vector3 cachedFaceDir = Vector3.forward;

    private class StreetSegment
    {
        public string name;
        public List<Vector3> points = new List<Vector3>();
    }

    public void Build3DMap(SingleRouteData[] routes, Vector3? targetWorldPos = null)
    {
        if (routes == null) return;

        Transform origin = mapOrigin != null ? mapOrigin : transform;

        if (mapHolder != null) Destroy(mapHolder);
        mapHolder = new GameObject("WallMap3D_Container");
        mapHolder.transform.SetParent(origin, false);

        if (!facingLocked)
        {
            Vector3 faceDir = Vector3.forward;
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Vector3 toPlayer = player.transform.position - origin.position;
                faceDir = Vector3.Dot(origin.forward, toPlayer) > 0f ? Vector3.forward : Vector3.back;
            }
            if (invertFacing) faceDir = -faceDir;

            cachedFaceDir = faceDir;
            facingLocked = true;
        }

        mapHolder.transform.localPosition = cachedFaceDir * wallOffset;
        mapHolder.transform.localRotation = cachedFaceDir == Vector3.back
            ? Quaternion.Euler(0f, 0f, 0f)
            : Quaternion.Euler(0f, 180f, 0f);

        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(board.GetComponent<Collider>());
        board.transform.SetParent(mapHolder.transform, false);
        board.transform.localPosition = new Vector3(0f, 0f, 0.02f);
        board.transform.localScale = new Vector3(mapSize * 1.35f, mapSize * 1.35f, 0.02f);
        board.GetComponent<Renderer>().material = CreateMat(new Color(0.1f, 0.11f, 0.14f));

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
        float scale = (mapSize * 0.82f) / span;

        Material defaultRoadMat = roadMaterial != null ? roadMaterial : CreateMat(new Color(0.28f, 0.31f, 0.38f));
        Material endMat = CreateMat(new Color(0.85f, 0.25f, 0.25f));
        Material targetMat = CreateMat(new Color(0.15f, 1f, 0.3f));

        List<StreetSegment> segments = new List<StreetSegment>();
        bool targetHighlighted = false;

        foreach (var route in routes)
        {
            if (route.blocks == null) continue;

            StreetSegment currentSeg = null;

            foreach (var block in route.blocks)
            {
                Vector3 localPos = new Vector3((block.x - centerX) * scale, (block.z - centerZ) * scale, -0.015f);

                GameObject node = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(node.GetComponent<Collider>());
                node.transform.SetParent(mapHolder.transform, false);
                node.transform.localPosition = localPos;

                float blockWidth = Mathf.Clamp(13f * scale, 0.032f, 0.1f);

                bool isTarget = false;
                if (!targetHighlighted && targetWorldPos.HasValue && block.type != "end")
                {
                    float dx = block.x - targetWorldPos.Value.x;
                    float dz = block.z - targetWorldPos.Value.z;
                    if ((dx * dx + dz * dz) < 4f)
                    {
                        isTarget = true;
                        targetHighlighted = true;
                    }
                }

                if (isTarget)
                {
                    node.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.035f);
                    node.transform.localScale = new Vector3(blockWidth * 2.1f, blockWidth * 2.1f, 0.06f);
                    node.GetComponent<Renderer>().material = targetMat;
                }
                else if (block.type == "end")
                {
                    node.transform.localScale = new Vector3(blockWidth * 1.15f, blockWidth * 1.15f, 0.03f);
                    node.GetComponent<Renderer>().material = endMat;
                }
                else
                {
                    node.transform.localScale = new Vector3(blockWidth, blockWidth, 0.025f);
                    node.GetComponent<Renderer>().material = defaultRoadMat;
                }

                if (!string.IsNullOrEmpty(block.street) && block.type != "end")
                {
                    if (currentSeg == null || currentSeg.name != block.street)
                    {
                        currentSeg = new StreetSegment { name = block.street };
                        segments.Add(currentSeg);
                    }
                    currentSeg.points.Add(localPos);
                }
            }
        }

        List<Vector2> placedLabels = new List<Vector2>();

        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.points.Count == 0) continue;

            Vector3 first = seg.points[0];
            Vector3 last = seg.points[seg.points.Count - 1];
            Vector3 rayDir = (last - first).normalized;

            float angleZ = 0f;
            if ((last - first).sqrMagnitude > 0.00001f)
            {
                angleZ = Mathf.Atan2(rayDir.y, rayDir.x) * Mathf.Rad2Deg;
                if (angleZ > 90f) angleZ -= 180f;
                if (angleZ < -90f) angleZ += 180f;
            }

            Vector3 candidate = Vector3.Lerp(first, last, 0.55f);

            bool tooCloseToNeighbor = false;
            foreach (var p in placedLabels)
            {
                if (Vector2.Distance(new Vector2(candidate.x, candidate.y), p) < 0.22f)
                {
                    tooCloseToNeighbor = true;
                    break;
                }
            }

            if (tooCloseToNeighbor)
            {
                Vector3 tipCandidate = last + rayDir * 0.34f;
                bool tipOccupied = false;
                foreach (var p in placedLabels)
                {
                    if (Vector2.Distance(new Vector2(tipCandidate.x, tipCandidate.y), p) < 0.18f)
                    {
                        tipOccupied = true;
                        break;
                    }
                }

                candidate = !tipOccupied ? tipCandidate : Vector3.Lerp(first, last, 0.28f);
            }

            placedLabels.Add(new Vector2(candidate.x, candidate.y));

            Vector3 labelPos = new Vector3(candidate.x, candidate.y, -0.055f);
            CreateStreetLabel(ShortenStreetName(seg.name), labelPos, angleZ);
        }
    }

    string ShortenStreetName(string raw)
    {
        return raw
            .Replace("Большой ", "Б. ")
            .Replace("проезд", "пр-д")
            .Replace("Спасоглинищевский", "Спасоглин.");
    }

    Material CreateMat(Color col)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = col;
        return m;
    }

    void CreateStreetLabel(string streetName, Vector3 localPos, float angleZ)
    {
        GameObject textObj = new GameObject("Label_" + streetName);
        textObj.transform.SetParent(mapHolder.transform, false);
        textObj.transform.localPosition = localPos;
        textObj.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);

        TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
        tmp.text = streetName;
        tmp.fontSize = 0.34f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = new Color(1f, 0.95f, 0.45f);
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = Color.black;
        tmp.rectTransform.sizeDelta = new Vector2(2.0f, 0.2f);
    }
}
