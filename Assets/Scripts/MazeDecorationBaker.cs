#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class MazeDecorations
{
    private const string Output = "Assets/Prefabs/Decorations";
    private const string CatalogPath = "Assets/Resources/Decorations/DecorationCatalog.asset";

    [InitializeOnLoadMethod]
    private static void ScheduleInitialBake()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.LoadAssetAtPath<DecorationCatalog>(CatalogPath) == null)
                BakePrefabs();
        };
    }

    [MenuItem("Tools/Maze/Generate decoration prefabs")]
    public static void BakePrefabs()
    {
        // Existing prefabs may have been edited in the Inspector.
        if (AssetDatabase.LoadAssetAtPath<DecorationCatalog>(CatalogPath) != null) return;
        EnsureFolder(Output + "/Meshes");
        EnsureFolder(Output + "/Materials");
        EnsureFolder("Assets/Resources/Decorations");
        EnsureLibrary();

        string texturePath = Output + "/Materials/PropWear.asset";
        Texture2D savedWear = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (savedWear == null)
        {
            savedWear = wearTexture;
            AssetDatabase.CreateAsset(savedWear, texturePath);
        }

        var savedMaterials = new Dictionary<Material, Material>();
        var prefabs = new List<GameObject>();
        foreach (Prop prop in Prototypes)
        {
            var root = new GameObject(prop.Name);
            root.transform.localScale = Vector3.one * .78f;
            for (int i = 0; i < prop.Meshes.Count; i++)
            {
                string meshPath = Output + "/Meshes/" + prop.Name.Replace(' ', '_') + "_" + i + ".asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    mesh = prop.Meshes[i];
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }
                Material source = prop.Materials[i];
                if (!savedMaterials.TryGetValue(source, out Material material))
                {
                    string path = Output + "/Materials/" + source.name.Replace(' ', '_') + "_" + savedMaterials.Count + ".mat";
                    material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(source);
                        material.SetTexture("_WearTex", savedWear);
                        AssetDatabase.CreateAsset(material, path);
                    }
                    savedMaterials.Add(source, material);
                }
                var child = new GameObject(material.name);
                child.transform.SetParent(root.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                child.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            string prefabPath = Output + "/" + prop.Name.Replace(' ', '_') + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            prefabs.Add(prefab);
            Object.DestroyImmediate(root);
        }

        var result = ScriptableObject.CreateInstance<DecorationCatalog>();
        result.prefabs = prefabs.ToArray();
        AssetDatabase.CreateAsset(result, CatalogPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Created " + prefabs.Count + " editable decoration prefabs in " + Output);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }
}
#endif
