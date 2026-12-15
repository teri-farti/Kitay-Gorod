using UnityEngine;

public class DistrictBuildingFootprint : MonoBehaviour
{
    [SerializeField] Bounds localBounds = new Bounds(Vector3.zero, Vector3.one);

    public Bounds LocalBounds { get => localBounds; set => localBounds = value; }

    public Bounds WorldBounds
    {
        get
        {
            Vector3 x = transform.TransformVector(Vector3.right * localBounds.extents.x);
            Vector3 y = transform.TransformVector(Vector3.up * localBounds.extents.y);
            Vector3 z = transform.TransformVector(Vector3.forward * localBounds.extents.z);
            Vector3 extents = new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y), Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
            return new Bounds(transform.TransformPoint(localBounds.center), extents * 2f);
        }
    }
}
