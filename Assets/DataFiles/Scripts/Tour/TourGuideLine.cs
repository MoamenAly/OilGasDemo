using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws a flowing arrow ribbon on the ground from the player to the current part.
/// The path curves through optional path points and follows the height of the floor.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TourGuideLine : MonoBehaviour
{
    [Header("Shape")]
    [SerializeField, Min(0.1f)] private float width = 1f;
    [SerializeField, Range(0.1f, 1f)] private float sampleSpacing = 0.25f;
    [SerializeField, Min(0f)] private float groundLift = 0.03f;

    [Header("Ground")]
    [SerializeField] private LayerMask groundMask = Physics.DefaultRaycastLayers;
    [Tooltip("Highest step the ribbon may climb between two samples.")]
    [SerializeField, Min(0.05f)] private float maxStep = 0.5f;

    [Header("Behaviour")]
    [Tooltip("Draw a new path when the player walks this far away from it.")]
    [SerializeField, Min(0.5f)] private float rebuildDistance = 3f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.6f;

    // Vertices across the ribbon; more than two keeps arrows straight-edged on curves.
    private const int Columns = 7;

    private static readonly int WidthId = Shader.PropertyToID("_Width");
    private static readonly int PathLengthId = Shader.PropertyToID("_PathLength");
    private static readonly int ProgressId = Shader.PropertyToID("_Progress");
    private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");

    private readonly List<Transform> waypoints = new List<Transform>();
    private readonly List<Vector3> controls = new List<Vector3>();
    private readonly List<Vector3> directions = new List<Vector3>();
    private readonly List<float> strengths = new List<float>();
    private readonly List<float> waypointDistances = new List<float>();
    private readonly List<Vector3> samples = new List<Vector3>();
    private readonly RaycastHit[] hits = new RaycastHit[24];

    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock block;
    private Mesh mesh;
    private Transform from;
    private Transform to;
    private float step;
    private float currentWidth = 1f;
    private TourPathStyle currentStyle = TourPathStyle.Curve;
    private float pathLength;
    private float progress;
    private float visibility;
    private bool showing;

    /// <summary>Points of the drawn path, on the ground.</summary>
    public IReadOnlyList<Vector3> PathSamples => samples;

    public bool IsShowing => showing;

    /// <summary>Width used when a part does not set its own.</summary>
    public float DefaultWidth => width;

    private void Awake()
    {
        Cache();
        if (!showing)
            meshRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        ReleaseMesh();
    }

    public void Show(Transform start, Transform end)
    {
        Show(start, end, null);
    }

    public void Show(Transform start, Transform end, IReadOnlyList<Transform> pathPoints)
    {
        Show(start, end, pathPoints, 0f);
    }

    /// <param name="widthOverride">Ribbon width in metres for this path; 0 or less uses the default width.</param>
    public void Show(Transform start, Transform end, IReadOnlyList<Transform> pathPoints, float widthOverride)
    {
        Show(start, end, pathPoints, widthOverride, TourPathStyle.Curve);
    }

    /// <param name="style">Curve bends smoothly through the points; Linear draws straight lines between them.</param>
    public void Show(Transform start, Transform end, IReadOnlyList<Transform> pathPoints, float widthOverride, TourPathStyle style)
    {
        Cache();
        currentWidth = widthOverride > 0f ? widthOverride : width;
        currentStyle = style;
        from = start;
        to = end;
        waypoints.Clear();
        if (pathPoints != null)
        {
            foreach (Transform point in pathPoints)
            {
                if (point != null)
                    waypoints.Add(point);
            }
        }

        showing = from != null && to != null;
        if (!showing)
            return;

        visibility = Application.isPlaying ? 0f : 1f;
        Rebuild();
        meshRenderer.enabled = true;
        Apply();
    }

    public void Hide()
    {
        showing = false;
        if (Application.isPlaying)
            return;

        Cache();
        visibility = 0f;
        meshRenderer.enabled = false;
        ReleaseMesh();
    }

    private void LateUpdate()
    {
        if (!showing && visibility <= 0f)
            return;

        visibility = Mathf.MoveTowards(visibility, showing ? 1f : 0f, Time.deltaTime / fadeDuration);
        if (!showing && visibility <= 0f)
        {
            meshRenderer.enabled = false;
            return;
        }

        if (showing && from != null && to != null)
            TrackPlayer();

        Apply();
    }

    private void TrackPlayer()
    {
        if (samples.Count < 2)
            return;

        // Search a window around the last position so a path that loops back never jumps ahead.
        int centre = Mathf.RoundToInt(progress / step);
        int first = Mathf.Clamp(centre - Mathf.CeilToInt(4f / step), 0, samples.Count - 1);
        int last = Mathf.Clamp(centre + Mathf.CeilToInt(8f / step), 0, samples.Count - 1);

        int nearest = first;
        float best = float.MaxValue;
        Vector3 position = from.position;
        for (int i = first; i <= last; i++)
        {
            float distance = FlatSqrDistance(samples[i], position);
            if (distance >= best)
                continue;

            best = distance;
            nearest = i;
        }

        if (best > rebuildDistance * rebuildDistance)
        {
            DropPassedWaypoints(nearest * step);
            Rebuild();
            return;
        }

        progress = Mathf.Lerp(progress, nearest * step, 1f - Mathf.Exp(-8f * Time.deltaTime));
    }

    private void DropPassedWaypoints(float distance)
    {
        int passed = 0;
        while (passed < waypointDistances.Count && waypointDistances[passed] <= distance + 1f)
            passed++;

        waypoints.RemoveRange(0, Mathf.Min(passed, waypoints.Count));
    }

    private void Rebuild()
    {
        progress = 0f;
        BuildSamples();
        BuildMesh();
    }

    private void BuildSamples()
    {
        CollectControls();

        // Dense curve first, then equal steps along it so arrows keep an even size.
        List<Vector3> dense = new List<Vector3> { controls[0] };
        List<float> controlDistances = new List<float>();
        float total = 0f;
        for (int i = 0; i < controls.Count - 1; i++)
        {
            Vector3 p1 = controls[i];
            Vector3 p2 = controls[i + 1];
            float length = Vector3.Distance(p1, p2);
            Vector3 m1 = directions[i] * (length * strengths[i]);
            Vector3 m2 = directions[i + 1] * (length * strengths[i + 1]);
            int divisions = Mathf.Max(8, Mathf.CeilToInt(length / 0.1f));
            for (int j = 1; j <= divisions; j++)
            {
                Vector3 point = Hermite(p1, m1, p2, m2, j / (float)divisions);
                total += FlatDistance(dense[dense.Count - 1], point);
                dense.Add(point);
            }

            controlDistances.Add(total);
        }

        waypointDistances.Clear();
        for (int i = 0; i < controlDistances.Count - 1; i++)
            waypointDistances.Add(controlDistances[i]);

        pathLength = total;
        int count = Mathf.Max(2, Mathf.RoundToInt(total / sampleSpacing) + 1);
        step = Mathf.Max(0.0001f, total / (count - 1));

        samples.Clear();
        samples.Add(dense[0]);
        float walked = 0f;
        for (int i = 1; i < dense.Count && samples.Count < count - 1; i++)
        {
            float segment = FlatDistance(dense[i - 1], dense[i]);
            while (segment > 0f && samples.Count < count - 1 && walked + segment >= samples.Count * step)
            {
                float t = (samples.Count * step - walked) / segment;
                samples.Add(Vector3.Lerp(dense[i - 1], dense[i], t));
            }

            walked += segment;
        }

        while (samples.Count < count)
            samples.Add(dense[dense.Count - 1]);

        DropToGround();
    }

    private void DropToGround()
    {
        int count = samples.Count;
        float[] ground = new float[count];
        float reference = samples[0].y;
        if (TryGround(samples[0], reference, out float startHeight))
            reference = startHeight;

        for (int i = 0; i < count; i++)
        {
            Vector3 side = SideAt(i) * (currentWidth * 0.5f);
            if (TryGround(samples[i], reference, out float height))
            {
                reference = height;
                if (TryGround(samples[i] - side, reference, out float left) && Mathf.Abs(left - height) < 0.25f)
                    reference = Mathf.Max(reference, left);
                if (TryGround(samples[i] + side, height, out float right) && Mathf.Abs(right - height) < 0.25f)
                    reference = Mathf.Max(reference, right);
            }

            ground[i] = reference;
        }

        // Round off kerbs, but never sink below the floor that was found.
        float[] smooth = (float[])ground.Clone();
        for (int pass = 0; pass < 3; pass++)
        {
            float previous = smooth[0];
            for (int i = 1; i < count - 1; i++)
            {
                float average = (previous + smooth[i] * 2f + smooth[i + 1]) * 0.25f;
                previous = smooth[i];
                smooth[i] = Mathf.Max(average, ground[i]);
            }
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 point = samples[i];
            point.y = smooth[i] + groundLift;
            samples[i] = point;
        }
    }

    // Points the curve passes through, and the direction it takes at each one.
    private void CollectControls()
    {
        controls.Clear();
        directions.Clear();
        strengths.Clear();

        controls.Add(from.position);
        directions.Add(Vector3.zero);
        strengths.Add(1f);
        foreach (Transform point in waypoints)
        {
            TourPathPoint settings = point.GetComponent<TourPathPoint>();
            Vector3 steer = settings != null ? settings.SteerDirection : Vector3.zero;
            controls.Add(point.position);
            directions.Add(steer);
            strengths.Add(steer != Vector3.zero ? settings.curveStrength : 1f);
        }

        controls.Add(to.position);
        directions.Add(Vector3.zero);
        strengths.Add(1f);

        int last = controls.Count - 1;
        if (currentStyle == TourPathStyle.Linear)
        {
            // No tangents: each segment becomes a straight line from point to point.
            for (int i = 0; i <= last; i++)
                strengths[i] = 0f;
        }

        for (int i = 0; i <= last; i++)
        {
            if (directions[i] != Vector3.zero)
                continue;

            Vector3 ahead = i < last ? Flat(controls[i + 1] - controls[i]) : Vector3.zero;
            Vector3 behind = i > 0 ? Flat(controls[i] - controls[i - 1]) : Vector3.zero;
            Vector3 direction = ahead + behind;
            directions[i] = direction.sqrMagnitude < 0.0001f ? (ahead != Vector3.zero ? ahead : behind) : direction.normalized;
        }
    }

    private bool TryGround(Vector3 position, float reference, out float height)
    {
        Vector3 origin = new Vector3(position.x, reference + maxStep + 1f, position.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, 8f, groundMask, QueryTriggerInteraction.Ignore);
        bool found = false;
        height = float.MinValue;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (hit.normal.y < 0.6f || hit.point.y > reference + maxStep || hit.point.y <= height)
                continue;
            if (from != null && hit.collider.transform.IsChildOf(from))
                continue;

            height = hit.point.y;
            found = true;
        }

        return found;
    }

    private Vector3 SideAt(int index)
    {
        Vector3 forward = samples[Mathf.Min(index + 1, samples.Count - 1)] - samples[Mathf.Max(index - 1, 0)];
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.000001f)
            forward = Vector3.forward;

        return Vector3.Cross(Vector3.up, forward.normalized);
    }

    private void BuildMesh()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "Tour Guide Ribbon", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
        }

        int count = samples.Count;
        Vector3[] vertices = new Vector3[count * Columns];
        Vector2[] uvs = new Vector2[count * Columns];
        int[] triangles = new int[(count - 1) * (Columns - 1) * 6];
        int t = 0;
        for (int i = 0; i < count; i++)
        {
            Vector3 side = SideAt(i) * currentWidth;
            for (int c = 0; c < Columns; c++)
            {
                float x = c / (Columns - 1f);
                int v = i * Columns + c;
                vertices[v] = transform.InverseTransformPoint(samples[i] + side * (x - 0.5f));
                uvs[v] = new Vector2(x, i * step);
                if (i == count - 1 || c == Columns - 1)
                    continue;

                triangles[t++] = v;
                triangles[t++] = v + Columns;
                triangles[t++] = v + 1;
                triangles[t++] = v + 1;
                triangles[t++] = v + Columns;
                triangles[t++] = v + Columns + 1;
            }
        }

        mesh.Clear();
        mesh.indexFormat = vertices.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        meshFilter.sharedMesh = mesh;
    }

    private void Apply()
    {
        if (block == null)
            block = new MaterialPropertyBlock();

        block.SetFloat(WidthId, currentWidth);
        block.SetFloat(PathLengthId, pathLength);
        block.SetFloat(ProgressId, progress);
        block.SetFloat(VisibilityId, Mathf.SmoothStep(0f, 1f, visibility));
        meshRenderer.SetPropertyBlock(block);
    }

    private void Cache()
    {
        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();
        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();
    }

    private void ReleaseMesh()
    {
        if (mesh == null)
            return;

        if (meshFilter != null)
            meshFilter.sharedMesh = null;
        if (Application.isPlaying)
            Destroy(mesh);
        else
            DestroyImmediate(mesh);
        mesh = null;
    }

    private static float FlatSqrDistance(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return x * x + z * z;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Mathf.Sqrt(FlatSqrDistance(a, b));
    }

    /// <summary>Cubic Hermite curve: passes through p1 and p2 leaving and arriving along m1 and m2.</summary>
    private static Vector3 Hermite(Vector3 p1, Vector3 m1, Vector3 p2, Vector3 m2, float t)
    {
        float t2 = t * t;
        float t3 = t2 * t;
        return (2f * t3 - 3f * t2 + 1f) * p1 + (t3 - 2f * t2 + t) * m1 + (-2f * t3 + 3f * t2) * p2 + (t3 - t2) * m2;
    }

    private static Vector3 Flat(Vector3 vector)
    {
        vector.y = 0f;
        return vector.sqrMagnitude < 0.000001f ? Vector3.zero : vector.normalized;
    }
}
