using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds Assets/Scenes/Main.unity entirely from code (scenes are YAML and
/// this project is kept text-only). Run from the Unity menu:
///   Bor -> Build Main Scene
/// Then press Play, or build Android via Bor -> Configure Android, then
/// File -> Build Settings -> Android -> Build.
/// </summary>
public static class SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Bor/Build Main Scene")]
    public static void BuildMainScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- World systems ----
        GameObject systems = new GameObject("GameSystems");
        GameManager gm = systems.AddComponent<GameManager>();
        IslandGenerator island = systems.AddComponent<IslandGenerator>();
        BuildingSystem buildings = systems.AddComponent<BuildingSystem>();
        SiegeManager siege = systems.AddComponent<SiegeManager>();
        gm.Island = island;
        gm.Buildings = buildings;
        gm.Siege = siege;

        // ---- Player ----
        GameObject player = new GameObject("Borys");
        player.transform.position = new Vector3(0f, 0f, 3f);
        PlayerController pc = player.AddComponent<PlayerController>();
        gm.Player = pc;

        // ---- Light ----
        GameObject lightGo = new GameObject("Sun");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.96f, 0.86f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(52f, 28f, 0f);
        RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.55f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.62f, 0.74f, 0.66f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 260f;

        // ---- Camera ----
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.farClipPlane = 600f;
        camGo.AddComponent<AudioListener>();
        CameraFollow follow = camGo.AddComponent<CameraFollow>();
        follow.Target = player.transform;
        camGo.transform.position = new Vector3(0f, 24f, -12f);

        // ---- HUD ----
        HUDController hud = BuildHud(pc, out VirtualJoystick joystick);
        pc.Joystick = joystick;
        gm.Hud = hud;

        // ---- Save ----
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("Bor: Main scene built at " + ScenePath);
    }

    [MenuItem("Bor/Configure Android")]
    public static void ConfigureAndroid()
    {
        PlayerSettings.companyName = "Art010102";
        PlayerSettings.productName = "Bór: Wieża Przetrwania";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.bor.wiezaprzetrwania");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        Debug.Log("Bor: Android player settings applied (bundle com.bor.wiezaprzetrwania).");
    }

    // ---------- HUD construction ----------

    private static HUDController BuildHud(PlayerController pc, out VirtualJoystick joystick)
    {
        GameObject canvasGo = new GameObject("Canvas");
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        HUDController hud = canvasGo.AddComponent<HUDController>();

        // Top-left: bars.
        hud.HpFill = MakeBar(canvasGo.transform, "HpBar", new Vector2(24f, -30f), new Color(0.85f, 0.22f, 0.18f), out Text hpText);
        hud.HpText = hpText;
        hud.HungerFill = MakeBar(canvasGo.transform, "HungerBar", new Vector2(24f, -78f), new Color(0.95f, 0.62f, 0.15f), out Text hungerText);
        hud.HungerText = hungerText;

        // Top-right: resources.
        hud.WoodText = MakeLabel(canvasGo.transform, "Wood: 0", new Vector2(-24f, -30f), TextAnchor.MiddleRight, "WoodText");
        hud.BerryText = MakeLabel(canvasGo.transform, "Berry: 0", new Vector2(-24f, -66f), TextAnchor.MiddleRight, "BerryText");
        hud.FiberText = MakeLabel(canvasGo.transform, "Fiber: 0", new Vector2(-24f, -102f), TextAnchor.MiddleRight, "FiberText");
        hud.MeatText = MakeLabel(canvasGo.transform, "Meat: 0 / 0", new Vector2(-24f, -138f), TextAnchor.MiddleRight, "MeatText");
        hud.SiegeText = MakeLabel(canvasGo.transform, "", new Vector2(0f, -30f), TextAnchor.MiddleCenter, "SiegeText");

        // Resource labels are refreshed with prefixes by HUDController.RefreshResources;
        // numbers-only fields are kept separate small labels to the left of the counters.
        // (RefreshResources writes plain numbers; add static captions.)
        MakeCaption(canvasGo.transform, "Drewno", new Vector2(-190f, -30f));
        MakeCaption(canvasGo.transform, "Jagody", new Vector2(-190f, -66f));
        MakeCaption(canvasGo.transform, "Włókno", new Vector2(-190f, -102f));
        MakeCaption(canvasGo.transform, "Mięso", new Vector2(-190f, -138f));

        // Bottom-left action buttons.
        Button axeBtn = MakeButton(canvasGo.transform, "Topór", new Vector2(36f, 150f), new Vector2(150f, 150f));
        UnityEventTools.AddVoidPersistentListener(axeBtn.onClick, hud.OnAxeButton);
        Button berryBtn = MakeButton(canvasGo.transform, "Jagoda", new Vector2(200f, 150f), new Vector2(110f, 110f));
        UnityEventTools.AddVoidPersistentListener(berryBtn.onClick, hud.OnEatBerryButton);
        Button meatBtn = MakeButton(canvasGo.transform, "Mięso", new Vector2(200f, 280f), new Vector2(110f, 110f));
        UnityEventTools.AddVoidPersistentListener(meatBtn.onClick, hud.OnEatMeatButton);

        // Build menu toggle + panel (bottom center).
        Button buildBtn = MakeButton(canvasGo.transform, "Budowa", new Vector2(-170f, 150f), new Vector2(150f, 110f), anchorRight: true);
        UnityEventTools.AddVoidPersistentListener(buildBtn.onClick, hud.OnToggleBuildMenu);

        GameObject panel = MakePanel(canvasGo.transform, "BuildMenuPanel", new Vector2(0f, 300f), new Vector2(980f, 170f));
        hud.BuildMenuPanel = panel;
        string[] names = { "Podłoga\n3 drewna", "Ściana\n4 drewna", "Drzwi\n4 + 2 wł.", "Łóżko\n6 + 4 wł.", "Ognisko\n5 + 2 wł.", "Katapulta\n8 + 4 wł." };
        for (int i = 0; i < names.Length; i++)
        {
            Button b = MakeButton(panel.transform, names[i], new Vector2(-400f + i * 160f, 0f), new Vector2(150f, 140f), centerAnchor: true);
            BuildingButton bb = b.gameObject.AddComponent<BuildingButton>();
            bb.TypeIndex = i;
        }
        panel.SetActive(false);

        // Pause button + panel.
        Button pauseBtn = MakeButton(canvasGo.transform, "II", new Vector2(-36f, 210f), new Vector2(90f, 90f), anchorRight: true, topAnchor: true);
        UnityEventTools.AddVoidPersistentListener(pauseBtn.onClick, hud.OnPauseButton);

        GameObject pausePanel = MakePanel(canvasGo.transform, "PausePanel", Vector2.zero, new Vector2(560f, 520f), center: true);
        hud.PausePanel = pausePanel;
        Button resumeBtn = MakeButton(pausePanel.transform, "Wznów", new Vector2(0f, 120f), new Vector2(320f, 100f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(resumeBtn.onClick, hud.OnResumeButton);
        Button saveBtn = MakeButton(pausePanel.transform, "Zapisz", new Vector2(0f, -20f), new Vector2(320f, 100f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(saveBtn.onClick, hud.OnSaveButton);
        pausePanel.SetActive(false);

        // Joystick bottom-right.
        joystick = MakeJoystick(canvasGo.transform);
        pc.Joystick = joystick;
        return hud;
    }

    private static Image MakeBar(Transform parent, string name, Vector2 offset, Color fillColor, out Text valueText)
    {
        GameObject bg = new GameObject(name);
        bg.transform.SetParent(parent, false);
        RectTransform rt = bg.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = offset;
        rt.sizeDelta = new Vector2(340f, 36f);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.55f);

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(bg.transform, false);
        RectTransform frt = fill.AddComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(3f, 3f);
        frt.offsetMax = new Vector2(-3f, -3f);
        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillOrigin = 0;
        fillImg.fillAmount = 1f;

        valueText = MakeLabel(bg.transform, "", Vector2.zero, TextAnchor.MiddleCenter, name + "Value");
        RectTransform vrt = valueText.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero;
        vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero;
        vrt.offsetMax = Vector2.zero;
        return fillImg;
    }

    private static Text MakeLabel(Transform parent, string text, Vector2 anchoredPos, TextAnchor anchor, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        bool right = anchor == TextAnchor.MiddleRight;
        bool center = anchor == TextAnchor.MiddleCenter;
        rt.anchorMin = new Vector2(right ? 1f : (center ? 0.5f : 0f), 1f);
        rt.anchorMax = rt.anchorMin;
        rt.pivot = new Vector2(right ? 1f : (center ? 0.5f : 0f), 1f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(220f, 34f);
        Text t = go.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        t.fontSize = 26;
        t.alignment = anchor;
        t.color = Color.white;
        t.text = text;
        return t;
    }

    private static void MakeCaption(Transform parent, string text, Vector2 anchoredPos)
    {
        Text t = MakeLabel(parent, text, anchoredPos, TextAnchor.MiddleRight, "Caption" + text);
        t.fontSize = 22;
        t.color = new Color(1f, 1f, 1f, 0.75f);
    }

    private static Button MakeButton(Transform parent, string text, Vector2 pos, Vector2 size,
        bool anchorRight = false, bool topAnchor = false, bool centerAnchor = false)
    {
        GameObject go = new GameObject("Button_" + text.Replace("\n", "_"));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (centerAnchor)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }
        else if (anchorRight && topAnchor)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
        }
        else if (anchorRight)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
        }
        else
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
        }
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.13f, 0.20f, 0.13f, 0.88f);
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        RectTransform lrt = labelGo.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = Vector2.zero;
        lrt.offsetMax = Vector2.zero;
        Text label = labelGo.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = 24;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = text;
        return btn;
    }

    private static GameObject MakePanel(Transform parent, string name, Vector2 pos, Vector2 size, bool center = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (center)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }
        else
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
        }
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.08f, 0.12f, 0.08f, 0.92f);
        return go;
    }

    private static VirtualJoystick MakeJoystick(Transform parent)
    {
        GameObject baseGo = new GameObject("Joystick");
        baseGo.transform.SetParent(parent, false);
        RectTransform rt = baseGo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-60f, 170f);
        rt.sizeDelta = new Vector2(240f, 240f);
        Image baseImg = baseGo.AddComponent<Image>();
        baseImg.color = new Color(1f, 1f, 1f, 0.18f);

        GameObject knobGo = new GameObject("Knob");
        knobGo.transform.SetParent(baseGo.transform, false);
        RectTransform krt = knobGo.AddComponent<RectTransform>();
        krt.anchorMin = krt.anchorMax = new Vector2(0.5f, 0.5f);
        krt.sizeDelta = new Vector2(100f, 100f);
        Image knobImg = knobGo.AddComponent<Image>();
        knobImg.color = new Color(1f, 1f, 1f, 0.45f);

        VirtualJoystick joy = baseGo.AddComponent<VirtualJoystick>();
        joy.Knob = krt;
        joy.Radius = 80f;
        return joy;
    }
}
