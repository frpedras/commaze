using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Ceiling, pendant lamps and warm pools of light inside the café.</summary>
[DefaultExecutionOrder(100)]
public sealed class CafeInterior : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private Material ceiling, brass, lamp;
    private Mesh cube, sphere;

    private void Start()
    {
        if (maze == null) return;
        var template = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube = template.GetComponent<MeshFilter>().sharedMesh;
        Destroy(template);
        template = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere = template.GetComponent<MeshFilter>().sharedMesh;
        Destroy(template);
        float w = (maze.width + 2) * 2f, d = (maze.height + 2) * 2f;
        Piece("Café ceiling", cube, ceiling, new Vector3(w / 2f - 1, 4.12f, d / 2f - 1), new Vector3(w + 1, .2f, d + 1));
        for (float x = 4; x < w - 2; x += 8)
        {
            Piece("Ceiling beam", cube, ceiling, new Vector3(x, 3.98f, d / 2f - 1), new Vector3(.16f, .16f, d));
            for (float z = 4; z < d - 2; z += 8)
            {
                int gx = Mathf.RoundToInt(x / 2f), gz = Mathf.RoundToInt(z / 2f);
                bool found = false;
                for (int dx = -1; dx <= 1 && !found; dx++)
                for (int dz = -1; dz <= 1 && !found; dz++)
                    if (maze.IsOpenCell(gx + dx, gz + dz)) { gx += dx; gz += dz; found = true; }
                if (!found) continue;
                float px = gx * 2f, pz = gz * 2f;
                Piece("Pendant stem", cube, brass, new Vector3(px, 3.73f, pz), new Vector3(.035f, .43f, .035f));
                Piece("Brass shade", sphere, brass, new Vector3(px, 3.50f, pz), new Vector3(.52f, .19f, .52f));
                Piece("Warm lamp", sphere, lamp, new Vector3(px, 3.39f, pz), new Vector3(.32f, .18f, .32f));
                var light = new GameObject("Café lamplight").AddComponent<Light>();
                light.transform.SetParent(transform, false);
                light.transform.position = new Vector3(px, 3.27f, pz);
                light.type = LightType.Point;
                light.color = new Color(1f, .69f, .37f);
                light.range = 5.5f;
                light.intensity = 1.3f;
            }
        }
    }

    private void Piece(string label, Mesh mesh, Material material, Vector3 position, Vector3 scale)
    {
        if (mesh == null || material == null) return;
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }
}
