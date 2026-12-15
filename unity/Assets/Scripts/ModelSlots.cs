using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using GLTFast;

/// <summary>
/// External CC BY model slots (see Assets/Models/README.md and
/// CREDITS.md). Files are loaded at runtime with glTFast
/// (com.unity.cloud.gltfast, declared in Packages/manifest.json):
/// GameManager preloads every filled slot before the world is built,
/// and gameplay code asks ModelSlots for a spawned instance; when a
/// slot is empty the procedural fallback model is used instead, so the
/// game runs identically with zero, some, or all files present.
///
/// Where files are looked for, in order:
///   1. <project>/Assets/Models/<file>      (Application.dataPath/Models)
///   2. <build>/StreamingAssets/Models/<file>
/// The user downloads the models under his own Sketchfab account (the
/// API refuses anonymous downloads), sends the .glb files, and they are
/// dropped into Assets/Models with exactly the slot file names - no
/// code changes needed.
/// </summary>
public static class ModelSlots
{
    public const string TreeSceneFile = "tree-scene-nicholas.glb";
    public const string TreesFile = "trees-djmaesen.glb";
    public const string StoneFile = "stone-pack.glb";
    public const string HeroFile = "hero-viking.glb";
    public const string PalisadeFile = "palisade.glb";
    public const string VikingHouseFile = "viking-house.glb";
    public const string WatchtowerFile = "watchtower.glb";
    public const string CatapultFile = "catapult.glb";
    public const string FirePitFile = "fire-pit.glb";

    public static readonly string[] SlotFiles =
    {
        TreeSceneFile, TreesFile, StoneFile, HeroFile, PalisadeFile,
        VikingHouseFile, WatchtowerFile, CatapultFile, FirePitFile
    };

    private static readonly Dictionary<string, GameObject> Loaded = new Dictionary<string, GameObject>();
    private static GameObject _holder;

    public static bool PreloadDone { get; private set; }

    public static string FindFile(string fileName)
    {
        string inAssets = Path.Combine(Application.dataPath, "Models", fileName);
        if (File.Exists(inAssets)) return inAssets;
        string inStreaming = Path.Combine(Application.streamingAssetsPath, "Models", fileName);
        if (File.Exists(inStreaming)) return inStreaming;
        return null;
    }

    public static bool IsFilled(string fileName) => FindFile(fileName) != null;

    public static int FilledCount()
    {
        int n = 0;
        foreach (string f in SlotFiles) if (IsFilled(f)) n++;
        return n;
    }

    public static bool Has(string fileName) => Loaded.ContainsKey(fileName);

    /// <summary>Loads every filled slot. Run as a coroutine before world building.</summary>
    public static IEnumerator PreloadAll()
    {
        if (PreloadDone) yield break;
        if (_holder == null)
        {
            _holder = new GameObject("ModelSlotHolder");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
        }
        foreach (string fileName in SlotFiles)
        {
            string path = FindFile(fileName);
            if (path == null) continue;
            yield return LoadOne(fileName, path);
        }
        PreloadDone = true;
        Debug.Log("ModelSlots: " + Loaded.Count + " GLB models loaded, " + FilledCount() + " slots filled on disk.");
    }

    private static IEnumerator LoadOne(string fileName, string path)
    {
        byte[] bytes;
        try { bytes = File.ReadAllBytes(path); }
        catch (System.Exception e)
        {
            Debug.LogWarning("ModelSlots: cannot read " + path + ": " + e.Message);
            yield break;
        }

        var import = new GltfImport();
        Task<bool> loadTask = import.LoadGltfBinary(bytes);
        while (!loadTask.IsCompleted) yield return null;
        if (loadTask.IsFaulted || !loadTask.Result)
        {
            Debug.LogWarning("ModelSlots: glTF load failed for " + fileName);
            yield break;
        }

        GameObject root = new GameObject(fileName);
        root.transform.SetParent(_holder.transform, false);
        Task<bool> instTask = import.InstantiateMainSceneAsync(root.transform);
        while (!instTask.IsCompleted) yield return null;
        if (instTask.IsFaulted || !instTask.Result)
        {
            Debug.LogWarning("ModelSlots: glTF instantiate failed for " + fileName);
            Object.Destroy(root);
            yield break;
        }
        Loaded[fileName] = root;
    }

    /// <summary>Instantiates the whole loaded model under a parent. Null when the slot is empty.</summary>
    public static GameObject Spawn(string fileName, Transform parent)
    {
        if (!Loaded.TryGetValue(fileName, out GameObject src)) return null;
        GameObject clone = Object.Instantiate(src, parent);
        clone.SetActive(true);
        return clone;
    }

    /// <summary>
    /// Instantiates one top-level child of a loaded scene (tree scenes
    /// and stone packs ship as one scene with many variants). Falls back
    /// to the whole scene when it has no children. Null when unloaded.
    /// </summary>
    public static GameObject SpawnChildVariant(string fileName, int childIndex, Transform parent)
    {
        if (!Loaded.TryGetValue(fileName, out GameObject src)) return null;
        if (src.transform.childCount == 0) return Spawn(fileName, parent);
        Transform child = src.transform.GetChild(Mathf.Abs(childIndex) % src.transform.childCount);
        GameObject clone = Object.Instantiate(child.gameObject, parent);
        clone.SetActive(true);
        return clone;
    }

    public static int VariantCount(string fileName)
    {
        if (!Loaded.TryGetValue(fileName, out GameObject src)) return 0;
        return Mathf.Max(1, src.transform.childCount);
    }
}
