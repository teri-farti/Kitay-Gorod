using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class MapTable3D : MonoBehaviour
{
    public Transform mapOrigin;
    public float mapSize = 4.8f;
    public float wallOffset = 0.08f;
    public bool invertFacing = false;

    [Header("Ручная докрутка поворота карты (0, 90, -90, 180)")]
    public float manualYRotationOffset = 0f;

    public Material roadMaterial;

    private GameObject mapHolder;
    private Transform playerPin;
    private Transform targetPulseRing;
    private Transform playerTransform;

    private bool facingLocked = false;
    private Vector3 cachedLocalNormal = Vector3.back;
    private Vector3 cachedStartHubWorld = Vector3.zero;
    private bool startHubCaptured = false;
    private float cachedCenterX;
    private float cachedCenterZ;
    private float cachedScale;
    private bool mapReady = false;

    private class StreetSegment
    {
        public string name;
        public List<Vector3> points = new List<Vector3>();
    }

    void Update()
    {
        if (mapHolder == null) return;

        ApplyHolderTransform();

        if (mapReady && playerPin != null)
        {
            if (playerTransform == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
            }
            if (playerTransform != null)
            {
                float px = Mathf.Clamp((playerTransform.position.x - cachedCenterX) * cachedScale, -mapSize * 0.6f, mapSize * 0.6f);
                float py = Mathf.Clamp((playerTransform.position.z - cachedCenterZ) * cachedScale, -mapSize * 0.6f, mapSize * 0.6f);
                playerPin.localPosition = new Vector3(px, py, -0.052f);
            }
        }

        if (targetPulseRing != null)
        {
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.25f;
            targetPulseRing.localScale = new Vector3(0.16f * pulse, 0.16f * pulse, 0.015f);
        }
    }

    void ApplyHolderTransform()
    {
        Vector3 n = invertFacing ? -cachedLocalNormal : cachedLocalNormal;
        Quaternion baseRot = Quaternion.LookRotation(-n, Vector3.up);
        Quaternion finalRot = baseRot * Quaternion.Euler(0f, manualYRotationOffset, 0f);

        Vector3 outDir = finalRot * Vector3.back;
        mapHolder.transform.localPosition = outDir * wallOffset;
        mapHolder.transform.localRotation = finalRot;
    }
    public void Build3DMap(SingleRouteData[] routes, Vector3? targetWorldPos = null)
    {
        if (routes == null) return;

        Transform origin = mapOrigin != null ? mapOrigin : transform;

        if (!startHubCaptured)
        {
            cachedStartHubWorld = Vector3.zero;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null && new Vector2(p.transform.position.x, p.transform.position.z).magnitude < 90f)
                cachedStartHubWorld = p.transform.position;
            startHubCaptured = true;
        }

        if (mapHolder != null) Destroy(mapHolder);
        mapHolder = new GameObject("WallMap_Container");
        mapHolder.transform.SetParent(origin, false);

        if (!facingLocked)
        {
            cachedLocalNormal = DetectBestLocalWallNormal(origin);
            facingLocked = true;
        }

        ApplyHolderTransform();
        BuildFrameAndBackdrop();

        float minX = cachedStartHubWorld.x, maxX = cachedStartHubWorld.x;
        float minZ = cachedStartHubWorld.z, maxZ = cachedStartHubWorld.z;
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

        cachedCenterX = (minX + maxX) * 0.5f;
        cachedCenterZ = (minZ + maxZ) * 0.5f;
        float span = Mathf.Max(maxX - minX, maxZ - minZ, 1f);
        cachedScale = (mapSize * 0.80f) / span;
        mapReady = true;

        Material cobbleMat = roadMaterial != null ? roadMaterial : CreateMat(new Color(0.42f, 0.36f, 0.30f));
        Material hubRoadMat = CreateMat(new Color(0.48f, 0.40f, 0.31f));
        Material borderRoadMat = CreateMat(new Color(0.24f, 0.20f, 0.17f));
        Material buildingWallMat = CreateMat(new Color(0.31f, 0.23f, 0.19f));
        Material buildingRoofMat = CreateMat(new Color(0.46f, 0.26f, 0.21f));
        Material endMat = CreateMat(new Color(0.72f, 0.26f, 0.20f));
        Material targetMat = CreateMat(new Color(0.95f, 0.76f, 0.25f));
        Material pinPlayerMat = CreateMat(new Color(0.30f, 0.72f, 0.88f));

        List<StreetSegment> segments = new List<StreetSegment>();
        bool targetHighlighted = false;
        float stripWidth = Mathf.Clamp(15f * cachedScale, 0.036f, 0.085f);

        Vector3 hubLocal = new Vector3(
            (cachedStartHubWorld.x - cachedCenterX) * cachedScale,
            (cachedStartHubWorld.z - cachedCenterZ) * cachedScale,
            -0.014f
        );

        CreateStartHubAreaAndBuildings(hubLocal, stripWidth, hubRoadMat, borderRoadMat);

        foreach (var route in routes)
        {
            if (route.blocks == null || route.blocks.Length == 0) continue;

            StreetSegment currentSeg = null;
            Vector3? prevPos = null;

            for (int bIdx = 0; bIdx < route.blocks.Length; bIdx++)
            {
                BlockData block = route.blocks[bIdx];
                Vector3 localPos = new Vector3((block.x - cachedCenterX) * cachedScale, (block.z - cachedCenterZ) * cachedScale, -0.014f);

                if (bIdx == 0)
                {
                    CreateRoadRibbon(hubLocal, localPos, stripWidth * 1.15f, -0.010f, borderRoadMat);
                    CreateRoadRibbon(hubLocal, localPos, stripWidth * 0.88f, -0.016f, hubRoadMat);
                }
                else if (prevPos.HasValue)
                {
                    CreateRoadRibbon(prevPos.Value, localPos, stripWidth * 1.28f, -0.010f, borderRoadMat);
                    CreateRoadRibbon(prevPos.Value, localPos, stripWidth, -0.016f, cobbleMat);
                }

                if (block.type != "end")
                {
                    float rotY = block.rotation != null ? block.rotation.y : 0f;
                    float mapAngle = 90f - rotY;
                    CreateStreetSideBuildings(localPos, mapAngle, stripWidth, buildingWallMat, buildingRoofMat, bIdx);
                }

                prevPos = localPos;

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
                    CreateTargetBeacon(localPos, stripWidth, targetMat);
                }
                else if (block.type == "end")
                {
                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    Destroy(cap.GetComponent<Collider>());
                    cap.transform.SetParent(mapHolder.transform, false);
                    cap.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.020f);
                    cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    cap.transform.localScale = new Vector3(stripWidth * 1.35f, 0.012f, stripWidth * 1.35f);
                    cap.GetComponent<Renderer>().material = endMat;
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

        GameObject pSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(pSphere.GetComponent<Collider>());
        pSphere.name = "PlayerMapPin";
        pSphere.transform.SetParent(mapHolder.transform, false);
        pSphere.transform.localScale = new Vector3(stripWidth * 1.6f, stripWidth * 1.6f, stripWidth * 1.6f);
        pSphere.GetComponent<Renderer>().material = pinPlayerMat;
        playerPin = pSphere.transform;

        PlaceLabelsCleanly(segments);
    }
    void CreateStreetSideBuildings(Vector3 blockLocalPos, float angleZ, float stripWidth, Material wallMat, Material roofMat, int seed)
    {
        float rad = angleZ * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
        Vector3 perp = new Vector3(-dir.y, dir.x, 0f);

        float bLen = Mathf.Max(stripWidth * 1.15f, 32f * cachedScale);
        float bWid = stripWidth * 0.62f;
        float sideDist = stripWidth * 0.98f;

        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 bPos = blockLocalPos + perp * (s * sideDist);
            float hDepth = 0.022f + ((seed + (s > 0 ? 1 : 0)) % 3) * 0.005f;

            GameObject house = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(house.GetComponent<Collider>());
            house.transform.SetParent(mapHolder.transform, false);
            house.transform.localPosition = new Vector3(bPos.x, bPos.y, -hDepth * 0.5f - 0.008f);
            house.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            house.transform.localScale = new Vector3(bLen, bWid, hDepth);
            house.GetComponent<Renderer>().material = ((seed + s) % 2 == 0) ? roofMat : wallMat;
        }
    }

    void CreateStartHubAreaAndBuildings(Vector3 hubLocal, float stripWidth, Material hubRoadMat, Material borderMat)
    {
        float hubWorldRingR = Mathf.Max(85f * cachedScale, stripWidth * 3.8f);

        for (int i = 0; i < 16; i++)
        {
            float a1 = (i / 16f) * Mathf.PI * 2f;
            float a2 = ((i + 1) / 16f) * Mathf.PI * 2f;
            Vector3 p1 = hubLocal + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * (hubWorldRingR * 0.55f);
            Vector3 p2 = hubLocal + new Vector3(Mathf.Cos(a2), Mathf.Sin(a2), 0f) * (hubWorldRingR * 0.55f);
            CreateRoadRibbon(p1, p2, stripWidth * 0.95f, -0.015f, hubRoadMat);
        }

        float plazaRadius = Mathf.Max(stripWidth * 4.0f, 0.20f);

        GameObject outerPlaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(outerPlaza.GetComponent<Collider>());
        outerPlaza.transform.SetParent(mapHolder.transform, false);
        outerPlaza.transform.localPosition = new Vector3(hubLocal.x, hubLocal.y, -0.012f);
        outerPlaza.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        outerPlaza.transform.localScale = new Vector3(plazaRadius * 1.18f, 0.010f, plazaRadius * 1.18f);
        outerPlaza.GetComponent<Renderer>().material = borderMat;

        GameObject innerPlaza = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(innerPlaza.GetComponent<Collider>());
        innerPlaza.transform.SetParent(mapHolder.transform, false);
        innerPlaza.transform.localPosition = new Vector3(hubLocal.x, hubLocal.y, -0.018f);
        innerPlaza.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        innerPlaza.transform.localScale = new Vector3(plazaRadius, 0.012f, plazaRadius);
        innerPlaza.GetComponent<Renderer>().material = hubRoadMat;

        Material mainBaseMat = CreateMat(new Color(0.85f, 0.67f, 0.36f));
        Material subBaseMat = CreateMat(new Color(0.62f, 0.36f, 0.25f));

        CreateHubBuildingCube(hubLocal, stripWidth * 1.8f, stripWidth * 1.4f, 0.036f, 0f, mainBaseMat);
        CreateHubBuildingCube(hubLocal + new Vector3(-plazaRadius * 0.36f, plazaRadius * 0.22f, 0f), stripWidth * 1.2f, stripWidth * 0.95f, 0.028f, 18f, subBaseMat);
        CreateHubBuildingCube(hubLocal + new Vector3(plazaRadius * 0.36f, -plazaRadius * 0.20f, 0f), stripWidth * 1.25f, stripWidth * 0.9f, 0.028f, -24f, subBaseMat);
        CreateHubBuildingCube(hubLocal + new Vector3(plazaRadius * 0.28f, plazaRadius * 0.30f, 0f), stripWidth * 0.95f, stripWidth * 0.95f, 0.025f, 40f, subBaseMat);

        GameObject baseLabel = new GameObject("Label_StartBase");
        baseLabel.transform.SetParent(mapHolder.transform, false);
        baseLabel.transform.localPosition = new Vector3(hubLocal.x, hubLocal.y, -0.068f);
        TextMeshPro tmp = baseLabel.AddComponent<TextMeshPro>();
        tmp.text = UITheme.Tr("БАЗА • БАР", "BASE • BAR");
        tmp.fontSize = 0.28f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 0.88f, 0.55f);
        tmp.outlineWidth = 0.26f;
        tmp.outlineColor = new Color(0.10f, 0.07f, 0.05f);
        tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.2f);
    }

    void CreateHubBuildingCube(Vector3 pos, float sx, float sy, float depth, float rotZ, Material mat)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(b.GetComponent<Collider>());
        b.transform.SetParent(mapHolder.transform, false);
        b.transform.localPosition = new Vector3(pos.x, pos.y, -depth * 0.5f - 0.018f);
        b.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        b.transform.localScale = new Vector3(sx, sy, depth);
        b.GetComponent<Renderer>().material = mat;
    }

    void BuildFrameAndBackdrop()
    {
        float full = mapSize * 1.36f;
        Material woodFrameMat = CreateMat(new Color(0.20f, 0.13f, 0.09f));
        Material brassTrimMat = CreateMat(new Color(0.68f, 0.53f, 0.30f));
        Material parchmentDarkMat = CreateMat(new Color(0.14f, 0.12f, 0.10f));

        GameObject woodBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(woodBack.GetComponent<Collider>());
        woodBack.transform.SetParent(mapHolder.transform, false);
        woodBack.transform.localPosition = new Vector3(0f, 0f, 0.032f);
        woodBack.transform.localScale = new Vector3(full + 0.22f, full + 0.32f, 0.026f);
        woodBack.GetComponent<Renderer>().material = woodFrameMat;

        GameObject brassTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(brassTrim.GetComponent<Collider>());
        brassTrim.transform.SetParent(mapHolder.transform, false);
        brassTrim.transform.localPosition = new Vector3(0f, -0.03f, 0.024f);
        brassTrim.transform.localScale = new Vector3(full + 0.06f, full + 0.06f, 0.022f);
        brassTrim.GetComponent<Renderer>().material = brassTrimMat;

        GameObject canvasBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(canvasBoard.GetComponent<Collider>());
        canvasBoard.transform.SetParent(mapHolder.transform, false);
        canvasBoard.transform.localPosition = new Vector3(0f, -0.03f, 0.015f);
        canvasBoard.transform.localScale = new Vector3(full, full, 0.018f);
        canvasBoard.GetComponent<Renderer>().material = parchmentDarkMat;

        for (int i = -3; i <= 3; i++)
        {
            float pos = i * (full / 7f);
            Material gridMat = CreateMat(new Color(0.22f, 0.19f, 0.16f));

            GameObject hLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(hLine.GetComponent<Collider>());
            hLine.transform.SetParent(mapHolder.transform, false);
            hLine.transform.localPosition = new Vector3(0f, pos - 0.03f, 0.004f);
            hLine.transform.localScale = new Vector3(full * 0.96f, 0.006f, 0.004f);
            hLine.GetComponent<Renderer>().material = gridMat;

            GameObject vLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(vLine.GetComponent<Collider>());
            vLine.transform.SetParent(mapHolder.transform, false);
            vLine.transform.localPosition = new Vector3(pos, -0.03f, 0.004f);
            vLine.transform.localScale = new Vector3(0.006f, full * 0.96f, 0.004f);
            vLine.GetComponent<Renderer>().material = gridMat;
        }

        GameObject titleObj = new GameObject("MapHeaderTitle");
        titleObj.transform.SetParent(mapHolder.transform, false);
        titleObj.transform.localPosition = new Vector3(0f, full * 0.5f + 0.075f, -0.01f);
        TextMeshPro titleTmp = titleObj.AddComponent<TextMeshPro>();
        titleTmp.text = UITheme.Tr("ПЛАНЪ КИТАЙ-ГОРОДА", "KITAY-GOROD PLAN");
        titleTmp.fontSize = 0.52f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = new Color(0.92f, 0.76f, 0.44f);
        titleTmp.rectTransform.sizeDelta = new Vector2(full, 0.3f);

        GameObject lampObj = new GameObject("MapWarmLamp");
        lampObj.transform.SetParent(mapHolder.transform, false);
        lampObj.transform.localPosition = new Vector3(0f, full * 0.42f, -0.65f);
        Light lamp = lampObj.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.color = new Color(1f, 0.84f, 0.58f);
        lamp.range = full * 1.4f;
        lamp.intensity = 1.6f;
    }
    void CreateRoadRibbon(Vector3 a, Vector3 b, float width, float zDepth, Material mat)
    {
        Vector3 mid = (a + b) * 0.5f;
        mid.z = zDepth;
        Vector3 diff = b - a;
        float len = Mathf.Sqrt(diff.x * diff.x + diff.y * diff.y);
        if (len < 0.0001f) return;

        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
        GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(seg.GetComponent<Collider>());
        seg.transform.SetParent(mapHolder.transform, false);
        seg.transform.localPosition = mid;
        seg.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        seg.transform.localScale = new Vector3(len + width * 0.65f, width, 0.016f);
        seg.GetComponent<Renderer>().material = mat;
    }

    void CreateTargetBeacon(Vector3 localPos, float stripWidth, Material targetMat)
    {
        GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(pin.GetComponent<Collider>());
        pin.transform.SetParent(mapHolder.transform, false);
        pin.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.058f);
        pin.transform.localScale = new Vector3(stripWidth * 2.2f, stripWidth * 2.2f, stripWidth * 2.2f);
        pin.GetComponent<Renderer>().material = targetMat;

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(mapHolder.transform, false);
        ring.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.036f);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ring.transform.localScale = new Vector3(0.16f, 0.008f, 0.16f);
        ring.GetComponent<Renderer>().material = CreateMat(new Color(0.95f, 0.42f, 0.20f));
        targetPulseRing = ring.transform;
    }

    void PlaceLabelsCleanly(List<StreetSegment> segments)
    {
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
            bool tooClose = false;
            foreach (var p in placedLabels)
            {
                if (Vector2.Distance(new Vector2(candidate.x, candidate.y), p) < 0.22f) { tooClose = true; break; }
            }

            if (tooClose)
            {
                Vector3 tipCandidate = last + rayDir * 0.34f;
                bool tipOccupied = false;
                foreach (var p in placedLabels)
                {
                    if (Vector2.Distance(new Vector2(tipCandidate.x, tipCandidate.y), p) < 0.18f) { tipOccupied = true; break; }
                }
                candidate = !tipOccupied ? tipCandidate : Vector3.Lerp(first, last, 0.28f);
            }

            placedLabels.Add(new Vector2(candidate.x, candidate.y));
            CreateStreetLabel(UITheme.TrStreet(ShortenStreetName(seg.name)), new Vector3(candidate.x, candidate.y - 0.03f, -0.064f), angleZ);
        }
    }

    Vector3 DetectBestLocalWallNormal(Transform origin)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return Vector3.back;

        Vector3 localToPlayer = origin.InverseTransformPoint(player.transform.position);
        localToPlayer.y = 0f;

        if (Mathf.Abs(localToPlayer.x) > Mathf.Abs(localToPlayer.z))
            return localToPlayer.x >= 0f ? Vector3.right : Vector3.left;
        return localToPlayer.z >= 0f ? Vector3.forward : Vector3.back;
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
        tmp.fontSize = 0.32f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = new Color(0.97f, 0.90f, 0.72f);
        tmp.outlineWidth = 0.24f;
        tmp.outlineColor = new Color(0.10f, 0.07f, 0.05f);
        tmp.rectTransform.sizeDelta = new Vector2(2.0f, 0.2f);
    }
}
