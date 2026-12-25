using System.Collections.Generic;
using UnityEngine;

// The Vespa levers, throttle and gloves are disconnected pieces inside two
// imported meshes. Work in scooter metres, independently of model import axes.
public sealed class ScooterControls : MonoBehaviour
{
    static readonly Vector3 throttleCenter = new(.307f, .957f, .258f);
    static readonly Vector3 throttleAxis = new Vector3(1, -.098f, -.127f).normalized;
    static readonly Vector3 hinge = new(.218f, .964f, .295f);

    Mesh body, gloves;
    Material lens;
    Vector3[] source, points, normals, sourceNormals, handSource, handPoints;
    Matrix4x4 toHandlebar, toGlove;
    readonly List<int> leftLever = new(), rightLever = new(), throttle = new();
    readonly List<(int index, float extension)> fingers = new();
    Transform left, right;
    Vector3 leftWrist, rightWrist;
    Quaternion leftRotation, rightRotation;
    float gas, brake;

    public void Setup(HumanoidProceduralAnim rider)
    {
        AddHeadlamp();
        // VehicleWheels already made a private copy without the wheel triangles.
        body = GetComponent<MeshFilter>().sharedMesh;
        if (!body || !body.isReadable || body.name != "Body") return;
        source = body.vertices;
        points = body.vertices;
        normals = body.normals;
        sourceNormals = body.normals;
        foreach (var piece in Islands(body, source))
        {
            var c = Center(piece,source);
            if (Mathf.Abs(c.y - .955f) > .015f) continue;
            if (Mathf.Abs(c.z - .324f) < .01f)
                (c.x < 0 ? leftLever : rightLever).AddRange(piece);
            else if (c.x > .26f && Mathf.Abs(c.z - .259f) < .01f)
                throttle.AddRange(piece);
        }
        IlluminateLens();
        left = rider.leftGrip;
        right = rider.rightGrip;
        if (!left || !right) return;
        leftWrist = left.localPosition;
        rightWrist = right.localPosition;
        leftRotation = left.localRotation;
        rightRotation = right.localRotation;

        var filter = transform.Find("RiderGripGloves")?.GetComponentInChildren<MeshFilter>();
        if (!filter || !filter.sharedMesh.isReadable) return;
        gloves = Instantiate(filter.sharedMesh);
        filter.sharedMesh = gloves;
        gloves.MarkDynamic();
        toHandlebar = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
        toGlove = toHandlebar.inverse;
        handPoints = gloves.vertices;
        handSource = System.Array.ConvertAll(handPoints, toHandlebar.MultiplyPoint3x4);
        var triangles=new List<int>(gloves.triangles);
        var palms=new List<int>();
        var digits=new List<List<int>>();
        foreach (var piece in Islands(gloves,handSource))
        {
            var c = Center(piece,handSource);
            if (c.z<.21f)
            {
                ClosePalm(piece,Mathf.Sign(c.x),triangles);
                palms.AddRange(piece);
                continue;
            }
            digits.Add(piece);
            if (c.z<.26f) continue;
            // Index and middle fingers reach over the lever. The other
            // fingers and thumb stay wrapped around the rubber grip.
            if (Mathf.Abs(c.x) > .316f) continue;
            foreach (int i in piece)
            {
                Vector3 p = handSource[i];
                float angle = Mathf.Atan2(p.z - .251f, p.y - .956f);
                fingers.Add((i,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1.52f,angle))));
            }
        }
        CloseDigits(digits,palms,triangles);
        gloves.SetTriangles(triangles,0);
        Pose();
    }

    // The glove model uses open tubes for all ten digits. Collect the
    // unpaired edges, welding UV seams for this lookup only. Reverse each
    // boundary edge to give its cap the same winding as the original mesh.
    void CloseDigits(List<List<int>> digits,List<int> palms,List<int> triangles)
    {
        var weld=new Dictionary<Vector3Int,int>();
        var ids=new int[handSource.Length];
        foreach (var piece in digits)
        foreach (int i in piece)
        {
            var key=Vector3Int.RoundToInt(handSource[i]*100000);
            if (!weld.TryGetValue(key,out var first)) weld[key]=first=i;
            ids[i]=first+1;
        }
        var edges=new HashSet<(int,int)>();
        for (int k=0;k<triangles.Count;k+=3)
        for (int j=0;j<3;j++)
        {
            int a=ids[triangles[k+j]]-1,b=ids[triangles[k+(j+1)%3]]-1;
            if (a<0 || b<0 || a==b) continue;
            if (!edges.Remove((a,b))) edges.Add((b,a));
        }
        var rim=new Dictionary<int,int>();
        foreach (var (a,b) in edges) rim[a]=b;
        foreach (var piece in digits)
        {
            bool thumb=Center(piece,handSource).z<.26f;
            float side=Mathf.Sign(handSource[piece[0]].x);
            foreach (int start in piece)
            {
                if (!rim.ContainsKey(start)) continue;
                var loop=new List<int>();
                int at=start;
                while (rim.TryGetValue(at,out var next))
                {
                    loop.Add(at);
                    rim.Remove(at);
                    at=next;
                }
                if (at!=start || loop.Count<3) continue;
                int joint=start;
                if (thumb && Center(loop,handSource).y>.95f)
                {
                    // Stitch the base into the palm before either the gas
                    // or brake animation. Both pieces share this vertex.
                    var anchor=new Vector3(side*.298f,.951f,.237f);
                    float best=float.PositiveInfinity;
                    foreach (int i in palms)
                    {
                        float distance=(handSource[i]-anchor).sqrMagnitude;
                        if (distance<best) { best=distance; joint=i; }
                    }
                }
                for (int i=0;i<loop.Count;i++)
                {
                    int a=loop[i],b=loop[(i+1)%loop.Count];
                    if (a==joint || b==joint) continue;
                    triangles.Add(a); triangles.Add(b); triangles.Add(joint);
                }
            }
            if (!thumb) continue;
            foreach (int i in piece)
            {
                var p=handSource[i];
                float along=p.y-.45f*(p.z+(side<0 ? .006f : 0));
                float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.819f,.869f,along));
                handSource[i]+=new Vector3(side*.027f,.009f,.001f)*blend;
            }
        }
    }

    // The imported cuffs end in open vertical rings behind the knuckles.
    // Widen each ring across all four fingers and close its front face.
    void ClosePalm(List<int> piece,float side,List<int> triangles)
    {
        var rim=new List<int>();
        float front=float.NegativeInfinity;
        foreach (int i in piece) front=Mathf.Max(front,handSource[i].z);
        float centerX=0;
        foreach (int i in piece)
        {
            var p=handSource[i];
            if (p.z<front-.005f || rim.Exists(j=>(handSource[j]-p).sqrMagnitude<1e-10f)) continue;
            rim.Add(i);
            centerX+=p.x;
        }
        if (rim.Count<8) return;
        centerX/=rim.Count;
        float Angle(int index)
        {
            var p=handSource[index];
            return Mathf.Atan2(p.y-.982f,p.x-centerX);
        }
        rim.Sort((a,b)=>Angle(a).CompareTo(Angle(b)));
        for (int j=1;j<rim.Count-1;j++)
        {
            triangles.Add(rim[0]);triangles.Add(rim[j]);triangles.Add(rim[j+1]);
        }
        foreach (int i in piece)
        {
            var p=handSource[i];
            float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(front-.063f,front-.004f,p.z));
            var knuckle=new Vector3(centerX-side*.002f+(p.x-centerX)*2.12f,
                .971f+(p.y-.982f)*.54f,p.z+.015f);
            handSource[i]=Vector3.Lerp(p,knuckle,blend);
        }
    }

    static Vector3 Center(List<int> piece, Vector3[] vertices)
    {
        Vector3 sum = Vector3.zero;
        foreach (int i in piece) sum += vertices[i];
        return sum / piece.Count;
    }

    // Weld UV seams for connectivity only, leaving the original UVs untouched.
    static IEnumerable<List<int>> Islands(Mesh mesh, Vector3[] vertices)
    {
        var parents = new int[vertices.Length];
        var weld = new Dictionary<Vector3Int,int>();
        int Root(int i)
        {
            while (parents[i] != i) i = parents[i] = parents[parents[i]];
            return i;
        }
        for (int i=0; i<vertices.Length; i++)
        {
            var key = Vector3Int.RoundToInt(vertices[i]*100000);
            if (!weld.TryGetValue(key,out var first)) weld[key] = first = i;
            parents[i] = first;
        }
        var indices = mesh.triangles;
        for (int i=0; i<indices.Length; i+=3)
        {
            int root = Root(indices[i]);
            parents[Root(indices[i+1])] = root;
            parents[Root(indices[i+2])] = root;
        }
        var pieces = new Dictionary<int,List<int>>();
        for (int i=0; i<parents.Length; i++)
        {
            int root = Root(i);
            if (!pieces.TryGetValue(root,out var part)) pieces[root] = part = new List<int>();
            part.Add(i);
        }
        return pieces.Values;
    }

    public void SetInput(bool accelerating, bool braking, float dt)
    {
        if (points == null || !left || !right) return;
        float g = Mathf.MoveTowards(gas, accelerating ? 1 : 0, dt * 6);
        float b = Mathf.MoveTowards(brake, braking ? 1 : 0, dt * 8);
        if (gas == g && brake == b) return;
        gas = g;
        brake = b;
        Pose();
    }

    void Turn(List<int> part, Vector3 pivot, Quaternion rotation)
    {
        foreach (int i in part)
        {
            points[i] = pivot + rotation * (source[i]-pivot);
            normals[i] = rotation * sourceNormals[i];
        }
    }

    void Pose()
    {
        var twist = Quaternion.AngleAxis(-20*gas,throttleAxis);
        var squeeze = Quaternion.AngleAxis(14*brake,Vector3.up);
        Turn(throttle, throttleCenter, twist);
        Turn(rightLever,hinge,squeeze);
        Turn(leftLever,new Vector3(-hinge.x,hinge.y,hinge.z),Quaternion.Inverse(squeeze));
        body.vertices = points;
        body.normals = normals;

        var reach = Vector3.forward * (.006f*brake);
        left.localPosition = leftWrist + reach;
        left.localRotation = leftRotation;
        right.localPosition = throttleCenter + twist*(rightWrist-throttleCenter) + reach;
        right.localRotation = twist * rightRotation;
        if (!gloves) return;
        for (int i=0; i<handPoints.Length; i++)
        {
            var p = handSource[i];
            if (p.x > 0)
            {
                // The cuff follows the forearm, while the palm twists with the grip.
                Vector3 wristDelta = right.localPosition - rightWrist - reach;
                float wristWeight = Mathf.InverseLerp(.07f,rightWrist.z,p.z);
                p = Vector3.Lerp(p + wristDelta*(.64f + .36f*wristWeight),
                    throttleCenter + twist*(p-throttleCenter),wristWeight);
            }
            handPoints[i] = toGlove.MultiplyPoint3x4(p + reach);
        }
        // Ease the fingertips from the grip onto the moving metal arc.
        foreach (var (index,extension) in fingers)
        {
            var p = handSource[index];
            float x = Mathf.Abs(p.x);
            var contact = new Vector3(x, .956f, .313f + (x-.282f)*.27f);
            var lever = hinge + squeeze*(contact-hinge);
            var curled = p + reach + Vector3.forward*(lever.z + .012f - .287f - reach.z)*extension;
            handPoints[index] = Vector3.Lerp(handPoints[index],toGlove.MultiplyPoint3x4(curled),Mathf.Clamp01(brake*4));
        }
        gloves.vertices = handPoints;
        gloves.RecalculateNormals();
        gloves.RecalculateBounds();
    }

    void AddHeadlamp()
    {
        var lamp = new GameObject("Vespa headlight").AddComponent<Light>();
        lamp.transform.SetParent(transform,false);
        lamp.transform.localPosition = new Vector3(.001f,1.014f,.46f);
        lamp.transform.localRotation = Quaternion.Euler(10,0,0);
        lamp.type = LightType.Spot;
        lamp.color = new Color(1,.95f,.8f);
        lamp.intensity = 1.8f;
        lamp.range = 14;
        lamp.spotAngle = 46;
        lamp.innerSpotAngle = 23;
        lamp.shadows = LightShadows.None;
    }

    void IlluminateLens()
    {
        var trim = new List<int>();
        var glass = new List<int>();
        var triangles = body.triangles;
        bool OnLens(int i) => source[i].z > .43f && source[i].y > .93f;
        for (int i=0; i<triangles.Length; i+=3)
        {
            var group = OnLens(triangles[i]) && OnLens(triangles[i+1]) && OnLens(triangles[i+2]) ? glass : trim;
            group.Add(triangles[i]); group.Add(triangles[i+1]); group.Add(triangles[i+2]);
        }
        if (glass.Count == 0) return;
        var renderer = GetComponent<MeshRenderer>();
        lens = new Material(renderer.sharedMaterial);
        lens.EnableKeyword("_EMISSION");
        lens.SetColor("_EmissionColor",new Color(.72f,.62f,.42f));
        body.subMeshCount = 2;
        body.SetTriangles(trim,0,false);
        body.SetTriangles(glass,1,false);
        renderer.sharedMaterials = new[] {renderer.sharedMaterial,lens};
    }

    void OnDestroy()
    {
        if (gloves) Destroy(gloves);
        if (lens) Destroy(lens);
    }
}
