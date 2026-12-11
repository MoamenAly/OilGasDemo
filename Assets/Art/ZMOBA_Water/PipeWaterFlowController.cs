using UnityEngine;

/// <summary>
/// Controls flow animation and fill height for one water mesh or a hierarchy
/// of water-mesh renderers. Add this component to the root of the WATER mesh
/// hierarchy (not to the outer pipe renderer).
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class PipeWaterFlowController : MonoBehaviour
{
    public enum FlowUVAxis { U, V }
    public enum LevelReference { WorldY, LocalY }

    [Header("Target Water Meshes")]
    [Tooltip("Assign the water Renderer(s). Leave empty to automatically find all child Renderers, including this object.")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("Flow")]
    [Tooltip("Positive = forward; negative = reverse; zero = stopped.")]
    [Range(-1f, 1f)]
    [SerializeField] private float flowDirection = 1f;

    [Tooltip("Movement speed of the water details.")]
    [Range(0f, 5f)]
    [SerializeField] private float flowSpeed = 0.75f;

    [Tooltip("Select the UV channel that runs along the pipe length.")]
    [SerializeField] private FlowUVAxis flowAxis = FlowUVAxis.V;

    [Header("Water Level")]
    [Tooltip("0 = hide water; 1 = show the complete water mesh. Intermediate values clip the mesh at the selected height.")]
    [Range(0f, 1f)]
    [SerializeField] private float waterLevel = 1f;

    [Tooltip("World Y makes a gravity-horizontal cut. Local Y uses each water mesh object's local vertical axis.")]
    [SerializeField] private LevelReference levelReference = LevelReference.WorldY;

    [Header("Surface")]
    [Range(0f, 1f)]
    [SerializeField] private float waveStrength = 0.45f;

    private MaterialPropertyBlock block;
    private bool warnedNoRenderer;

    private static readonly int FlowDirectionId = Shader.PropertyToID("_FlowDirection");
    private static readonly int FlowSpeedId = Shader.PropertyToID("_FlowSpeed");
    private static readonly int FlowUVId = Shader.PropertyToID("_FlowUV");
    private static readonly int WavesStrengthId = Shader.PropertyToID("_Wavesstrength");
    private static readonly int WaterLevelId = Shader.PropertyToID("_WaterLevel");
    private static readonly int LevelEnabledId = Shader.PropertyToID("_LevelEnabled");
    private static readonly int LevelMinHeightId = Shader.PropertyToID("_LevelMinHeight");
    private static readonly int LevelMaxHeightId = Shader.PropertyToID("_LevelMaxHeight");
    private static readonly int LevelSpaceId = Shader.PropertyToID("_LevelSpace");

    private void Reset()
    {
        FindTargetRenderers();
        ApplySettings();
    }

    private void OnEnable()
    {
        if (block == null) block = new MaterialPropertyBlock();
        FindTargetRenderers();
        ApplySettings();
    }

    private void OnValidate()
    {
        flowDirection = Mathf.Clamp(flowDirection, -1f, 1f);
        flowSpeed = Mathf.Clamp(flowSpeed, 0f, 5f);
        waterLevel = Mathf.Clamp01(waterLevel);
        waveStrength = Mathf.Clamp01(waveStrength);
        FindTargetRenderers();
        ApplySettings();
    }

    private void OnTransformChildrenChanged()
    {
        FindTargetRenderers();
        ApplySettings();
    }

    private void Update()
    {
        // Also refresh bounds while objects move in Edit Mode or Play Mode.
        ApplySettings();
    }

    private void FindTargetRenderers()
    {
        if (targetRenderers != null && targetRenderers.Length > 0)
        {
            // Remove missing references, but keep manually assigned targets.
            int valid = 0;
            for (int i = 0; i < targetRenderers.Length; i++)
                if (targetRenderers[i] != null) valid++;

            if (valid == targetRenderers.Length) return;
        }

        targetRenderers = GetComponentsInChildren<Renderer>(true);
    }

    public void ApplySettings()
    {
        if (block == null) block = new MaterialPropertyBlock();
        if (targetRenderers == null || targetRenderers.Length == 0)
            FindTargetRenderers();

        bool hasAny = false;
        Bounds combinedWorldBounds = new Bounds();
        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer r = targetRenderers[i];
            if (r == null) continue;
            if (!hasAny)
            {
                combinedWorldBounds = r.bounds;
                hasAny = true;
            }
            else combinedWorldBounds.Encapsulate(r.bounds);
        }

        if (!hasAny)
        {
            if (!warnedNoRenderer)
            {
                Debug.LogWarning("PipeWaterFlowController: No water Renderer found. Assign the water mesh Renderer(s) or place this component on their parent.", this);
                warnedNoRenderer = true;
            }
            return;
        }
        warnedNoRenderer = false;

        Vector4 uvAxis = flowAxis == FlowUVAxis.U
            ? new Vector4(1f, 0f, 0f, 0f)
            : new Vector4(0f, 1f, 0f, 0f);

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer r = targetRenderers[i];
            if (r == null) continue;

            r.GetPropertyBlock(block);
            block.SetFloat(FlowDirectionId, flowDirection);
            block.SetFloat(FlowSpeedId, flowSpeed);
            block.SetVector(FlowUVId, uvAxis);
            block.SetFloat(WavesStrengthId, waveStrength);
            block.SetFloat(WaterLevelId, waterLevel);
            block.SetFloat(LevelEnabledId, 1f);

            if (levelReference == LevelReference.WorldY)
            {
                block.SetFloat(LevelMinHeightId, combinedWorldBounds.min.y);
                block.SetFloat(LevelMaxHeightId, Mathf.Max(combinedWorldBounds.max.y, combinedWorldBounds.min.y + 0.0001f));
                block.SetFloat(LevelSpaceId, 0f);
            }
            else
            {
                Bounds localBounds = GetLocalBounds(r);
                block.SetFloat(LevelMinHeightId, localBounds.min.y);
                block.SetFloat(LevelMaxHeightId, Mathf.Max(localBounds.max.y, localBounds.min.y + 0.0001f));
                block.SetFloat(LevelSpaceId, 1f);
            }

            r.SetPropertyBlock(block);
        }
    }

    private static Bounds GetLocalBounds(Renderer r)
    {
        SkinnedMeshRenderer skinned = r as SkinnedMeshRenderer;
        if (skinned != null) return skinned.localBounds;

        MeshFilter filter = r.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null) return filter.sharedMesh.bounds;

        // Fallback for unusual Renderer types: transform its world-bounds corners.
        Bounds world = r.bounds;
        Vector3 min = new Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
        Vector3 max = new Vector3(float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity);
        Vector3 c = world.center;
        Vector3 e = world.extents;
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            Vector3 corner = c + Vector3.Scale(e, new Vector3(x, y, z));
            Vector3 local = r.transform.InverseTransformPoint(corner);
            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }
        return new Bounds((min + max) * 0.5f, max - min);
    }
}
