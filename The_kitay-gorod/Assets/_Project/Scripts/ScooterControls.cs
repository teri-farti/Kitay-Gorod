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
        foreach (var piece in Islands(gloves,handSource))
        {
            var c = Center(piece,handSource);
            // Index and middle fingers reach over the lever. The other
            // fingers and thumb stay wrapped around the rubber grip.
            if (c.z < .26f || Mathf.Abs(c.x) > .316f) continue;
            foreach (int i in piece)
            {
                Vector3 p = handSource[i];
                float angle = Mathf.Atan2(p.z - .251f, p.y - .956f);
                fingers.Add((i,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,1.52f,angle))));
            }
        }
        Pose();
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
