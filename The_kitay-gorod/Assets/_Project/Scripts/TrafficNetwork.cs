using System.Collections.Generic;
using UnityEngine;

// Road centrelines in the scene overlap at junctions. Split them there, including T junctions.
public sealed class TrafficNetwork
{
    sealed class Node
    {
        public Vector2 position;
        public readonly List<Node> neighbours = new List<Node>();
        public Node next;
        public float cost;
        public bool visited;
    }

    readonly List<Node> nodes = new List<Node>();
    static Vector2 XZ(Vector3 p) => new Vector2(p.x, p.z);
    static Vector2 Right(Vector2 v) => new Vector2(v.y, -v.x);
    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    Node Junction(Vector2 p, float tolerance)
    {
        Node closest = null;
        foreach (var node in nodes)
        {
            float distance = Vector2.Distance(node.position, p);
            if (distance >= tolerance) continue;
            closest = node;
            tolerance = distance;
        }
        if (closest != null) return closest;
        var added = new Node { position = p };
        nodes.Add(added);
        return added;
    }

    static void Link(Node a, Node b)
    {
        if (a == b || a.neighbours.Contains(b)) return;
        a.neighbours.Add(b);
        b.neighbours.Add(a);
    }

    public TrafficNetwork(List<BaseDistrict.Road> roads)
    {
        // Find the shared centre first. End caps may fall short or extend past the crossing.
        var cuts = new List<Node>[roads.Count];
        for (int i = 0; i < roads.Count; i++) cuts[i] = new List<Node>();
        for (int i = 0; i < roads.Count; i++)
        for (int j = 0; j < i; j++)
        {
            var a = roads[i];
            var b = roads[j];
            Vector2 u = XZ(a.forward), v = XZ(b.forward);
            float det = Cross(u, v);
            if (Mathf.Abs(det) < .35f) continue;
            Vector2 delta = XZ(b.center - a.center);
            float t = Cross(delta, v) / det;
            float s = Cross(delta, u) / det;
            if (Mathf.Abs(t) > a.length * .5f + 10 || Mathf.Abs(s) > b.length * .5f + 10) continue;
            Node junction = Junction(XZ(a.center) + u * t, 10);
            cuts[i].Add(junction);
            cuts[j].Add(junction);
        }
        for (int i = 0; i < roads.Count; i++)
        {
            var road = roads[i];
            Vector2 c = XZ(road.center), d = XZ(road.forward);
            // End caps within a corner's turning space belong to that same junction.
            var line = cuts[i];
            line.Add(Junction(c - d * (road.length * .5f), 16));
            line.Add(Junction(c + d * (road.length * .5f), 16));
            line.Sort((a,b) => Vector2.Dot(a.position, d).CompareTo(Vector2.Dot(b.position, d)));
            for (int j = 1; j < line.Count; j++) Link(line[j - 1], line[j]);
        }
    }

    // The backend sends 50 m blocks. Connect the first block to the district exit
    // and leave a turnaround on the last piece of actual road, before the end plaza.
    public void AddRoutes(SingleRouteData[] routes)
    {
        foreach (var route in routes)
        {
            if (route.blocks == null) continue;
            Node previous = null;
            Vector2 direction = default, last = default;
            foreach (var block in route.blocks)
            {
                if (block.type != "straight") continue;
                Vector2 center = new Vector2(block.x, block.z);
                Vector2 forward = XZ(Quaternion.Euler(0, block.rotation?.y ?? 0, 0) * Vector3.forward);
                if (previous == null) previous = Junction(center - forward * 25, 18);
                else if (Vector2.Dot(direction, forward) < .999f)
                {
                    Node bend = Junction(center - forward * 25, 10);
                    Link(previous, bend);
                    previous = bend;
                }
                last = center;
                direction = forward;
            }
            if (previous != null) Link(previous, Junction(last + direction * 24, 10));
        }
    }

    // Project onto segments, so a delivery halfway down a long street never
    // requires driving all the way to its end and back.
    (Node a, Node b, Vector2 point) ClosestEdge(Vector2 p)
    {
        (Node, Node, Vector2) best = default;
        float distance = float.PositiveInfinity;
        foreach (var a in nodes)
        foreach (var b in a.neighbours)
        {
            Vector2 v = b.position - a.position;
            Vector2 q = a.position + v * Mathf.Clamp01(Vector2.Dot(p - a.position, v) / v.sqrMagnitude);
            float d = (p - q).sqrMagnitude;
            if (d >= distance) continue;
            distance = d;
            best = (a, b, q);
        }
        return best;
    }

    public void Directions(Vector2 start, Vector2 destination, List<Vector2> path)
    {
        path.Clear();
        var src = ClosestEdge(start);
        var dst = ClosestEdge(destination);
        if (src.a == null || dst.a == null) return;
        path.Add(start);
        path.Add(src.point);
        if (!(src.a == dst.a && src.b == dst.b || src.a == dst.b && src.b == dst.a))
        {
            // Reverse Dijkstra on the small junction graph.
            foreach (var n in nodes)
            {
                n.visited = false;
                n.next = null;
                n.cost = n == dst.a || n == dst.b ? Vector2.Distance(n.position, dst.point) : float.PositiveInfinity;
            }
            while (true)
            {
                Node current = null;
                foreach (var n in nodes)
                    if (!n.visited && n.cost < (current?.cost ?? float.PositiveInfinity)) current = n;
                if (current == null) break;
                current.visited = true;
                foreach (var n in current.neighbours)
                {
                    float cost = current.cost + Vector2.Distance(current.position, n.position);
                    if (cost >= n.cost) continue;
                    n.cost = cost;
                    n.next = current;
                }
            }
            if (float.IsInfinity(src.a.cost)) { path.Clear(); return; }
            float Cost(Node n) => n.cost + Vector2.Distance(n.position, src.point);
            for (var n = Cost(src.a) < Cost(src.b) ? src.a : src.b; n != null; n = n.next)
                path.Add(n.position);
        }
        path.Add(dst.point);
        path.Add(destination);
    }

