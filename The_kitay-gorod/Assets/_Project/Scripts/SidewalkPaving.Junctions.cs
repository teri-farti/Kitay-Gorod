using System.Collections.Generic;
using UnityEngine;

public sealed partial class SidewalkPaving
{
    // All distances below are in metres, in the horizontal plane.
    const float Cut = 12.5f;
    readonly List<Strip> streets = new(), walks = new();
    readonly List<Mesh> junctionMeshes = new();
    Material junctionAsphalt, marking;
    RenderTexture unmarked;
    Transform pavingRoot;

    sealed class Strip
    {
        public readonly BoxCollider box;
        public readonly Vector3 center, forward, right;
        public readonly float half, radius;
        public readonly List<(float start,float end)> cuts = new();
        public readonly List<Strip> paths = new();
        public float leftWidth = 3, rightWidth = 3;

        public Strip(BoxCollider collider,Vector3 size)
        {
            box = collider;
            var t = collider.transform;
            center = t.TransformPoint(collider.center);
            center.y = 0;
            forward = t.forward;
            right = t.right;
            half = size.z*.5f;
            radius = size.x*.5f;
        }

        public float Along(Vector3 p) => Vector3.Dot(p-center,forward);
        public float Across(Vector3 p) => Vector3.Dot(p-center,right);
        public void Hide()
        {
            box.enabled = false;
            box.GetComponent<MeshRenderer>().enabled = false;
        }
    }

    struct Arm
    {
        public Vector3 end, dir;
        public float halfWidth, left, right;
        public bool crossing;
        public Vector3 Side => Vector3.Cross(Vector3.up,dir);
        public float Angle => Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
    }

    static float Cross(Vector3 a,Vector3 b) => a.x*b.z-a.z*b.x;

    List<Vector3> JunctionCentres()
    {
        var centres = new List<Vector3>();
        bool Near(Vector3 point,float radius)
        {
            foreach (var c in centres) if ((point-c).sqrMagnitude<radius*radius) return true;
            return false;
        }

        for (int i=0;i<streets.Count;i++)
        for (int j=0;j<i;j++)
        {
            var a=streets[i];
            var b=streets[j];
            if ((a.center-b.center).sqrMagnitude > Mathf.Pow(a.half+b.half+22,2)) continue;
            float det = Cross(a.forward,b.forward);
            if (Mathf.Abs(det)<.35f) continue;
            var p = a.center + a.forward*(Cross(b.center-a.center,b.forward)/det);
            if (Mathf.Abs(a.Along(p))>a.half+10 || Mathf.Abs(b.Along(p))>b.half+10) continue;
            if (!Near(p,2*Cut)) centres.Add(p);
        }
        // Nearly parallel ends on the southern streets form shallow bends.
        // Leave consecutive straight prefab blocks alone.
        for (int i=0;i<streets.Count;i++)
        for (int j=0;j<i;j++)
        {
            var a=streets[i];
            var b=streets[j];
            float dot = Vector3.Dot(a.forward,b.forward);
            if (Mathf.Abs(dot)<.93f || Mathf.Abs(dot)>.99995f) continue;
            float sign = Mathf.Sign(a.Along(b.center));
            var p = a.center + a.forward*(sign*a.half);
            var q = b.center - b.forward*(sign*Mathf.Sign(dot)*b.half);
            if ((p-q).sqrMagnitude<14*14 && !Near((p+q)*.5f,2*Cut)) centres.Add((p+q)*.5f);
        }
        return centres;
    }

    void MatchPavements()
    {
        foreach (var walk in walks)
        {
            Strip match=null;
            float best=2;
            foreach (var street in streets)
            {
                if (Mathf.Abs(Vector3.Dot(walk.forward,street.forward))<.999f ||
                    Mathf.Abs(street.Along(walk.center))>street.half+1) continue;
                float error=Mathf.Abs(Mathf.Abs(street.Across(walk.center))-walk.radius-street.radius);
                if (error>=best) continue;
                match=street;
                best=error;
            }
            if (match==null) continue;
            match.paths.Add(walk);
            float offset=match.Across(walk.center);
            float width=Mathf.Clamp(Mathf.Abs(offset)+walk.radius-match.radius,2.4f,6f);
            if (offset>0) match.rightWidth=width;
            else match.leftWidth=width;
        }
    }

