using System.Collections.Generic;
using UnityEngine;

public partial class BaseDistrict
{
    Material paving, oak, iron;
    Mesh benchMesh;
    readonly List<Mesh> pavingMeshes = new();

    Material Surface(string texture)
    {
        var mat = new Material(Resources.Load<Material>("District/Stone")) { color = Color.white, enableInstancing = true };
        mat.SetTexture("_BaseMap",Resources.Load<Texture2D>("District/" + texture));
        mat.SetFloat("_Smoothness",.16f);
        return mat;
    }

    void FurnishParks(Transform root,Vector3[] benches)
    {
        oak = Surface("OakBoards");
        iron = new Material(oak) { color = new Color(.115f,.16f,.16f) };
        iron.SetTexture("_BaseMap",null);
        iron.SetFloat("_Metallic",.64f);
        iron.SetFloat("_Smoothness",.42f);
        benchMesh = BuildBench();
        foreach (var b in benches)
        {
            var seat = new GameObject("ParkBench").transform;
            seat.SetParent(root,false);
            seat.SetPositionAndRotation(new Vector3(b.x,.15f,b.y),Quaternion.Euler(0,b.z,0));
            InstallBench(seat);
        }

        // The raised garden is authored separately from the six generated parks.
        var terrace = GameObject.Find("GorkaPark");
        if (!terrace) return;
        // The two paths in Quarter meet the lower landing at 18 cm.
        // Move the entire group, including the lettering and raised beds.
        terrace.transform.position += terrace.transform.TransformDirection(new Vector3(-1.6f,-.399f,-2f));
        foreach (Transform child in terrace.transform)
        {
            if (child.name.StartsWith("ParkBench"))
            {
                foreach (Transform old in child) old.gameObject.SetActive(false);
                child.position-=Vector3.up*.005f;
                InstallBench(child);
            }
            else if (child.name.EndsWith("courtyard") || child.name.EndsWith("upper terrace") || child.name == "Terrace Step")
            {
                if (!child.TryGetComponent(out MeshFilter filter)) continue;
                if (child.name.EndsWith("upper terrace"))
                {
                    float extra=child.GetComponent<Renderer>().bounds.min.y-.1f;
                    child.localScale+=Vector3.up*extra;
                    child.position-=Vector3.up*(extra*.5f);
                }
                // Place the three treads in front of the riser. The authored
                // cubes were entirely inside the upper landing.
                if (child.name=="Terrace Step")
                {
                    child.localPosition-=Vector3.forward*.91f;
                    child.localPosition+=Vector3.up*.065f;
                }
                var mesh = Instantiate(filter.sharedMesh);
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var uv = new Vector2[vertices.Length];
                for(int i=0;i<uv.Length;i++)
                {
                    Vector3 p = child.TransformPoint(vertices[i]);
                    var along=Mathf.Abs(normals[i].x)>.5f ? child.forward : child.right;
                    uv[i] = Mathf.Abs(normals[i].y) > .5f ? new Vector2(p.x,p.z)/2 :
                        new Vector2(Vector3.Dot(p,along),p.y)/2;
                }
                mesh.uv = uv;
                pavingMeshes.Add(mesh);
                filter.sharedMesh = mesh;
                child.GetComponent<MeshRenderer>().sharedMaterial = paving;
            }
        }

        var sign = terrace.transform.Find("Zigzag courtyard sign");
        if (!sign) return;
        var lettering=terrace.transform.Find("Lettering");
        if (lettering && lettering.TryGetComponent(out TMPro.TextMeshPro text))
        {
            lettering.position=sign.position-sign.forward*(sign.lossyScale.z*.5f+.026f);
            text.ForceMeshUpdate();
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var post = new GameObject("Courtyard sign support");
            post.transform.SetParent(terrace.transform,false);
            post.transform.SetPositionAndRotation(sign.position + sign.right*(side*.78f)
                + sign.forward*.045f - Vector3.up*.71f,sign.rotation);
            post.transform.localScale = new Vector3(.066f,1.06f,.066f);
            post.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            post.AddComponent<MeshRenderer>().sharedMaterial = iron;
        }
    }

