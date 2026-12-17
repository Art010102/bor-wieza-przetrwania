using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Main menu flow: the game starts on the main menu (time frozen).
/// New Game deletes the local save and reloads the scene fresh;
/// Continue closes the menu (the save was already auto-loaded by
/// GameManager). Settings holds the language switcher (7 languages,
/// Localization) and a camera distance slider. The how-to panel shows
/// the localized rules text. All panels and labels are created by
/// SceneBuilder and wired into the public fields below; this class
/// only holds behaviour and re-applies localized texts on language
/// change.
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("Panels")]
    public GameObject MainMenuPanel;
    public GameObject SettingsPanel;
    public GameObject HowToPanel;

    [Header("Labels (re-localized at runtime)")]
    public Text TitleText;
    public Text NewButtonText;
    public Text ContinueButtonText;
    public Text SettingsButtonText;
    public Text HowToButtonText;
    public Text GoogleButtonText;
    public Text SettingsTitleText;
    public Text LanguageLabelText;
    public Text CameraLabelText;
    public Text SettingsBackText;
    public Text HowToTitleText;
    public Text HowToBodyText;
    public Text HowToBackText;

    [Header("Settings controls")]
    public Button LanguageCycleButton;
    public Text LanguageValueText;
    public Slider CameraSlider;

    private static bool _startFreshAfterReload;

    private void Start()
    {
        if (LanguageCycleButton != null)
            LanguageCycleButton.onClick.AddListener(OnLanguageCycle);
        if (CameraSlider != null)
        {
            CameraSlider.minValue = 16f;
            CameraSlider.maxValue = 42f;
            CameraSlider.value = 26f;
            CameraSlider.onValueChanged.AddListener(OnCameraDistanceChanged);
        }
        Localization.OnLanguageChanged += RefreshTexts;
        if (GoogleAuth.Instance != null)
            GoogleAuth.Instance.OnSignInChanged += OnGoogleSignInChanged;
        RefreshTexts();

        if (_startFreshAfterReload)
        {
            _startFreshAfterReload = false;
            BeginGame();
        }
        else
        {
            ShowMainMenu();
        }
    }

    private void OnDestroy()
    {
        Localization.OnLanguageChanged -= RefreshTexts;
        if (GoogleAuth.Instance != null)
            GoogleAuth.Instance.OnSignInChanged -= OnGoogleSignInChanged;
    }

    public void ShowMainMenu()
    {
        if (MainMenuPanel != null) MainMenuPanel.SetActive(true);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        if (HowToPanel != null) HowToPanel.SetActive(false);
        Time.timeScale = 0f;
        if (GameManager.Instance != null) GameManager.Instance.GameStarted = false;
    }

    private void BeginGame()
    {
        if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        if (HowToPanel != null) HowToPanel.SetActive(false);
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.GameStarted = true;
    }

    // ---- Button handlers (wired in SceneBuilder) ----

    public void OnNewGame()
    {
        SaveSystem.DeleteSave();
        _startFreshAfterReload = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnContinue()
    {
        BeginGame();
    }

    public void OnOpenSettings()
    {
        if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
        if (SettingsPanel != null) SettingsPanel.SetActive(true);
    }

    public void OnOpenHowTo()
    {
        if (MainMenuPanel != null) MainMenuPanel.SetActive(false);
        if (HowToPanel != null) HowToPanel.SetActive(true);
    }

    public void OnBackToMenu()
    {
        if (SettingsPanel != null) SettingsPanel.SetActive(false);
        if (HowToPanel != null) HowToPanel.SetActive(false);
        if (MainMenuPanel != null) MainMenuPanel.SetActive(true);
    }

    public void OnGoogleButton()
    {
        if (GoogleAuth.Instance == null) return;
        if (GoogleAuth.Instance.IsSignedIn) GoogleAuth.Instance.SignOut();
        else GoogleAuth.Instance.SignIn();
    }

    private void OnGoogleSignInChanged(bool signedIn)
    {
        RefreshTexts();
    }

    /// <summary>Cycles to the next of the 7 languages.</summary>
    public void OnLanguageCycle()
    {
        int next = ((int)Localization.Current + 1) % Localization.LanguageNames.Length;
        Localization.SetLanguageByIndex(next);
    }

    private void OnCameraDistanceChanged(float value)
    {
        CameraFollow cam = FindFirstObjectByType<CameraFollow>();
        if (cam != null) cam.Distance = value;
    }

    private void RefreshTexts()
    {
        if (TitleText != null) TitleText.text = Localization.Get("game_title");
        if (NewButtonText != null) NewButtonText.text = Localization.Get("menu_new");
        if (ContinueButtonText != null) ContinueButtonText.text = Localization.Get("menu_continue");
        if (SettingsButtonText != null) SettingsButtonText.text = Localization.Get("menu_settings");
        if (HowToButtonText != null) HowToButtonText.text = Localization.Get("menu_howto");
        if (SettingsTitleText != null) SettingsTitleText.text = Localization.Get("settings_title");
        if (LanguageLabelText != null) LanguageLabelText.text = Localization.Get("settings_language");
        if (CameraLabelText != null) CameraLabelText.text = Localization.Get("settings_camera");
        if (SettingsBackText != null) SettingsBackText.text = Localization.Get("back");
        if (HowToTitleText != null) HowToTitleText.text = Localization.Get("howto_title");
        if (HowToBodyText != null) HowToBodyText.text = Localization.Get("howto_body");
        if (HowToBackText != null) HowToBackText.text = Localization.Get("back");
        if (GoogleButtonText != null)
        {
            GoogleAuth auth = GoogleAuth.Instance;
            GoogleButtonText.text = auth != null && auth.IsSignedIn
                ? "Google: " + auth.PlayerName
                : "Google: Sign in";
        }
        if (LanguageValueText != null)
            LanguageValueText.text = Localization.LanguageNames[(int)Localization.Current];
    }
}
