using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Stone ceilings and narrow shafts of sunlight in the pyramid.</summary>
[DefaultExecutionOrder(100)]
public sealed class PyramidInterior : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private Material stone, gold, aperture, sunbeam;
    [SerializeField] private Shader dustShader;
    private Mesh cube, shaft;
    private Material dust;

    private void Start()
    {
        if (maze == null) return;
        var template = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube = template.GetComponent<MeshFilter>().sharedMesh;
        Destroy(template);
        float w = (maze.width + 2) * 2f, d = (maze.height + 2) * 2f;
        Piece("Limestone ceiling", cube, stone, new Vector3(w / 2 - 1, 4.12f, d / 2 - 1), new Vector3(w + 1, .22f, d + 1));
        for (float x = 4; x < w - 2; x += 8)
            Piece("Ceiling course", cube, stone, new Vector3(x, 3.98f, d / 2 - 1), new Vector3(.20f, .16f, d));
        shaft = MakeShaft();
        if (dustShader != null) dust = new Material(dustShader);
        for (int x = 2; x < maze.width; x += 4)
        for (int z = 2; z < maze.height; z += 4)
        {
            int gx = x, gz = z;
            bool found = false;
            for (int dx = -1; dx <= 1 && !found; dx++)
            for (int dz = -1; dz <= 1 && !found; dz++)
                if (maze.IsOpenCell(x + dx, z + dz)) { gx = x + dx; gz = z + dz; found = true; }
            if (!found) continue;
            float px = gx * 2f, pz = gz * 2f;
            Piece("Aperture surround", cube, gold, new Vector3(px, 3.98f, pz), new Vector3(.67f, .08f, .67f));
            Piece("Sunlit opening", cube, aperture, new Vector3(px, 3.925f, pz), new Vector3(.44f, .04f, .44f));
            Piece("Sunbeam", shaft, sunbeam, new Vector3(px, .03f, pz), Vector3.one);
            var light = new GameObject("Sunlight").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = new Vector3(px, 3.7f, pz);
            light.type = LightType.Point;
            light.color = new Color(1f, .70f, .37f);
            light.range = 5f;
            light.intensity = 1.25f;
            if (dust != null) CreateDust(new Vector3(px, 2f, pz));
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

    private static Mesh MakeShaft()
    {
        const int sides = 24;
        var vertices = new Vector3[(sides + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[sides * 6];
        for (int i = 0; i <= sides; i++)
        {
            float a = i * Mathf.PI * 2 / sides;
            Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            vertices[i * 2] = radial * .70f + new Vector3(.22f, 0, .12f);
            vertices[i * 2 + 1] = radial * .19f + Vector3.up * 3.88f;
            uv[i * 2] = new Vector2((float)i / sides, 0);
            uv[i * 2 + 1] = new Vector2((float)i / sides, 1);
            if (i == sides) continue;
            int k = i * 6, v = i * 2;
            triangles[k] = v; triangles[k+1] = v+1; triangles[k+2] = v+2;
            triangles[k+3] = v+2; triangles[k+4] = v+1; triangles[k+5] = v+3;
        }
        var mesh = new Mesh { name = "Sunlight shaft", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    private void CreateDust(Vector3 position)
    {
        var go = new GameObject("Sunlit dust");
        go.transform.SetParent(transform, false);
        go.transform.position = position;
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6, 10);
        main.startSpeed = .04f;
        main.startSize = new ParticleSystem.MinMaxCurve(.014f, .045f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .69f, .30f, .35f), new Color(1, .89f, .56f, .65f));
        main.maxParticles = 80;
        var emission = particles.emission;
        emission.rateOverTime = 5;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(.6f, 3.5f, .6f);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = dust;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particles.Simulate(8, true, true, true);
        particles.Play();
    }

    private void OnDestroy()
    {
        if (dust != null) Destroy(dust);
        if (shaft != null) Destroy(shaft);
    }
}