    void InstallBench(Transform seat)
    {
        seat.gameObject.AddComponent<MeshFilter>().sharedMesh = benchMesh;
        seat.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { oak,iron };
        var collider = seat.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(0,.45f,.04f);
        collider.size = new Vector3(2.42f,.9f,.63f);
    }

    // One shared mesh. Extrude bevelled boards and sweep the cast iron
    // armrests around each end, with continuous grain along each plank.
    static Mesh BuildBench()
    {
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var wood = new List<int>();
        var metal = new List<int>();

        void Quad(List<int> indices,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float v=0)
        {
            int i=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            uvs.Add(new Vector2(0,v)); uvs.Add(new Vector2(1,v));
            uvs.Add(new Vector2(1,v+.105f)); uvs.Add(new Vector2(0,v+.105f));
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        void Board(Vector3 center,float angle,float v)
        {
            Quaternion rot=Quaternion.Euler(angle,0,0);
            Vector3 end=Vector3.right*1.22f;
            Vector2[] edge = {new(-.022f,-.044f),new(-.016f,-.05f),new(.016f,-.05f),new(.022f,-.044f),
                new(.022f,.044f),new(.016f,.05f),new(-.016f,.05f),new(-.022f,.044f)};
            for (int i=0;i<edge.Length;i++)
            {
                Vector2 a=edge[i],b=edge[(i+1)%edge.Length];
                Vector3 p=center+rot*new Vector3(0,a.x,a.y);
                Vector3 q=center+rot*new Vector3(0,b.x,b.y);
                Quad(wood,q-end,q+end,p+end,p-end,v);
                Quad(wood,center+end,p+end,q+end,center+end,v);
                Quad(wood,center-end,q-end,p-end,center-end,v);
            }
        }

        void Rail(Vector3 a,Vector3 b,float radius)
        {
            Vector3 direction=(b-a).normalized;
            var up=Vector3.Cross(direction,Mathf.Abs(direction.x)>.95f?Vector3.up:Vector3.right).normalized;
            var right=Vector3.Cross(direction,up);
            Vector3 Rim(float angle) => radius*(up*Mathf.Cos(angle)+right*Mathf.Sin(angle));
            for(int i=0;i<10;i++)
            {
                Vector3 p=Rim(i*Mathf.PI/5),q=Rim((i+1)*Mathf.PI/5);
                Quad(metal,a+q,b+q,b+p,a+p);
                Quad(metal,a,a+q,a+p,a);
                Quad(metal,b,b+p,b+q,b);
            }
        }

        for(int i=0;i<5;i++) Board(new Vector3(0,.487f-i*.006f,-.235f+.112f*i),3,i*.113f);
        for(int i=0;i<4;i++) Board(new Vector3(0,.583f+.111f*i,.255f+.024f*i),-78,.56f+i*.108f);
        Rail(new Vector3(-.96f,.32f,0),new Vector3(.96f,.32f,0),.026f);
        foreach (float x in new[]{-.96f,.96f})
        {
            Vector3 P(float y,float z) => new(x,y,z);
            foreach(float side in new[]{-1f,1f})
            {
                Rail(P(.016f,side*.26f),P(.413f,side*.143f),.043f);
                Rail(P(.005f,side*.26f),P(.035f,side*.26f),.082f);
            }
            Rail(P(.423f,-.25f),P(.405f,.285f),.039f);
            Rail(P(.405f,.28f),P(.97f,.397f),.038f);
            Rail(P(.44f,-.215f),P(.625f,-.215f),.026f);
            for (int i=0;i<6;i++)
            {
                Vector3 Arc(float a) => P(.625f+.09f*Mathf.Sin(a),-.125f-.09f*Mathf.Cos(a));
                Rail(Arc(i*Mathf.PI/12),Arc((i+1)*Mathf.PI/12),.026f);
            }
            Rail(P(.715f,-.125f),P(.715f,.34f),.026f);
            for(int i=0;i<4;i++) Rail(P(.583f+i*.111f,.223f+i*.024f),P(.583f+i*.111f,.25f+i*.024f),.013f);
        }
        var mesh = new Mesh { name="Oak and iron bench" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uvs);
        mesh.subMeshCount=2;
        mesh.SetTriangles(wood,0);
        mesh.SetTriangles(metal,1);
        mesh.RecalculateNormals();
        if (Application.isPlaying) mesh.UploadMeshData(true);
        return mesh;
    }
}
