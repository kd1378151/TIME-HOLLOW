
using UnityEngine;

public class EnemyExperience : MonoBehaviour
{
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

        if (experienceSoulPrefab == null)
        {
            Debug.LogWarning("EnemyExperienceにExperienceSoulPickup prefabが設定されていません。", this);
            return;
        }

        int groundLayer = LayerMask.NameToLayer("Ground");
        int defaultLayer = LayerMask.NameToLayer("Default");
        int blockingLayers = 0;
        if (groundLayer >= 0) blockingLayers |= 1 << groundLayer;
        if (defaultLayer >= 0) blockingLayers |= 1 << defaultLayer;

        Vector3 enemyCenter = GetEnemyVisualCenter();
        if (!TryFindSingleSoulPosition(enemyCenter, blockingLayers, out Vector3 firstSoulPosition))
            return;

        SpawnSoul(firstSoulPosition);

        for (int i = 1; i < soulCount; i++)
        {
            if (!TryFindSoulPosition(blockingLayers, firstSoulPosition, out Vector3 position))
                continue;

            SpawnSoul(position);
        }
    }

    private void SpawnSoul(Vector3 position)
    {
        GameObject soul = Instantiate(experienceSoulPrefab, position, Quaternion.identity);
        ExperienceSoulPickup pickup = soul.GetComponent<ExperienceSoulPickup>();
        if (pickup != null)
            pickup.Initialize();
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

    private bool TryFindSingleSoulPosition(Vector3 enemyCenter, int blockingLayers, out Vector3 position)
    {
        const int attempts = 24;
        const float verticalStep = 0.12f;
        const float collisionRadius = 0.46f;

        for (int i = 0; i < attempts; i++)
        {
            Vector2 candidate = (Vector2)enemyCenter + Vector2.up * (verticalStep * i);
            if (!IsSoulPositionClear(candidate, blockingLayers, collisionRadius))
                continue;

            position = new Vector3(candidate.x, candidate.y, enemyCenter.z);
            return true;
        }

        position = default;
        return false;
    }

    private bool TryFindSoulPosition(int blockingLayers, Vector3 center, out Vector3 position)
    {
        const int attempts = 200;
        const float minimumSpawnRadius = 0.65f;
        const float maximumSpawnRadius = 1.5f;
        // The flame sprite is about 0.66 x 0.59 world units at the prefab's 0.15 scale.
        // Use its full visual footprint so the glow stays above floors and away from walls.
        const float collisionRadius = 0.46f;

        for (int attempt = 0; attempt < attempts; attempt++)
        {
            Vector2 direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.up;
            else
                direction.Normalize();

            float radius = Random.Range(minimumSpawnRadius, maximumSpawnRadius);
            Vector2 candidate = (Vector2)center + direction * radius;

            if (!IsSoulPositionClear(candidate, blockingLayers, collisionRadius))
                continue;

            position = new Vector3(candidate.x, candidate.y, center.z);
            return true;
        }

        position = default;
        return false;
    }

    private bool IsSoulPositionClear(Vector2 candidate, int blockingLayers, float collisionRadius)
    {
        if (!ExperienceSoulPickup.IsPositionAvailable(candidate))
            return false;

        if (blockingLayers == 0)
            return true;

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(candidate, collisionRadius, blockingLayers);
        foreach (Collider2D overlap in overlaps)
        {
            if (overlap == null || overlap.isTrigger || IsPartOfThisEnemy(overlap.transform))
                continue;

            return false;
        }

        return true;
    }

    private bool IsPartOfThisEnemy(Transform candidate)
    {
        return candidate == transform || candidate.IsChildOf(transform);
    }
}
