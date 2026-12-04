
using UnityEngine;
using System.Collections;

public class DamageFlash : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    public float flashDuration = 0.2f;

    private Color originalColor;

    void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
        }
    }

    public void Flash()
    {
        Debug.Log("DamageFlashが呼ばれました");

        if (spriteRenderer == null)
        {
            Debug.LogError("SpriteRendererが取得できません");
            return;
        }

        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        spriteRenderer.color = new Color(10f, 10f, 10f, 0.7f);

        yield return new WaitForSeconds(flashDuration);

        spriteRenderer.color = originalColor;
    }
}
