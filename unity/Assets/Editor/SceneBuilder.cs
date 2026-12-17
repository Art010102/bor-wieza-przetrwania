using UnityEditor;
using UnityEditor.Build;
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
///
/// The scene contains: world systems (island, neighbours, buildings,
/// siege, progression, boat, fishing, Google auth stub), Borys, camera,
/// the full HUD (bars, resources, 18-piece build menu with locks, plan
/// and inventory panels) and the menu flow (main menu, settings with
/// the 7-language switcher, how-to) built by MenuController.
/// </summary>
public static class SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Bor/Build Main Scene")]
    public static void BuildMainScene()
    {
        // Unity 7 renders black without a URP asset assigned; make sure
        // the pipeline exists before building anything.
        BorUrpSetup.EnsureUrpSetup();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ---- World systems ----
        GameObject systems = new GameObject("GameSystems");
        GameManager gm = systems.AddComponent<GameManager>();
        IslandGenerator island = systems.AddComponent<IslandGenerator>();
        BuildingSystem buildings = systems.AddComponent<BuildingSystem>();
        SiegeManager siege = systems.AddComponent<SiegeManager>();
        ProgressionSystem progression = systems.AddComponent<ProgressionSystem>();
        NeighborIslands neighbors = systems.AddComponent<NeighborIslands>();
        BoatSystem boat = systems.AddComponent<BoatSystem>();
        FishingSystem fishing = systems.AddComponent<FishingSystem>();
        GoogleAuth auth = systems.AddComponent<GoogleAuth>();
        gm.Island = island;
        gm.Buildings = buildings;
        gm.Siege = siege;
        gm.Progression = progression;
        gm.Neighbors = neighbors;
        gm.Boat = boat;
        gm.Fishing = fishing;
        gm.Auth = auth;

        // ---- Sound (clips load from Resources/Audio, no wiring needed) ----
        GameObject audio = new GameObject("AudioManager");
        audio.AddComponent<AudioManager>();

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
        sun.intensity = 1.35f; // directional: unchanged by the Unity 7 punctual-light 1/PI correction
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
        cam.farClipPlane = 900f;
        camGo.AddComponent<AudioListener>();
        CameraFollow follow = camGo.AddComponent<CameraFollow>();
        follow.Target = player.transform;
        camGo.transform.position = new Vector3(0f, 24f, -12f);

        // ---- HUD + menus ----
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
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bor.wiezaprzetrwania");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        // API 24 is below the minimum Unity supports now (26 since
        // Unity 6.5); ARM64 requires the IL2CPP scripting backend.
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        Debug.Log("Bor: Android player settings applied (bundle com.bor.wiezaprzetrwania).");
    }

    // ---------- HUD + menu construction ----------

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
        MenuController menu = canvasGo.AddComponent<MenuController>();

        // Top-left: bars + level.
        hud.HpFill = MakeBar(canvasGo.transform, "HpBar", new Vector2(24f, -30f), new Color(0.85f, 0.22f, 0.18f), out Text hpText);
        hud.HpText = hpText;
        hud.HungerFill = MakeBar(canvasGo.transform, "HungerBar", new Vector2(24f, -78f), new Color(0.95f, 0.62f, 0.15f), out Text hungerText);
        hud.HungerText = hungerText;
        hud.XpFill = MakeBar(canvasGo.transform, "XpBar", new Vector2(24f, -126f), new Color(0.20f, 0.75f, 0.70f), out Text xpBarText);
        xpBarText.text = "";
        hud.LevelText = MakeLabel(canvasGo.transform, "Poziom 1", new Vector2(24f, -172f), TextAnchor.MiddleLeft, "LevelText");

        // Top-right: resources (numbers + localizable captions).
        hud.WoodText = MakeLabel(canvasGo.transform, "0", new Vector2(-24f, -30f), TextAnchor.MiddleRight, "WoodText");
        hud.BerryText = MakeLabel(canvasGo.transform, "0", new Vector2(-24f, -66f), TextAnchor.MiddleRight, "BerryText");
        hud.FiberText = MakeLabel(canvasGo.transform, "0", new Vector2(-24f, -102f), TextAnchor.MiddleRight, "FiberText");
        hud.MeatText = MakeLabel(canvasGo.transform, "0 / 0", new Vector2(-24f, -138f), TextAnchor.MiddleRight, "MeatText");
        hud.FishText = MakeLabel(canvasGo.transform, "0 / 0", new Vector2(-24f, -174f), TextAnchor.MiddleRight, "FishText");
        hud.WoodCaption = MakeCaption(canvasGo.transform, "Drewno", new Vector2(-190f, -30f));
        hud.BerryCaption = MakeCaption(canvasGo.transform, "Jagody", new Vector2(-190f, -66f));
        hud.FiberCaption = MakeCaption(canvasGo.transform, "Włókno", new Vector2(-190f, -102f));
        hud.MeatCaption = MakeCaption(canvasGo.transform, "Mięso", new Vector2(-190f, -138f));
        hud.FishCaption = MakeCaption(canvasGo.transform, "Ryba", new Vector2(-190f, -174f));
        hud.SiegeText = MakeLabel(canvasGo.transform, "", new Vector2(0f, -30f), TextAnchor.MiddleCenter, "SiegeText");

        // Fishing bite prompt (top center, hidden).
        Text biteText = MakeLabel(canvasGo.transform, "Brania!", new Vector2(0f, -240f), TextAnchor.MiddleCenter, "BitePrompt");
        biteText.fontSize = 40;
        biteText.color = new Color(1f, 0.85f, 0.3f);
        hud.BitePrompt = biteText.gameObject;
        hud.BitePrompt.SetActive(false);

        // Bottom-left action buttons.
        Button axeBtn = MakeButton(canvasGo.transform, "Topór", new Vector2(36f, 150f), new Vector2(150f, 150f));
        UnityEventTools.AddVoidPersistentListener(axeBtn.onClick, hud.OnAxeButton);
        Button berryBtn = MakeButton(canvasGo.transform, "Jagoda", new Vector2(200f, 150f), new Vector2(110f, 110f));
        UnityEventTools.AddVoidPersistentListener(berryBtn.onClick, hud.OnEatBerryButton);
        Button meatBtn = MakeButton(canvasGo.transform, "Mięso", new Vector2(200f, 280f), new Vector2(110f, 110f));
        UnityEventTools.AddVoidPersistentListener(meatBtn.onClick, hud.OnEatMeatButton);
        Button fishBtn = MakeButton(canvasGo.transform, "Ryba", new Vector2(200f, 410f), new Vector2(110f, 110f));
        UnityEventTools.AddVoidPersistentListener(fishBtn.onClick, hud.OnEatFishButton);
        Button planBtn = MakeButton(canvasGo.transform, "Plan", new Vector2(36f, 320f), new Vector2(150f, 90f));
        UnityEventTools.AddVoidPersistentListener(planBtn.onClick, hud.OnTogglePlan);
        Button invBtn = MakeButton(canvasGo.transform, "Plecak", new Vector2(36f, 430f), new Vector2(150f, 90f));
        UnityEventTools.AddVoidPersistentListener(invBtn.onClick, hud.OnToggleInventory);

        // Right side above the joystick: Use (boat) and Fish.
        Button useBtn = MakeButton(canvasGo.transform, "Użyj", new Vector2(-360f, 150f), new Vector2(130f, 130f), anchorRight: true);
        UnityEventTools.AddVoidPersistentListener(useBtn.onClick, hud.OnUseButton);
        Button castBtn = MakeButton(canvasGo.transform, "Łów", new Vector2(-360f, 300f), new Vector2(130f, 110f), anchorRight: true);
        UnityEventTools.AddVoidPersistentListener(castBtn.onClick, hud.OnFishButton);

        // Build menu toggle + panel with all 18 pieces (2 rows of 9).
        Button buildBtn = MakeButton(canvasGo.transform, "Budowa", new Vector2(-170f, 150f), new Vector2(150f, 110f), anchorRight: true);
        UnityEventTools.AddVoidPersistentListener(buildBtn.onClick, hud.OnToggleBuildMenu);

        GameObject panel = MakePanel(canvasGo.transform, "BuildMenuPanel", new Vector2(0f, 470f), new Vector2(1020f, 330f));
        hud.BuildMenuPanel = panel;
        var buildButtons = new Button[BuildingSystem.AllTypes.Length];
        var buildLabels = new Text[BuildingSystem.AllTypes.Length];
        for (int i = 0; i < BuildingSystem.AllTypes.Length; i++)
        {
            int row = i / 9;
            int col = i % 9;
            Vector2 pos = new Vector2(-452f + col * 113f, row == 0 ? 82f : -82f);
            Button b = MakeButton(panel.transform, "?", pos, new Vector2(104f, 140f), centerAnchor: true);
            Text label = FindLabel(b);
            label.fontSize = 16;
            BuildingButton bb = b.gameObject.AddComponent<BuildingButton>();
            bb.TypeIndex = (int)BuildingSystem.AllTypes[i];
            buildButtons[i] = b;
            buildLabels[i] = label;
        }
        hud.BuildButtons = buildButtons;
        hud.BuildButtonLabels = buildLabels;
        panel.SetActive(false);

        // Plan panel (center).
        GameObject planPanel = MakePanel(canvasGo.transform, "PlanPanel", Vector2.zero, new Vector2(840f, 920f), center: true);
        hud.PlanPanel = planPanel;
        hud.PlanText = MakeCenterText(planPanel.transform, "", new Vector2(0f, 40f), new Vector2(780f, 760f), 22, TextAnchor.UpperLeft);
        Button planClose = MakeButton(planPanel.transform, "Zamknij", new Vector2(0f, -390f), new Vector2(280f, 84f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(planClose.onClick, hud.OnTogglePlan);
        planPanel.SetActive(false);

        // Inventory panel with workbench crafting.
        GameObject invPanel = MakePanel(canvasGo.transform, "InventoryPanel", Vector2.zero, new Vector2(700f, 880f), center: true);
        hud.InventoryPanel = invPanel;
        hud.InventoryText = MakeCenterText(invPanel.transform, "", new Vector2(0f, 90f), new Vector2(640f, 560f), 24, TextAnchor.UpperLeft);
        Button craftBoat = MakeButton(invPanel.transform, "Łódź", new Vector2(-220f, -290f), new Vector2(200f, 92f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(craftBoat.onClick, hud.OnCraftBoat);
        Button craftRod = MakeButton(invPanel.transform, "Wędka", new Vector2(0f, -290f), new Vector2(200f, 92f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(craftRod.onClick, hud.OnCraftRod);
        Button craftGold = MakeButton(invPanel.transform, "Złota wędka", new Vector2(220f, -290f), new Vector2(200f, 92f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(craftGold.onClick, hud.OnCraftGoldenRod);
        Button invClose = MakeButton(invPanel.transform, "Zamknij", new Vector2(0f, -385f), new Vector2(280f, 84f), centerAnchor: true);
        UnityEventTools.AddVoidPersistentListener(invClose.onClick, hud.OnToggleInventory);
        invPanel.SetActive(false);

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

        BuildMenus(canvasGo.transform, menu);
        return hud;
    }

    // ---------- Main menu / settings / how-to ----------

    private static void BuildMenus(Transform canvas, MenuController menu)
    {
        // Main menu panel.
        GameObject main = MakePanel(canvas, "MainMenuPanel", Vector2.zero, new Vector2(780f, 1020f), center: true);
        menu.MainMenuPanel = main;
        menu.TitleText = MakeCenterText(main.transform, "Bór: Wieża Przetrwania", new Vector2(0f, 360f), new Vector2(720f, 130f), 46, TextAnchor.MiddleCenter);
        Button newBtn = MakeButton(main.transform, "Nowa gra", new Vector2(0f, 200f), new Vector2(430f, 110f), centerAnchor: true);
        menu.NewButtonText = FindLabel(newBtn);
        UnityEventTools.AddVoidPersistentListener(newBtn.onClick, menu.OnNewGame);
        Button contBtn = MakeButton(main.transform, "Kontynuuj", new Vector2(0f, 70f), new Vector2(430f, 110f), centerAnchor: true);
        menu.ContinueButtonText = FindLabel(contBtn);
        UnityEventTools.AddVoidPersistentListener(contBtn.onClick, menu.OnContinue);
        Button setBtn = MakeButton(main.transform, "Ustawienia", new Vector2(0f, -60f), new Vector2(430f, 110f), centerAnchor: true);
        menu.SettingsButtonText = FindLabel(setBtn);
        UnityEventTools.AddVoidPersistentListener(setBtn.onClick, menu.OnOpenSettings);
        Button howBtn = MakeButton(main.transform, "Jak grać", new Vector2(0f, -190f), new Vector2(430f, 110f), centerAnchor: true);
        menu.HowToButtonText = FindLabel(howBtn);
        UnityEventTools.AddVoidPersistentListener(howBtn.onClick, menu.OnOpenHowTo);
        Button googleBtn = MakeButton(main.transform, "Google: Sign in", new Vector2(0f, -330f), new Vector2(430f, 100f), centerAnchor: true);
        menu.GoogleButtonText = FindLabel(googleBtn);
        UnityEventTools.AddVoidPersistentListener(googleBtn.onClick, menu.OnGoogleButton);

        // Settings panel: language cycle button + camera slider.
        GameObject settings = MakePanel(canvas, "SettingsPanel", Vector2.zero, new Vector2(780f, 840f), center: true);
        menu.SettingsPanel = settings;
        menu.SettingsTitleText = MakeCenterText(settings.transform, "Ustawienia", new Vector2(0f, 320f), new Vector2(700f, 90f), 38, TextAnchor.MiddleCenter);
        menu.LanguageLabelText = MakeCenterText(settings.transform, "Język", new Vector2(0f, 210f), new Vector2(700f, 60f), 28, TextAnchor.MiddleCenter);
        Button langBtn = MakeButton(settings.transform, "Polski", new Vector2(0f, 120f), new Vector2(430f, 100f), centerAnchor: true);
        menu.LanguageCycleButton = langBtn;
        menu.LanguageValueText = FindLabel(langBtn);
        menu.CameraLabelText = MakeCenterText(settings.transform, "Odległość kamery", new Vector2(0f, 10f), new Vector2(700f, 60f), 28, TextAnchor.MiddleCenter);
        menu.CameraSlider = MakeSlider(settings.transform, new Vector2(0f, -70f), new Vector2(430f, 44f));
        Button setBack = MakeButton(settings.transform, "Wstecz", new Vector2(0f, -230f), new Vector2(320f, 100f), centerAnchor: true);
        menu.SettingsBackText = FindLabel(setBack);
        UnityEventTools.AddVoidPersistentListener(setBack.onClick, menu.OnBackToMenu);
        settings.SetActive(false);

        // How-to panel.
        GameObject howto = MakePanel(canvas, "HowToPanel", Vector2.zero, new Vector2(840f, 1060f), center: true);
        menu.HowToPanel = howto;
        menu.HowToTitleText = MakeCenterText(howto.transform, "Jak grać", new Vector2(0f, 450f), new Vector2(760f, 90f), 38, TextAnchor.MiddleCenter);
        menu.HowToBodyText = MakeCenterText(howto.transform, "", new Vector2(0f, 30f), new Vector2(760f, 720f), 25, TextAnchor.UpperLeft);
        Button howBack = MakeButton(howto.transform, "Wstecz", new Vector2(0f, -440f), new Vector2(320f, 100f), centerAnchor: true);
        menu.HowToBackText = FindLabel(howBack);
        UnityEventTools.AddVoidPersistentListener(howBack.onClick, menu.OnBackToMenu);
        howto.SetActive(false);
    }

    // ---------- Widget helpers ----------

    private static Text FindLabel(Button button) => button.GetComponentInChildren<Text>();

    private static Text MakeCenterText(Transform parent, string text, Vector2 pos, Vector2 size, int fontSize, TextAnchor anchor)
    {
        GameObject go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.AddComponent<Text>();
        t.font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
        t.fontSize = fontSize;
        t.alignment = anchor;
        t.color = Color.white;
        t.text = text;
        return t;
    }

    private static Slider MakeSlider(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject("Slider");
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.5f);

        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(go.transform, false);
        RectTransform frt = fillGo.AddComponent<RectTransform>();
        frt.anchorMin = new Vector2(0f, 0.25f);
        frt.anchorMax = new Vector2(1f, 0.75f);
        frt.offsetMin = new Vector2(4f, 0f);
        frt.offsetMax = new Vector2(-4f, 0f);
        Image fillImg = fillGo.AddComponent<Image>();
        fillImg.color = new Color(0.85f, 0.65f, 0.20f);

        GameObject handleGo = new GameObject("Handle");
        handleGo.transform.SetParent(go.transform, false);
        RectTransform hrt = handleGo.AddComponent<RectTransform>();
        hrt.anchorMin = hrt.anchorMax = new Vector2(0f, 0.5f);
        hrt.sizeDelta = new Vector2(52f, 52f);
        Image handleImg = handleGo.AddComponent<Image>();
        handleImg.color = Color.white;

        Slider slider = go.AddComponent<Slider>();
        slider.fillRect = frt;
        slider.handleRect = hrt;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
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
        t.font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
        t.fontSize = 26;
        t.alignment = anchor;
        t.color = Color.white;
        t.text = text;
        return t;
    }

    private static Text MakeCaption(Transform parent, string text, Vector2 anchoredPos)
    {
        Text t = MakeLabel(parent, text, anchoredPos, TextAnchor.MiddleRight, "Caption" + text);
        t.fontSize = 22;
        t.color = new Color(1f, 1f, 1f, 0.75f);
        return t;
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
        label.font = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf"));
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
