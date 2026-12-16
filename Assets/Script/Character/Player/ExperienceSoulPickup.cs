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
    private const float ReferenceScale = 0.15f;
    private const float PlacementOverlapAllowance = 0.72f;
    private static readonly HashSet<ExperienceSoulPickup> ActivePickups = new HashSet<ExperienceSoulPickup>();

    private float elapsed;
    private bool isEmerging;
    private bool hasReservedPosition;
    private Vector3 reservedPosition;
    private Vector3 emergenceOrigin;
    private Vector3 emergenceTarget;
    private Vector3 emergenceStartScale;
    private float emergenceElapsed;
    private float emergenceDuration;
    private float emergenceHeight;

    public static bool IsPositionAvailable(Vector2 position, float candidateSizeMultiplier = 1f)
    {
        candidateSizeMultiplier = Mathf.Max(0.01f, candidateSizeMultiplier);
        float candidateHalfWidth = PlacementHalfWidth * candidateSizeMultiplier;
        float candidateHalfHeight = PlacementHalfHeight * candidateSizeMultiplier;

        foreach (ExperienceSoulPickup pickup in ActivePickups)
        {
            if (pickup == null)
                continue;

            Vector3 existingScale = pickup.isEmerging
                ? pickup.emergenceStartScale
                : pickup.transform.lossyScale;
            float existingHalfWidth = PlacementHalfWidth * Mathf.Abs(existingScale.x / ReferenceScale);
            float existingHalfHeight = PlacementHalfHeight * Mathf.Abs(existingScale.y / ReferenceScale);
            Vector2 existingPosition = pickup.hasReservedPosition
                ? (Vector2)pickup.reservedPosition
                : (Vector2)pickup.transform.position;
            Vector2 difference = position - existingPosition;
            if (Mathf.Abs(difference.x)
                    < (candidateHalfWidth + existingHalfWidth) * PlacementOverlapAllowance
                && Mathf.Abs(difference.y)
                    < (candidateHalfHeight + existingHalfHeight) * PlacementOverlapAllowance)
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

    public void PlayEmergence(Vector3 origin, Vector3 target, float duration, float height)
    {
        emergenceOrigin = origin;
        emergenceTarget = target;
        emergenceDuration = Mathf.Max(0.01f, duration);
        emergenceHeight = Mathf.Max(0f, height);
        emergenceStartScale = transform.localScale;
        emergenceElapsed = 0f;
        isEmerging = true;
        hasReservedPosition = true;
        reservedPosition = target;
        transform.position = origin;
        transform.localScale = emergenceStartScale * 0.65f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        if (isEmerging)
            UpdateEmergence();

        AnimateSprite();
    }

    private void UpdateEmergence()
    {
        emergenceElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(emergenceElapsed / emergenceDuration);
        Vector3 position = Vector3.Lerp(emergenceOrigin, emergenceTarget, progress);
        position.y += Mathf.Sin(progress * Mathf.PI) * emergenceHeight;
        transform.position = position;
        transform.localScale = Vector3.Lerp(
            emergenceStartScale * 0.65f,
            emergenceStartScale,
            progress
        );

        if (progress >= 1f)
        {
            transform.position = emergenceTarget;
            transform.localScale = emergenceStartScale;
            isEmerging = false;
        }
    }

    private void AnimateSprite()
    {
        if (spriteRenderer == null || animationFrames == null || animationFrames.Length == 0)
            return;

        int frameIndex = Mathf.FloorToInt(elapsed * framesPerSecond) % animationFrames.Length;
        spriteRenderer.sprite = animationFrames[frameIndex];
    }
}
