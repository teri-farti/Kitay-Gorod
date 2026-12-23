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
    private readonly List<Material> ownedMaterials = new List<Material>();
    private readonly List<Mesh> ownedMeshes = new List<Mesh>();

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

        if (mapHolder != null) Release(mapHolder);
        foreach (Material material in ownedMaterials) Release(material);
        ownedMaterials.Clear();
        foreach (Mesh mesh in ownedMeshes) Release(mesh);
        ownedMeshes.Clear();
        mapHolder = new GameObject("WallMap_Container");
        mapHolder.transform.SetParent(origin, false);

        if (!facingLocked)
        {
            cachedLocalNormal = mapOrigin != null ? Vector3.back : DetectBestLocalWallNormal(origin);
            facingLocked = true;
        }

        ApplyHolderTransform();
        BuildFrameAndBackdrop();

        float minX = cachedStartHubWorld.x, maxX = cachedStartHubWorld.x;
        float minZ = cachedStartHubWorld.z, maxZ = cachedStartHubWorld.z;
        bool hasBlocks = false;
        BaseDistrict district = FindFirstObjectByType<BaseDistrict>();
        int footprintLayer = 0;
        if (district != null)
        foreach (var footprint in district.footprints)
        {
            hasBlocks = true;
            float radius = Mathf.Max(footprint.size.x, footprint.size.z) * .5f;
            minX = Mathf.Min(minX, footprint.center.x - radius);
            maxX = Mathf.Max(maxX, footprint.center.x + radius);
            minZ = Mathf.Min(minZ, footprint.center.z - radius);
            maxZ = Mathf.Max(maxZ, footprint.center.z + radius);
        }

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
        Material borderRoadMat = CreateMat(new Color(0.24f, 0.20f, 0.17f));
        Material buildingWallMat = CreateMat(new Color(0.31f, 0.23f, 0.19f));
        Material buildingRoofMat = CreateMat(new Color(0.46f, 0.26f, 0.21f));
        Material endMat = CreateMat(new Color(0.72f, 0.26f, 0.20f));
        Material targetMat = CreateMat(new Color(0.95f, 0.76f, 0.25f));
        Material pinPlayerMat = CreateMat(new Color(0.30f, 0.72f, 0.88f));

        List<StreetSegment> segments = new List<StreetSegment>();
        bool targetHighlighted = false;
        float stripWidth = Mathf.Clamp(15f * cachedScale, 0.036f, 0.085f);

        if (district != null)
        foreach (var footprint in district.footprints)
        {
            if (footprint.parkMesh != null)
            {
                var park = new GameObject(footprint.parkMesh.name);
                park.transform.SetParent(mapHolder.transform, false);
                park.transform.localPosition = new Vector3(-cachedCenterX * cachedScale, -cachedCenterZ * cachedScale, -.021f);
                park.transform.localRotation = Quaternion.Euler(-90, 0, 0);
                park.transform.localScale = Vector3.one * cachedScale;
                park.AddComponent<MeshFilter>().sharedMesh = footprint.parkMesh;
                park.AddComponent<MeshRenderer>().sharedMaterials = new[] { CreateMat(new Color(.2f, .46f, .25f)), cobbleMat };
                if (footprint.title != null)
                {
                    string label = footprint.parkMesh.name == "Gorka" ? "Gorka Park" : "Ilyinsky Square";
                    CreateStreetLabel(UITheme.Tr(footprint.title, label), new Vector3(
                        (footprint.center.x - cachedCenterX) * cachedScale, (footprint.center.z - cachedCenterZ) * cachedScale, -.065f), 0);
                }
                continue;
            }
            var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Release(model.GetComponent<Collider>());
            model.name = footprint.road ? "AuthoredRoad" : "AuthoredBuilding";
            model.transform.SetParent(mapHolder.transform, false);
            model.transform.localPosition = new Vector3((footprint.center.x - cachedCenterX) * cachedScale,
                (footprint.center.z - cachedCenterZ) * cachedScale, (footprint.road ? -.014f : -.035f) - footprintLayer++ * .000034f);
            model.transform.localRotation = Quaternion.Euler(0, 0, -footprint.rotation.eulerAngles.y);
            model.transform.localScale = new Vector3(footprint.size.x * cachedScale, footprint.size.z * cachedScale, footprint.road ? .008f : .035f);
            model.GetComponent<Renderer>().sharedMaterial = footprint.road ? cobbleMat : buildingWallMat;
            if (!string.IsNullOrEmpty(footprint.title))
                CreateStreetLabel(footprint.title == "Metro" ? UITheme.Tr("М Китай-город", "M Kitay-Gorod") : footprint.title,
                    model.transform.localPosition + new Vector3(0, .04f, -.06f), 0);
        }
        if (targetWorldPos.HasValue)
        {
            CreateTargetBeacon(new Vector3((targetWorldPos.Value.x - cachedCenterX) * cachedScale,
                (targetWorldPos.Value.z - cachedCenterZ) * cachedScale, -.014f), stripWidth, targetMat);
            targetHighlighted = true;
        }

        int routeLayer = 0;
        foreach (var route in routes)
        {
            if (route.blocks == null || route.blocks.Length == 0) continue;

            StreetSegment currentSeg = null;
            var roadPoints = new List<Vector3>(route.blocks.Length);
            float layer = routeLayer++ * .00026f;

            for (int bIdx = 0; bIdx < route.blocks.Length; bIdx++)
            {
                BlockData block = route.blocks[bIdx];
                Vector3 localPos = new Vector3((block.x - cachedCenterX) * cachedScale, (block.z - cachedCenterZ) * cachedScale, -0.014f);

                if (roadPoints.Count == 0 || (localPos - roadPoints[roadPoints.Count - 1]).sqrMagnitude > .00000001f)
                    roadPoints.Add(localPos);

                if (block.type != "end")
                {
                    float rotY = block.rotation != null ? block.rotation.y : 0f;
                    float mapAngle = 90f - rotY;
                    CreateStreetSideBuildings(localPos, mapAngle, stripWidth, buildingWallMat, buildingRoofMat, bIdx, layer);
                }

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
                    Release(cap.GetComponent<Collider>());
                    cap.transform.SetParent(mapHolder.transform, false);
                    cap.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.020f);
                    cap.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    cap.transform.localScale = new Vector3(stripWidth * 1.35f, 0.012f, stripWidth * 1.35f);
                    cap.GetComponent<Renderer>().sharedMaterial = endMat;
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
            CreateRoadRibbon(roadPoints, stripWidth * 1.28f, -.010f - layer, borderRoadMat);
            CreateRoadRibbon(roadPoints, stripWidth, -.017f - layer, cobbleMat);
        }

        GameObject pSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Release(pSphere.GetComponent<Collider>());
        pSphere.name = "PlayerMapPin";
        pSphere.transform.SetParent(mapHolder.transform, false);
        pSphere.transform.localScale = new Vector3(stripWidth * 1.6f, stripWidth * 1.6f, stripWidth * 1.6f);
        pSphere.GetComponent<Renderer>().sharedMaterial = pinPlayerMat;
        playerPin = pSphere.transform;

        PlaceLabelsCleanly(segments);
    }
    void CreateStreetSideBuildings(Vector3 blockLocalPos, float angleZ, float stripWidth, Material wallMat, Material roofMat, int seed, float layer)
    {
        float rad = angleZ * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
        Vector3 perp = new Vector3(-dir.y, dir.x, 0f);

        float bLen = 32f * cachedScale;
        float bWid = stripWidth * 0.62f;
        float sideDist = stripWidth * 0.98f;

        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 bPos = blockLocalPos + perp * (s * sideDist);
            float hDepth = 0.022f + ((seed + (s > 0 ? 1 : 0)) % 3) * 0.005f;

            GameObject house = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Release(house.GetComponent<Collider>());
            house.transform.SetParent(mapHolder.transform, false);
            house.transform.localPosition = new Vector3(bPos.x, bPos.y, -hDepth * 0.5f - 0.008f - layer);
            house.transform.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            house.transform.localScale = new Vector3(bLen, bWid, hDepth);
            house.GetComponent<Renderer>().sharedMaterial = ((seed + s) % 2 == 0) ? roofMat : wallMat;
        }
    }

    void BuildFrameAndBackdrop()
    {
        float full = mapSize * 1.36f;
        Material woodFrameMat = CreateMat(new Color(0.20f, 0.13f, 0.09f));
        Material brassTrimMat = CreateMat(new Color(0.68f, 0.53f, 0.30f));
        Material parchmentDarkMat = CreateMat(new Color(0.14f, 0.12f, 0.10f));

        GameObject woodBack = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Release(woodBack.GetComponent<Collider>());
        woodBack.transform.SetParent(mapHolder.transform, false);
        woodBack.transform.localPosition = new Vector3(0f, 0f, 0.032f);
        woodBack.transform.localScale = new Vector3(full + 0.22f, full + 0.32f, 0.026f);
        woodBack.GetComponent<Renderer>().sharedMaterial = woodFrameMat;

        GameObject brassTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Release(brassTrim.GetComponent<Collider>());
        brassTrim.transform.SetParent(mapHolder.transform, false);
        brassTrim.transform.localPosition = new Vector3(0f, -0.03f, 0.024f);
        brassTrim.transform.localScale = new Vector3(full + 0.06f, full + 0.06f, 0.022f);
        brassTrim.GetComponent<Renderer>().sharedMaterial = brassTrimMat;

        GameObject canvasBoard = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Release(canvasBoard.GetComponent<Collider>());
        canvasBoard.transform.SetParent(mapHolder.transform, false);
        canvasBoard.transform.localPosition = new Vector3(0f, -0.03f, 0.015f);
        canvasBoard.transform.localScale = new Vector3(full, full, 0.018f);
        canvasBoard.GetComponent<Renderer>().sharedMaterial = parchmentDarkMat;

        for (int i = -3; i <= 3; i++)
        {
            float pos = i * (full / 7f);
            Material gridMat = CreateMat(new Color(0.22f, 0.19f, 0.16f));

            GameObject hLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Release(hLine.GetComponent<Collider>());
            hLine.transform.SetParent(mapHolder.transform, false);
            hLine.transform.localPosition = new Vector3(0f, pos - 0.03f, 0.004f);
            hLine.transform.localScale = new Vector3(full * 0.96f, 0.006f, 0.004f);
            hLine.GetComponent<Renderer>().sharedMaterial = gridMat;

            GameObject vLine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Release(vLine.GetComponent<Collider>());
            vLine.transform.SetParent(mapHolder.transform, false);
            vLine.transform.localPosition = new Vector3(pos, -0.03f, 0.003f);
            vLine.transform.localScale = new Vector3(0.006f, full * 0.96f, 0.004f);
            vLine.GetComponent<Renderer>().sharedMaterial = gridMat;
        }

        GameObject titleObj = new GameObject("MapHeaderTitle");
        titleObj.transform.SetParent(mapHolder.transform, false);
        titleObj.transform.localPosition = new Vector3(0f, full * 0.5f + 0.075f, -0.01f);
        TextMeshPro titleTmp = titleObj.AddComponent<TextMeshPro>();
        titleTmp.text = UITheme.Tr("ПЛАН КИТАЙ-ГОРОДА", "KITAY-GOROD PLAN");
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
          lamp.intensity = mapOrigin != null ? 0.65f : 1.6f;
    }
    void CreateRoadRibbon(List<Vector3> points, float width, float zDepth, Material mat)
    {
        if (points.Count < 2) return;
        var vertices = new Vector3[points.Count * 2];
        var triangles = new int[(points.Count - 1) * 6];
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 previous = i > 0 ? (points[i] - points[i - 1]).normalized : (points[1] - points[0]).normalized;
            Vector3 next = i < points.Count - 1 ? (points[i + 1] - points[i]).normalized : previous;
            Vector3 side = Vector3.Cross(Vector3.forward, next);
            Vector3 join = (side + Vector3.Cross(Vector3.forward, previous)).normalized;
            if (join.sqrMagnitude < .01f) join = side;
            Vector3 offset = join * (width * .5f / Mathf.Max(.65f, Vector3.Dot(side, join)));
            Vector3 center = points[i];
            center.z = zDepth;
            int vertex = i * 2;
            vertices[vertex] = center + offset;
            vertices[vertex + 1] = center - offset;
            if (i == points.Count - 1) continue;
            int triangle = i * 6;
            triangles[triangle] = vertex;
            triangles[triangle + 1] = vertex + 2;
            triangles[triangle + 2] = vertex + 1;
            triangles[triangle + 3] = vertex + 1;
            triangles[triangle + 4] = vertex + 2;
            triangles[triangle + 5] = vertex + 3;
        }

        var mesh = new Mesh { name = "Map Road Ribbon", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        ownedMeshes.Add(mesh);
        var ribbon = new GameObject("MapRoadRibbon");
        ribbon.transform.SetParent(mapHolder.transform, false);
        ribbon.AddComponent<MeshFilter>().sharedMesh = mesh;
        ribbon.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    void CreateTargetBeacon(Vector3 localPos, float stripWidth, Material targetMat)
    {
        GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Release(pin.GetComponent<Collider>());
        pin.transform.SetParent(mapHolder.transform, false);
        pin.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.058f);
        pin.transform.localScale = new Vector3(stripWidth * 2.2f, stripWidth * 2.2f, stripWidth * 2.2f);
        pin.GetComponent<Renderer>().sharedMaterial = targetMat;

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Release(ring.GetComponent<Collider>());
        ring.transform.SetParent(mapHolder.transform, false);
        ring.transform.localPosition = new Vector3(localPos.x, localPos.y, -0.036f);
        ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ring.transform.localScale = new Vector3(0.16f, 0.008f, 0.16f);
        ring.GetComponent<Renderer>().sharedMaterial = CreateMat(new Color(0.95f, 0.42f, 0.20f));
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

    static void Release(UnityEngine.Object obj)
    {
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    Material CreateMat(Color col)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh);
        m.color = col;
        ownedMaterials.Add(m);
        return m;
    }

    void OnDestroy()
    {
        if (mapHolder != null) Release(mapHolder);
        foreach (Material material in ownedMaterials) Release(material);
        foreach (Mesh mesh in ownedMeshes) Release(mesh);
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
        if (Application.isPlaying)
        {
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = new Color(0.10f, 0.07f, 0.05f);
        }
        tmp.rectTransform.sizeDelta = new Vector2(2.0f, 0.2f);
    }
}
