using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
[DefaultExecutionOrder(200)]
public class TiledSpaceBackground : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameplayCamera;

    [Header("Coverage")]
    [SerializeField, Min(0)] private int extraTiles = 2;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        spriteRenderer.tileMode = SpriteTileMode.Continuous;

        if (gameplayCamera == null)
            gameplayCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (gameplayCamera == null)
            gameplayCamera = Camera.main;

        if (gameplayCamera == null ||
            spriteRenderer.sprite == null)
        {
            return;
        }

        UpdateBackground();
    }

    private void UpdateBackground()
    {
        Sprite sprite = spriteRenderer.sprite;

        // Natural tile dimensions in local space.
        float localTileWidth =
            sprite.rect.width / sprite.pixelsPerUnit;

        float localTileHeight =
            sprite.rect.height / sprite.pixelsPerUnit;

        // Convert tile dimensions to world space.
        float tileWidth =
            localTileWidth * Mathf.Abs(transform.lossyScale.x);

        float tileHeight =
            localTileHeight * Mathf.Abs(transform.lossyScale.y);

        if (tileWidth <= 0f || tileHeight <= 0f)
            return;

        // Determine the actual visible camera boundaries.
        if (!TryGetViewportBounds(out Bounds viewBounds))
            return;

        // Maintain alignment with the toroidal world.
        Vector2 origin = Vector2.zero;

        if (ToroidalWorld.TryGetBounds(out Bounds worldBounds))
            origin = worldBounds.min;

        // Snap the center to the existing repeating grid.
        float snappedX = SnapToTile(
            viewBounds.center.x,
            origin.x,
            tileWidth
        );

        float snappedY = SnapToTile(
            viewBounds.center.y,
            origin.y,
            tileHeight
        );

        // Account for the difference between the camera
        // center and the snapped background center.
        float requiredWidth = 2f * Mathf.Max(
            Mathf.Abs(viewBounds.min.x - snappedX),
            Mathf.Abs(viewBounds.max.x - snappedX)
        );

        float requiredHeight = 2f * Mathf.Max(
            Mathf.Abs(viewBounds.min.y - snappedY),
            Mathf.Abs(viewBounds.max.y - snappedY)
        );

        int tilesX = CalculateTileCount(
            requiredWidth,
            tileWidth
        );

        int tilesY = CalculateTileCount(
            requiredHeight,
            tileHeight
        );

        Vector2 requiredSize = new Vector2(
            tilesX * localTileWidth,
            tilesY * localTileHeight
        );

        // Only resize the renderer when necessary.
        if (spriteRenderer.size != requiredSize)
            spriteRenderer.size = requiredSize;

        // Account for sprites with an offset pivot.
        Vector3 centerOffset =
            spriteRenderer.bounds.center - transform.position;

        transform.position = new Vector3(
            snappedX - centerOffset.x,
            snappedY - centerOffset.y,
            transform.position.z
        );
    }

    // ============================================================
    // CAMERA VIEWPORT
    // ============================================================

    private bool TryGetViewportBounds(out Bounds bounds)
    {
        bounds = default;

        Plane backgroundPlane = new Plane(
            Vector3.forward,
            transform.position
        );

        // Project all four viewport corners onto the background.
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2;
            float y = i / 2;

            Ray ray = gameplayCamera.ViewportPointToRay(
                new Vector3(x, y, 0f)
            );

            if (!backgroundPlane.Raycast(ray, out float distance))
                return false;

            Vector3 point = ray.GetPoint(distance);

            if (i == 0)
                bounds = new Bounds(point, Vector3.zero);
            else
                bounds.Encapsulate(point);
        }

        return true;
    }

    // ============================================================
    // TILE UTILITIES
    // ============================================================

    private int CalculateTileCount(
        float requiredSize,
        float tileSize)
    {
        int count = Mathf.CeilToInt(requiredSize / tileSize)
            + Mathf.Max(0, extraTiles);

        // Odd counts maintain a consistent center tile.
        if (count % 2 == 0)
            count++;

        return Mathf.Max(1, count);
    }

    private float SnapToTile(
        float position,
        float origin,
        float tileSize)
    {
        return origin +
            (Mathf.Floor(
                (position - origin) / tileSize
            ) + 0.5f) * tileSize;
    }
}