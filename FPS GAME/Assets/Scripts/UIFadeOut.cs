using UnityEngine;
using UnityEngine.UI;

// Fades an image out and then destroys it (used by the red damage flash instead of a hard cut)
public class UIFadeOut : MonoBehaviour
{
    public float duration = 0.4f;

    private Image image;
    private float startAlpha;
    private float timer;

    void Start()
    {
        image = GetComponent<Image>();
        startAlpha = image.color.a;
    }

    void Update()
    {
        // Unscaled so the flash still fades if you die (time stops on the death screen)
        timer += Time.unscaledDeltaTime;

        Color color = image.color;
        color.a = Mathf.Lerp(startAlpha, 0f, timer / duration);
        image.color = color;

        if (timer >= duration)
        {
            Destroy(gameObject);
        }
    }
}
