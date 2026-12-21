using UnityEngine;

/// <summary>Windblown rain, ground ripples and splash droplets around the Forest camera.</summary>
public sealed class ForestRain : MonoBehaviour
{
    [SerializeField] private Shader rainShader;
    [SerializeField, Min(0f)] private float dropsPerSecond = 1500f;
    [SerializeField, Min(0f)] private float ripplesPerSecond = 180f;
    [SerializeField, Range(1, 8)] private int splashDropsPerImpact = 4;
    [SerializeField, Min(.5f)] private float impactRadius = 5f;
    private Camera target;
    private Transform impactCenter;
    private Material streakMaterial, rippleMaterial, splashMaterial;
    private Mesh rippleMesh;
    private ParticleSystem rain, ripples, splashes;
    private readonly System.Random random = new System.Random();
    private float impactAccumulator;

    private void LateUpdate()
    {
        if (target == null)
        {
            target = Camera.main;
            if (target != null)
            {
                PlayerController player = target.GetComponentInParent<PlayerController>();
                impactCenter = player != null ? player.transform : target.transform;
            }
        }
        if (target == null) return;
        Vector3 p = target.transform.position;
        transform.position = new Vector3(p.x, 0f, p.z);
        if (rain == null && rainShader != null) CreateWeather();
        if (splashes != null)
        {
            Vector3 center = impactCenter != null ? impactCenter.position : p;
            SetImpactRange(rippleMaterial, center);
            SetImpactRange(splashMaterial, center);
            EmitImpacts(center);
        }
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
        splashMaterial = new Material(rainShader) { name = "Forest splash droplets" };
        splashMaterial.SetFloat("_Splash", 1f);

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
        main.maxParticles = 3200;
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
        main.maxParticles = 300;
        emission = ripples.emission;
        emission.enabled = false;
        shape = ripples.shape;
        shape.enabled = false;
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
        ripples.Play();

        splashes = CreateSystem("Rain impact droplets", Vector3.zero);
        main = splashes.main;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startSpeed = 0f;
        main.gravityModifier = .65f;
        main.startColor = new Color(.75f, .84f, .77f, .68f);
        main.maxParticles = 1500;
        emission = splashes.emission;
        emission.enabled = false;
        shape = splashes.shape;
        shape.enabled = false;
        color = splashes.colorOverLifetime;
        color.enabled = true;
        color.color = new ParticleSystem.MinMaxGradient(gradient);
        renderer = splashes.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = splashMaterial;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.minParticleSize = 0f;
        renderer.maxParticleSize = .04f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        splashes.Play();
    }

    private float RandomRange(float min, float max) => min + (max - min) * (float)random.NextDouble();

    private void SetImpactRange(Material material, Vector3 center)
    {
        material.SetVector("_ImpactCenter", center);
        material.SetFloat("_ImpactRadius", impactRadius);
    }

    private void EmitImpacts(Vector3 center)
    {
        impactAccumulator = Mathf.Min(impactAccumulator + Time.deltaTime * ripplesPerSecond, 100f);
        while (impactAccumulator >= 1f)
        {
            impactAccumulator -= 1f;
            float angle = RandomRange(0f, Mathf.PI * 2f);
            float radius = Mathf.Sqrt(RandomRange(0f, 1f)) * impactRadius;
            Vector3 point = new Vector3(center.x + Mathf.Cos(angle) * radius, .085f, center.z + Mathf.Sin(angle) * radius);
            // Avoid splashes inside walls and large objects.
            if (Physics.CheckSphere(point + Vector3.up * .15f, .08f, ~0, QueryTriggerInteraction.Ignore)) continue;
            var ring = new ParticleSystem.EmitParams { position = point, applyShapeToPosition = false };
            ripples.Emit(ring, 1);
            for (int i = 0; i < splashDropsPerImpact; i++)
            {
                float dropAngle = RandomRange(0f, Mathf.PI * 2f), speed = RandomRange(.2f, .65f);
                var drop = new ParticleSystem.EmitParams
                {
                    position = point,
                    velocity = new Vector3(Mathf.Cos(dropAngle) * speed, RandomRange(.7f, 1.35f), Mathf.Sin(dropAngle) * speed),
                    startSize = RandomRange(.012f, .026f),
                    startLifetime = RandomRange(.18f, .33f),
                    applyShapeToPosition = false
                };
                splashes.Emit(drop, 1);
            }
        }
    }

    private void OnDestroy()
    {
        if (streakMaterial != null) Destroy(streakMaterial);
        if (rippleMaterial != null) Destroy(rippleMaterial);
        if (splashMaterial != null) Destroy(splashMaterial);
        if (rippleMesh != null) Destroy(rippleMesh);
    }
}
