using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Ceiling and hanging lamps for the enclosed library.</summary>
[DefaultExecutionOrder(100)]
public sealed class LibraryInterior : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private Material ceiling, brass, lamp;
    [SerializeField] private Shader moteShader;
    private Mesh cube, sphere;
    private Material moteMaterial;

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
        Piece("Timber ceiling", cube, ceiling, new Vector3(w / 2f - 1, 4.65f, d / 2f - 1),
            new Vector3(w + 1, .22f, d + 1));
        for (float x = 4; x < w - 2; x += 8)
        {
            Piece("Ceiling beam", cube, ceiling, new Vector3(x, 4.46f, d / 2f - 1), new Vector3(.18f, .17f, d));
            for (float z = 4; z < d - 2; z += 8)
            {
                // Place each pendant above a passage instead of inside a bookcase.
                int gx = Mathf.RoundToInt(x / 2f), gz = Mathf.RoundToInt(z / 2f);
                bool found = false;
                for (int dx = -1; dx <= 1 && !found; dx++)
                for (int dz = -1; dz <= 1 && !found; dz++)
                    if (maze.IsOpenCell(gx + dx, gz + dz))
                    {
                        gx += dx; gz += dz; found = true;
                    }
                if (!found) continue;
                float px = gx * 2f, pz = gz * 2f;
                Piece("Pendant stem", cube, brass, new Vector3(px, 4.19f, pz), new Vector3(.035f, .55f, .035f));
                Piece("Lamp crown", cube, brass, new Vector3(px, 3.94f, pz), new Vector3(.46f, .065f, .46f));
                Piece("Amber glass", sphere, lamp, new Vector3(px, 3.77f, pz), new Vector3(.35f, .32f, .35f));
                Piece("Lamp base", cube, brass, new Vector3(px, 3.61f, pz), new Vector3(.24f, .045f, .24f));
                var light = new GameObject("Lamplight").AddComponent<Light>();
                light.transform.SetParent(transform, false);
                light.transform.position = new Vector3(px, 3.5f, pz);
                light.type = LightType.Point;
                light.color = new Color(1f, .69f, .36f);
                light.range = 5.5f;
                light.intensity = 1.3f;
            }
        }
        CreateMotes(w, d);
    }

    private void CreateMotes(float width, float depth)
    {
        if (moteShader == null) return;
        var go = new GameObject("Floating golden dust");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(width / 2f - 1, 2.2f, depth / 2f - 1);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = true;
        main.duration = 12;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(8, 14);
        main.startSpeed = .025f;
        main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .61f, .22f, .45f), new Color(1, .87f, .48f, .7f));
        main.maxParticles = 500;
        var emission = particles.emission;
        emission.rateOverTime = 24;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, 3.7f, depth);
        var noise = particles.noise;
        noise.enabled = true;
        noise.strength = .12f;
        noise.frequency = .35f;
        moteMaterial = new Material(moteShader);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = moteMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        particles.Simulate(12, true, true, true);
        particles.Play();
    }

    private void OnDestroy() { if (moteMaterial != null) Destroy(moteMaterial); }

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
