using UnityEngine;

/// <summary>
/// Draws a straight line (using a LineRenderer on this same GameObject)
/// between two points every frame:
///  - pointA: a stable/fixed reference (e.g. the rotation axis / center)
///  - pointB: a point that is a CHILD of the ring, so as the ring scales
///            in/out (bigger/smaller radius), this point moves with it
///            automatically and the line updates to match.
///
/// No need to manually update anything else - just make sure pointB
/// is parented under your ring/trail object at the correct local offset.
/// </summary>
public class RadiusLineRenderer : MonoBehaviour
{
    [Header("Line Endpoints")]
    [Tooltip("Fixed/stable point - e.g. the center of rotation")]
    public Transform pointA;

    [Tooltip("Point that is a child of the ring - moves/scales automatically with it")]
    public Transform pointB;

    [Header("Line Appearance")]
    public float startWidth = 0.02f;
    public float endWidth = 0.05f;
    public Color startColor = new Color(1f, 0f, 0f, 1f);
    public Color endColor = new Color(1f, 0f, 0f, 1f);
    [Tooltip("Leave empty to auto-create a default Sprites/Default material")]
    public Material lineMaterial;

    private LineRenderer lineRenderer;

    private void Awake()
    {
        // Auto-attach a LineRenderer if one isn't already on this GameObject
        lineRenderer = gameObject.GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        // Basic LineRenderer setup
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.startWidth = startWidth;
        lineRenderer.endWidth = endWidth;
        lineRenderer.startColor = startColor;
        lineRenderer.endColor = endColor;
        lineRenderer.material = lineMaterial != null ? lineMaterial : new Material(Shader.Find("Sprites/Default"));
    }

    private void LateUpdate()
    {
        if (pointA == null || pointB == null || lineRenderer == null) return;

        lineRenderer.SetPosition(0, pointA.position);
        lineRenderer.SetPosition(1, pointB.position);
    }
}