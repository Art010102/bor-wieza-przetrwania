using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// uGUI HUD: HP and hunger bars, resource counters, build menu buttons,
/// axe / eat buttons, pause panel. All widgets are created by
/// Assets/Editor/SceneBuilder.cs and wired into the public fields below.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Bars")]
    public Image HpFill;
    public Image HungerFill;
    public Text HpText;
    public Text HungerText;

    [Header("Resources")]
    public Text WoodText;
    public Text BerryText;
    public Text FiberText;
    public Text MeatText;

    [Header("Panels")]
    public GameObject BuildMenuPanel;
    public GameObject PausePanel;
    public Text SiegeText;

    private PlayerController _player;

    private void Start()
    {
        _player = GameManager.Instance != null ? GameManager.Instance.Player : FindObjectOfType<PlayerController>();
        if (GameManager.Instance != null)
            GameManager.Instance.OnResourcesChanged += RefreshResources;
        RefreshResources();
        ShowPause(false);
        if (BuildMenuPanel != null) BuildMenuPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnResourcesChanged -= RefreshResources;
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
            SiegeText.text = alive > 0 ? "Wilki oblężnicze: " + alive : "";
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

    public void OnToggleBuildMenu()
    {
        if (BuildMenuPanel != null) BuildMenuPanel.SetActive(!BuildMenuPanel.activeSelf);
    }

    public void OnSelectBuilding(int typeIndex)
    {
        if (GameManager.Instance != null && GameManager.Instance.Buildings != null)
            GameManager.Instance.Buildings.Select((BuildingType)typeIndex);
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
    }

    public void ShowPause(bool show)
    {
        if (PausePanel != null) PausePanel.SetActive(show);
    }
}
