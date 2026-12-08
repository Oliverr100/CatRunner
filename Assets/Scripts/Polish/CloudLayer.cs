using UnityEngine;

/// <summary>
/// POLISH (world reaction): an endless strip of clouds behind the level that drifts slowly
/// on its own and moves with parallax when the camera moves, so the sky feels alive instead
/// of being a still picture glued to the camera.
///
/// Put it on an empty GameObject, give it a sprite that tiles left-to-right (in Cat Runner: the
/// Sunny Land sky), and it fills the screen width with copies of that sprite and keeps re-using
/// them as the camera moves. Use more layers with different parallax / speed values for depth.
/// </summary>
public class CloudLayer : MonoBehaviour
{
    [Tooltip("The cloud picture to repeat. Wide pictures that tile left-to-right look best.")]
    public Sprite sprite;

    [Tooltip("1 = glued to the camera (infinitely far away), 0 = fixed in the world like the ground. Far clouds ~0.9, near clouds ~0.7.")]
    [Range(0f, 1f)] public float parallax = 0.85f;

    [Tooltip("How fast the clouds drift on their own, in world units per second (positive = to the left).")]
    public float driftSpeed = 0.25f;

    [Tooltip("Extra space between copies of the sprite (0 = touching, for pictures that tile).")]
    public float gap = 0f;

    [Tooltip("Size of each copy (x = width, y = height).")]
    public Vector2 scale = Vector2.one;

    [Tooltip("How much the layer follows the camera up and down (1 = fully).")]
    [Range(0f, 1f)] public float verticalFollow = 1f;

    public Color tint = Color.white;
    public string sortingLayerName = "Default";
    public int sortingOrder = -9;

    private Transform cam;
    private Camera camComponent;
    private SpriteRenderer[] tiles;
    private float spacing;        // distance from one copy to the next
    private float offset;         // accumulated drift
    private float startCamY;
    private float baseY;

    private void Start()
    {
        camComponent = Camera.main;
        if (sprite == null || camComponent == null) { enabled = false; return; }
        cam = camComponent.transform;
        startCamY = cam.position.y;
        baseY = transform.position.y;

        float width = sprite.bounds.size.x * scale.x;
        spacing = width + gap;

        // enough copies to cover the widest the camera gets (zoom punches included), plus one spare on each side
        int count = Mathf.CeilToInt(ViewWidth() * 1.5f / spacing) + 3;
        tiles = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject(sprite.name + " " + i);
            go.transform.SetParent(transform, false);
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            tiles[i] = sr;
        }
        LateUpdate();
    }

    private float ViewWidth()
    {
        if (camComponent.orthographic) return 2f * camComponent.orthographicSize * camComponent.aspect;
        return 40f;
    }

    private void LateUpdate()
    {
        if (tiles == null) return;

        // drift on unscaled time, so the sky keeps moving gently even while the game is paused on Game Over
        offset += driftSpeed * Time.unscaledDeltaTime;

        Vector3 c = cam.position;
        float anchor = c.x * parallax - offset;                       // where copy 0 would be
        float left = c.x - ViewWidth() * 0.75f - spacing;              // left edge we must cover
        float first = anchor + Mathf.Floor((left - anchor) / spacing) * spacing;

        float y = baseY + (c.y - startCamY) * verticalFollow;
        float centreOffset = sprite.bounds.center.x * scale.x;           // works with any sprite pivot
        for (int i = 0; i < tiles.Length; i++)
        {
            float x = first + i * spacing + spacing * 0.5f - centreOffset;
            tiles[i].transform.position = new Vector3(x, y, transform.position.z);
        }
    }
}
