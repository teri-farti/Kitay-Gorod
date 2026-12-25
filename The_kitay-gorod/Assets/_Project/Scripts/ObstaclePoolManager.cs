using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ObstacleSlotData
{
    public string type;
    public float x;
    public float y;
    public float z;
    public float rotY;
    public float speed;
    public float startX;
    public float startZ;
    public float endX;
    public float endZ;
}

[DefaultExecutionOrder(-10)]
public partial class ObstaclePoolManager : MonoBehaviour
{
    [Header("Игрок и радиус спавна")]
    public Transform player;
    public float spawnRadius = 90f;
    public float despawnRadius = 110f;
    public bool snapToSurfaceRaycast = true;

    [Header("Точная подстройка высоты по типам")]
    public float carHeightExtra = 0.02f;
    public float personHeightExtra = 0.02f;
    public float trashHeightExtra = 0.02f;
    public float bushHeightExtra = 0.18f;

    [Header("Скорость и фары")]
    public float carSpeedMultiplier = 1f;
    public float personSpeedMultiplier = 1f;
    public bool enableCarHeadlights = true;
    public bool enableAmbient3DSounds = true;

    [Header("Префабы 4 типов")]
    public GameObject[] carPrefabs;
    public GameObject[] personPrefabs;
    public GameObject[] trashPrefabs;
    public GameObject[] bushPrefabs;

    [Header("Поправка поворота Y (180 = задом, 90/-90 = боком)")]
    public float[] carRotationOffsets;
    public float[] personRotationOffsets;
    public float[] trashRotationOffsets;
    public float[] bushRotationOffsets;
    private class PooledEntry
    {
        public GameObject obj;
        public int variantIndex;
        public float autoGroundY;
        public HumanoidProceduralAnim humanAnim;
        public VehicleWheels wheels;
        public Body shape;
        public Vector2 displacement, impulse;
        public float wait,detour,stagger,queued,speed,passSide;
    }

    private ObstacleSlotData[] allSlots;
    private TrafficNetwork network;
    public TrafficNetwork Network => network;
    private TrafficNetwork.Traveller[] travellers;
    private readonly RaycastHit[] surfaceHits = new RaycastHit[16];
    private float[] cachedSurfaceY;
    private bool[] surfaceResolved;
    private Vector2[] surfaceSamples;

    private readonly Dictionary<int, PooledEntry> activeObstacles = new Dictionary<int, PooledEntry>();
    private readonly Dictionary<string, List<PooledEntry>> pools = new Dictionary<string, List<PooledEntry>>();
    private float checkTimer = 0f;

    private static AudioClip sharedEngineHumClip;
    private static AudioClip sharedCrowdMurmurClip;

