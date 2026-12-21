using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Applies the shared inscription font while retaining symbol fallbacks.</summary>
public sealed class TotemLettering : MonoBehaviour
{
    [SerializeField] private Font sourceFont;
    [SerializeField] private TMP_Text target;

    private sealed class Inscription
    {
        public TMP_FontAsset Font;
        public Material Material;
    }

    private static readonly Dictionary<Font, Inscription> Inscriptions
        = new Dictionary<Font, Inscription>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache() => Inscriptions.Clear();

    private void Awake()
    {
        if (sourceFont == null || target == null)
            return;

        TMP_FontAsset originalFont = target.font;
        if (!Inscriptions.TryGetValue(sourceFont, out Inscription inscription))
        {
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (font == null)
            {
                Debug.LogWarning("Could not load the totem inscription font. Keeping the original font.", this);
                return;
            }

            font.name = sourceFont.name + " Totem SDF";
            font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (originalFont != null)
                font.fallbackFontAssetTable.Add(originalFont);

            // Preserve the new atlas and copy only the editable carving style.
            Material material = new Material(font.material) { name = "Totem Inscription" };
            Material style = target.fontSharedMaterial;
            if (style != null)
            {
                string[] colors = { "_FaceColor", "_OutlineColor", "_UnderlayColor" };
                string[] values = { "_OutlineWidth", "_OutlineSoftness", "_UnderlayDilate",
                    "_UnderlayOffsetX", "_UnderlayOffsetY", "_UnderlaySoftness" };
                foreach (string property in colors)
                    if (style.HasProperty(property) && material.HasProperty(property))
                        material.SetColor(property, style.GetColor(property));
                foreach (string property in values)
                    if (style.HasProperty(property) && material.HasProperty(property))
                        material.SetFloat(property, style.GetFloat(property));
                material.EnableKeyword("OUTLINE_ON");
                material.EnableKeyword("UNDERLAY_INNER");
            }

            inscription = new Inscription { Font = font, Material = material };
            Inscriptions.Add(sourceFont, inscription);
        }

        target.font = inscription.Font;
        target.fontSharedMaterial = inscription.Material;
        target.UpdateMeshPadding();
    }
}
