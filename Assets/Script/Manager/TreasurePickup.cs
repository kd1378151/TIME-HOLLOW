using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class TreasurePickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int experienceReward = 10;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !isActiveAndEnabled || other.isTrigger)
            return;

        PlayerExperience playerExperience = other.GetComponentInParent<PlayerExperience>();
        if (playerExperience == null)
            return;

        collected = true;
        playerExperience.AddExperience(experienceReward);
        Destroy(gameObject);
    }
}
