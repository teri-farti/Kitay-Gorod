using System.Collections.Generic;
using UnityEngine;

public partial class BaseDistrict
{
    [System.Serializable] class Setback
    {
        public string row;
        public float left, right, back, front;
    }

    [System.Serializable] class StreetLayout
    {
        // Clockwise XZ contour of the central district. The signed Y field
        // marks the left/right corner of a variable length delivery street.
        public Vector3[] perimeter;
        // Each pair of XZ points lies inside two neighbouring buildings.
        public Vector4[] joins;
        public Vector3[] infill; // XZ location in x,y and facade yaw in z
        public Setback[] setbacks;
    }

    StreetLayout layout;
    [SerializeField, HideInInspector] Vector3[] savedPerimeter;
    public bool IsPrepared => savedPerimeter != null && savedPerimeter.Length > 0;
#if UNITY_EDITOR
    public void SealScene() => savedPerimeter=layout.perimeter;
#endif
    Vector3[] boundary;
    Transform enclosure;
    Material masonry, coping;
    readonly List<Mesh> wallMeshes = new();

    void ApplySetback(DistrictBuildingFootprint building)
    {
        foreach (var inset in layout.setbacks)
        {
            if (inset.row!=building.name) continue;
            var t=building.transform;
            var local=building.LocalBounds;
            var scale=t.localScale;
            Vector3 center=t.TransformPoint(local.center);
            center+=t.right*((inset.left-inset.right)*.5f)+t.forward*((inset.back-inset.front)*.5f);
            scale.x-=(inset.left+inset.right)/local.size.x;
            scale.z-=(inset.front+inset.back)/local.size.z;
            t.localScale=scale;
            t.position=center-t.TransformVector(local.center);
            break;
        }
    }

    // Clip the first pair of rows against the actual corner buildings and
    // both sidewalks. The far end still meets the next 50 m block exactly.
    public void FitEntrance(Transform block,SingleRouteData[] routes,int current)
    {
        var houses=block.Find("House");
        if (!houses) return;
        var signs=block.GetComponentsInChildren<StreetBlock>(true);
        foreach (Transform row in houses)
        {
            if (row.childCount!=4) continue;
            float side=Mathf.Sign(row.localPosition.x);
            float start=-25;
            // Two outbound streets can meet at the same corner. Reserve
            // the entire mouth of the other street before placing a bay.
            foreach (var route in routes)
            {
                if (route.route_id==current || route.blocks==null || route.blocks.Length==0) continue;
                var first=route.blocks[0];
                var origin=block.InverseTransformPoint(new Vector3(first.x,0,first.z));
                if (origin.sqrMagnitude>80*80) continue;
                var direction=block.InverseTransformDirection(Quaternion.Euler(0,first.rotation?.y??0,0)*Vector3.forward);
                var across=Vector3.Cross(Vector3.up,direction);
                if (Mathf.Abs(across.z)<.35f) continue;
                float crossing=Vector3.Dot(origin,across)/across.z;
                if (crossing>=-44 && crossing<=-15) start=Mathf.Max(start,crossing+16.2f);
            }
            foreach (var lot in footprints)
            {
                if (lot.park) continue;
                var c=block.InverseTransformPoint(lot.center);
                if (c.sqrMagnitude>Mathf.Pow(40+lot.size.magnitude*.5f,2)) continue;
                var x=block.InverseTransformDirection(lot.rotation*Vector3.right)*lot.size.x*.5f;
                var z=block.InverseTransformDirection(lot.rotation*Vector3.forward)*lot.size.z*.5f;
                // Do not mistake the continuation of this same road for a cross street.
                if (lot.road && Mathf.Abs(z.normalized.z)>.94f) continue;
                void Edge(Vector3 a,Vector3 b)
                {
                    a.x*=side; b.x*=side;
                    if (a.x>b.x) (a,b)=(b,a);
                    if (b.x<7.3f || a.x>14.45f) return;
                    float near=Mathf.Lerp(a.z,b.z,Mathf.InverseLerp(a.x,b.x,7.3f));
                    float far=Mathf.Lerp(a.z,b.z,Mathf.InverseLerp(a.x,b.x,14.45f));
                    if (Mathf.Min(near,far)>12) return;
                    start=Mathf.Max(start,Mathf.Max(near,far)+.1f);
                }
                Edge(c-x-z,c+x-z);Edge(c+x-z,c+x+z);
                Edge(c+x+z,c-x+z);Edge(c-x+z,c-x-z);
            }
            start=Mathf.Min(start,3);
            if (start<=-25) continue;
            float length=25-start;
            int bays=Mathf.Clamp(Mathf.RoundToInt(length/12.5f),2,4);
            var pos=row.localPosition;
            pos.z=(start+25)*.5f;
            row.localPosition=pos;
            var size=row.localScale;
            size.x=length;
            row.localScale=size;
            for (int i=0;i<row.childCount;i++)
            {
                var bay=row.GetChild(i);
                if (i>=bays) { bay.gameObject.SetActive(false); continue; }
                var offset=bay.localPosition;
                offset.x=side*((i+.5f)/bays-.5f);
                bay.localPosition=offset;
                var scale=bay.localScale;
                scale.x=.995f/bays;
                bay.localScale=scale;
            }
            int index=0;
            foreach (var plaque in signs)
            {
                if (!plaque.signText || Mathf.Sign(plaque.transform.localPosition.x)!=side) continue;
                if (index>=bays)
                {
                    plaque.gameObject.SetActive(false);
                    continue;
                }
                var p=plaque.transform.localPosition;
                p.z=start+length*(index+.5f)/bays;
                index++;
                plaque.transform.localPosition=p;
            }
        }
    }

