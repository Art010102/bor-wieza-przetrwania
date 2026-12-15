using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BuildingType { Floor, Wall, Door, Bed, Campfire, Catapult }

/// <summary>One placed building piece. Wolves bite it; durability in hits (web version: 5, catapult 2).</summary>
public class BuildingPiece : MonoBehaviour
{
    public BuildingType Type;
    public int MaxHp = 5;
    public int Hp { get; private set; }
    public bool IsDestroyed => Hp <= 0;

    private void Awake() => Hp = MaxHp;

    public void RestoreHp(int hp) => Hp = Mathf.Clamp(hp, 1, MaxHp);

    public void TakeDamage(int amount)
    {
        if (IsDestroyed) return;
        Hp -= amount;
        transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, (float)Hp / MaxHp);
        if (Hp <= 0)
        {
            if (GameManager.Instance != null && GameManager.Instance.Buildings != null)
                GameManager.Instance.Buildings.Unregister(this);
            Destroy(gameObject);
        }
    }
}

/// <summary>
/// Building placement: pick a piece in the HUD build menu, a ghost follows
/// the grid cell in front of the player (or under the mouse ray), tap/click
/// to place. Costs from the web version. Placing the first piece starts
/// the wolf siege. Campfires cook raw meat (4 s per piece, as in the web
/// version) while the player stands close.
/// </summary>
public class BuildingSystem : MonoBehaviour
{
    public float GridSize = 2f;
    public float PlaceRange = 9f;

    public bool IsBuildMode => _selected.HasValue;
    public IReadOnlyList<BuildingPiece> Pieces => _pieces;

    private readonly List<BuildingPiece> _pieces = new List<BuildingPiece>();
    private BuildingType? _selected;
    private GameObject _ghost;
    private float _cookTimer;

    public static void GetCost(BuildingType type, out int wood, out int fiber)
    {
        switch (type)
        {
            case BuildingType.Floor: wood = 3; fiber = 0; break;
            case BuildingType.Wall: wood = 4; fiber = 0; break;
            case BuildingType.Door: wood = 4; fiber = 2; break;
            case BuildingType.Bed: wood = 6; fiber = 4; break;
            case BuildingType.Campfire: wood = 5; fiber = 2; break;
            case BuildingType.Catapult: wood = 8; fiber = 4; break;
            default: wood = 0; fiber = 0; break;
        }
    }

    public static int GetDurability(BuildingType type) => type == BuildingType.Catapult ? 2 : 5;

    public void Select(BuildingType type)
    {
        _selected = type;
        RefreshGhost();
    }

    public void CancelSelection()
    {
        _selected = null;
        RefreshGhost();
    }

    private void RefreshGhost()
    {
        if (_ghost != null) Destroy(_ghost);
        _ghost = null;
        if (_selected.HasValue)
        {
            _ghost = BuildPieceVisual(_selected.Value, ghost: true);
            _ghost.name = "BuildGhost";
        }
    }

