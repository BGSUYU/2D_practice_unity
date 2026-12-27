using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
[RequireComponent(typeof(Animator))]
public class FadeController : MonoBehaviour
{
    private const string FadeFromBlackState = "FadeFromBlack";
    private const string FadeToBlackTrigger = "FadeToBlack";

    private Image fadeImage;
    private Animator fadeAnimator;
    private bool fadeStarted;
    private bool fadeToBlackRequested;
    private int waitFramesRemaining = 2;

    private void Awake()
    {
        fadeImage = GetComponent<Image>();
        fadeAnimator = GetComponent<Animator>();

        // Keep Edit Mode unobstructed (Image alpha = 0 in prefab), while guaranteeing solid black
        // before the first rendered frame at runtime and pausing Animator across startup lag frames.
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.r = 0f;
            color.g = 0f;
            color.b = 0f;
            color.a = 1f;
            fadeImage.color = color;
        }

        if (fadeAnimator != null)
        {
            fadeAnimator.enabled = false;
        }
    }

    private void Update()
    {
        if (fadeStarted || fadeToBlackRequested)
        {
            return;
        }

        if (waitFramesRemaining > 0)
        {
            waitFramesRemaining--;
            return;
        }

        fadeStarted = true;
        if (fadeAnimator != null)
        {
            fadeAnimator.enabled = true;
            fadeAnimator.Play(FadeFromBlackState, 0, 0f);
            fadeAnimator.Update(0f);
        }
    }

    public void TriggerFadeToBlack()
    {
        fadeToBlackRequested = true;
        fadeStarted = true;
        if (fadeAnimator != null)
        {
            fadeAnimator.enabled = true;
            fadeAnimator.SetTrigger(FadeToBlackTrigger);
        }
    }
}
