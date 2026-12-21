# Cozy stone materials

The Wall and Floor prefabs use the materials in `Assets/Materials/CozyStone`.
Their meshes and colliders retain the original dimensions.

The World Stone shader projects the color and height maps in world space.
Adjacent tiles therefore share the same pattern at their boundaries.

## Adjusting the look

Select **CozyWall** or **CozyFloor** in the Project window.

- **Tint** adjusts the stone color.
- **Texture size in world units** controls the size of the repeating pattern.
- **Surface relief** controls the strength of the shallow stone and mortar bump.
- **Smoothness** controls the softness of the light reflection.
- **Broad color variation** adds gentle changes along long corridors.

The two PNG files contain color in RGB and surface height in alpha. The source
generator is `Tools/Art/GenerateCozyStone.cs`. On Windows, the maps can be
regenerated from a PowerShell session with:

```powershell
Add-Type -Path .\Tools\Art\GenerateCozyStone.cs -ReferencedAssemblies System.Drawing
[GenerateCozyStone]::WriteMaps((Join-Path (Get-Location).Path 'Assets/Materials/CozyStone'))
```

The generator replaces both PNGs. Keep their Unity `.meta` files so material
references remain intact.
