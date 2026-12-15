using System;
using UnityEngine;

/// <summary>
/// Central game state: resources, references to the main systems, pause,
/// save/load hooks. One instance, created by the SceneBuilder scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int Wood { get; private set; }
    public int Berry { get; private set; }
    public int Fiber { get; private set; }
    public int RawMeat { get; private set; }
    public int CookedMeat { get; private set; }

    public event Action OnResourcesChanged;

    public PlayerController Player;
    public IslandGenerator Island;
    public BuildingSystem Buildings;
    public SiegeManager Siege;
    public HUDController Hud;

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        if (Player == null) Player = FindObjectOfType<PlayerController>();
        if (Island == null) Island = FindObjectOfType<IslandGenerator>();
        if (Buildings == null) Buildings = FindObjectOfType<BuildingSystem>();
        if (Siege == null) Siege = FindObjectOfType<SiegeManager>();
        if (Hud == null) Hud = FindObjectOfType<HUDController>();

        // Six wild wolves live on the island from the start (web version rule).
        if (Island != null)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 p = Island.RandomLandPoint(0.75f);
                WolfAI.CreateWolf(new Vector3(p.x, 0f, p.y), siege: false);
            }
        }
        SaveSystem.TryLoadIntoGame();
    }

    public void AddResource(ResourceKind kind, int amount)
    {
        switch (kind)
        {
            case ResourceKind.Wood: Wood += amount; break;
            case ResourceKind.Berry: Berry += amount; break;
            case ResourceKind.Fiber: Fiber += amount; break;
        }
        OnResourcesChanged?.Invoke();
    }

    public void AddMeat(bool cooked, int amount)
    {
        if (cooked) CookedMeat += amount; else RawMeat += amount;
        OnResourcesChanged?.Invoke();
    }

    public bool Spend(int wood, int fiber)
    {
        if (Wood < wood || Fiber < fiber) return false;
        Wood -= wood;
        Fiber -= fiber;
        OnResourcesChanged?.Invoke();
        return true;
    }

    public bool EatBerry()
    {
        if (Berry <= 0 || Player == null) return false;
        Berry--;
        Player.AddHunger(30f);
        OnResourcesChanged?.Invoke();
        return true;
    }

    public bool EatCookedMeat()
    {
        if (CookedMeat <= 0 || Player == null) return false;
        CookedMeat--;
        Player.Heal(5);
        Player.AddHunger(20f);
        OnResourcesChanged?.Invoke();
        return true;
    }

    /// <summary>Campfire cooking: one raw meat becomes cooked after 4 s near a fire (handled by BuildingSystem).</summary>
    public bool ConvertRawMeatToCooked()
    {
        if (RawMeat <= 0) return false;
        RawMeat--;
        CookedMeat++;
        OnResourcesChanged?.Invoke();
        return true;
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (Hud != null) Hud.ShowPause(paused);
    }

    public void TogglePause() => SetPaused(!IsPaused);

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        if (Input.GetKeyDown(KeyCode.F5)) SaveSystem.SaveFromGame();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveSystem.SaveFromGame();
    }

    // ---- Save data application (used by SaveSystem) ----

    public SaveData CaptureState()
    {
        var data = new SaveData
        {
            wood = Wood, berry = Berry, fiber = Fiber,
            rawMeat = RawMeat, cookedMeat = CookedMeat
        };
        if (Player != null)
        {
            data.playerX = Player.transform.position.x;
            data.playerZ = Player.transform.position.z;
            data.hp = Player.Hp;
            data.hunger = Player.Hunger;
        }
        if (Buildings != null) data.buildings = Buildings.CaptureBuildings();
        return data;
    }

    public void ApplyState(SaveData data)
    {
        Wood = data.wood; Berry = data.berry; Fiber = data.fiber;
        RawMeat = data.rawMeat; CookedMeat = data.cookedMeat;
        if (Player != null)
        {
            Player.transform.position = new Vector3(data.playerX, 0f, data.playerZ);
            Player.RestoreStats(data.hp, data.hunger);
        }
        if (Buildings != null) Buildings.RestoreBuildings(data.buildings);
        OnResourcesChanged?.Invoke();
    }
}