    private void Update()
    {
        UpdateCooking();

        if (!IsBuildMode) return;
        Vector3 cell = CurrentTargetCell();
        if (_ghost != null)
        {
            _ghost.transform.position = cell;
            if (GameManager.Instance.Player != null)
            {
                Vector3 look = cell - GameManager.Instance.Player.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    _ghost.transform.rotation = Quaternion.LookRotation(look, Vector3.up);
            }
        }

        bool placePressed = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
        if (placePressed && !IsPointerOverBuildButton()) TryPlace(cell);
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q)) CancelSelection();
    }

    private bool IsPointerOverBuildButton()
    {
        // HUD buttons live on the left/bottom UI; treat touches starting in
        // the bottom 22 percent of the screen as UI, not placement.
        Vector2 p = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        return p.y < Screen.height * 0.22f;
    }

    private Vector3 CurrentTargetCell()
    {
        PlayerController player = GameManager.Instance.Player;
        Vector3 raw;
        Camera cam = Camera.main;
        if (cam != null && Input.touchCount == 0 && Application.isEditor)
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            raw = ray.origin + ray.direction * (ray.origin.y / Mathf.Max(0.2f, -ray.direction.y));
            raw.y = 0f;
            if (player != null && Vector3.Distance(raw, player.transform.position) > PlaceRange)
                raw = player.transform.position + player.transform.forward * 4f;
        }
        else if (player != null)
        {
            raw = player.transform.position + player.transform.forward * 4f;
        }
        else
        {
            raw = Vector3.zero;
        }
        return new Vector3(Mathf.Round(raw.x / GridSize) * GridSize, 0f, Mathf.Round(raw.z / GridSize) * GridSize);
    }

    private void TryPlace(Vector3 cell)
    {
        if (!_selected.HasValue) return;
        BuildingType type = _selected.Value;
        GetCost(type, out int wood, out int fiber);
        if (!GameManager.Instance.Spend(wood, fiber)) return;

        PlacePiece(type, cell, GameManager.Instance.Player != null ? GameManager.Instance.Player.transform.eulerAngles.y : 0f, GetDurability(type));
    }

    public BuildingPiece PlacePiece(BuildingType type, Vector3 position, float rotY, int hp)
    {
        GameObject go = BuildPieceVisual(type, ghost: false);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        BuildingPiece piece = go.AddComponent<BuildingPiece>();
        piece.Type = type;
        piece.MaxHp = GetDurability(type);
        piece.RestoreHp(hp);
        _pieces.Add(piece);

        if (type == BuildingType.Catapult) go.AddComponent<CatapultTower>();
        if (_pieces.Count == 1 && GameManager.Instance.Siege != null)
            GameManager.Instance.Siege.NotifyFirstBuilding();
        return piece;
    }

    public void Unregister(BuildingPiece piece) => _pieces.Remove(piece);

    // ---- Campfire cooking ----

    private void UpdateCooking()
    {
        PlayerController player = GameManager.Instance != null ? GameManager.Instance.Player : null;
        if (player == null || GameManager.Instance.RawMeat <= 0) { _cookTimer = 0f; return; }
        bool nearFire = false;
        foreach (BuildingPiece piece in _pieces)
        {
            if (piece.Type == BuildingType.Campfire && !piece.IsDestroyed
                && Vector3.Distance(piece.transform.position, player.transform.position) < 3.5f)
            {
                nearFire = true;
                break;
            }
        }
        if (!nearFire) { _cookTimer = 0f; return; }
        _cookTimer += Time.deltaTime;
        if (_cookTimer >= 4f)
        {
            _cookTimer = 0f;
            GameManager.Instance.ConvertRawMeatToCooked();
        }
    }

    // ---- Save / restore ----

    public List<BuildingRecord> CaptureBuildings()
    {
        var list = new List<BuildingRecord>();
        foreach (BuildingPiece piece in _pieces)
        {
            list.Add(new BuildingRecord
            {
                type = piece.Type.ToString(),
                x = piece.transform.position.x,
                z = piece.transform.position.z,
                rotY = piece.transform.eulerAngles.y,
                hp = piece.Hp
            });
        }
        return list;
    }

    public void RestoreBuildings(List<BuildingRecord> records)
    {
        if (records == null) return;
        foreach (BuildingRecord r in records)
        {
            if (System.Enum.TryParse(r.type, out BuildingType type))
                PlacePiece(type, new Vector3(r.x, 0f, r.z), r.rotY, Mathf.Max(1, r.hp));
        }
    }

    // ---- Visuals ----

    public static GameObject BuildPieceVisual(BuildingType type, bool ghost)
    {
        GameObject root = new GameObject(type.ToString());
        Color wood = new Color(0.55f, 0.38f, 0.20f);
        Color woodDark = new Color(0.42f, 0.28f, 0.14f);
        Color stone = new Color(0.45f, 0.45f, 0.47f);
        Color cloth = new Color(0.80f, 0.74f, 0.60f);

        switch (type)
        {
            case BuildingType.Floor:
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(2f, 0.16f, 2f), wood, "Planks");
                break;
            case BuildingType.Wall:
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 1.1f, -0.9f), new Vector3(2f, 2.2f, 0.18f), wood, "WallPlanks");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 2.25f, -0.9f), new Vector3(2.1f, 0.16f, 0.24f), woodDark, "WallTop");
                break;
            case BuildingType.Door:
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(-0.85f, 1.1f, -0.9f), new Vector3(0.3f, 2.2f, 0.18f), wood, "PostL");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0.85f, 1.1f, -0.9f), new Vector3(0.3f, 2.2f, 0.18f), wood, "PostR");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 2.2f, -0.9f), new Vector3(2f, 0.2f, 0.2f), woodDark, "Lintel");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.95f, -0.88f), new Vector3(1.3f, 1.9f, 0.10f), wood * 1.08f, "DoorLeaf");
                break;
            case BuildingType.Bed:
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.3f, 2f), woodDark, "BedFrame");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.45f, 0.1f), new Vector3(1.0f, 0.14f, 1.8f), cloth, "Mattress");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.75f), new Vector3(0.8f, 0.14f, 0.4f), new Color(0.9f, 0.88f, 0.82f), "Pillow");
                break;
            case BuildingType.Campfire:
                for (int i = 0; i < 7; i++)
                {
                    float a = (float)i / 7f * Mathf.PI * 2f;
                    MatUtil.Part(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.75f, 0.12f, Mathf.Sin(a) * 0.75f),
                        Vector3.one * 0.34f, stone, "FireStone");
                }
                MatUtil.Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 0.16f, 0.16f), woodDark, "LogA")
                    .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                MatUtil.Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0.16f, 0f), new Vector3(0.16f, 0.16f, 0.16f), woodDark, "LogB")
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                GameObject flame = MatUtil.Cone(root, new Vector3(0f, 0.25f, 0f), 0.34f, 0.85f, new Color(1f, 0.52f, 0.10f), "Flame", 8);
                flame.AddComponent<FlameFlicker>();
                PointLight(root);
                break;
            case BuildingType.Catapult:
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.3f, 0f), new Vector3(1.8f, 0.3f, 1.4f), woodDark, "Base");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(-0.7f, 0.9f, 0f), new Vector3(0.18f, 1.2f, 0.18f), wood, "LegL");
                MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0.7f, 0.9f, 0f), new Vector3(0.18f, 1.2f, 0.18f), wood, "LegR");
                GameObject arm = MatUtil.Part(root, PrimitiveType.Cube, new Vector3(0f, 1.35f, -0.3f), new Vector3(0.16f, 0.16f, 2.2f), wood, "Arm");
                arm.name = "CatapultArm";
                MatUtil.Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0.75f), Vector3.one * 0.4f, stone, "Counterweight");
                MatUtil.Part(root, PrimitiveType.Sphere, new Vector3(-0.55f, 0.35f, 0.45f), Vector3.one * 0.5f, stone, "WheelL");
                MatUtil.Part(root, PrimitiveType.Sphere, new Vector3(0.55f, 0.35f, 0.45f), Vector3.one * 0.5f, stone, "WheelR");
                break;
        }

        if (ghost)
        {
            foreach (Collider c in root.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = MatUtil.Get(new Color(0.4f, 1f, 0.5f, 0.55f));
            }
        }
        else if (type != BuildingType.Floor)
        {
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(2f, 1.6f, 2f);
        }
        return root;
    }

    private static void PointLight(GameObject root)
    {
        GameObject lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.62f, 0.25f);
        light.intensity = 1.6f;
        light.range = 7f;
    }
}

/// <summary>Simple campfire flame animation: scale and light style flicker via scale only.</summary>
public class FlameFlicker : MonoBehaviour
{
    private Vector3 _baseScale;
    private float _seed;

    private void Awake()
    {
        _baseScale = transform.localScale;
        _seed = Random.Range(0f, 100f);
    }

    private void Update()
    {
        float f = 0.9f + 0.18f * Mathf.Sin(Time.time * 11f + _seed) + 0.07f * Mathf.Sin(Time.time * 23f + _seed);
        transform.localScale = new Vector3(_baseScale.x, _baseScale.y * f, _baseScale.z);
    }
}
