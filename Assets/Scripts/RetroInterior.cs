using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Acoustic ceiling tiles in the retro maze.</summary>
[DefaultExecutionOrder(100)]
public sealed class RetroInterior : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private Material ceiling;

    private void Start()
    {
        if (maze == null) return;
        var template = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cube = template.GetComponent<MeshFilter>().sharedMesh;
        Destroy(template);
        float w = (maze.width + 2) * 2f, d = (maze.height + 2) * 2f;
        var roof = new GameObject("Tiled ceiling");
        roof.transform.SetParent(transform, false);
        roof.transform.position = new Vector3(w / 2 - 1, 4.12f, d / 2 - 1);
        roof.transform.localScale = new Vector3(w + 1, .2f, d + 1);
        roof.AddComponent<MeshFilter>().sharedMesh = cube;
        var renderer = roof.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = ceiling;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
}
