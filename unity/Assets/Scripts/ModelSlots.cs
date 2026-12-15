using System.IO;
using UnityEngine;

/// <summary>
/// External model slots (see Assets/Models/README.md). GLB loading needs a
/// glTF loader package, which is intentionally not a dependency of this
/// skeleton; until one is added, this class only reports which slots are
/// filled on disk so the game (and the credits screen) can acknowledge the
/// real models, while gameplay uses the procedural fallbacks.
/// </summary>
public static class ModelSlots
{
    public static readonly string[] SlotFiles =
    {
        "tree-scene-nicholas.glb",
        "trees-djmaesen.glb",
        "stone-pack.glb",
        "hero-viking.glb",
        "palisade.glb",
        "viking-house.glb",
        "watchtower.glb",
        "catapult.glb",
        "fire-pit.glb"
    };

    public static bool IsFilled(string fileName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Models", fileName);
        return File.Exists(path);
    }

    public static int FilledCount()
    {
        int n = 0;
        foreach (string f in SlotFiles) if (IsFilled(f)) n++;
        return n;
    }
}
