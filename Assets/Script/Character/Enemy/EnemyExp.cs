
using UnityEngine;
using System.Collections.Generic;

public class EnemyExperience : MonoBehaviour
{
    public const float SoulPrefabBaseScale = 0.15f;
    public const float SoulDisplayScale = 0.08f;
    // Treasure collider size (0.9 x 0.75) expanded by 10% for soul placement.
    public static readonly Vector2 SoulSpawnAreaSize = new Vector2(0.99f, 0.825f);

    [Header("獲得経験値")]
    [Range(1, 9)]
    public int experienceReward = 1;

    [Header("経験値の魂")]
    [SerializeField] private GameObject experienceSoulPrefab;

    public void DropExperienceSouls(PlayerExperience playerExperience)
    {
        if (playerExperience == null)
            return;

        int soulCount = Mathf.Clamp(experienceReward, 1, 9);
        playerExperience.AddExperience(soulCount);

        SpawnSoulCluster(
            experienceSoulPrefab,
            GetEnemyVisualCenter(),
            soulCount,
            transform,
            SoulDisplayScale / SoulPrefabBaseScale,
            0f,
            0f,
            1,
            SoulSpawnAreaSize,
            true
        );
    }

    public static void SpawnSoulCluster(
        GameObject soulPrefab,
        Vector3 center,
        int soulCount,
        Transform ignoredRoot,
        float sizeMultiplier = 1f,
        float minimumSpawnRadius = 0.65f,
        float maximumSpawnRadius = 1.5f,
        int sortingOrderOffset = 0,
        Vector2 spawnAreaSize = default,
        bool emergeFromCenter = false)
    {
        if (soulCount <= 0)
            return;

        if (soulPrefab == null)
        {
            Debug.LogWarning("ExperienceSoulPickup prefab is not assigned.", ignoredRoot);
            return;
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        int defaultLayer = LayerMask.NameToLayer("Default");
        int blockingLayers = 0;
        if (groundLayer >= 0) blockingLayers |= 1 << groundLayer;
        if (defaultLayer >= 0) blockingLayers |= 1 << defaultLayer;

        if (!TryFindSingleSoulPosition(
            center,
            blockingLayers,
            ignoredRoot,
            sizeMultiplier,
            out Vector3 firstSoulPosition))
        {
            return;
        }

        SpawnSoul(
            soulPrefab,
            firstSoulPosition,
            sizeMultiplier,
            ignoredRoot,
            sortingOrderOffset,
            center,
            emergeFromCenter
        );

        for (int i = 1; i < soulCount; i++)
        {
            if (!TryFindSoulPosition(
                blockingLayers,
                firstSoulPosition,
                ignoredRoot,
                sizeMultiplier,
                minimumSpawnRadius,
                maximumSpawnRadius,
                spawnAreaSize,
                out Vector3 position))
            {
                continue;
            }

            SpawnSoul(
                soulPrefab,
                position,
                sizeMultiplier,
                ignoredRoot,
                sortingOrderOffset + (emergeFromCenter ? i : 0),
                center,
                emergeFromCenter
            );
        }
    }

    private static void SpawnSoul(
        GameObject soulPrefab,
        Vector3 position,
        float sizeMultiplier,
        Transform sourceRoot,
        int sortingOrderOffset,
        Vector3 emergenceOrigin,
        bool emergeFromCenter)
    {
        GameObject soul = Instantiate(soulPrefab, position, Quaternion.identity);
        Vector3 soulScale = soul.transform.localScale;
        soulScale.x *= sizeMultiplier;
        soulScale.y *= sizeMultiplier;
        soul.transform.localScale = soulScale;

        if (sortingOrderOffset != 0)
        {
            SpriteRenderer sourceRenderer = sourceRoot != null
                ? sourceRoot.GetComponentInChildren<SpriteRenderer>()
                : null;
            SpriteRenderer soulRenderer = soul.GetComponent<SpriteRenderer>();
            if (sourceRenderer != null && soulRenderer != null)
            {
                soulRenderer.sortingLayerID = sourceRenderer.sortingLayerID;
                soulRenderer.sortingOrder = sourceRenderer.sortingOrder + sortingOrderOffset;
            }
        }

        ExperienceSoulPickup pickup = soul.GetComponent<ExperienceSoulPickup>();
        if (pickup != null)
        {
            pickup.Initialize();
            if (emergeFromCenter)
            {
                float distance = Vector3.Distance(emergenceOrigin, position);
                pickup.PlayEmergence(
                    emergenceOrigin,
                    position,
                    0.4f,
                    0.18f + distance * 0.2f
                );
            }
        }
        else
        {
            Debug.LogWarning("経験値の魂PrefabにExperienceSoulPickupがありません。経験値は直接加算します。", soul);
            Destroy(soul);
        }
    }

    private Vector3 GetEnemyVisualCenter()
    {
        SpriteRenderer enemySprite = GetComponentInChildren<SpriteRenderer>();
        return enemySprite != null ? enemySprite.bounds.center : transform.position;
    }

    private static bool TryFindSingleSoulPosition(
        Vector3 center,
        int blockingLayers,
        Transform ignoredRoot,
        float sizeMultiplier,
        out Vector3 position)
    {
        const int attempts = 24;
        const float verticalStep = 0.12f;
        float collisionRadius = 0.46f * sizeMultiplier;

        for (int i = 0; i < attempts; i++)
        {
            Vector2 candidate = (Vector2)center + Vector2.up * (verticalStep * i);
            if (!IsSoulPositionClear(
                candidate,
                blockingLayers,
                collisionRadius,
                ignoredRoot,
                sizeMultiplier))
                continue;

            position = new Vector3(candidate.x, candidate.y, center.z);
            return true;
        }

        position = default;
        return false;
    }

    private static bool TryFindSoulPosition(
        int blockingLayers,
        Vector3 center,
        Transform ignoredRoot,
        float sizeMultiplier,
        float minimumSpawnRadius,
        float maximumSpawnRadius,
        Vector2 spawnAreaSize,
        out Vector3 position)
    {
        if (spawnAreaSize.x > 0f && spawnAreaSize.y > 0f)
        {
            return TryFindSoulPositionInArea(
                blockingLayers,
                center,
                ignoredRoot,
                sizeMultiplier,
                spawnAreaSize,
                out position
            );
        }

        const int angleSteps = 72;
        const int radiusSteps = 5;
        // The flame sprite is about 0.66 x 0.59 world units at the prefab's 0.15 scale.
        // Use its full visual footprint so the glow stays above floors and away from walls.
        float collisionRadius = 0.46f * sizeMultiplier;
        float startAngle = Random.Range(0f, 360f);
        float innerRadius = Mathf.Min(minimumSpawnRadius, maximumSpawnRadius);
        float outerRadius = Mathf.Max(minimumSpawnRadius, maximumSpawnRadius);

        for (int radiusStep = 0; radiusStep < radiusSteps; radiusStep++)
        {
            float radiusRatio = radiusSteps > 1
                ? radiusStep / (float)(radiusSteps - 1)
                : 0f;
            float radius = Mathf.Lerp(innerRadius, outerRadius, radiusRatio);

            for (int angleStep = 0; angleStep < angleSteps; angleStep++)
            {
                float angle = (startAngle + angleStep * (360f / angleSteps)) * Mathf.Deg2Rad;
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Vector2 candidate = (Vector2)center + direction * radius;

                if (!IsSoulPositionClear(
                    candidate,
                    blockingLayers,
                    collisionRadius,
                    ignoredRoot,
                    sizeMultiplier))
                {
                    continue;
                }

                position = new Vector3(candidate.x, candidate.y, center.z);
                return true;
            }
        }

        position = default;
        return false;
    }

    private static bool TryFindSoulPositionInArea(
        int blockingLayers,
        Vector3 center,
        Transform ignoredRoot,
        float sizeMultiplier,
        Vector2 spawnAreaSize,
        out Vector3 position)
    {
        const int columns = 4;
        const int rows = 3;
        float collisionRadius = 0.46f * sizeMultiplier;
        float halfWidth = spawnAreaSize.x * 0.5f;
        float halfHeight = spawnAreaSize.y * 0.5f;
        var candidates = new List<Vector2>(columns * rows);

        for (int row = 0; row < rows; row++)
        {
            float yRatio = Mathf.Lerp(-0.75f, 0.75f, row / (float)(rows - 1));
            for (int column = 0; column < columns; column++)
            {
                float xRatio = Mathf.Lerp(-0.9f, 0.9f, column / (float)(columns - 1));
                candidates.Add(new Vector2(halfWidth * xRatio, halfHeight * yRatio));
            }
        }

        // Shuffle the safe positions so the cluster varies each time.
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
        }

        foreach (Vector2 offset in candidates)
        {
            Vector2 candidate = (Vector2)center + offset;
            if (!IsSoulPositionClear(
                candidate,
                blockingLayers,
                collisionRadius,
                ignoredRoot,
                sizeMultiplier))
            {
                continue;
            }

            position = new Vector3(candidate.x, candidate.y, center.z);
            return true;
        }

        position = default;
        return false;
    }

    private static bool IsSoulPositionClear(
        Vector2 candidate,
        int blockingLayers,
        float collisionRadius,
        Transform ignoredRoot,
        float sizeMultiplier)
    {
        if (!ExperienceSoulPickup.IsPositionAvailable(candidate, sizeMultiplier))
            return false;

        if (blockingLayers == 0)
            return true;

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(candidate, collisionRadius, blockingLayers);
        foreach (Collider2D overlap in overlaps)
        {
            if (overlap == null || overlap.isTrigger || IsPartOfRoot(overlap.transform, ignoredRoot))
                continue;

            return false;
        }

        return true;
    }

    private static bool IsPartOfRoot(Transform candidate, Transform root)
    {
        return root != null && (candidate == root || candidate.IsChildOf(root));
    }
}
