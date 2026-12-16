using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class TreasurePickup : MonoBehaviour
{
    [SerializeField, Min(1)] private int experienceReward = 10;

    [Header("Earned EXP")]
    [SerializeField] private TextMeshPro experienceLabel;
    [SerializeField, Min(0f)] private float displayDuration = 3f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0f;

    private bool collected;

    private void OnValidate()
    {
        minAlpha = Mathf.Min(minAlpha, maxAlpha);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !isActiveAndEnabled || other.isTrigger)
            return;

        PlayerExperience playerExperience = other.GetComponentInParent<PlayerExperience>();
        if (playerExperience == null)
            return;

        collected = true;
        GetComponent<BoxCollider2D>().enabled = false;

        int previousExperience = PlayerExperience.SavedExperience;
        playerExperience.AddExperience(experienceReward);
        ShowExperience(PlayerExperience.SavedExperience - previousExperience);

        if (TryGetComponent(out Animator animator) && animator.isActiveAndEnabled
            && animator.runtimeAnimatorController != null)
            animator.SetTrigger("Open");
        else
            Destroy(gameObject);
    }

    private void ShowExperience(int amount)
    {
        if (experienceLabel == null || displayDuration <= 0f)
            return;

        // Keep the label at the pickup position after the opening animation destroys the chest.
        RectTransform rect = experienceLabel.rectTransform;
        Vector3 position = rect.position;
        rect.SetParent(null, true);
        rect.position = position;
        experienceLabel.text = $"+{amount} EXP";
        experienceLabel.gameObject.SetActive(true);
        experienceLabel.StartCoroutine(FadeLabel(experienceLabel, displayDuration, maxAlpha, minAlpha));
    }

    private static IEnumerator FadeLabel(TextMeshPro label, float duration, float startAlpha, float endAlpha)
    {
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            label.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsed / duration);
            yield return null;
        }

        label.alpha = endAlpha;
        Destroy(label.gameObject);
    }

    // Called by the final animation event in ChestOpen.
    private void FinishOpening()
    {
        Destroy(gameObject);
    }
}
