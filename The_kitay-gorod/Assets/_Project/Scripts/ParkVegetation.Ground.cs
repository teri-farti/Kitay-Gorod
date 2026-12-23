using System.Collections;
using UnityEngine;

public sealed partial class ParkVegetation
{
    // Half-metre cells. Rasterize the actual park triangles (no colliders)
    // and oriented footprints, so diagonal roads leave their verges available.
    sealed class Cover
    {
        readonly bool[,] occupied;
        readonly Vector3 origin;
        readonly int width, depth;

        public Cover(Bounds bounds)
        {
            origin = bounds.min;
            width = Mathf.FloorToInt(bounds.size.x*2);
            depth = Mathf.FloorToInt(bounds.size.z*2);
            occupied = new bool[width,depth];
        }

        public void Triangle(Vector3 a,Vector3 b,Vector3 c)
        {
            a = (a-origin)*2;
            b = (b-origin)*2;
            c = (c-origin)*2;
            if (a.z>b.z) (a,b)=(b,a);
            if (b.z>c.z) (b,c)=(c,b);
            if (a.z>b.z) (a,b)=(b,a);
            float X(Vector3 u,Vector3 v,float z) => Mathf.Lerp(u.x,v.x,Mathf.InverseLerp(u.z,v.z,z));
            int start = Mathf.Max(0,Mathf.FloorToInt(a.z));
            int end = Mathf.Min(depth-1,Mathf.FloorToInt(c.z));
            for(int z=start;z<=end;z++)
            {
                float x0 = X(a,c,z), x1 = X(a,c,z+1);
                float left = Mathf.Min(x0,x1), right = Mathf.Max(x0,x1);
                if(z<=b.z)
                {
                    float l=X(a,b,z), r=X(a,b,z+1);
                    left=Mathf.Min(left,Mathf.Min(l,r));
                    right=Mathf.Max(right,Mathf.Max(l,r));
                }
                if(z+1>=b.z)
                {
                    float l=X(b,c,z), r=X(b,c,z+1);
                    left=Mathf.Min(left,Mathf.Min(l,r));
                    right=Mathf.Max(right,Mathf.Max(l,r));
                }
                int last = Mathf.Min(width-1,Mathf.FloorToInt(right));
                for(int x=Mathf.Max(0,Mathf.FloorToInt(left));x<=last;x++) occupied[x,z]=true;
            }
        }

        public void Block(Vector3 center,Vector3 x,Vector3 z)
        {
            Triangle(center-x-z,center+x-z,center+x+z);
            Triangle(center-x-z,center+x+z,center-x+z);
        }

        public bool Free(Vector3 p,float radius)
        {
            p=(p-origin)*2;
            radius*=2;
            if(p.x<radius || p.z<radius || p.x+radius>=width || p.z+radius>=depth) return false;
            for(int x=(int)(p.x-radius);x<=p.x+radius;x++)
            for(int z=(int)(p.z-radius);z<=p.z+radius;z++)
                if(occupied[x,z]) return false;
            return true;
        }
    }

    public IEnumerator FillGround(Collider ground, BaseDistrict district)
    {
        if (!ground) yield break;
        var bounds = ground.bounds;
        var cover = new Cover(bounds);
        foreach (var f in district.footprints)
        {
            if (f.parkMesh == null)
            {
                cover.Block(f.center,f.rotation*Vector3.right*f.size.x*.5f,f.rotation*Vector3.forward*f.size.z*.5f);
                continue;
            }
            var v = f.parkMesh.vertices;
            var t = f.parkMesh.triangles;
            for(int i=0;i<t.Length;i+=3) cover.Triangle(v[t[i]],v[t[i+1]],v[t[i+2]]);
        }
        var quarter = transform.Find("Kitay-Gorod");
        foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if(!r.enabled || r.transform==ground.transform || r.bounds.max.y<bounds.max.y ||
                r.bounds.min.y>bounds.max.y+1 || (quarter && r.transform.IsChildOf(quarter))) continue;
            var t = r.transform;
            var b = r.localBounds;
            cover.Block(t.TransformPoint(b.center),t.TransformVector(Vector3.right*b.extents.x),
                t.TransformVector(Vector3.forward*b.extents.z));
        }
        var root = new GameObject("Ground vegetation").transform;
        root.SetParent(transform,true);
        const int tile=24;
        int budget=0;
        for(float x=bounds.min.x;x<bounds.max.x;x+=tile)
        for(float z=bounds.min.z;z<bounds.max.z;z+=tile)
        {
            var origin=new Vector3(x,bounds.max.y,z);
            var grass=new Geometry();
            var shrubs=new Geometry();
            for(int j=0;j<tile*tile/2;j++)
            {
                var p=origin+new Vector3(Range(0,tile),0,Range(0,tile));
                if(!cover.Free(p,.15f)) continue;
                Tuft(grass,p);
                if(j<4 && cover.Free(p,3.8f))
                {
                    AddTree(root,p,Range(.8f,1.08f));
                    cover.Block(p,Vector3.right*1.1f,Vector3.forward*1.1f);
                }
                else if(j<13 && cover.Free(p,1.65f)) Shrub(shrubs,p);
            }
            if(grass.vertices.Count>0) GrassPatch(root,grass,"Ground",origin);
            if(shrubs.vertices.Count>0) Plant(root,Bake(shrubs,"Ground • shrubs",origin),hedge,origin);
            if(++budget==20) { budget=0; yield return null; }
        }
    }
}
