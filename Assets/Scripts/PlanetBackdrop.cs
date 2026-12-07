using UnityEngine;

/// <summary>
/// Renders the planetary backdrop (Mercury, Venus, Earth, Mars, Jupiter) in the distant sky horizon.
/// Odd levels (1, 3, 5, 7, 9) show the planet at normal orbital distance;
/// Even levels (2, 4, 6, 8, 10) show a dramatic zoomed-in low-orbit view.
/// </summary>
public class PlanetBackdrop : MonoBehaviour
{
    public static PlanetBackdrop Instance { get; private set; }

    private SpriteRenderer planetRenderer;
    private bool isZoomedIn = false;
    private float baseScale = 24f;
    private Vector3 baseOffset = new Vector3(36f, 44f, 560f);

    public static PlanetBackdrop EnsureExists()
    {
        if (Instance != null) return Instance;
        PlanetBackdrop existing = FindObjectOfType<PlanetBackdrop>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject obj = new GameObject("PlanetBackdrop");
        return obj.AddComponent<PlanetBackdrop>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SetupRenderer();
    }

    private void SetupRenderer()
    {
        planetRenderer = GetComponent<SpriteRenderer>();
        if (planetRenderer == null)
        {
            planetRenderer = gameObject.AddComponent<SpriteRenderer>();
        }

        Shader spriteShader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
        if (spriteShader != null)
        {
            planetRenderer.material = new Material(spriteShader);
        }
        planetRenderer.sortingOrder = -500;
    }

    public void SetPlanetForLevel(LevelDefinition level)
    {
        if (planetRenderer == null) SetupRenderer();

        string fileName = $"planet_{level.planetName.ToLower()}.png";
        Sprite planetSprite = ShipController.LoadSpriteResourceOrFile(fileName);
        if (planetSprite != null)
        {
            planetRenderer.sprite = planetSprite;
            planetRenderer.enabled = true;
        }

        isZoomedIn = (level.levelNumber % 2 == 0);

        if (isZoomedIn)
        {
            // Even levels (2, 4, 6, 8, 10): Dramatic zoomed-in planetary horizon
            baseScale = 72f;
            baseOffset = new Vector3(14f, 18f, 555f);
            planetRenderer.color = new Color(1f, 1f, 1f, 0.96f);
        }
        else
        {
            // Odd levels (1, 3, 5, 7, 9): Normal full-globe view in space backdrop
            baseScale = 24f;
            baseOffset = new Vector3(38f, 46f, 560f);
            planetRenderer.color = new Color(1f, 1f, 1f, 0.95f);
        }

        EnsureCameraFarPlane();
        UpdateBackdropTransform();
    }

    private void EnsureCameraFarPlane()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.farClipPlane < 700f)
        {
            cam.farClipPlane = 700f;
        }
    }

    private void LateUpdate()
    {
        UpdateBackdropTransform();
    }

    private void UpdateBackdropTransform()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (cam.farClipPlane < 700f) cam.farClipPlane = 700f;

        float parallaxX = 0f;
        float approachFactor = 1f;
        if (ShipController.Instance != null)
        {
            parallaxX = -ShipController.Instance.transform.position.x * 1.6f;
        }
        if (GameManager.Instance != null)
        {
            // Subtle approach zoom as the ship nears the end of the 520m track
            float prog = Mathf.Clamp01(GameManager.Instance.progressPercent / 100f);
            approachFactor = 1f + prog * 0.12f;
        }

        Vector3 camPos = cam.transform.position;
        transform.position = new Vector3(
            camPos.x + baseOffset.x + parallaxX,
            camPos.y + baseOffset.y,
            camPos.z + baseOffset.z
        );

        // Billboard gently toward camera orientation
        transform.rotation = cam.transform.rotation;

        float finalScale = baseScale * approachFactor;
        transform.localScale = new Vector3(finalScale, finalScale, 1f);
    }
}