    public void ConnectStreets()
    {
        if (pavingRoot || streets.Count==0) return;
        pavingRoot=new GameObject("Street junctions").transform;
        pavingRoot.SetParent(transform,true);
        MatchPavements();

        // Reuse a clean strip of the same asphalt between the painted lines.
        unmarked=new RenderTexture(320,1536,0) { name="Unmarked asphalt",
            wrapModeU=TextureWrapMode.Mirror,wrapModeV=TextureWrapMode.Repeat,
            useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear };
        var active=RenderTexture.active;
        Graphics.Blit(road.GetTexture("_BaseMap"),unmarked,new Vector2(.31f,1),new Vector2(.15f,0));
        RenderTexture.active=active;
        junctionAsphalt=new Material(road) { name="Junction asphalt" };
        junctionAsphalt.SetTexture("_BaseMap",unmarked);
        marking=new Material(materials[1]) { name="Road paint",color=new Color(.97f,.96f,.9f) };

        var arms=new List<Arm>();
        var candidates=new List<Strip>();
        var centres=JunctionCentres();
        foreach (var center in centres)
        {
            arms.Clear();
            candidates.Clear();
            foreach (var street in streets)
            {
                float t=street.Along(center);
                if (Mathf.Abs(t)>street.half+16 || Mathf.Abs(street.Across(center))>8) continue;
                candidates.Add(street);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    if (street.half-sign*t<=17) continue;
                    bool crossing=true;
                    foreach (var other in centres)
                    {
                        float gap=(street.Along(other)-t)*sign;
                        if (gap>0 && gap<36 && Mathf.Abs(street.Across(other))<6) crossing=false;
                    }
                    arms.Add(new Arm {
                        end=street.center+street.forward*(t+sign*Cut)-center,
                        dir=street.forward*sign,halfWidth=street.radius,crossing=crossing,
                        left=sign>0 ? street.leftWidth : street.rightWidth,
                        right=sign>0 ? street.rightWidth : street.leftWidth
                    });
                }
            }
            if (arms.Count<2) continue;
            arms.Sort((a,b)=>a.Angle.CompareTo(b.Angle));
            // At a fork the pavements need more room than the road itself.
            // Move both tangent points out past the outer kerb intersection.
            float cut=Cut;
            for (int i=0;i<arms.Count;i++)
            {
                var a=arms[i];
                var b=arms[(i+1)%arms.Count];
                float angle=Mathf.Repeat(b.Angle-a.Angle,360);
                if (angle<72) cut=18.5f;
                else if (angle<145)
                {
                    // Offset streets can put the garden-side intersection
                    // past the usual cut. Leave room for both tangents.
                    var delta=(a.end+a.Side*(a.halfWidth+a.right)
                        -b.end+b.Side*(b.halfWidth+b.left))/Cross(a.dir,b.dir);
                    float nearest=Mathf.Min(Cross(delta,b.dir),Cross(delta,a.dir));
                    cut=Mathf.Max(cut,Mathf.Min(14.8f,Cut+1.65f-nearest));
                }
            }
            if (cut>Cut)
            {
                for (int i=0;i<arms.Count;i++)
                {
                    var arm=arms[i];
                    arm.end+=arm.dir*(cut-Cut);
                    arms[i]=arm;
                }
            }
            foreach (var street in candidates)
            {
                float t=street.Along(center);
                street.cuts.Add((t+street.half<=17 ? -street.half : t-cut,
                    street.half-t<=17 ? street.half : t+cut));
            }
            BuildJunction(center,arms,cut);
        }
        foreach (var street in streets)
        {
            if (street.cuts.Count==0) continue;
            street.Hide();
            foreach (var path in street.paths) path.Hide();
            street.cuts.Sort((a,b)=>a.start.CompareTo(b.start));
            // Some end caps stop just short of the tangent. Extend the
            // remaining straight to that tangent, even outside the old box.
            float start=Mathf.Min(-street.half,street.cuts[0].end);
            foreach (var cut in street.cuts)
            {
                Span(street,start,cut.start);
                start=Mathf.Max(start,cut.end);
            }
            Span(street,start,street.half);
        }
        Physics.SyncTransforms();
        SeatLamps();
        streets.Clear();
        walks.Clear();
    }

    // The old straight kerbs had lamps on corners now used for turning.
    // Move the entire post (including light and collider) onto the new footway.
    void SeatLamps()
    {
        var slabs=new HashSet<Collider>();
        foreach (var path in walks) if (path.box.enabled) slabs.Add(path.box);
        var hits=new RaycastHit[12];
        bool Supported(Vector3 p)
        {
            int n=Physics.RaycastNonAlloc(p+Vector3.up,Vector3.down,hits,1,~0,QueryTriggerInteraction.Ignore);
            for (int i=0;i<n;i++)
                if (Mathf.Abs(hits[i].point.y-Top)<.004f &&
                    (hits[i].transform.parent==pavingRoot || slabs.Contains(hits[i].collider))) return true;
            return false;
        }
        bool Fits(Vector3 p)
        {
            if (!Supported(p)) return false;
            for (int i=0;i<8;i++)
                if (!Supported(p+Quaternion.Euler(0,i*45,0)*Vector3.forward*.53f)) return false;
            return true;
        }
        foreach (var post in FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
        {
            if (!post.enabled || post.name!="Lamp_Model") continue;
            var group=post.transform.parent;
            if (!group || !group.name.StartsWith("Lamp")) continue;
            Vector3 p=post.bounds.center;
            p.y=0;
            bool placed=Fits(p);
            for (float r=.65f;r<=8 && !placed;r+=.4f)
            for (int i=0;i<16;i++)
            {
                var dir=Quaternion.Euler(0,i*22.5f,0)*Vector3.forward;
                var candidate=p+r*dir;
                if (!Fits(candidate) ||
                    Physics.CheckSphere(candidate+Vector3.up*1.35f,.4f,~0,QueryTriggerInteraction.Ignore)) continue;
                group.position+=candidate-p;
                placed=true;
                break;
            }
            if (placed) group.position+=Vector3.up*(Top-post.bounds.min.y-.003f);
            else group.gameObject.SetActive(false);
        }
    }

    void Span(Strip street,float start,float end)
    {
        if (end-start<.05f) return;
        var center=street.center+street.forward*((start+end)*.5f);
        void Piece(float offset,float width,bool drive)
        {
            var obj=new GameObject(drive ? "Road approach" : "Footway");
            var t=obj.transform;
            t.SetParent(pavingRoot,true);
            var size=new Vector3(width,drive ? .30f : .42f,end-start);
            t.SetPositionAndRotation(center+street.right*offset+Vector3.up*((drive ? RoadTop : Top)-size.y*.5f),
                Quaternion.LookRotation(street.forward));
            t.localScale=size;
            var filter=obj.AddComponent<MeshFilter>();
            var renderer=obj.AddComponent<MeshRenderer>();
            if (drive && end-start<8)
            {
                // A short link between two junctions cannot fit a full dash.
                filter.sharedMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                renderer.sharedMaterial=junctionAsphalt;
            }
            else if (drive) Asphalt(filter,renderer,size);
            else
            {
                var mesh=Section(size,t);
                junctionMeshes.Add(mesh);
                filter.sharedMesh=mesh;
                renderer.sharedMaterials=materials;
            }
            obj.AddComponent<BoxCollider>().size=Vector3.one;
        }
        Piece(0,street.radius*2,true);
        Piece(-street.radius-street.leftWidth*.5f,street.leftWidth,false);
        Piece(street.radius+street.rightWidth*.5f,street.rightWidth,false);
    }

    void ReleaseJunctions()
    {
        foreach (var mesh in junctionMeshes) Destroy(mesh);
        if (junctionAsphalt) Destroy(junctionAsphalt);
        if (marking) Destroy(marking);
        if (unmarked) { unmarked.Release(); Destroy(unmarked); }
    }

    void BuildJunction(Vector3 center,List<Arm> arms,float cut)
    {
        var vertices=new List<Vector3>();
        var uvs=new List<Vector2>();
        var asphalt=new List<int>();
        var pavement=new List<int>();
        var stone=new List<int>();
        var paint=new List<int>();
        Vector3 Up(float height) => Vector3.up*height;
        int Point(Vector3 p,List<int> surface)
        {
            var uv=new Vector2(p.x+center.x,p.z+center.z);
            if (surface==asphalt) uv=new Vector2(uv.x/2.75f,uv.y/12.5f);
            else if (surface==paint) uv/=1.5f;
            else if (surface==pavement) uv/=2.4f;
            vertices.Add(p);
            uvs.Add(uv);
            return vertices.Count-1;
        }
        void Quad(List<int> surface,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=Point(a,surface);
            Point(b,surface); Point(c,surface); Point(d,surface);
            // A top-down UV projection collapses to a line on a vertical face.
            if (surface==stone && Mathf.Abs(a.y-b.y)>.025f)
            {
                float length=Vector3.Distance(a,d);
                uvs[k]=new Vector2(0,a.y);
                uvs[k+1]=new Vector2(0,b.y);
                uvs[k+2]=new Vector2(length,c.y);
                uvs[k+3]=new Vector2(length,d.y);
            }
            surface.Add(k);surface.Add(k+1);surface.Add(k+2);
            surface.Add(k);surface.Add(k+2);surface.Add(k+3);
        }

        // Walk clockwise around the asphalt. The left side of each edge
        // is the pavement. Slope its first metre down to each crossing.
        void Edge(Vector3 a,Vector3 b,Vector3 outerA,Vector3 outerB,float ha,float hb)
        {
            asphalt.Add(Point(Up(RoadTop),asphalt));
            asphalt.Add(Point(a+Up(RoadTop),asphalt));
            asphalt.Add(Point(b+Up(RoadTop),asphalt));
            Vector3 x=(outerA-a).normalized,z=(outerB-b).normalized;
            var kerbA=a+Up(ha);
            var kerbB=b+Up(hb);
            Quad(stone,a+Up(RoadTop-.06f),kerbA,kerbB,b+Up(RoadTop-.06f));
            var lipA=kerbA+x*.18f;
            var lipB=kerbB+z*.18f;
            Quad(stone,kerbA,lipA,lipB,kerbB);
            var slopeA=a+x*Mathf.Min(1.35f,(outerA-a).magnitude*.69f)+Up(Top);
            var slopeB=b+z*Mathf.Min(1.35f,(outerB-b).magnitude*.69f)+Up(Top);
            Quad(pavement,lipA,slopeA,slopeB,lipB);
            var rimA=outerA+Up(Top);
            var rimB=outerB+Up(Top);
            var innerA=rimA-x*.18f;
            var innerB=rimB-z*.18f;
            Quad(pavement,slopeA,innerA,innerB,slopeB);
            Quad(stone,innerA,rimA,rimB,innerB);
            Quad(stone,rimA,outerA+Up(.09f),outerB+Up(.09f),rimB);
        }

        Vector3 Curve(Vector3 a,Vector3 b,Vector3 dirA,Vector3 dirB,float handle,float t)
        {
            float s=1-t;
            return Vector3.Lerp(a,b,t*t*(3-2*t))-3*s*t*handle*(dirB*t+dirA*s);
        }
        // Each side can be offset by several metres at a skew junction.
        // Measure the actual kerb-line intersection before rounding it.
        float Run(Arm a,Arm b,bool first)
        {
            float angle=Mathf.Repeat(b.Angle-a.Angle,360);
            float extension=angle<72 ? 0 : cut-Cut;
            if (angle>145) return 4.5f+extension;
            Vector3 delta=a.end+a.Side*a.halfWidth-(b.end-b.Side*b.halfWidth);
            float length=Cross(delta,first ? b.dir : a.dir)/Cross(a.dir,b.dir);
            return Mathf.Clamp(length-3.5f,.45f,4.5f+extension);
        }
        bool Mark(int index)
        {
            Arm arm=arms[index];
            return arm.crossing && arms.Count>=3 &&
                Run(arm,arms[(index+1)%arms.Count],true)>=3.6f &&
                Run(arms[(index+arms.Count-1)%arms.Count],arm,false)>=3.6f;
        }
        for (int i=0;i<arms.Count;i++)
        {
            Arm a=arms[i], b=arms[(i+1)%arms.Count];
            var left=a.end-a.Side*a.halfWidth;
            var right=a.end+a.Side*a.halfWidth;
            asphalt.Add(Point(Up(RoadTop),asphalt));
            asphalt.Add(Point(left+Up(RoadTop),asphalt));
            asphalt.Add(Point(right+Up(RoadTop),asphalt));
            if (Mark(i))
            {
                void Stripe(float x0,float x1,float start,float end)
                {
                    var p=a.end+Up(RoadTop+.007f);
                    Quad(paint,p+a.Side*x0-a.dir*end,p+a.Side*x0-a.dir*start,
                        p+a.Side*x1-a.dir*start,p+a.Side*x1-a.dir*end);
                }
                int count=Mathf.RoundToInt((a.halfWidth*2-.6f)/.92f);
                for (int j=0;j<count;j++)
                {
                    float x=(j-(count-1)*.5f)*.92f;
                    Stripe(x-.23f,x+.23f,1.1f,3.55f);
                }
                Stripe(-a.halfWidth+.42f,-.08f,.24f,.61f);
            }

            var next=b.end-b.Side*b.halfWidth;
            float angle=Mathf.Repeat(b.Angle-a.Angle,360);
            float runA=Run(a,b,true),runB=Run(a,b,false);
            Vector3 from=right-a.dir*runA,to=next-b.dir*runB;
            // Round the garden edge independently. At a fork the offset
            // lines meet well before the kerb, so tapering each approach
            // to a common width leaves a pointed notch and two elbows.
            Vector3 start=right+a.Side*a.right,finish=next-b.Side*b.left;
            float cot=1/Mathf.Tan(angle*.5f*Mathf.Deg2Rad);
            float handle=angle<=145 ? 2.95f :
                Mathf.Clamp((cut-runA-(a.halfWidth+b.halfWidth)*.5f*cot)*.86f,.45f,18);
            float outside=Mathf.Clamp(handle-(a.right+b.left)*.43f*cot,.15f,16);
            float span=runA+runB+2*handle;
            // Pull in only the garden curve that clips the SPAR floor.
            // Extending both tangent handles keeps the approaches straight.
            float gardenFactor=.59f;
            Vector3 delta=angle<=145 ? (start-finish)/Cross(a.dir,b.dir) : Vector3.zero;
            if (angle<=145 && shopFloor.size.x>0)
            {
                var corner=shopFloor;
                corner.Expand(new Vector3(.35f,0,.35f));
                for (int step=1;step<24;step++)
                {
                    var sample=center+Garden(span*step/24f);
                    sample.y=corner.center.y;
                    if (!corner.Contains(sample)) continue;
                    gardenFactor=.92f;
                    break;
                }
            }
            Vector3 Garden(float distance)
            {
                if (angle>145)
                {
                    if (distance<=runA) return start-a.dir*distance;
                    if (distance>=span-runB) return finish-b.dir*(span-distance);
                    return Curve(start-a.dir*runA,finish-b.dir*runB,a.dir,b.dir,outside,
                        (distance-runA)/(2*handle));
                }
                float t=distance/span,s=1-t;
                float reachA=Mathf.Max(.12f,Cross(delta,b.dir)*gardenFactor);
                float reachB=Mathf.Max(.12f,Cross(delta,a.dir)*gardenFactor);
                return Vector3.Lerp(start,finish,t*t*(3-2*t))-3*s*t*(b.dir*(t*reachB)+a.dir*(s*reachA));
            }

            void Approach(Vector3 x,Vector3 y,bool reverse,bool crossing)
            {
                float Ramp(float t)
                {
                    if (!crossing) return Top;
                    float reach=reverse ? runB : runA;
                    float dist=(reverse ? 1-t : t)*reach;
                    return Mathf.Lerp(Top,RoadTop+.024f,Mathf.Clamp01(Mathf.Min(dist,Mathf.Min(reach,4.5f)-dist)/.72f));
                }
                int segments=Mathf.CeilToInt((reverse ? runB : runA)/.75f);
                for (int k=0;k<segments;k++)
                {
                    float s=(float)k/segments,t=(k+1f)/segments;
                    Edge(Vector3.Lerp(x,y,s),Vector3.Lerp(x,y,t),
                        Garden(reverse ? span-runB*(1-s) : runA*s),
                        Garden(reverse ? span-runB*(1-t) : runA*t),Ramp(s),Ramp(t));
                }
            }
            Approach(right,from,false,Mark(i));
            var prev=from;
            var outer=Garden(runA);
            for (int k=1;k<=14;k++)
            {
                float t=k/14f;
                var p=Curve(from,to,a.dir,b.dir,handle,t);
                var q=Garden(runA+2*handle*t);
                Edge(prev,p,outer,q,Top,Top);
                prev=p;
                outer=q;
            }
            Approach(to,next,true,Mark((i+1)%arms.Count));
        }

        var obj=new GameObject("Junction");
        obj.transform.SetParent(pavingRoot,true);
        obj.transform.position=center;
        var mesh=new Mesh {name="Junction with dropped kerbs"};
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uvs);
        mesh.subMeshCount=4;
        mesh.SetTriangles(asphalt,0);
        mesh.SetTriangles(pavement,1);
        mesh.SetTriangles(stone,2);
        mesh.SetTriangles(paint,3);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        junctionMeshes.Add(mesh);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterials=new[]{junctionAsphalt,materials[0],materials[1],marking};

        // The paint is visual only. It must not introduce tiny steps under wheels.
        var collision=new Mesh {name="Junction collision"};
        collision.SetVertices(vertices);
        asphalt.AddRange(pavement);
        asphalt.AddRange(stone);
        collision.SetTriangles(asphalt,0);
        junctionMeshes.Add(collision);
        obj.AddComponent<MeshCollider>().sharedMesh=collision;
    }
}
