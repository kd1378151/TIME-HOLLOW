using UnityEngine;
using System.Collections.Generic;

public class ExperienceSoulPickup : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] animationFrames;
    [SerializeField, Min(1f)] private float framesPerSecond = 12f;
    [SerializeField, Min(0.1f)] private float lifeTime = 2f;

    private const float PlacementHalfWidth = 0.34f;
    private const float PlacementHalfHeight = 0.31f;
    private static readonly HashSet<ExperienceSoulPickup> ActivePickups = new HashSet<ExperienceSoulPickup>();

    private float elapsed;

    public static bool IsPositionAvailable(Vector2 position)
    {
        foreach (ExperienceSoulPickup pickup in ActivePickups)
        {
            if (pickup == null)
                continue;

            Vector2 difference = position - (Vector2)pickup.transform.position;
            if (Mathf.Abs(difference.x) < PlacementHalfWidth * 2f
                && Mathf.Abs(difference.y) < PlacementHalfHeight * 2f)
                return false;
        }

        return true;
    }

    private void Awake()
    {
        ActivePickups.Add(this);

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && animationFrames != null && animationFrames.Length > 0)
            spriteRenderer.sprite = animationFrames[0];
    }

    private void OnDestroy()
    {
        ActivePickups.Remove(this);
    }

    public void Initialize()
    {
        elapsed = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        AnimateSprite();
    }

    private void AnimateSprite()
    {
        if (spriteRenderer == null || animationFrames == null || animationFrames.Length == 0)
            return;

        int frameIndex = Mathf.FloorToInt(elapsed * framesPerSecond) % animationFrames.Length;
        spriteRenderer.sprite = animationFrames[frameIndex];
    }
}
