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
    [Range(0.02f, 1f)] public float width = 0.13f;
    [Tooltip("How wide each bend is when the path has 3 or more points. Two points stay a straight line.")]
    public float curveRadius = 0.8f;
    public float flowSpeed = 1.6f;
    public float groundOffset = 0.1f;
    public float ringRadius = 0.85f;
    public float bobHeight = 0.28f;
    public float bobSpeed = 2.2f;
    public Color color = new Color(0.1f, 0.88f, 0.98f, 0.95f);
    public LayerMask groundMask = ~0;

    Transform destination;
    Transform[] via;
    Vector3 startPoint;
    bool visible;
    Material runtimeMaterial;
    float builtRadius = -1f;

    readonly List<Vector3> anchors = new List<Vector3>(8);
    readonly List<Vector3> points = new List<Vector3>(96);
    readonly List<Vector3> dense = new List<Vector3>(128);
    static readonly RaycastHit[] hits = new RaycastHit[24];
    Mesh ribbonMesh;
    MeshRenderer ribbonRenderer;

    void Awake()
    {
        var shader = Shader.Find("SimulXR/Guide Arrow");
        if (shader != null)
            runtimeMaterial = new Material(shader);
        else if (arrowMaterial != null)
            runtimeMaterial = new Material(arrowMaterial);

        if (runtimeMaterial != null)
        {
            ApplyMaterialValues();
            if (path != null) path.sharedMaterial = runtimeMaterial;
            if (ring != null) ring.sharedMaterial = runtimeMaterial;
            ApplyMaterial(arrowHead);
            ApplyMaterial(marker);
        }

        if (Mathf.Approximately(width, 0.16f) || Mathf.Approximately(width, 0.045f) || Mathf.Approximately(width, 0.09f))
            width = 0.13f;
        if (groundOffset < 0.08f || groundOffset > 0.16f)
            groundOffset = 0.1f;

        ApplyStyle();
        Hide();
    }

    void OnDestroy()
    {
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
        if (ribbonMesh != null)
            Destroy(ribbonMesh);
    }

    void OnValidate()
    {
        width = Mathf.Max(0.02f, width);
        curveRadius = Mathf.Max(0.05f, curveRadius);
        ringRadius = Mathf.Max(0.1f, ringRadius);
        ApplyStyle();
    }

    public void ApplyStyle()
    {
        if (path != null)
        {
            path.widthMultiplier = width;
            path.textureMode = LineTextureMode.Stretch;
            path.useWorldSpace = true;
            path.alignment = LineAlignment.TransformZ;
            path.numCornerVertices = 4;
            path.numCapVertices = 2;
            path.loop = false;
            path.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            path.receiveShadows = false;
            path.startColor = Color.white;
            path.endColor = Color.white;
            path.transform.rotation = Quaternion.identity;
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

        ApplyMaterialValues();
    }

    void ApplyMaterialValues()
    {
        var mat = runtimeMaterial != null ? runtimeMaterial : arrowMaterial;
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_GlowColor"))
            mat.SetColor("_GlowColor", Color.Lerp(color, Color.white, 0.45f));
        if (mat.HasProperty("_Lift"))
            mat.SetFloat("_Lift", 0.04f);
        if (mat.HasProperty("_FlowSpeed"))
            mat.SetFloat("_FlowSpeed", flowSpeed);
        if (mat.HasProperty("_DashScale"))
            mat.SetFloat("_DashScale", 1.8f);
        if (mat.HasProperty("_Cull"))
            mat.SetFloat("_Cull", 0f);
    }

    public void Show(Transform from, Transform target, Transform[] waypoints)
    {
        destination = target;
        via = waypoints;
        visible = from != null && target != null;
        if (visible)
            startPoint = Ground(from.position);
        SetVisible(visible);
    }

    public void Hide()
    {
        visible = false;
        SetVisible(false);
    }

    void SetVisible(bool value)
    {
        if (path != null)
        {
            path.gameObject.SetActive(value);
            path.enabled = false;
            EnsureRibbon();
            if (ribbonRenderer != null)
                ribbonRenderer.enabled = value;
        }
        if (arrowHead != null) arrowHead.gameObject.SetActive(false);
        if (ring != null) ring.enabled = value;
        if (marker != null) marker.gameObject.SetActive(value);
    }

    void LateUpdate()
    {
        if (!visible || destination == null || path == null) return;

        anchors.Clear();
        anchors.Add(Ground(startPoint));
        if (via != null)
        {
            foreach (var waypoint in via)
            {
                if (waypoint != null)
                    anchors.Add(Ground(waypoint.position));
            }
        }
        anchors.Add(Ground(destination.position));
        if (anchors.Count < 2) return;

        Sample(anchors, points, curveRadius);
        Densify(points, dense, 0.28f);
        for (int i = 0; i < dense.Count; i++)
            dense[i] = Ground(dense[i]);
        if (dense.Count < 2) return;

        EnsureRibbon();
        BuildRibbon(dense, width * 0.5f);
        ApplyMaterialValues();

        if (ring != null)
        {
            ring.transform.position = destination.position;
            ring.transform.rotation = Quaternion.identity;
        }

        if (marker != null)
        {
            float bob = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            marker.position = destination.position + Vector3.up * (1.35f + bob);
            Camera cam = Camera.main;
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
        Vector3 origin = new Vector3(world.x, world.y + 12f, world.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 30f, groundMask, QueryTriggerInteraction.Ignore);
        float aboveGap = float.MaxValue;
        float belowGap = float.MaxValue;
        Vector3 abovePoint = world;
        Vector3 belowPoint = world;
        Vector3 aboveNormal = Vector3.up;
        Vector3 belowNormal = Vector3.up;
        bool above = false;
        bool below = false;
        for (int i = 0; i < count; i++)
        {
            var col = hits[i].collider;
            if (col == null) continue;
            if (col.transform.IsChildOf(transform)) continue;

            float y = hits[i].point.y;
            if (y >= world.y - 0.02f)
            {
                float gap = y - world.y;
                if (gap >= aboveGap) continue;
                aboveGap = gap;
                abovePoint = hits[i].point;
                aboveNormal = hits[i].normal;
                above = true;
            }
            else
            {
                float gap = world.y - y;
                if (gap >= belowGap) continue;
                belowGap = gap;
                belowPoint = hits[i].point;
                belowNormal = hits[i].normal;
                below = true;
            }
        }

        Vector3 point = world;
        Vector3 normal = Vector3.up;
        if (above && aboveGap <= 0.45f)
        {
            point = abovePoint;
            normal = aboveNormal;
        }
        else if (below)
        {
            point = belowPoint;
            normal = belowNormal;
        }
        else if (above)
        {
            point = abovePoint;
            normal = aboveNormal;
        }

        if (normal.sqrMagnitude < 0.01f)
            normal = Vector3.up;
        return point + Vector3.up * Mathf.Max(0.08f, groundOffset);
    }

    void EnsureRibbon()
    {
        if (path == null) return;
        if (ribbonMesh == null)
        {
            ribbonMesh = new Mesh { name = "GuideRibbon" };
            ribbonMesh.MarkDynamic();
        }

        var filter = path.GetComponent<MeshFilter>();
        if (filter == null)
            filter = path.gameObject.AddComponent<MeshFilter>();
        filter.sharedMesh = ribbonMesh;

        if (ribbonRenderer == null)
            ribbonRenderer = path.GetComponent<MeshRenderer>();
        if (ribbonRenderer == null)
            ribbonRenderer = path.gameObject.AddComponent<MeshRenderer>();
        ribbonRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ribbonRenderer.receiveShadows = false;
        if (runtimeMaterial != null)
            ribbonRenderer.sharedMaterial = runtimeMaterial;
        else if (arrowMaterial != null)
            ribbonRenderer.sharedMaterial = arrowMaterial;
    }

    void BuildRibbon(List<Vector3> pts, float halfWidth)
    {
        if (ribbonMesh == null || path == null || pts.Count < 2) return;

        float length = 0f;
        for (int i = 1; i < pts.Count; i++)
            length += Vector3.Distance(pts[i - 1], pts[i]);
        if (length < 0.05f) return;

        float headLen = Mathf.Clamp(Mathf.Max(0.42f, halfWidth * 6f), 0.32f, length * 0.35f);
        int n = pts.Count;
        var verts = new Vector3[n * 2];
        var uvs = new Vector2[n * 2];
        var tris = new int[(n - 1) * 12];

        float travelled = 0f;
        for (int i = 0; i < n; i++)
        {
            if (i > 0)
                travelled += Vector3.Distance(pts[i - 1], pts[i]);

            Vector3 forward = i == 0 ? pts[1] - pts[0] : i == n - 1 ? pts[i] - pts[i - 1] : pts[i + 1] - pts[i - 1];
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();

            float remain = length - travelled;
            float localWidth = halfWidth;
            if (remain < headLen)
            {
                float k = 1f - remain / headLen;
                if (k < 0.55f)
                    localWidth = Mathf.Lerp(halfWidth, halfWidth * 2.35f, k / 0.55f);
                else
                    localWidth = Mathf.Lerp(halfWidth * 2.35f, 0.002f, (k - 0.55f) / 0.45f);
            }

            Vector3 side = Vector3.Cross(Vector3.up, forward) * localWidth;
            Vector3 lifted = pts[i] + Vector3.up * 0.02f;
            verts[i * 2] = path.transform.InverseTransformPoint(lifted - side);
            verts[i * 2 + 1] = path.transform.InverseTransformPoint(lifted + side);
            float v = travelled;
            uvs[i * 2] = new Vector2(0f, v);
            uvs[i * 2 + 1] = new Vector2(1f, v);
        }

        int t = 0;
        for (int i = 0; i < n - 1; i++)
        {
            int a = i * 2;
            int b = a + 1;
            int c = a + 2;
            int d = a + 3;
            tris[t++] = a; tris[t++] = c; tris[t++] = b;
            tris[t++] = b; tris[t++] = c; tris[t++] = d;
            tris[t++] = a; tris[t++] = b; tris[t++] = c;
            tris[t++] = b; tris[t++] = d; tris[t++] = c;
        }

        ribbonMesh.Clear();
        ribbonMesh.vertices = verts;
        ribbonMesh.uv = uvs;
        ribbonMesh.triangles = tris;
        ribbonMesh.RecalculateNormals();
        ribbonMesh.RecalculateBounds();
    }

    static void Densify(List<Vector3> source, List<Vector3> output, float spacing)
    {
        output.Clear();
        if (source == null || source.Count == 0) return;
        output.Add(source[0]);
        spacing = Mathf.Max(0.08f, spacing);
        for (int i = 1; i < source.Count; i++)
        {
            Vector3 a = source[i - 1];
            Vector3 b = source[i];
            float span = Vector3.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(span / spacing));
            for (int s = 1; s <= steps; s++)
                output.Add(Vector3.Lerp(a, b, s / (float)steps));
        }
    }

    public static void Sample(IList<Vector3> anchors, List<Vector3> output)
    {
        Sample(anchors, output, 0.8f);
    }

    public static void Sample(IList<Vector3> anchors, List<Vector3> output, float radius)
    {
        output.Clear();
        if (anchors == null || anchors.Count < 2) return;

        if (anchors.Count == 2)
        {
            output.Add(anchors[0]);
            output.Add(anchors[1]);
            return;
        }

        radius = Mathf.Max(0.05f, radius);
        output.Add(anchors[0]);
        for (int i = 1; i < anchors.Count - 1; i++)
        {
            Vector3 corner = anchors[i];
            Vector3 next = anchors[i + 1];
            Vector3 from = output[output.Count - 1];
            Vector3 inVec = corner - from;
            Vector3 outVec = next - corner;
            float inLen = inVec.magnitude;
            float outLen = outVec.magnitude;
            if (inLen < 0.05f || outLen < 0.05f)
            {
                output.Add(corner);
                continue;
            }

            Vector3 inDir = inVec / inLen;
            Vector3 outDir = outVec / outLen;
            if (Vector3.Dot(inDir, outDir) > 0.995f)
            {
                output.Add(corner);
                continue;
            }

            float trim = Mathf.Min(radius, inLen * 0.45f, outLen * 0.45f);
            Vector3 start = corner - inDir * trim;
            Vector3 leave = corner + outDir * trim;
            const int steps = 16;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                output.Add(Quadratic(start, corner, leave, t));
            }
        }
        output.Add(anchors[anchors.Count - 1]);
    }

    static Vector3 Quadratic(Vector3 a, Vector3 control, Vector3 b, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * control + t * t * b;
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
