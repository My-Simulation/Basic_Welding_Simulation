using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controls the Drag & Drop activity for Types of Welding ("Classify the Welding Process").
/// Handles 6 items, 3 target zones:
/// - Arc Welding: Capacity = 2
/// - Gas Welding: Capacity = 1
/// - Resistance Welding: Capacity = 2
/// 1 item is a distractor / unplaceable (cannot be placed anywhere, snaps back on drop).
/// Placed items can still be re-dragged freely but cannot be dropped again.
/// When all 5 slots are filled:
/// - Displays completion message ("Great job! You have correctly classified all the welding processes into their respective families.")
/// - Shows dragContinueButton (if assigned) so the user can click Continue to finish the activity
/// - On finish: hides the headPanel text, closes the drag panel, restores default model, and resets menu button visuals.
/// </summary>
public class WeldingDragDropManager : MonoBehaviour
{
    private static WeldingDragDropManager _instance;
    public static WeldingDragDropManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<WeldingDragDropManager>(true);
            }
            return _instance;
        }
        set => _instance = value;
    }

    [System.Serializable]
    public class TargetZone
    {
        public string targetName;        // e.g. "Arc Welding", "Gas Welding", "Resistance Welding"
        public int targetId;             // 0 = Arc, 1 = Gas, 2 = Resistance
        public int capacity = 2;         // Capacity: Arc = 2, Gas = 1, Resistance = 2
        public RectTransform dropArea;   // UI container / boundary for drops
        public Transform textContainer;  // Where placed text items are instantiated
        [HideInInspector] public int currentCount = 0;
    }

    [System.Serializable]
    public class DraggableItemData
    {
        public string itemName;          // e.g. "SMAW", "GMAW", "OAW", "RSW", "RSEW", "Distractor"
        public int correctTargetId = -1; // 0 = Arc, 1 = Gas, 2 = Resistance, -1 = Unplaceable
        public DraggableImage itemScript;// Script attached to draggable item
    }

    [Header("UI Panels & Finish Button")]
    public GameObject dragDropPanel;
    public GameObject headPanel;             // The "Great job!" top banner/panel
    public Button dragContinueButton;        // Optional Continue button inside Drag & Drop panel

    [Header("Configuration")]
    public List<TargetZone> targetZones = new List<TargetZone>();
    public List<DraggableItemData> draggableItems = new List<DraggableItemData>();

    [Header("Completion Settings")]
    public float completionDelaySeconds = 2.0f;

    private bool isCompleted = false;

    public bool IsCompleted => isCompleted;
    public bool IsDragDropActive => dragDropPanel != null && dragDropPanel.activeInHierarchy;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    private void Start()
    {
        if (dragContinueButton != null)
        {
            dragContinueButton.onClick.RemoveAllListeners();
            dragContinueButton.onClick.AddListener(OnFinishDragDropClicked);
        }

        ResetActivityState();
    }

    /// <summary>
    /// Opens the Drag & Drop activity panel.
    /// Called when the 4th OST of Types of Welding finishes.
    /// </summary>
    public void OpenDragDropPanel()
    {
        // 1. Ensure this GameObject is active
        gameObject.SetActive(true);

        // 2. Reset state & clear old text
        ResetActivityState();

        // 3. Hide 3D step models and default model
        if (WeldingTopicController.Instance != null)
        {
            WeldingTopicController.Instance.HideAllStepModels();

            if (WeldingTopicController.Instance.defaultModel != null)
            {
                WeldingTopicController.Instance.defaultModel.SetActive(false);
            }

            // Hide standard topicPanel so the DragDrop UI takes full screen focus
            if (WeldingTopicController.Instance.topicPanel != null)
            {
                WeldingTopicController.Instance.topicPanel.SetActive(false);
            }

            if (WeldingTopicController.Instance.continueButton != null)
            {
                WeldingTopicController.Instance.continueButton.gameObject.SetActive(false);
            }
        }

        // 4. Open Drag & Drop UI panel
        if (dragDropPanel != null)
        {
            dragDropPanel.SetActive(true);
        }

        // Ensure continue button is hidden at start of activity
        if (dragContinueButton != null)
        {
            dragContinueButton.gameObject.SetActive(false);
        }

        // 5. Reset camera framing
        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }
    }

    /// <summary>
    /// Closes the Drag & Drop panel and resets state.
    /// </summary>
    public void CloseDragDropPanel()
    {
        if (dragDropPanel != null)
            dragDropPanel.SetActive(false);

        if (dragContinueButton != null)
            dragContinueButton.gameObject.SetActive(false);

        ResetActivityState();
    }

    /// <summary>
    /// Evaluates whether an item was dropped over a valid target zone with available capacity.
    /// </summary>
    public bool TryDropItem(DraggableImage item, PointerEventData eventData, out TargetZone targetZone)
    {
        targetZone = null;
        if (item == null) return false;

        // 1. Identify which target zone the item was dropped onto
        if (eventData != null)
        {
            Canvas canvas = item.GetComponentInParent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();
            Camera cam = (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : ((canvas != null) ? canvas.worldCamera : null);

            foreach (var zone in targetZones)
            {
                Transform targetTransform = (zone.dropArea != null) ? zone.dropArea : zone.textContainer;
                if (targetTransform == null) continue;

                RectTransform targetRect = targetTransform as RectTransform;

                // Check A: Pointer Raycast direct hit
                if (eventData.pointerEnter != null)
                {
                    if (eventData.pointerEnter.transform.IsChildOf(targetTransform) || targetTransform.IsChildOf(eventData.pointerEnter.transform))
                    {
                        targetZone = zone;
                        break;
                    }
                }

                // Check B: RectTransform bounds check (with camera)
                if (targetRect != null && RectTransformUtility.RectangleContainsScreenPoint(targetRect, eventData.position, cam))
                {
                    targetZone = zone;
                    break;
                }

                // Check C: RectTransform bounds check (with null camera for ScreenSpaceOverlay)
                if (targetRect != null && RectTransformUtility.RectangleContainsScreenPoint(targetRect, eventData.position, null))
                {
                    targetZone = zone;
                    break;
                }

                // Check D: Screen-space distance tolerance (within 220px)
                Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, targetTransform.position);
                Vector2 screenPosNull = RectTransformUtility.WorldToScreenPoint(null, targetTransform.position);
                if (Vector2.Distance(eventData.position, screenPos) <= 220f || Vector2.Distance(eventData.position, screenPosNull) <= 220f)
                {
                    targetZone = zone;
                    break;
                }
            }
        }

        // If not dropped over any target area, reject drop (snap back)
        if (targetZone == null)
        {
            Debug.Log($"[WeldingDragDropManager] Drop position did not match any target zone.");
            return false;
        }

        // 2. Find the item's configured correct target ID
        DraggableItemData itemData = draggableItems.Find(i => i.itemScript == item);
        int targetIdToCheck = (itemData != null) ? itemData.correctTargetId : item.CorrespondingTargetIndex;

        // Unplaceable item (target ID = -1) can never be placed
        if (targetIdToCheck < 0)
        {
            Debug.Log($"[WeldingDragDropManager] {item.name} is an unplaceable distractor (ID -1). Returning to original position.");
            return false;
        }

        // 3. Validate correct target ID and remaining capacity
        if (targetIdToCheck == targetZone.targetId && targetZone.currentCount < targetZone.capacity)
        {
            return true;
        }

        Debug.Log($"[WeldingDragDropManager] Drop rejected for {item.name} in {targetZone.targetName}. ItemTargetId: {targetIdToCheck}, ZoneId: {targetZone.targetId}, Count: {targetZone.currentCount}/{targetZone.capacity}");
        return false;
    }

    /// <summary>
    /// Overload fallback for targetId based evaluation.
    /// </summary>
    public bool TryDropItem(DraggableImage item, int targetId, out TargetZone targetZone)
    {
        targetZone = targetZones.Find(t => t.targetId == targetId);
        if (targetZone == null) return false;

        DraggableItemData itemData = draggableItems.Find(i => i.itemScript == item);
        int targetIdToCheck = (itemData != null) ? itemData.correctTargetId : targetId;

        if (targetIdToCheck < 0) return false;

        if (targetIdToCheck == targetId && targetZone.currentCount < targetZone.capacity)
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Called when an item is successfully dropped onto a target.
    /// </summary>
    public void OnItemSuccessfullyPlaced(DraggableImage item, int targetId)
    {
        TargetZone target = targetZones.Find(t => t.targetId == targetId);
        if (target == null) return;

        target.currentCount++;
        Debug.Log($"[WeldingDragDropManager] Item placed in {target.targetName}. Count: {target.currentCount}/{target.capacity}");

        // Check completion criteria: Arc = 2, Gas = 1, Resistance = 2 (total 5 items)
        CheckCompletion();
    }

    private void CheckCompletion()
    {
        if (isCompleted) return;

        bool allTargetsFilled = true;
        foreach (var zone in targetZones)
        {
            if (zone.currentCount < zone.capacity)
            {
                allTargetsFilled = false;
                break;
            }
        }

        if (allTargetsFilled)
        {
            isCompleted = true;

            // 1. Show feedback message in head panel
            if (headPanel != null)
            {
                headPanel.SetActive(true);
                TMP_Text txt = headPanel.GetComponentInChildren<TMP_Text>();
                if (txt != null)
                {
                    txt.text = "Great job! You have correctly classified all the welding processes into their respective families.";
                }
            }
            else if (Menu_AMD.Instance != null)
            {
                Menu_AMD.Instance.OnClick_HeadPanel("Great job! You have correctly classified all the welding processes into their respective families.");
            }

            // 2. Enable Continue button inside Drag & Drop panel if assigned
            if (dragContinueButton != null)
            {
                dragContinueButton.gameObject.SetActive(true);
                dragContinueButton.interactable = true;
            }
            else
            {
                // If no dedicated button assigned, automatically finish after delay
                StartCoroutine(AutoFinishAfterDelay());
            }
        }
    }

    private IEnumerator AutoFinishAfterDelay()
    {
        yield return new WaitForSeconds(completionDelaySeconds);
        OnFinishDragDropClicked();
    }

    /// <summary>
    /// Called when the user clicks the Continue button on the Drag & Drop panel after completing the activity.
    /// Turns off the headPanel message, closes the drag panel, restores the default model view, and resets visuals.
    /// </summary>
    public void OnFinishDragDropClicked()
    {
        // 1. Turn off "Great job!" head panel
        if (headPanel != null)
        {
            headPanel.SetActive(false);
        }
        else if (Menu_AMD.Instance != null && Menu_AMD.Instance.headPanel != null)
        {
            Menu_AMD.Instance.headPanel.SetActive(false);
        }

        // 2. Hide Continue button and close Drag & Drop panel
        if (dragContinueButton != null)
        {
            dragContinueButton.gameObject.SetActive(false);
        }

        if (dragDropPanel != null)
        {
            dragDropPanel.SetActive(false);
        }

        // 3. Finalize Types of Welding topic
        if (WeldingTopicController.Instance != null)
        {
            WeldingTopicController.Instance.CloseCurrentTopic();

            if (WeldingTopicController.Instance.defaultModel != null)
            {
                WeldingTopicController.Instance.defaultModel.SetActive(true);
            }
        }

        // 4. Reset menu button visuals and camera
        if (Menu_AMD.Instance != null)
        {
            Menu_AMD.Instance.ResetAllWeldingButtonVisuals();
        }

        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }

        // 5. Reset activity state for future playthroughs
        ResetActivityState();
    }

    /// <summary>
    /// Clears target containers, resets counts, and restores all draggable items to home positions.
    /// </summary>
    public void ResetActivityState()
    {
        isCompleted = false;

        // 1. Reset target zones & remove instantiated text copies
        foreach (var zone in targetZones)
        {
            zone.currentCount = 0;

            if (zone.textContainer != null)
            {
                ClearDroppedTextsFrom(zone.textContainer);
            }

            if (zone.dropArea != null && zone.dropArea != zone.textContainer)
            {
                ClearDroppedTextsFrom(zone.dropArea);
            }
        }

        // 2. Clear any lingering dropped texts under the entire panel
        if (dragDropPanel != null)
        {
            ClearDroppedTextsFrom(dragDropPanel.transform);
        }

        // 3. Reset draggable items
        foreach (var item in draggableItems)
        {
            if (item.itemScript != null)
            {
                item.itemScript.ResetActivity();
            }
        }

        if (dragDropPanel != null)
        {
            DraggableImage[] items = dragDropPanel.GetComponentsInChildren<DraggableImage>(true);
            foreach (var img in items)
            {
                if (img != null) img.ResetActivity();
            }
        }
    }

    private void ClearDroppedTextsFrom(Transform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child == null) continue;
            if (child.name.EndsWith("_DroppedText"))
            {
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }
    }
}