    void Start()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        EnsureSharedAmbientClips();
    }

    public void SetDistrict(BaseDistrict district)
    {
        ClearAllActive();
        network = new TrafficNetwork(district.roads);
        allSlots = Array.Empty<ObstacleSlotData>();
        AppendSlots(district.traffic.ToArray());
    }

    public void AddRoutes(SingleRouteData[] routes, ObstacleSlotData[] slots)
    {
        network.AddRoutes(routes);
        AppendSlots(slots);
    }

    void AppendSlots(ObstacleSlotData[] slots)
    {
        int first = allSlots.Length;
        int count = first + slots.Length;
        Array.Resize(ref allSlots, count);
        Array.Resize(ref travellers, count);
        Array.Resize(ref cachedSurfaceY, count);
        Array.Resize(ref surfaceResolved, count);
        Array.Resize(ref surfaceSamples, count);
        slots.CopyTo(allSlots, first);
        for (int i = first; i < count; i++)
        {
            var slot = allSlots[i];
            cachedSurfaceY[i] = slot.y;
            if (slot.speed > .01f) travellers[i] = new TrafficNetwork.Traveller(network, slot, i);
        }
        if (player != null) RefreshAroundPlayer();
    }

    void Update()
    {
        if (allSlots == null || player == null) return;

        float dt = Time.deltaTime;
        if (dt > 0f) SimulateMovement(dt);

        checkTimer += Time.unscaledDeltaTime;
        if (checkTimer >= 0.12f)
        {
            checkTimer = 0f;
            RefreshAroundPlayer();
        }
    }
    void SimulateMovement(float dt)
    {
        for (int i = 0; i < allSlots.Length; i++)
        {
            ObstacleSlotData slot = allSlots[i];
            if (slot.speed <= 0.01f) continue;

            float currentSpd = slot.speed * (slot.type == "car" ? carSpeedMultiplier : personSpeedMultiplier);
            if (activeObstacles.TryGetValue(i, out PooledEntry entry) && entry.obj)
            {
                if (slot.type=="person") currentSpd=Mathf.Min(2.15f,currentSpd);
                float moved=AdvanceVisible(i,entry,currentSpd,dt);
                ApplySlotTransform(i, slot, entry);
                if (entry.wheels != null) entry.wheels.Roll(moved);
                if (entry.humanAnim != null)
                    entry.humanAnim.SetMoveSpeed(moved/dt);
            }
            else travellers[i].Advance(slot, currentSpd * dt);
        }
    }

    float ResolveGroundY(int slotIdx, ObstacleSlotData slot,Vector2 point)
    {
        if (!snapToSurfaceRaycast) return slot.y;

        if (!surfaceResolved[slotIdx] || (point-surfaceSamples[slotIdx]).sqrMagnitude > .45f*.45f)
        {
            surfaceSamples[slotIdx] = point;
            surfaceResolved[slotIdx] = false;
            Vector3 rayStart = new Vector3(point.x, slot.y + 1.1f, point.y);
            int count = Physics.RaycastNonAlloc(rayStart, Vector3.down, surfaceHits, 2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            for (int h = 0; h < count; h++)
            {
                var hit = surfaceHits[h];
                Collider col = hit.collider;
                if (hit.normal.y < .85f || Mathf.Abs(hit.point.y - slot.y) > .62f) continue;
                if (col.CompareTag("Obstacle") || col.CompareTag("Player")) continue;
                if (col.name == "Asphalt Foundation" || col.name == "WideAsphaltBase" || col.name == "EndPlazaAsphalt") continue;
                if (!col.TryGetComponent(out Renderer surface) || surface.sharedMaterial == null) continue;
                string material = surface.sharedMaterial.name;
                if (material == "Asphalt" || (slot.speed > .01f && (material == "Road" || material=="Junction asphalt")))
                    bestY = Mathf.Max(bestY, hit.point.y);
            }
            if (bestY > -999f)
            {
                cachedSurfaceY[slotIdx] = bestY;
                surfaceResolved[slotIdx] = true;
            }
        }
        return cachedSurfaceY[slotIdx];
    }

    void ApplySlotTransform(int idx, ObstacleSlotData slot, PooledEntry entry)
    {
        float rotFix = GetRotationOffset(slot.type, entry.variantIndex);
        Vector2 point=new(slot.x+entry.displacement.x,slot.z+entry.displacement.y);
        float baseSurfaceY = ResolveGroundY(idx, slot,point);
        // Keep the last valid elevation across a seam or missed ray at a crossing.
        bool onSurface = slot.speed > .01f || surfaceResolved[idx] || !snapToSurfaceRaycast;
        float typeExtra = carHeightExtra;
        if (slot.type == "person") typeExtra = personHeightExtra;
        else if (slot.type == "trash") typeExtra = trashHeightExtra;
        else if (slot.type == "bush") typeExtra = bushHeightExtra;

        entry.obj.transform.SetPositionAndRotation(
            new Vector3(point.x, baseSurfaceY + entry.autoGroundY + typeExtra, point.y),
            Quaternion.Euler(0f, slot.rotY + rotFix, 0f)
        );
        if (entry.stagger>0 && entry.impulse.sqrMagnitude>.001f)
        {
            var axis=new Vector3(entry.impulse.y,0,-entry.impulse.x);
            float reach=FreeStep(point,entry.impulse.normalized*.66f);
            float tilt=22*Mathf.Sin(Mathf.PI*entry.stagger/.52f)*Mathf.Clamp01(reach/.66f);
            entry.obj.transform.rotation=Quaternion.AngleAxis(tilt,axis)*entry.obj.transform.rotation;
        }
        if (entry.obj.activeSelf != onSurface) entry.obj.SetActive(onSurface);
    }

    float GetRotationOffset(string type, int variantIndex)
    {
        float[] arr = null;
        if (type == "car") arr = carRotationOffsets;
        else if (type == "person") arr = personRotationOffsets;
        else if (type == "trash") arr = trashRotationOffsets;
        else if (type == "bush") arr = bushRotationOffsets;
        if (arr != null && variantIndex >= 0 && variantIndex < arr.Length) return arr[variantIndex];
        return 0f;
    }

    void RefreshAroundPlayer()
    {
        Vector3 pPos = player.position;
        float spawnSq = spawnRadius * spawnRadius;
        float despawnSq = despawnRadius * despawnRadius;
        // Simulate every lane, but only animate nearby skeletons and vehicles.
        float Range(ObstacleSlotData slot) => slot.type == "car" ? 205f : 132f;

        List<int> toRemove = null;
        foreach (var kvp in activeObstacles)
        {
            ObstacleSlotData slot = allSlots[kvp.Key];
            float dx = slot.x - pPos.x; float dz = slot.z - pPos.z;
            float release = Mathf.Max(despawnRadius, Range(slot)+18);
            if ((dx * dx + dz * dz) > (slot.speed > .01f ? release * release : despawnSq))
            {
                if (toRemove == null) toRemove = new List<int>();
                toRemove.Add(kvp.Key);
            }
        }

        if (toRemove != null)
        {
            for (int r = 0; r < toRemove.Count; r++)
            {
                int idx = toRemove[r];
                moving.Remove(idx);
                ReturnToPool(allSlots[idx].type, activeObstacles[idx]);
                activeObstacles.Remove(idx);
            }
        }

        for (int i = 0; i < allSlots.Length; i++)
        {
            if (activeObstacles.ContainsKey(i)) continue;
            ObstacleSlotData slot = allSlots[i];
            float dx = slot.x - pPos.x; float dz = slot.z - pPos.z;
            float preload = Mathf.Max(spawnRadius, Range(slot));
            if ((dx * dx + dz * dz) <= (slot.speed > .01f ? preload * preload : spawnSq))
            {
                // Half dimensions of the bodywork without the mirrors.
                var half=slot.type=="car"
                    ? (GetVariantIndex(slot.type,i)==1 ? new Vector2(.94f,2.17f) : new Vector2(.91f,2.30f))
                    : new Vector2(.225f,.16f);
                var shape=new Body(new Vector2(slot.x,slot.z),slot.rotY,half);
                if (slot.speed>.01f && (!Clear(i,shape) || (slot.type=="person" && !Fits(shape.center)) ||
                    (slot.type=="car" && travellers[i].InJunction && !CanEnter(i,travellers[i])))) continue;
                // Outside the visible area a slot can catch a queue from
                // behind. Wait for a safe opening before joining the lane.
                if (slot.speed>.01f && !HasSpawnRoom(shape,slot.type)) continue;
                PooledEntry entry = GetFromPool(slot.type, i);
                if (entry != null && entry.obj != null)
                {
                    entry.shape=shape;
                    entry.displacement=entry.impulse=Vector2.zero;
                    entry.wait=entry.detour=entry.stagger=entry.queued=entry.passSide=0;
                    entry.speed=slot.type=="car"
                        ? Mathf.Min(travellers[i]?.StopDistance<8 ? 2f : 7f,slot.speed*carSpeedMultiplier)
                        : Mathf.Min(2,slot.speed*personSpeedMultiplier);
                    if(slot.speed>.01f) moving.Add(i);
                    ApplySlotTransform(i, slot, entry);
                    activeObstacles[i] = entry;
                }
            }
        }
    }

    bool HasSpawnRoom(Body shape,string type)
    {
        float spacing=type=="car" ? 9f : 1.65f;
        foreach (var other in moving)
        {
            if(allSlots[other].type!=type) continue;
            var neighbour=activeObstacles[other].shape;
            var delta=shape.center-neighbour.center;
            if(delta.sqrMagnitude>spacing*spacing) continue;
            if(type=="person" || Mathf.Abs(Vector2.Dot(delta,shape.right))<2.1f) return false;
        }
        return true;
    }

    PooledEntry GetFromPool(string type, int seedIndex)
    {
        int variant = GetVariantIndex(type, seedIndex);
        string poolKey = type + "_" + variant;

        if (pools.TryGetValue(poolKey, out List<PooledEntry> list) && list.Count > 0)
        {
            int lastIdx = list.Count - 1;
            PooledEntry reused = list[lastIdx];
            list.RemoveAt(lastIdx);
            return reused;
        }

        GameObject[] sourceArray = GetPrefabArray(type);
        if (sourceArray == null || sourceArray.Length == 0) return null;
        GameObject prefab = sourceArray[variant];
        if (prefab == null) return null;

        GameObject created = Instantiate(prefab, Vector3.zero, Quaternion.identity, transform);
        if (type == "car")
        {
            // Imported units vary from centimetres to hundreds of metres per unit.
            // Keep the lights and collision dimensions in a metre-scale frame.
            var model = created.transform;
            created = new GameObject(prefab.name + " Traffic");
            created.transform.SetParent(transform, true);
            model.SetParent(created.transform, true);
            Bounds bounds = ModelBounds(created);
            model.localScale *= Mathf.Min(1, 2.05f / Mathf.Min(bounds.size.x, bounds.size.z));
        }
        // Walkers place their feet relative to the prefab origin. Skinned bounds
        // include padding for animation and do not describe the soles.
        float bottomOffset = type == "person" ? 0f : created.transform.position.y - ModelBounds(created).min.y;
        if (type == "car" || type == "person")
        {
            // Use one oriented traffic body, never imported per-bone shapes.
            created.tag = "Obstacle";
            foreach (var collider in created.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            foreach (var body in created.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        }

        HumanoidProceduralAnim hAnim = null;
        VehicleWheels wheels = null;
        if (type == "car")
        {
            if (enableCarHeadlights) AttachCarHeadlights(created, variant);
            wheels = created.AddComponent<VehicleWheels>();
            wheels.SetupCar(GetRotationOffset(type, variant));
            if (enableAmbient3DSounds && sharedEngineHumClip != null)
                AttachLooping3DSound(created, sharedEngineHumClip, 0.28f, 18f, 0.9f + (seedIndex % 5) * 0.05f);
        }
        else if (type == "person")
        {
            hAnim = created.GetComponent<HumanoidProceduralAnim>();
            if (hAnim == null) hAnim = created.AddComponent<HumanoidProceduralAnim>();
            hAnim.mode = HumanoidProceduralAnim.AnimMode.Walker;
            if (enableAmbient3DSounds && sharedCrowdMurmurClip != null && (seedIndex % 2 == 0))
                AttachLooping3DSound(created, sharedCrowdMurmurClip, 0.16f, 10f, 0.92f + (seedIndex % 4) * 0.05f);
        }

        return new PooledEntry { obj = created, variantIndex = variant, autoGroundY = bottomOffset, humanAnim = hAnim, wheels = wheels };
    }

    void AttachCarHeadlights(GameObject carObj, int variantIndex)
    {
        Bounds b = ModelBounds(carObj);
        float rotFix = GetRotationOffset("car", variantIndex);
        Vector3 worldFwd = Quaternion.Euler(0f, -rotFix, 0f) * Vector3.forward;
        Vector3 worldRight = Quaternion.Euler(0f, -rotFix, 0f) * Vector3.right;

        float halfLen = Mathf.Max(b.extents.x, b.extents.z) * 0.92f;
        float halfWid = Mathf.Min(b.extents.x, b.extents.z) * 0.58f;
        float lampY = b.min.y - carObj.transform.position.y + b.size.y * 0.42f;

        for (int s = -1; s <= 1; s += 2)
        {
            GameObject hl = new GameObject("Headlight_" + s);
            hl.transform.SetParent(carObj.transform, false);
            Vector3 localPos = worldFwd * halfLen + worldRight * (s * halfWid) + Vector3.up * lampY;
            hl.transform.localPosition = localPos;
            hl.transform.localRotation = Quaternion.LookRotation(worldFwd, Vector3.up) * Quaternion.Euler(8f, 0f, 0f);

            Light spot = hl.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.96f, 0.84f);
            spot.range = 20f;
            spot.spotAngle = 48f;
            spot.intensity = 2.8f;
            spot.shadows = LightShadows.None;
        }
    }

    void AttachLooping3DSound(GameObject target, AudioClip clip, float vol, float maxDist, float pitch)
    {
        AudioSource src = target.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.playOnAwake = true;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f;
        src.maxDistance = maxDist;
        src.volume = vol;
        src.pitch = pitch;
        src.Play();
    }

    static void EnsureSharedAmbientClips()
    {
        if (sharedEngineHumClip == null)
        {
            int sr = 22050; int len = sr * 2;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float w = Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 116f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 29f * t) * 0.2f;
                data[i] = w * 0.4f;
            }
            sharedEngineHumClip = AudioClip.Create("EngineHum", len, 1, sr, false);
            sharedEngineHumClip.SetData(data, 0);
        }
        if (sharedCrowdMurmurClip == null)
        {
            int sr = 22050; int len = sr * 2;
            float[] data = new float[len];
            float prev = 0f;
            System.Random rng = new System.Random(42);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.92f + n * 0.08f;
                float mod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3.5f * t);
                data[i] = prev * mod * 0.45f;
            }
            sharedCrowdMurmurClip = AudioClip.Create("FootstepMurmur", len, 1, sr, false);
            sharedCrowdMurmurClip.SetData(data, 0);
        }
    }

    int GetVariantIndex(string type, int seedIndex)
    {
        GameObject[] arr = GetPrefabArray(type);
        if (arr == null || arr.Length == 0) return 0;
        return seedIndex % arr.Length;
    }

    static Bounds ModelBounds(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(instance.transform.position, Vector3.one);
        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
        return combined;
    }

    void ReturnToPool(string type, PooledEntry entry)
    {
        if (entry == null || entry.obj == null) return;
        entry.obj.SetActive(false);
        string poolKey = type + "_" + entry.variantIndex;
        if (!pools.TryGetValue(poolKey, out List<PooledEntry> list))
        {
            list = new List<PooledEntry>();
            pools[poolKey] = list;
        }
        list.Add(entry);
    }

    GameObject[] GetPrefabArray(string type)
    {
        if (type == "car") return carPrefabs;
        if (type == "person") return personPrefabs;
        if (type == "trash") return trashPrefabs;
        if (type == "bush") return bushPrefabs;
        return null;
    }

    void ClearAllActive()
    {
        if (allSlots != null)
        {
            foreach (var kvp in activeObstacles)
                if (kvp.Key < allSlots.Length) ReturnToPool(allSlots[kvp.Key].type, kvp.Value);
        }
        activeObstacles.Clear();
        moving.Clear();
    }
}
