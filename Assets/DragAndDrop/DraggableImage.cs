using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Attached to draggable items in the Drag & Drop quiz (e.g. SMAW, GMAW, OAW, RSW, RSEW, GTAW).
/// Handles drag events, multi-touch safety, layout placeholder preservation, and drop communication with WeldingDragDropManager.
/// Supports re-dragging placed items: placed items can still be dragged freely around the screen,
/// but cannot be dropped again (they simply snap back to their home slot).
/// </summary>
public class DraggableImage : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private TMP_Text draggableText;
    private Canvas parentCanvas;
    private Graphic graphicComponent;

    // Layout preservation fields
    private Transform originalParent;
    private int originalSiblingIndex;
    private GameObject placeholder;

    private bool isPlaced = false;
    private bool multiTouchBlocked = false;

    [Header("Item Configuration")]
    [Tooltip("Target Family ID: 0 = Arc Welding, 1 = Gas Welding, 2 = Resistance Welding, -1 = Unplaceable Distractor")]
    [SerializeField] private int correspondingTargetIndex = 0;

    [Header("Visual Settings")]
    [SerializeField] private float instantiatedFontSize = 14f;
    public TMP_FontAsset poppins;

    public int CorrespondingTargetIndex
    {
        get => correspondingTargetIndex;
        set => correspondingTargetIndex = value;
    }

    public bool IsPlaced => isPlaced;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        draggableText = GetComponentInChildren<TMP_Text>();
        parentCanvas = GetComponentInParent<Canvas>();
        graphicComponent = GetComponent<Graphic>();

        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Input.touchCount > 1)
        {
            multiTouchBlocked = true;
            return;
        }

        multiTouchBlocked = false;

        if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();

        // 1. Record original layout parent & sibling index
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // 2. Create invisible placeholder in original layout to preserve slot and prevent shifting
        if (originalParent != null)
        {
            placeholder = new GameObject($"{gameObject.name}_Placeholder", typeof(RectTransform));
            placeholder.transform.SetParent(originalParent, false);
            placeholder.transform.SetSiblingIndex(originalSiblingIndex);

            RectTransform placeholderRect = placeholder.GetComponent<RectTransform>();
            placeholderRect.sizeDelta = rectTransform.sizeDelta;

            LayoutElement le = placeholder.AddComponent<LayoutElement>();
            LayoutElement myLe = GetComponent<LayoutElement>();
            if (myLe != null)
            {
                le.preferredWidth = myLe.preferredWidth;
                le.preferredHeight = myLe.preferredHeight;
                le.minWidth = myLe.minWidth;
                le.minHeight = myLe.minHeight;
                le.flexibleWidth = myLe.flexibleWidth;
                le.flexibleHeight = myLe.flexibleHeight;
            }
            else
            {
                le.preferredWidth = rectTransform.rect.width;
                le.preferredHeight = rectTransform.rect.height;
            }
        }

        // 3. Reparent to canvas root so it renders on top during drag without affecting layout
        if (parentCanvas != null)
        {
            transform.SetParent(parentCanvas.transform, true);
        }
        transform.SetAsLastSibling();

        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (multiTouchBlocked || Input.touchCount > 1)
        {
            multiTouchBlocked = true;
            CancelDragAndReturn();
            return;
        }

        if (parentCanvas != null)
        {
            rectTransform.anchoredPosition += eventData.delta / parentCanvas.scaleFactor;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (multiTouchBlocked)
        {
            multiTouchBlocked = false;
            CancelDragAndReturn();
            return;
        }

        canvasGroup.blocksRaycasts = true;

        // If item has not been placed yet, attempt to drop into target
        if (!isPlaced)
        {
            if (WeldingDragDropManager.Instance != null && WeldingDragDropManager.Instance.IsDragDropActive)
            {
                WeldingDragDropManager.TargetZone targetZone;
                bool canDrop = WeldingDragDropManager.Instance.TryDropItem(this, eventData, out targetZone);

                if (canDrop && targetZone != null)
                {
                    Transform container = (targetZone.textContainer != null) ? targetZone.textContainer : targetZone.dropArea.transform;

                    if (container != null && draggableText != null)
                    {
                        // Successful Drop -> Instantiate text card into target zone
                        GameObject textCopy = Instantiate(draggableText.gameObject, container, false);
                        textCopy.name = $"{gameObject.name}_DroppedText";

                        RectTransform copyRect = textCopy.GetComponent<RectTransform>();
                        if (copyRect != null)
                        {
                            copyRect.anchoredPosition = Vector2.zero;
                            copyRect.localScale = Vector3.one;
                        }

                        TMP_Text copyText = textCopy.GetComponent<TMP_Text>();
                        if (copyText != null)
                        {
                            copyText.fontSize = instantiatedFontSize;
                            copyText.color = Color.white;
                            if (poppins != null) copyText.font = poppins;
                        }

                        textCopy.SetActive(true);

                        // Rebuild layout of target if applicable
                        if (container is RectTransform rt)
                        {
                            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                        }

                        isPlaced = true;

                        // Dim / grey out placed card
                        if (graphicComponent == null) graphicComponent = GetComponent<Graphic>();
                        if (graphicComponent != null)
                        {
                            Color c = graphicComponent.color;
                            c.a = 0.4f;
                            graphicComponent.color = c;
                        }

                        // Notify manager
                        WeldingDragDropManager.Instance.OnItemSuccessfullyPlaced(this, targetZone.targetId);
                    }
                }
            }
        }

        // Return original item back to its exact home slot in original parent layout
        ReturnToOriginalParent();
    }

    private void CancelDragAndReturn()
    {
        canvasGroup.blocksRaycasts = true;
        ReturnToOriginalParent();
    }

    private void ReturnToOriginalParent()
    {
        if (originalParent != null)
        {
            transform.SetParent(originalParent, false);
            transform.SetSiblingIndex(originalSiblingIndex);
            transform.localPosition = Vector3.zero;

            if (originalParent is RectTransform parentRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
            }
        }

        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }

        // Maintain dimmed visual state if already placed
        if (isPlaced && graphicComponent != null)
        {
            Color c = graphicComponent.color;
            c.a = 0.4f;
            graphicComponent.color = c;
        }
    }

    /// <summary>
    /// Resets this draggable item back to initial draggable state.
    /// </summary>
    public void ResetActivity()
    {
        if (placeholder != null)
        {
            Destroy(placeholder);
            placeholder = null;
        }

        if (originalParent != null && transform.parent != originalParent)
        {
            transform.SetParent(originalParent, false);
            transform.SetSiblingIndex(originalSiblingIndex);
            transform.localPosition = Vector3.zero;
        }

        isPlaced = false;

        if (graphicComponent == null) graphicComponent = GetComponent<Graphic>();
        if (graphicComponent != null)
        {
            Color c = graphicComponent.color;
            c.a = 1.0f;
            graphicComponent.color = c;
        }

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }

        if (transform.parent is RectTransform prt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(prt);
        }
    }

    /// <summary>
    /// Static utility to reset all DraggableImage instances in the scene.
    /// </summary>
    public static void ResetAllInScene()
    {
        DraggableImage[] allDraggables = FindObjectsOfType<DraggableImage>();
        foreach (var draggable in allDraggables)
        {
            if (draggable != null)
            {
                draggable.ResetActivity();
            }
        }
    }
}