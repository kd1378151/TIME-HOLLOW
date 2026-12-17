using UnityEngine;
using UnityEngine.UI;

public sealed class TitleFlameAnimator : MonoBehaviour
{
    [SerializeField] private Image flameImage;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float framesPerSecond = 10f;

    private float elapsed;

    public void Configure(Image image, Sprite[] animationFrames, float fps)
    {
        flameImage = image;
        frames = animationFrames;
        framesPerSecond = Mathf.Max(1f, fps);
        elapsed = 0f;

        if (flameImage != null && frames.Length > 0)
            flameImage.sprite = frames[0];
    }

    private void Awake()
    {
        if (flameImage == null)
            flameImage = GetComponent<Image>();

        if (flameImage != null && frames != null && frames.Length > 0)
            flameImage.sprite = frames[0];
    }

    private void Update()
    {
        if (flameImage == null || frames == null || frames.Length == 0)
            return;

        elapsed += Time.unscaledDeltaTime;
        int index = Mathf.FloorToInt(elapsed * framesPerSecond) % frames.Length;
        flameImage.sprite = frames[index];
    }
}
