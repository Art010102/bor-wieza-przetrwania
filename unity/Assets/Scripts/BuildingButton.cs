using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Build-menu button: carries its BuildingType index and wires its own
/// click at runtime, so the SceneBuilder does not need persistent
/// int-argument UnityEvents in the saved scene.
/// </summary>
[RequireComponent(typeof(Button))]
public class BuildingButton : MonoBehaviour
{
    public int TypeIndex;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(OnClick);
    }

    private void OnClick()
    {
        HUDController hud = FindFirstObjectByType<HUDController>();
        if (hud != null) hud.OnSelectBuilding(TypeIndex);
    }
}
