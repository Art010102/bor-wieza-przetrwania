using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// uGUI HUD: HP and hunger bars, level + XP bar, resource counters
/// (wood, berry, fiber, meat, fish), the 18-piece build menu with
/// level locks, action buttons (axe, eat berry/meat/fish, Use for the
/// boat, Fish), the Development plan panel, the inventory panel with
/// workbench crafting, the pause panel and the fishing bite prompt.
/// All widgets are created by Assets/Editor/SceneBuilder.cs and wired
/// into the public fields below. Texts re-localize at runtime through
/// Localization.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Bars")]
    public Image HpFill;
    public Image HungerFill;
    public Image XpFill;
    public Text HpText;
    public Text HungerText;
    public Text LevelText;

    [Header("Resources")]
    public Text WoodText;
    public Text BerryText;
    public Text FiberText;
    public Text MeatText;
    public Text FishText;
    public Text WoodCaption;
    public Text BerryCaption;
    public Text FiberCaption;
    public Text MeatCaption;
    public Text FishCaption;

    [Header("Panels")]
    public GameObject BuildMenuPanel;
    public GameObject PausePanel;
    public GameObject PlanPanel;
    public GameObject InventoryPanel;
    public Text PlanText;
    public Text InventoryText;
    public Text SiegeText;
    public GameObject BitePrompt;

    [Header("Build buttons (18, created by SceneBuilder)")]
    public Button[] BuildButtons;
    public Text[] BuildButtonLabels;

    private PlayerController _player;
    private ProgressionSystem _progression;

    private void Start()
    {
        _player = GameManager.Instance != null ? GameManager.Instance.Player : FindFirstObjectByType<PlayerController>();
        _progression = GameManager.Instance != null ? GameManager.Instance.Progression : FindFirstObjectByType<ProgressionSystem>();
        if (GameManager.Instance != null)
            GameManager.Instance.OnResourcesChanged += RefreshResources;
        if (_progression != null)
            _progression.OnXpChanged += RefreshProgression;
        Localization.OnLanguageChanged += RefreshAllTexts;
        RefreshResources();
        RefreshProgression();
        RefreshAllTexts();
        ShowPause(false);
        ShowBitePrompt(false);
        if (BuildMenuPanel != null) BuildMenuPanel.SetActive(false);
        if (PlanPanel != null) PlanPanel.SetActive(false);
        if (InventoryPanel != null) InventoryPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnResourcesChanged -= RefreshResources;
        if (_progression != null)
            _progression.OnXpChanged -= RefreshProgression;
        Localization.OnLanguageChanged -= RefreshAllTexts;
    }

    private void Update()
    {
        if (_player == null) return;
        if (HpFill != null) HpFill.fillAmount = (float)_player.Hp / _player.MaxHp;
        if (HungerFill != null) HungerFill.fillAmount = _player.Hunger / 100f;
        if (HpText != null) HpText.text = _player.Hp + " / " + _player.MaxHp;
        if (HungerText != null) HungerText.text = Mathf.CeilToInt(_player.Hunger).ToString();
        if (SiegeText != null && GameManager.Instance != null && GameManager.Instance.Siege != null)
        {
            int alive = GameManager.Instance.Siege.AliveCount;
            SiegeText.text = alive > 0 ? Localization.Format("siege_wolves", alive) : "";
        }
    }

    public void RefreshResources()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (WoodText != null) WoodText.text = gm.Wood.ToString();
        if (BerryText != null) BerryText.text = gm.Berry.ToString();
        if (FiberText != null) FiberText.text = gm.Fiber.ToString();
        if (MeatText != null) MeatText.text = gm.RawMeat + " / " + gm.CookedMeat;
        if (FishText != null) FishText.text = gm.RawFish + " / " + gm.CookedFish;
        RefreshBuildButtons();
        RefreshInventoryText();
    }

    public void RefreshProgression()
    {
        if (_progression == null) return;
        if (LevelText != null)
            LevelText.text = Localization.Get("level") + " " + _progression.Level + "  •  " + _progression.TotalXp + " " + Localization.Get("xp");
        if (XpFill != null) XpFill.fillAmount = _progression.LevelProgress();
        RefreshBuildButtons();
        RefreshPlanText();
        RefreshInventoryText();
    }

    private void RefreshAllTexts()
    {
        if (WoodCaption != null) WoodCaption.text = Localization.Get("wood");
        if (BerryCaption != null) BerryCaption.text = Localization.Get("berry");
        if (FiberCaption != null) FiberCaption.text = Localization.Get("fiber");
        if (MeatCaption != null) MeatCaption.text = Localization.Get("meat_cooked");
        if (FishCaption != null) FishCaption.text = Localization.Get("fish_cooked");
        RefreshProgression();
        RefreshResources();
    }

    /// <summary>Build buttons show name + cost, or the required level while locked.</summary>
    public void RefreshBuildButtons()
    {
        if (BuildButtons == null) return;
        for (int i = 0; i < BuildButtons.Length && i < BuildingSystem.AllTypes.Length; i++)
        {
            BuildingType type = BuildingSystem.AllTypes[i];
            bool unlocked = _progression == null || _progression.IsUnlocked(type);
            if (BuildButtons[i] != null) BuildButtons[i].interactable = unlocked;
            if (BuildButtonLabels != null && i < BuildButtonLabels.Length && BuildButtonLabels[i] != null)
            {
                if (unlocked)
                {
                    BuildingSystem.GetCost(type, out int wood, out int fiber);
                    BuildButtonLabels[i].text = Localization.BuildingName(type) + "\n" + wood + " / " + fiber;
                }
                else
                {
                    BuildButtonLabels[i].text = Localization.BuildingName(type) + "\n"
                        + Localization.Format("locked_level", ProgressionSystem.RequiredLevel(type));
                }
            }
        }
    }

    public void RefreshPlanText()
    {
        if (PlanText == null || _progression == null) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Localization.Get("plan_title"));
        for (int level = 1; level <= ProgressionSystem.MaxLevel; level++)
        {
            string marker = level == _progression.Level ? "▶ " : (level < _progression.Level ? "✓ " : "  ");
            sb.Append(marker);
            sb.Append(Localization.Get("level")).Append(' ').Append(level);
            sb.Append(" (").Append(ProgressionSystem.Thresholds[level - 1]).Append(' ').Append(Localization.Get("xp")).Append("): ");
            var names = new System.Collections.Generic.List<string>();
            foreach (BuildingType t in ProgressionSystem.UnlocksAtLevel(level))
                names.Add(Localization.BuildingName(t));
            if (level == 5) { names.Add(Localization.Get("craft_boat")); names.Add(Localization.Get("craft_rod")); }
            if (level == 10) names.Add(Localization.Get("craft_golden_rod"));
            sb.AppendLine(string.Join(", ", names));
        }
        PlanText.text = sb.ToString();
    }

    public void RefreshInventoryText()
    {
        if (InventoryText == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Localization.Get("inventory_title"));
        sb.AppendLine(Localization.Get("wood") + ": " + gm.Wood);
        sb.AppendLine(Localization.Get("berry") + ": " + gm.Berry);
        sb.AppendLine(Localization.Get("fiber") + ": " + gm.Fiber);
        sb.AppendLine(Localization.Get("meat_raw") + ": " + gm.RawMeat + "  •  " + Localization.Get("meat_cooked") + ": " + gm.CookedMeat);
        sb.AppendLine(Localization.Get("fish_raw") + ": " + gm.RawFish + "  •  " + Localization.Get("fish_cooked") + ": " + gm.CookedFish);
        sb.AppendLine(Localization.Get("craft_boat") + ": " + (gm.HasBoat ? Localization.Get("owned") : "-"));
        sb.AppendLine(Localization.Get("craft_rod") + ": " + (gm.HasRod ? Localization.Get("owned") : "-"));
        sb.AppendLine(Localization.Get("craft_golden_rod") + ": " + (gm.HasGoldenRod ? Localization.Get("owned") : "-"));
        InventoryText.text = sb.ToString();
    }

    public void ShowBitePrompt(bool show)
    {
        if (BitePrompt != null) BitePrompt.SetActive(show);
    }

    // ---- Button handlers (wired in SceneBuilder) ----

    public void OnAxeButton()
    {
        if (_player != null) _player.SwingAxe();
    }

    public void OnEatBerryButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.EatBerry();
    }

    public void OnEatMeatButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.EatCookedMeat();
    }

    public void OnEatFishButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.EatCookedFish();
    }

    public void OnUseButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.Interact();
    }

    public void OnFishButton()
    {
        FishingSystem fishing = GameManager.Instance != null ? GameManager.Instance.Fishing : null;
        if (fishing != null && fishing.OnFishButton()) ShowBitePrompt(false);
    }

    public void OnToggleBuildMenu()
    {
        if (BuildMenuPanel != null) BuildMenuPanel.SetActive(!BuildMenuPanel.activeSelf);
        RefreshBuildButtons();
    }

    public void OnTogglePlan()
    {
        if (PlanPanel != null) PlanPanel.SetActive(!PlanPanel.activeSelf);
        RefreshPlanText();
    }

    public void OnToggleInventory()
    {
        if (InventoryPanel != null) InventoryPanel.SetActive(!InventoryPanel.activeSelf);
        RefreshInventoryText();
    }

    public void OnCraftBoat()
    {
        if (GameManager.Instance != null) GameManager.Instance.CraftBoat();
        RefreshInventoryText();
    }

    public void OnCraftRod()
    {
        if (GameManager.Instance != null) GameManager.Instance.CraftRod();
        RefreshInventoryText();
    }

    public void OnCraftGoldenRod()
    {
        if (GameManager.Instance != null) GameManager.Instance.CraftGoldenRod();
        RefreshInventoryText();
    }

    public void OnSelectBuilding(int typeIndex)
    {
        if (GameManager.Instance != null && GameManager.Instance.Buildings != null)
        {
            // typeIndex is the BuildingType value; SceneBuilder passes the enum value.
            if (typeIndex >= 0 && typeIndex < System.Enum.GetValues(typeof(BuildingType)).Length)
                GameManager.Instance.Buildings.Select((BuildingType)typeIndex);
        }
    }

    public void OnCancelBuilding()
    {
        if (GameManager.Instance != null && GameManager.Instance.Buildings != null)
            GameManager.Instance.Buildings.CancelSelection();
    }

    public void OnPauseButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.TogglePause();
    }

    public void OnResumeButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
    }

    public void OnSaveButton()
    {
        SaveSystem.SaveFromGame();
        if (GoogleAuth.Instance != null) GoogleAuth.Instance.SyncCurrentSaveToCloud();
    }

    public void ShowPause(bool show)
    {
        if (PausePanel != null) PausePanel.SetActive(show);
    }
}
