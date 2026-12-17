using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class TreasurePickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int experienceReward = 5;
    [SerializeField] private GameObject experienceSoulPrefab;

    private bool collected;
    private bool soulsSpawned;
    private int pendingSoulCount;
    private Vector3 pendingSoulCenter;
    private Vector2 pendingSoulSpawnArea;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !isActiveAndEnabled || other.isTrigger)
            return;

        PlayerExperience playerExperience = other.GetComponentInParent<PlayerExperience>();
        if (playerExperience == null)
            return;

        collected = true;
        BoxCollider2D chestCollider = GetComponent<BoxCollider2D>();
        pendingSoulCenter = transform.position;
        pendingSoulSpawnArea = chestCollider.bounds.size * 1.2f;
        chestCollider.enabled = false;

        playerExperience.AddExperience(experienceReward);
        pendingSoulCount = experienceReward;

        if (TryGetComponent(out Animator animator) && animator.isActiveAndEnabled
            && animator.runtimeAnimatorController != null)
            animator.SetTrigger("Open");
        else
        {
            SpawnExperienceSouls();
            Destroy(gameObject);
        }
    }

    // Called by the final animation event in ChestOpen.
    private void FinishOpening()
    {
        SpawnExperienceSouls();
        Destroy(gameObject);
    }

    private void SpawnExperienceSouls()
    {
        if (soulsSpawned || pendingSoulCount <= 0)
            return;

        soulsSpawned = true;
        EnemyExperience.SpawnSoulCluster(
            experienceSoulPrefab,
            pendingSoulCenter,
            pendingSoulCount,
            transform,
            EnemyExperience.SoulDisplayScale / EnemyExperience.SoulPrefabBaseScale,
            0f,
            0f,
            1,
                pendingSoulSpawnArea,
                true
        );
    }
}
