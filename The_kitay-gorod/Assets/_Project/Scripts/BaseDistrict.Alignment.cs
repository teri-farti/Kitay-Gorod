using System.Collections.Generic;
using UnityEngine;

public partial class BaseDistrict
{
    // Keep each facade rectangular even beneath non-uniformly scaled street groups.
    struct Parcel
    {
        public DistrictBuildingFootprint building;
        public Vector3 center, half;
        public Quaternion rotation;

        float Radius(Vector3 axis) =>
            half.x * Mathf.Abs(Vector3.Dot(axis, rotation * Vector3.right)) +
            half.z * Mathf.Abs(Vector3.Dot(axis, rotation * Vector3.forward));

        public bool Overlaps(Parcel other)
        {
            Vector3 delta = other.center - center;
            delta.y = 0;
            float reach = half.magnitude + other.half.magnitude + .08f;
            if (delta.sqrMagnitude > reach*reach) return false;
            bool Separated(Parcel a, Parcel b, Vector3 axis) =>
                Mathf.Abs(Vector3.Dot(delta,axis)) >= a.Radius(axis) + b.Radius(axis) + .08f;
            return !Separated(this,other,rotation * Vector3.right) &&
                   !Separated(this,other,rotation * Vector3.forward) &&
                   !Separated(this,other,other.rotation * Vector3.right) &&
                   !Separated(this,other,other.rotation * Vector3.forward);
        }
    }

    // Repeat the model across long plots rather than stretching its two
    // end windows across the whole depth. Collision and address stay per row.
    static void FitFacadeModules(Transform row)
    {
        var building = row.GetComponent<DistrictBuildingFootprint>();
        var bounds = building.LocalBounds;
        foreach (var filter in row.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.name != "default") continue;
            Transform bay = filter.transform.parent;
            if (bay.name != "Brick" && bay.name != "Ochre" && bay.name != "Corner" && bay.name != "Courtyard") continue;
            Vector3 size = bay.lossyScale;
            Vector3 origin = bay.position;
            // Some tall lots were sunk twelve metres below the pavement.
            if (size.x <= 0 || size.y <= 0 || size.z <= 0) continue;
            // A compressed four-storey model beside SPAR was only 2.34 m high.
            float height = Mathf.Max(9, size.y + Mathf.Min(0,origin.y-.16f));
            origin.y = Mathf.Max(.16f,origin.y);
            float top = row.InverseTransformPoint(origin + Vector3.up*height).y;
            if (top > bounds.max.y + .001f)
            {
                bounds.SetMinMax(bounds.min,new Vector3(bounds.max.x,top,bounds.max.z));
                building.LocalBounds = bounds;
                var box = row.GetComponent<BoxCollider>() ?? row.Find("BuildingCollision")?.GetComponent<BoxCollider>();
                if (box)
                {
                    box.center = box.transform.InverseTransformPoint(row.TransformPoint(bounds.center));
                    box.size = bounds.size;
                }
            }
            int columns = Mathf.CeilToInt(size.x / (height * 1.87f));
            int rows = Mathf.CeilToInt(size.z / (height * 1.32f));
            var scale = bay.localScale;
            scale.x /= columns;
            scale.z /= rows;
            scale.y *= height/size.y;
            var right = bay.right * (size.x/columns);
            var forward = bay.forward * (size.z/rows);
            for (int i=0;i<columns;i++)
            for (int j=0;j<rows;j++)
            {
                var part = i+j==0 ? bay : Instantiate(bay,bay.parent);
                part.name = bay.name;
                part.localScale = scale;
                part.position = origin + right*(i-(columns-1)*.5f) + forward*(j-(rows-1)*.5f);
            }
        }
    }

    static List<Parcel> OccupiedLots(Quarter plan)
    {
        var lots = new List<Parcel>();
        foreach (var b in FindObjectsByType<DistrictBuildingFootprint>(FindObjectsSortMode.None))
            lots.Add(new Parcel { building = b, center = b.WorldBounds.center,
                half = Vector3.Scale(b.transform.lossyScale,b.LocalBounds.extents),
                rotation = Quaternion.Euler(0,b.transform.eulerAngles.y,0) });
        foreach (var lot in plan.houses)
            lots.Add(new Parcel { center = new Vector3(lot.x,0,lot.z),
                half = new Vector3(lot.width,0,lot.depth)*.5f, rotation = Quaternion.Euler(0,lot.yaw,0) });
        return lots;
    }

    void AlignHouse(DistrictBuildingFootprint house, List<Parcel> lots, Transform root)
    {
        int index = lots.FindIndex(lot => lot.building == house);
        if (index < 0) return;
        var parcel = lots[index];
        var t = house.transform;
        var scale = t.lossyScale;
        Road road = NearestRoad(parcel.center, out var nearest);
        float yaw = t.eulerAngles.y;
        float street = Quaternion.LookRotation(road.forward).eulerAngles.y;
        float aligned = street + 90 * Mathf.Round((yaw - street)/90);
        // Keep intentional diagonal courtyards. Snap only small street-facing
        // errors, and only where the new corners clear all neighbouring lots.
        if (Mathf.Abs(aligned-yaw) <= 4 && Vector3.Distance(nearest,parcel.center) < 30)
        {
            var candidate = parcel;
            candidate.rotation = Quaternion.Euler(0,aligned,0);
            bool clear = true;
            for (int j = 0; j < lots.Count && clear; j++)
                if (j != index && candidate.Overlaps(lots[j])) clear = false;
            if (clear) parcel = candidate;
        }
        t.SetParent(root,false);
        t.localScale = scale;
        t.rotation = parcel.rotation;
        t.position = parcel.center - t.TransformVector(house.LocalBounds.center);
        lots[index] = parcel;
    }
}
