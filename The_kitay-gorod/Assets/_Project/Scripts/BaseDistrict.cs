using System.Collections.Generic;
using UnityEngine;

// The authored scene is the source of truth for the central district.
public partial class BaseDistrict : MonoBehaviour
{
    [System.Serializable]
    public struct Footprint
    {
        public Vector3 center, size;
        public Quaternion rotation;
        public bool road, park;
        public string title;
        public Mesh parkMesh;
    }
    [System.Serializable]
    public struct Road
    {
        public Vector3 center, forward, right;
        public float length, width;
    }
    [HideInInspector] public List<Footprint> footprints = new List<Footprint>();
    [HideInInspector] public List<Road> roads = new List<Road>();
    [HideInInspector] public List<ObstacleSlotData> traffic = new List<ObstacleSlotData>();
    GameManager manager;
    const string CentralStreet = "Большой Спасоглинищевский пер.";
    [SerializeField, HideInInspector] List<Transform> deliveryPoints = new();

    public void Bind(GameManager game)
    {
        manager=game;
        for (int i=0; i<deliveryPoints.Count; ++i)
            manager?.RegisterAddress(CentralStreet + ", д. " + (i+1), deliveryPoints[i], Vector3.zero);
        GetComponent<MetroStation>().Bind(game);
        Enclose(null);
    }

