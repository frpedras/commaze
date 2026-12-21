using UnityEngine;

/// <summary>Gentle, camera-local snowfall for the village.</summary>
public sealed class SnowyWeather : MonoBehaviour
{
    [SerializeField] private Shader snowShader;
    [SerializeField, Min(0f)] private float flakesPerSecond = 220f;
    private Camera target;
    private ParticleSystem snow;
    private Material material;

    private void LateUpdate()
    {
        if (target == null) target = Camera.main;
        if (target == null) return;
        Vector3 p = target.transform.position;
        transform.position = new Vector3(p.x, 0, p.z);
        if (snow != null || snowShader == null) return;
        var go = new GameObject("Falling snow");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0, 7, 0);
        snow = go.AddComponent<ParticleSystem>();
        snow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = snow.main;
        main.duration = 6;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 6.1f);
        main.startSpeed = 0;
        main.startSize = new ParticleSystem.MinMaxCurve(.018f, .055f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(.83f, .91f, 1, .48f), Color.white);
        main.maxParticles = 1800;
        var emission = snow.emission;
        emission.rateOverTime = flakesPerSecond;
        var shape = snow.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(20, .2f, 20);
        var velocity = snow.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(.15f, .38f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, -1.05f);
        velocity.z = new ParticleSystem.MinMaxCurve(.05f, .2f);
        var turbulence = snow.noise;
        turbulence.enabled = true;
        turbulence.strength = .22f;
        turbulence.frequency = .55f;
        turbulence.scrollSpeed = .18f;
        material = new Material(snowShader);
        var renderer = snow.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.minParticleSize = 0;
        renderer.maxParticleSize = .04f;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        snow.Simulate(6, true, true, true);
        snow.Play();
    }

    private void OnDestroy() { if (material != null) Destroy(material); }
}