    // Before routes arrive, close the mouths of the side streets. Replace
    // this contour atomically when the server supplies the actual end blocks.
    public void Enclose(SingleRouteData[] routes, Transform streets = null)
    {
        var ends=new Dictionary<int,BlockData>();
        if (routes!=null)
            foreach (var route in routes)
                if (route.blocks!=null && route.blocks.Length>0)
                    ends[route.route_id]=route.blocks[route.blocks.Length-1];
        var points=new List<Vector3>();
        foreach (var v in IsPrepared ? savedPerimeter : layout.perimeter)
        {
            if (v.y==0) points.Add(v);
            else if (ends.TryGetValue(Mathf.RoundToInt(Mathf.Abs(v.y)),out var end))
            {
                var orientation=Quaternion.Euler(0,end.rotation?.y??0,0);
                points.Add(new Vector3(end.x,0,end.z)+orientation*new Vector3(Mathf.Sign(v.y)*11,0,20));
            }
        }
        boundary=points.ToArray();
        if (IsPrepared) return;
        if (enclosure)
        {
            enclosure.gameObject.SetActive(false);
            Destroy(enclosure.gameObject);
            foreach (var mesh in wallMeshes) Destroy(mesh);
            wallMeshes.Clear();
        }
        // The contour is only a safety check. Seal actual openings at
        // the ends of building rows, never along the backs of the houses.
        if (routes==null) return;
        enclosure=new GameObject("Courtyard infill").transform;
        enclosure.SetParent(transform,true);
        if (!masonry)
        {
            masonry=Surface("CutGranite");
            masonry.color=new Color(.74f,.62f,.5f);
            coping=new Material(masonry){color=new Color(.36f,.34f,.33f)};
        }
        // A corner building at the west junction and two courtyard houses
        // behind the short fences on the southeast fork.
        for (int i=0;i<layout.infill.Length;i++)
        {
            var site=layout.infill[i];
            var house=new GameObject("Courtyard house");
            house.transform.SetParent(enclosure,false);
            house.transform.SetPositionAndRotation(new Vector3(site.x,.1f,site.y),Quaternion.Euler(0,site.z,0));
            house.transform.localScale=i==0 ? new Vector3(10.77f,12,8) : new Vector3(12,14,7);
            var model=Resources.Load<GameObject>(i==1 ? "District/OchreBlock" : "District/BrickHouse")
                .GetComponentInChildren<MeshFilter>();
            house.AddComponent<MeshFilter>().sharedMesh=model.sharedMesh;
            house.AddComponent<MeshRenderer>().sharedMaterial=model.GetComponent<MeshRenderer>().sharedMaterial;
            var body=house.AddComponent<BoxCollider>();
            body.center=model.sharedMesh.bounds.center;
            body.size=new Vector3(.94f,.98f,.92f);
            if (i==0)
            {
                // Follow the slight difference in angle between the two
                // neighbouring rows. Start behind the downpipes on the street.
                // Span the recessed collision boxes of both neighbours.
                Bridge(new Vector3(-383.10f,0,-453.60f),new Vector3(-388.41f,0,-452.32f),10.4f,1.56f);
                Bridge(new Vector3(-380.97f,0,-442.83f),new Vector3(-387.65f,0,-441.45f),10.4f,1.56f);
            }
        }

        foreach (var seam in layout.joins)
            Bridge(new Vector3(seam.x,0,seam.y),new Vector3(seam.z,0,seam.w));

        // The end block moves when the server changes the route length.
        // Return each wing into the end house, just behind its front face.
        foreach (var pair in ends)
        {
            var end=pair.Value;
            var route=streets ? streets.Find("Route_"+pair.Key) : null;
            var terminal=route ? route.GetChild(route.childCount-1) : null;
            var facing=Quaternion.Euler(0,end.rotation?.y??0,0);
            var center=new Vector3(end.x,0,end.z)+facing*Vector3.forward*19;
            for (int s=-1;s<=1;s+=2)
                Bridge(center+facing*Vector3.right*(s*6.4f),center+facing*Vector3.right*(s*8.15f), parent:terminal);
        }
    }

