using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("SimulXR/Guide Arrow")]
public class GuideArrow : MonoBehaviour
{
    public LineRenderer path;
    public Transform arrowHead;
    public LineRenderer ring;
    public Transform marker;

    public Material arrowMaterial;
    [Range(0.02f, 1f)] public float width = 0.16f;
    public float flowSpeed = 1.4f;
    public float groundOffset = 0.08f;
    public float ringRadius = 0.85f;
    public float bobHeight = 0.28f;
    public float bobSpeed = 2.2f;
    public Color color = new Color(0.1f, 0.88f, 0.98f, 0.95f);
    public LayerMask groundMask = ~0;

    Transform follower;
    Transform destination;
    Transform[] via;
    bool visible;
    Material runtimeMaterial;
    float builtRadius = -1f;

    readonly List<Vector3> points = new List<Vector3>(8);
    static readonly RaycastHit[] hits = new RaycastHit[24];

    void Awake()
    {
        if (arrowMaterial != null)
        {
            runtimeMaterial = new Material(arrowMaterial);
            if (runtimeMaterial.HasProperty("_BaseMap"))
                runtimeMaterial.SetTexture("_BaseMap", Texture2D.whiteTexture);
            if (runtimeMaterial.HasProperty("_BaseColor"))
                runtimeMaterial.SetColor("_BaseColor", color);
            if (path != null) path.sharedMaterial = runtimeMaterial;
            if (ring != null) ring.sharedMaterial = runtimeMaterial;
            ApplyMaterial(arrowHead);
            ApplyMaterial(marker);
        }

        // Earlier builds stored a wide ribbon. The reference line is a thin stroke.
        if (Mathf.Approximately(width, 0.16f))
            width = 0.045f;

        ApplyStyle();
        Hide();
    }

    void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }

    void OnValidate()
    {
        width = Mathf.Max(0.02f, width);
        ringRadius = Mathf.Max(0.1f, ringRadius);
        ApplyStyle();
    }

    public void ApplyStyle()
    {
        if (path != null)
        {
            path.widthMultiplier = width;
            path.textureMode = LineTextureMode.Tile;
            path.startColor = Color.white;
            path.endColor = Color.white;
        }

        if (ring != null)
        {
            ring.widthMultiplier = Mathf.Max(0.02f, width * 0.5f);
            ring.startColor = Color.white;
            ring.endColor = Color.white;
            ring.loop = true;
            ring.useWorldSpace = false;
            if (!Mathf.Approximately(builtRadius, ringRadius))
                BuildRing();
        }

        var mat = runtimeMaterial != null ? runtimeMaterial : arrowMaterial;
        if (mat != null && mat.HasProperty("_BaseColor") && mat.GetColor("_BaseColor") != color)
            mat.SetColor("_BaseColor", color);
    }

    public void Show(Transform from, Transform target, Transform[] waypoints)
    {
        follower = from;
        destination = target;
        via = waypoints;
        visible = from != null && target != null;
        SetVisible(visible);
    }

    public void Hide()
    {
        visible = false;
        SetVisible(false);
    }

    void SetVisible(bool value)
    {
        if (path != null) path.enabled = false;
        if (arrowHead != null) arrowHead.gameObject.SetActive(false);
        if (ring != null) ring.enabled = value;
        if (marker != null) marker.gameObject.SetActive(value);
    }

    void LateUpdate()
    {
        if (!visible || follower == null || destination == null || path == null) return;

        points.Clear();
        points.Add(Ground(follower.position + follower.forward * 0.45f));
        if (via != null)
        {
            foreach (var waypoint in via)
            {
                if (waypoint != null)
                    points.Add(Ground(waypoint.position));
            }
        }
        points.Add(Ground(destination.position));

        if (points.Count < 2) return;

        path.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            path.SetPosition(i, points[i]);

        if (runtimeMaterial != null)
        {
            Vector2 offset = new Vector2(-Time.time * flowSpeed, 0f);
            runtimeMaterial.mainTextureOffset = offset;
            if (runtimeMaterial.HasProperty("_BaseMap"))
                runtimeMaterial.SetTextureOffset("_BaseMap", offset);
        }

        Vector3 end = points[points.Count - 1];
        Vector3 prev = points[points.Count - 2];
        Vector3 direction = end - prev;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f)
            direction = follower.forward;
        Quaternion facing = Quaternion.LookRotation(direction.normalized, Vector3.up);

        if (arrowHead != null)
        {
            arrowHead.position = end;
            arrowHead.rotation = facing;
        }

        if (ring != null)
        {
            ring.transform.position = end;
            ring.transform.rotation = Quaternion.identity;
        }

        if (marker != null)
        {
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            marker.position = destination.position + Vector3.up * (1.35f + bob);
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 toCamera = cam.transform.position - marker.position;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude > 0.0001f)
                    marker.rotation = Quaternion.LookRotation(toCamera, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
            }
        }
    }

    Vector3 Ground(Vector3 world)
    {
        Vector3 origin = world + Vector3.up * 6f;
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 30f, groundMask, QueryTriggerInteraction.Ignore);
        float bestDistance = float.MaxValue;
        Vector3 best = new Vector3(world.x, world.y + groundOffset, world.z);
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            var col = hits[i].collider;
            if (col == null) continue;
            if (follower != null && col.transform.root == follower.root) continue;
            if (col.transform.IsChildOf(transform)) continue;
            if (hits[i].distance < bestDistance)
            {
                bestDistance = hits[i].distance;
                best = hits[i].point;
                found = true;
            }
        }
        if (!found) return best;
        return best + Vector3.up * groundOffset;
    }

    void BuildRing()
    {
        const int segments = 40;
        ring.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * ringRadius, 0.02f, Mathf.Sin(angle) * ringRadius));
        }
        builtRadius = ringRadius;
    }

    void ApplyMaterial(Transform target)
    {
        if (target == null || runtimeMaterial == null) return;
        var renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = runtimeMaterial;
    }
}
