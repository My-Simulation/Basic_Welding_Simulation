using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Attach this to the same GameObject as the Content Size Fitter (the panel
/// wrapping your TMP_Text, e.g. HeaderPanel).
///
/// Behaviour:
///  - While the text is short, the panel hugs the text width (grows with content).
///  - Once the text's natural width would exceed 'maxWidth', the panel width is
///    clamped to maxWidth, TMP wraps the text onto new lines, and the panel's
///    height grows instead (via the Content Size Fitter's Vertical Fit).
///
/// Requires: Content Size Fitter (Horizontal Fit = Preferred Size, Vertical Fit = Preferred Size),
///           a Vertical/Horizontal Layout Group (its left+right padding is accounted for),
///           and a LayoutElement - all on this same GameObject.
/// </summary>
[RequireComponent(typeof(LayoutElement))]
public class MaxWidthLayoutElement : MonoBehaviour
{
    [Tooltip("The TMP_Text whose content determines the panel's natural width")]
    public TMP_Text targetText;

    [Tooltip("Maximum width (in canvas units/pixels) before the text starts wrapping - this is the panel's OUTER width, padding included")]
    public float maxWidth = 600f;

    private LayoutElement layoutElement;
    private RectTransform rectTransform;
    private HorizontalOrVerticalLayoutGroup layoutGroup;
    private string lastText = null;

    private void Awake()
    {
        layoutElement = GetComponent<LayoutElement>();
        rectTransform = GetComponent<RectTransform>();
        layoutGroup = GetComponent<HorizontalOrVerticalLayoutGroup>(); // covers both Vertical and Horizontal Layout Group
    }

    private void LateUpdate()
    {
        if (targetText == null) return;

        // Only recalculate when the text actually changes (cheap early-out)
        if (targetText.text == lastText) return;
        lastText = targetText.text;

        Refresh();
    }

    public void Refresh()
    {
        if (targetText == null) return;

        // Ask TMP how wide this text would naturally be on a single line
        Vector2 preferred = targetText.GetPreferredValues(targetText.text);

        // Account for the layout group's left+right padding, since that space
        // is not available to the text itself.
        float horizontalPadding = 0f;
        if (layoutGroup != null)
            horizontalPadding = layoutGroup.padding.left + layoutGroup.padding.right;

        float requiredWidth = preferred.x + horizontalPadding;

        layoutElement.preferredWidth = requiredWidth <= maxWidth ? requiredWidth : maxWidth;

        // Force an immediate rebuild so the new width is applied this frame,
        // not on the next one - avoids a one-frame-late wrap/flicker.
        if (rectTransform != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
    }
}