    public sealed class Traveller
    {
        Node from, to;
        float offset;
        readonly Vector2[] path = new Vector2[17];
        int index, count, turn;
        Vector2 position;
        const float Trim = 10f;

        // Plan advances "from" to the junction being traversed. Index
        // zero is the incoming straight up to the stop line.
        internal bool HasCrossing => from.neighbours.Count!=2;
        internal bool InJunction => index>0 && HasCrossing;
        internal float StopDistance => index==0 ? Vector2.Distance(position,path[0]) : 0;
        internal float TurnSpeed => from.neighbours.Count==1 ? 3.8f :
            Vector2.Dot((path[1]-path[0]).normalized,ExitDirection)>.87f ? 6.6f : 5.2f;
        internal bool SameJunction(Traveller other) => from==other.from;
        internal Vector2 Exit => path[count-1];
        internal Vector2 ExitDirection => (to.position-from.position).normalized;

        // A junction turn mutates the path as well as the position. Preview
        // on a spare cursor so a blocked move consumes neither distance nor
        // the next turn. No per-frame path allocations.
        internal Traveller() {}
        internal void CopyFrom(Traveller other)
        {
            from=other.from; to=other.to; offset=other.offset;
            index=other.index; count=other.count; turn=other.turn;
            position=other.position;
            System.Array.Copy(other.path,index,path,index,count-index);
        }

        public Traveller(TrafficNetwork graph, ObstacleSlotData slot, int seed)
        {
            turn = seed;
            // Spread pedestrians across the pavement rather than putting
            // everyone on the same centreline.
            offset = slot.type == "car" ? 1.85f : 5.47f + (seed*7%11)*.103f;
            Vector2 p = new Vector2(slot.x, slot.z);
            Vector2 heading = new Vector2(slot.endX - slot.startX, slot.endZ - slot.startZ).normalized;
            float best = float.MaxValue;
            foreach (var a in graph.nodes)
            foreach (var b in a.neighbours)
            {
                Vector2 edge = b.position - a.position;
                Vector2 d = edge.normalized;
                float alignment = Vector2.Dot(d, heading);
                if (slot.type == "car" && alignment < 0) continue;
                Vector2 start = a.position + Right(d) * offset;
                Vector2 q = start + d * Mathf.Clamp(Vector2.Dot(p - start, d), 0, edge.magnitude);
                float score = (q - p).sqrMagnitude + 100 * (1 - Mathf.Abs(alignment));
                if (score >= best) continue;
                best = score;
                from = a;
                to = b;
                float trim = Mathf.Min(Trim, edge.magnitude * .42f);
                position = start + d * Mathf.Clamp(Vector2.Dot(p - start, d), trim, edge.magnitude - trim);
            }
            if (to == null) { slot.speed = 0; return; }
            Plan();
            Advance(slot, 0);
        }

        void Plan()
        {
            int choices = to.neighbours.Count - 1;
            Node next = from;
            if (choices > 0)
            {
                int pick = turn++ % choices;
                foreach (var candidate in to.neighbours)
                    if (candidate != from && pick-- == 0) { next = candidate; break; }
            }

            Vector2 incoming = to.position - from.position, outgoing = next.position - to.position;
            Vector2 u = incoming.normalized, v = outgoing.normalized;
            Vector2 start = to.position + Right(u) * offset - u * Mathf.Min(Trim, incoming.magnitude * .42f);
            Vector2 end = to.position + Right(v) * offset + v * Mathf.Min(Trim, outgoing.magnitude * .42f);
            index = 0;
            count = 0;
            path[count++] = start;
            if (next == from)
            {
                Vector2 center = (start + end) * .5f;
                for (int j = 1; j <= 16; j++)
                {
                    float angle = j * Mathf.PI / 16;
                    path[count++] = center + offset * (Right(u) * Mathf.Cos(angle) + u * Mathf.Sin(angle));
                }
            }
            else
            {
                // Intersect the two offset lanes. The quadratic keeps the heading
                // tangent on both sides of the junction, including the outer kerb.
                Vector2 control = to.position + Right(u + v) * (offset / Mathf.Max(.35f, 1 + Vector2.Dot(u,v)));
                if (Vector2.Dot(control - start, u) <= 0 || Vector2.Dot(end - control, v) <= 0)
                    control = (start + end) * .5f;
                for (int j = 1; j <= 12; j++)
                {
                    float t = j / 12f;
                    path[count++] = Vector2.Lerp(Vector2.Lerp(start, control, t), Vector2.Lerp(control, end, t), t);
                }
            }
            from = to;
            to = next;
        }

        public void Advance(ObstacleSlotData slot, float distance)
        {
            while (true)
            {
                Vector2 delta = path[index] - position;
                float length = delta.magnitude;
                if (length > distance && length > .0001f)
                {
                    position += delta * (distance / length);
                    slot.x = position.x;
                    slot.z = position.y;
                    slot.rotY = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
                    return;
                }
                distance = Mathf.Max(0, distance - length);
                position = path[index];
                if (++index == count) Plan();
            }
        }
    }
}
