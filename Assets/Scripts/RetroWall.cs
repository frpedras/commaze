using UnityEngine;

/// <summary>Raises the brick walls to meet the tiled ceiling.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class RetroWall : MonoBehaviour
{
    private void Awake()
    {
        transform.position += Vector3.up * .75f;
        Vector3 scale = transform.localScale;
        scale.y = 4.5f;
        transform.localScale = scale;
    }
}
