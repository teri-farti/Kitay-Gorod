using System;
using UnityEngine;

// The scene keeps its doors, address anchors, NPCs and gameplay references.
// Only the surfaces and props built by the district tools are stored here.
[PreferBinarySerialization]
public sealed class DistrictBake : ScriptableObject
{
    public const string Resource = "District/ReadyCity";
    public const string Scenery = "District/CityScenery";
    public Mesh ground, foundation;
    public Layout city, shop;
    public Street[] streets;

    [Serializable]
    public struct Street
    {
        public int id;
        public Layout approach, straight, end;
    }

    [Serializable]
    public struct Layout
    {
        public Surface[] surfaces;
        public Post[] posts;

        public void Apply(Transform root, Transform lamps)
        {
            foreach (var surface in surfaces) surface.Apply(root);
            if (!lamps) return;
            foreach (var post in posts)
            {
                var t=Resolve(lamps,post.indices);
                t.localPosition=post.position;
                t.gameObject.SetActive(post.active);
            }
        }
    }

    // Sibling indices distinguish repeated names such as Road and DisplayWindow.
    static Transform Resolve(Transform root,int[] indices)
    {
        foreach (var i in indices) root=root.GetChild(i);
        return root;
    }

    [Serializable]
    public struct Post
    {
        public int[] indices;
        public Vector3 position;
        public bool active;
    }

    [Serializable]
    public struct Surface
    {
        public int[] indices;
        public Vector3 position,scale,center;
        public Quaternion rotation;
        public Mesh mesh;
        public Material[] materials;
        public bool visible,solid;
        public UnityEngine.Rendering.ShadowCastingMode shadows;

        public void Apply(Transform root)
        {
            var t=Resolve(root,indices);
            t.SetLocalPositionAndRotation(position,rotation);
            t.localScale=scale;
            t.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.GetComponent<MeshRenderer>();
            renderer.sharedMaterials=materials;
            renderer.enabled=visible;
            renderer.shadowCastingMode=shadows;
            if(t.TryGetComponent(out BoxCollider box))
            {
                box.center=center;
                box.enabled=solid;
            }
        }
    }

    public void ApplyBlock(int id,Transform block,bool first,bool end)
    {
        foreach (var street in streets)
        {
            if (street.id!=id) continue;
            var layout=end ? street.end : first ? street.approach : street.straight;
            layout.Apply(block.Find("Road"),block.Find("Lamps"));
            return;
        }
    }
}
