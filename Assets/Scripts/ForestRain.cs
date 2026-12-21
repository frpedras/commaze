using UnityEngine;

/// <summary>Light windblown rain and brief ground ripples around the Forest camera.</summary>
public sealed class ForestRain : MonoBehaviour
{
    [SerializeField] private Shader rainShader;
    [SerializeField, Min(0f)] private float dropsPerSecond = 650f;
    [SerializeField, Min(0f)] private float ripplesPerSecond = 20f;
    private Camera target;
    private Material streakMaterial, rippleMaterial;
    private Mesh rippleMesh;
    private ParticleSystem rain, ripples;

    private void LateUpdate()
    {
        if (target == null) target = Camera.main;
        if (target == null) return;
        Vector3 p = target.transform.position;
        transform.position = new Vector3(p.x, 0f, p.z);
        if (rain == null && rainShader != null) CreateWeather();
    }

    private ParticleSystem CreateSystem(string label, Vector3 position)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = position;
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return system;
    }

    private void CreateWeather()
    {
        streakMaterial = new Material(rainShader) { name = "Forest rain streaks" };
        rippleMaterial = new Material(rainShader) { name = "Forest rain ripples" };
        rippleMaterial.SetFloat("_Ring", 1f);

        rain = CreateSystem("Rain streaks", new Vector3(0, 7f, 0));
        var main = rain.main;
        main.duration = 1.2f;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.78f, .92f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(.018f, .032f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(.72f, .82f, .77f, .22f), new Color(.86f, .91f, .83f, .42f));
        main.maxParticles = 1600;
        var emission = rain.emission;
        emission.rateOverTime = dropsPerSecond;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(20f, .2f, 20f);
        var velocity = rain.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = 1.1f;
        velocity.y = -9f;
        velocity.z = .3f;
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = streakMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 4f;
        renderer.velocityScale = .035f;
        renderer.minParticleSize = .0001f;
        renderer.maxParticleSize = .5f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        rain.Simulate(1f, true, true, true);
        rain.Play();

        ripples = CreateSystem("Ground ripples", new Vector3(0, .085f, 0));
        main = ripples.main;
        main.duration = 1f;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.45f, .8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(.10f, .24f);
        main.startColor = new Color(.72f, .80f, .67f, .35f);
        main.maxParticles = 150;
        emission = ripples.emission;
        emission.rateOverTime = ripplesPerSecond;
        shape = ripples.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(16f, .01f, 16f);
        var size = ripples.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .18f, 1f, 1f));
        var color = ripples.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .16f), new GradientAlphaKey(0f, 1f) });
        color.color = new ParticleSystem.MinMaxGradient(gradient);
        rippleMesh = new Mesh { name = "Forest ripple plane" };
        rippleMesh.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
            new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) };
        rippleMesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
        rippleMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        rippleMesh.RecalculateBounds();
        renderer = ripples.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.alignment = ParticleSystemRenderSpace.World;
        renderer.mesh = rippleMesh;
        renderer.sharedMaterial = rippleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        ripples.Simulate(.8f, true, true, true);
        ripples.Play();
    }

    private void OnDestroy()
    {
        if (streakMaterial != null) Destroy(streakMaterial);
        if (rippleMaterial != null) Destroy(rippleMaterial);
        if (rippleMesh != null) Destroy(rippleMesh);
    }
}