    void Bridge(Vector3 a,Vector3 b,float height=0,float depth=.49f, Transform parent=null)
    {
        float length=Vector3.Distance(a,b);
        var wall=new GameObject("Courtyard return");
        wall.transform.SetParent(parent ? parent : enclosure,true);
        wall.transform.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(Vector3.Cross(b-a,Vector3.up)));
        var box=wall.AddComponent<BoxCollider>();
        if (height==0) height=length<3.3f ? 8.49f : 3.5f;
        box.center=Vector3.up*(height-.55f)*.5f;
        box.size=new Vector3(length,height+.55f,depth);
        var mesh=Wall(length,height);
        wallMeshes.Add(mesh);
        wall.AddComponent<MeshFilter>().sharedMesh=mesh;
        wall.AddComponent<MeshRenderer>().sharedMaterials=new[]{masonry,coping};
    }

    public bool Contains(Vector3 p)
    {
        if (boundary==null) return true;
        bool inside=false;
        Vector3 prev=boundary[boundary.Length-1];
        foreach (var next in boundary)
        {
            if ((prev.z>p.z)!=(next.z>p.z) &&
                p.x < prev.x+(next.x-prev.x)*(p.z-prev.z)/(next.z-prev.z)) inside=!inside;
            prev=next;
        }
        return inside;
    }

    // One mesh per run, including the plinth, cap stones and piers.
    static Mesh Wall(float length,float height)
    {
        var vertices=new List<Vector3>();
        var uv=new List<Vector2>();
        var face=new List<int>();
        var trim=new List<int>();
        void Block(float x,float low,float high,float width,float depth,List<int> indices)
        {
            void Side(Vector3 center,Vector3 right,Vector3 up)
            {
                int k=vertices.Count;
                vertices.Add(center-right-up);vertices.Add(center+right-up);
                vertices.Add(center+right+up);vertices.Add(center-right+up);
                float w=right.magnitude*2,h=up.magnitude*2;
                uv.Add(Vector2.zero);uv.Add(new Vector2(w,0));uv.Add(new Vector2(w,h));uv.Add(new Vector2(0,h));
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            Vector3 p=new(x,(low+high)*.5f,0);
            Vector3 u=Vector3.right*(width*.5f),v=Vector3.up*((high-low)*.5f),w=Vector3.forward*(depth*.5f);
            Side(p+w,u,v);Side(p-w,-u,v);Side(p-u,w,v);Side(p+u,-w,v);Side(p+v,u,-w);
        }
        // Narrow seams are closed up to the second floor. Wider openings
        // have a short fence with a house beyond it.
        if (height>3.5f)
        {
            Block(0,-.55f,height-.14f,length,.54f,face);
            Block(0,.15f,.64f,length,.59f,trim);
            Block(0,height-.14f,height,length,.61f,trim);
        }
        else
        {
            Block(0,-.55f,.58f,length,.48f,trim);
            Block(0,.58f,3.32f,length,.38f,face);
            Block(0,3.32f,3.5f,length,.56f,trim);
            int n=Mathf.CeilToInt(length/5);
            for (int j=0;j<=n;j++)
            {
                float x=length*(j/(float)n-.5f);
                Block(x,-.56f,3.56f,.65f,.64f,face);
                Block(x,3.56f,3.68f,.78f,.77f,trim);
            }
        }
        var mesh=new Mesh{name="Courtyard masonry"};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
        mesh.subMeshCount=2;mesh.SetTriangles(face,0);mesh.SetTriangles(trim,1);
        mesh.RecalculateNormals();
        return mesh;
    }
}
