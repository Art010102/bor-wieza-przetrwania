using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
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
/// Each slot exists in one of two on-disk forms:
///   A. A glTF folder set (the form the 9 models ship in):
///      <slot>/scene.gltf + <slot>/scene.bin + <slot>/textures/*
///      where <slot> is the slot file name without the ".glb" suffix.
///   B. A single binary .glb file with the slot file name (fallback,
///      kept for hand-made exports).
/// Both forms are looked for, in order:
///   1. <project>/Assets/Models/...          (Application.dataPath/Models)
///   2. <build>/StreamingAssets/Models/...
/// Android exception: in an APK, StreamingAssets files are packed
/// inside the archive, so File.Exists / File.ReadAllBytes cannot see
/// them. On Android the loader therefore skips the file-system lookup
/// entirely and loads from Application.streamingAssetsPath as a URL:
/// glTFast's GltfImport.Load(Uri) fetches scene.gltf through
/// UnityWebRequest and resolves the relative scene.bin / textures
/// itself; the single-file .glb form is downloaded as bytes with
/// UnityWebRequest and fed to LoadGltfBinary. A slot that fails to
/// load over the URL counts as empty, exactly like a missing file on
/// desktop, so the procedural fallbacks apply unchanged.
/// The public API is keyed by the slot file names below and is used
/// unchanged by IslandGenerator, BuildingSystem and PlayerController.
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

    /// <summary>Slot folder name for a slot file name: "hero-viking.glb" -> "hero-viking".</summary>
    public static string SlotFolder(string fileName)
    {
        return fileName.EndsWith(".glb")
            ? fileName.Substring(0, fileName.Length - ".glb".Length)
            : fileName;
    }

    /// <summary>
    /// Resolves a slot to a loadable path: the folder set's scene.gltf
    /// when present, otherwise the single .glb file. Null when the slot
    /// is empty in both forms.
    /// </summary>
    public static string FindFile(string fileName)
    {
        string folder = SlotFolder(fileName);
        string folderInAssets = Path.Combine(Application.dataPath, "Models", folder, "scene.gltf");
        if (File.Exists(folderInAssets)) return folderInAssets;
        string folderInStreaming = Path.Combine(Application.streamingAssetsPath, "Models", folder, "scene.gltf");
        if (File.Exists(folderInStreaming)) return folderInStreaming;
        string inAssets = Path.Combine(Application.dataPath, "Models", fileName);
        if (File.Exists(inAssets)) return inAssets;
        string inStreaming = Path.Combine(Application.streamingAssetsPath, "Models", fileName);
        if (File.Exists(inStreaming)) return inStreaming;
        return null;
    }

    public static bool IsFilled(string fileName) => FindFile(fileName) != null;

    /// <summary>
    /// True when slot files can only be reached as URLs: on Android
    /// StreamingAssets live inside the APK and the file system APIs
    /// used by FindFile cannot see them. (Editor/desktop always use
    /// plain file paths, including in the Android-target editor.)
    /// </summary>
    private static bool UseStreamingUrls =>
        Application.platform == RuntimePlatform.Android;

    /// <summary>
    /// URLs of a slot inside StreamingAssets. On Android
    /// Application.streamingAssetsPath is already a URL
    /// ("jar:file:///...apk!/assets"); the segments are joined with
    /// "/" so the result stays a valid absolute URI that glTFast can
    /// resolve the folder set's relative resources against.
    /// </summary>
    private static string StreamingFolderUrl(string fileName) =>
        Application.streamingAssetsPath + "/Models/" + SlotFolder(fileName) + "/scene.gltf";

    private static string StreamingFileUrl(string fileName) =>
        Application.streamingAssetsPath + "/Models/" + fileName;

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
            if (UseStreamingUrls)
            {
                // No existence check is possible inside the APK;
                // a failed load simply leaves the slot empty.
                yield return LoadOneFromStreaming(fileName);
                continue;
            }
            string path = FindFile(fileName);
            if (path == null) continue;
            yield return LoadOne(fileName, path);
        }
        PreloadDone = true;
        // FilledCount() counts files on disk; inside an APK there is
        // no disk view, so on Android only the loaded count is real.
        Debug.Log(UseStreamingUrls
            ? "ModelSlots: " + Loaded.Count + " glTF models loaded from StreamingAssets URLs."
            : "ModelSlots: " + Loaded.Count + " glTF models loaded, " + FilledCount() + " slots filled on disk.");
    }

    private static IEnumerator LoadOne(string fileName, string path)
    {
        var import = new GltfImport();
        Task<bool> loadTask;
        if (path.EndsWith(".gltf"))
        {
            // Folder set: load from the file path so glTFast resolves
            // the external scene.bin and textures/ relative to it.
            loadTask = import.Load(path);
        }
        else
        {
            byte[] bytes;
            try { bytes = File.ReadAllBytes(path); }
            catch (System.Exception e)
            {
                Debug.LogWarning("ModelSlots: cannot read " + path + ": " + e.Message);
                yield break;
            }
            loadTask = import.LoadGltfBinary(bytes);
        }
        while (!loadTask.IsCompleted) yield return null;
        if (loadTask.IsFaulted || !loadTask.Result)
        {
            Debug.LogWarning("ModelSlots: glTF load failed for " + fileName);
            yield break;
        }

        yield return InstantiateLoaded(import, fileName);
    }

    /// <summary>
    /// Android path: the slot lives inside the APK's StreamingAssets,
    /// reachable only as a URL. Tries the folder set first by handing
    /// glTFast the scene.gltf URI (its default download provider
    /// fetches it and all relative resources, scene.bin and
    /// textures/, through UnityWebRequest), then the single .glb
    /// form as downloaded bytes. Any failure leaves the slot empty,
    /// which is a supported state (procedural fallback), so a missing
    /// slot is not logged as an error.
    /// </summary>
    private static IEnumerator LoadOneFromStreaming(string fileName)
    {
        var import = new GltfImport();
        Task<bool> loadTask = import.Load(new Uri(StreamingFolderUrl(fileName)));
        while (!loadTask.IsCompleted) yield return null;
        if (!loadTask.IsFaulted && loadTask.Result)
        {
            yield return InstantiateLoaded(import, fileName);
            yield break;
        }

        using (UnityWebRequest req = UnityWebRequest.Get(StreamingFileUrl(fileName)))
        {
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success) yield break;
            var binImport = new GltfImport();
            Task<bool> binTask = binImport.LoadGltfBinary(req.downloadHandler.data);
            while (!binTask.IsCompleted) yield return null;
            if (binTask.IsFaulted || !binTask.Result)
            {
                Debug.LogWarning("ModelSlots: glTF load failed for " + fileName);
                yield break;
            }
            yield return InstantiateLoaded(binImport, fileName);
        }
    }

    /// <summary>Instantiates a successfully loaded import into the holder and registers it.</summary>
    private static IEnumerator InstantiateLoaded(GltfImport import, string fileName)
    {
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
