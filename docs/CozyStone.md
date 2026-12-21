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

The stone PNG files contain color in RGB and surface height in alpha. The source
generator is `Tools/Art/GenerateCozyStone.cs`. On Windows, the maps can be
regenerated using Windows PowerShell with:

```powershell
powershell.exe -NoProfile -Command 'Add-Type -Path .\Tools\Art\GenerateCozyStone.cs -ReferencedAssemblies System.Drawing; [GenerateCozyStone]::WriteMaps((Join-Path (Get-Location).Path "Assets/Materials/CozyStone"))'
```

The generator replaces the PNGs. Keep their Unity `.meta` files so material
references remain intact.

## Totems

Adjust **TotemSandstone** and **TotemCarvedPanel** to change the stone tint.
The text object's **TotemCarvedLettering** material controls the white face,
dark outline and inner shadow. The `TotemLettering` component applies Josefin
Slab at runtime using a shared dynamic TextMesh Pro font atlas. The original
font remains available as a fallback for the maze symbols. The prefab preview
uses the original font until Play mode starts.

Josefin Slab is distributed under the SIL Open Font License. Its license is in
`Assets/Fonts/JosefinSlab/OFL.txt`.