    public void Initialize(GameManager gameManager, DistrictBuildingFootprint spar = null, DistrictBake ready = null)
    {
        manager = gameManager;
        layout=JsonUtility.FromJson<StreetLayout>(Resources.Load<TextAsset>("District/StreetLayout").text);
        var roadsRoot = GameObject.Find("Roads");
        if (roadsRoot == null) return;
        foreach (MeshFilter mesh in roadsRoot.GetComponentsInChildren<MeshFilter>())
        {
            var renderer = mesh.GetComponent<Renderer>();
            if (mesh.sharedMesh == null || renderer == null || renderer.bounds.size.y > 1.5f) continue;
            bool surface = false;
            bool driveable = false;
            foreach (var material in renderer.sharedMaterials)
            {
                if (material == null) continue;
                driveable |= material.name == "Road";
                surface |= driveable || material.name == "Asphalt";
            }
            if (!surface) continue;
            Bounds local = mesh.sharedMesh.bounds;
            Vector3 scale = mesh.transform.lossyScale;
            float xLength = local.size.x * Mathf.Abs(scale.x);
            float zLength = local.size.z * Mathf.Abs(scale.z);
            bool alongZ = zLength > xLength;
            Road road = new Road { center = mesh.transform.TransformPoint(local.center),
                forward = mesh.transform.TransformDirection(alongZ ? Vector3.forward : Vector3.right).normalized,
                length = Mathf.Max(xLength, zLength), width = Mathf.Min(xLength, zLength) };
            road.forward.y = 0; road.forward.Normalize();
            road.right = Vector3.Cross(Vector3.up, road.forward);
            if (road.length < 15 || road.width > 35 || road.width < 3) continue;
            footprints.Add(new Footprint { center = road.center, size = new Vector3(road.width, .2f, road.length),
                rotation = Quaternion.LookRotation(road.forward), road = true });
            // Narrow strips are authored sidewalks, not additional traffic lanes.
            if (driveable && road.width >= 6) roads.Add(road);
        }
        if (roads.Count == 0) return;
        // Capture existing houses before adding new prefabs or generated street blocks.
        var houses = new List<Transform>();
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "House" || t.name.StartsWith("House (")) houses.Add(t);
        houses.Sort((a, b) => { int x = a.position.x.CompareTo(b.position.x); return x != 0 ? x : a.position.z.CompareTo(b.position.z); });
        var plan = JsonUtility.FromJson<Quarter>(Resources.Load<TextAsset>("District/Quarter").text);
        var lots = OccupiedLots(plan);
        var upright = new GameObject("Aligned houses").transform;
        upright.SetParent(transform, true);
        int number = 1;
        var captured = new HashSet<Transform>();
        foreach (Transform house in houses)
        {
            foreach (Transform part in house.GetComponentsInChildren<Transform>())
            {
                if (!captured.Add(part)) continue;
                var footprint = part.GetComponentInParent<DistrictBuildingFootprint>();
                Bounds bounds;
                if (footprint != null)
                {
                    if (part != footprint.transform) continue;
                    AlignHouse(footprint, lots, upright);
                    ApplySetback(footprint);
                    if (part.name == "Historic building 011")
                        MetroStation.ReplaceSection(footprint);
                    FitFacadeModules(part);
                    bounds = footprint.WorldBounds;
                }
                else if (part.TryGetComponent(out Renderer renderer)) bounds = renderer.bounds;
                else continue;
                bool cityFootprint = bounds.size.y >= 3 && bounds.size.x >= 3 && bounds.size.z >= 3 &&
                    bounds.size.x <= 150 && bounds.size.z <= 150;
                if (!cityFootprint && footprint == null) continue;
                if (footprint != null) AddBuilding(footprint);
                else AddBuilding(bounds);
                RegisterHouse(bounds, number++, part);
            }
        }
        if (spar != null)
        {
            if (!ready) FinishShop(spar.transform);
            ProtectStaff(spar.transform);
            AddBuilding(spar, "SPAR");
            RegisterHouse(spar.WorldBounds, number++, spar.transform);
        }
        BuildQuarter(plan, ref number, ready);
        var station = gameObject.AddComponent<MetroStation>();
        if (ready) station.Bind(manager);
        else station.Build(manager);
        footprints.Add(new Footprint { center = MetroStation.Entrance, rotation = MetroStation.Facing,
            size = new Vector3(9, 4, 7), title = "Metro" });
        foreach (Road road in roads) AddTraffic(road);
        Enclose(null);
        Physics.SyncTransforms();
    }

    void AddBuilding(Bounds bounds)
    {
        footprints.Add(new Footprint { center = bounds.center, size = bounds.size, rotation = Quaternion.identity });
    }

    void AddBuilding(DistrictBuildingFootprint building, string title = null)
    {
        var t = building.transform;
        footprints.Add(new Footprint {
            center = building.WorldBounds.center, size = Vector3.Scale(t.lossyScale, building.LocalBounds.size),
            rotation = Quaternion.Euler(0, t.eulerAngles.y, 0), title = title
        });
    }

    Road NearestRoad(Vector3 point, out Vector3 nearest)
    {
        Road best = roads[0]; nearest = best.center;
        float distance = float.MaxValue;
        foreach (Road road in roads)
        {
            Vector3 p = road.center + road.forward * Mathf.Clamp(Vector3.Dot(point - road.center, road.forward), -road.length / 2 + 5, road.length / 2 - 5);
            float d = (new Vector2(point.x - p.x, point.z - p.z)).sqrMagnitude;
            if (d < distance) { distance = d; best = road; nearest = p; }
        }
        return best;
    }

    void RegisterHouse(Bounds bounds, int number, Transform building)
    {
        Road road = NearestRoad(bounds.center, out Vector3 near);
        float side = Vector3.Dot(bounds.center - near, road.right) >= 0 ? 1 : -1;
        Vector3 entrance = near + road.right * side * (road.width / 2 + 1.2f);
        var anchor = new GameObject("BaseDelivery_" + number).transform;
        anchor.SetParent(transform);
        anchor.position = entrance;
        anchor.rotation = Quaternion.LookRotation(road.forward);
        deliveryPoints.Add(anchor);
        string street = CentralStreet;
        string house = "д. " + number;
        manager?.RegisterAddress(street + ", " + house, anchor, Vector3.zero);
        var plaque = Resources.Load<GameObject>("District/AddressPlaque");
        if (plaque != null)
        {
            var sign = building.Find("AddressPlaque");
            if (sign == null)
            {
                var footprint = building.GetComponent<DistrictBuildingFootprint>();
                var mesh = building.GetComponent<MeshFilter>();
                if (footprint == null && (mesh == null || mesh.sharedMesh == null)) return;
                Bounds local = footprint != null ? footprint.LocalBounds : mesh.sharedMesh.bounds;
                var toRoad = building.InverseTransformDirection(near - bounds.center);
                bool xFace = Mathf.Abs(toRoad.x) > Mathf.Abs(toRoad.z);
                Vector3 facadeNormal = xFace ? Vector3.right * Mathf.Sign(toRoad.x) : Vector3.forward * Mathf.Sign(toRoad.z);
                Vector3 edge = local.center + Vector3.Scale(facadeNormal, local.extents);
                Vector3 pos = building.TransformPoint(edge) + building.TransformDirection(facadeNormal) * .065f;
                pos.y = Mathf.Max(.2f, bounds.min.y) + Mathf.Min(2.1f, bounds.size.y * .58f);
                if (building.Find("WallMapMount") != null)
                {
                    pos = building.TransformPoint(new Vector3(3.2f, 2.77f, -2.89f));
                    facadeNormal = Vector3.back;
                }
                sign = Instantiate(plaque, pos, Quaternion.LookRotation(-building.TransformDirection(facadeNormal))).transform;
                sign.name = "AddressPlaque";
                sign.SetParent(building, true);
            }
            sign.GetComponent<StreetBlock>().Setup(new BlockData { street = street, house = house });
        }
    }

    void AddTraffic(Road road)
    {
        float half = road.length / 2 - 7;
        // One car per long authored segment; pedestrians use both sidewalks.
        if (road.length > 65) AddSlot("car", road, 1.8f, -half, half, 8, 0.35f);
        int count = Mathf.Clamp(Mathf.FloorToInt(road.length / 50), 2, 8);
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? 1 : -1;
            AddSlot("person", road, side * (road.width / 2 + 1.2f), -half * side, half * side, 1.5f + i % 3 * .2f, (i + .5f) / count);
        }
    }

    void AddSlot(string type, Road road, float offset, float start, float end, float speed, float progress)
    {
        Vector3 a = road.center + road.right * offset + road.forward * start;
        Vector3 b = road.center + road.right * offset + road.forward * end;
        Vector3 p = Vector3.Lerp(a, b, progress);
        traffic.Add(new ObstacleSlotData { type = type, x = p.x, y = road.center.y, z = p.z,
            startX = a.x, startZ = a.z, endX = b.x, endZ = b.z, speed = speed,
            rotY = Quaternion.LookRotation(b - a).eulerAngles.y });
    }
}
