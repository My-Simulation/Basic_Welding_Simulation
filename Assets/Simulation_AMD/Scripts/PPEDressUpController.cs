using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller for the interactive PPE Dress-Up activity ("Get Ready to Weld").
/// Enforces strict equip order: Boots -> Apron -> Gloves -> Helmet.
/// Keeps shared intro topicPanel visible during setup, hiding its Continue button
/// until all 4 items are equipped, then enabling it to finish the PPE topic.
/// </summary>
public class PPEDressUpController : MonoBehaviour
{
    private static PPEDressUpController _instance;
    public static PPEDressUpController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<PPEDressUpController>(true);
            }
            return _instance;
        }
        set => _instance = value;
    }

    [Header("UI Panels & Speech Elements")]
    public GameObject dressUpPanelRoot;
    public TMP_Text speechBubbleText;         // e.g. "Tap an item to equip it. Tap the 'Helmet' last."

    [Header("Character Base & Equip Models")]
    public GameObject characterBaseModel;    // Avatar in normal workshop clothes
    public GameObject bootsEquippedModel;    // Boots 3D sub-model
    public GameObject apronEquippedModel;    // Apron 3D sub-model
    public GameObject glovesEquippedModel;   // Gloves 3D sub-model
    public GameObject helmetEquippedModel;   // Helmet 3D sub-model

    [Header("Bottom Row Equip Buttons")]
    public Button bootsButton;
    public GameObject bootsEquippedOverlay;  // Green checkmark overlay on button
    public Button apronButton;
    public GameObject apronEquippedOverlay;
    public Button glovesButton;
    public GameObject glovesEquippedOverlay;
    public Button helmetButton;
    public GameObject helmetEquippedOverlay;

    [Header("Top-Right Completion Checklist")]
    public GameObject bootsCheckmarkIcon;
    public GameObject apronCheckmarkIcon;
    public GameObject glovesCheckmarkIcon;
    public GameObject helmetCheckmarkIcon;

    [Header("Optional Finish / Continue Button")]
    public Button dressUpContinueButton;      // Optional local continue/close button inside dressUpPanelRoot

    // Equip Step Tracker (0 = Start with Boots, 1 = BootsDone, 2 = ApronDone, 3 = GlovesDone, 4 = AllDone)
    private int currentEquipStep = 0;

    public bool IsDressUpCompleted => currentEquipStep >= 4;
    public bool IsDressUpActive => dressUpPanelRoot != null && dressUpPanelRoot.activeInHierarchy;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    private void Start()
    {
        // Wire equip buttons
        if (bootsButton != null) bootsButton.onClick.AddListener(OnTapBoots);
        if (apronButton != null) apronButton.onClick.AddListener(OnTapApron);
        if (glovesButton != null) glovesButton.onClick.AddListener(OnTapGloves);
        if (helmetButton != null) helmetButton.onClick.AddListener(OnTapHelmet);
        if (dressUpContinueButton != null) dressUpContinueButton.onClick.AddListener(OnFinishDressUpClicked);

        ResetDressUpState();
    }

    /// <summary>
    /// Opens the PPE Dress-Up activity panel.
    /// Keeps shared topicPanel active with dress-up instructions, hiding its Continue button until setup is complete.
    /// </summary>
    public void OpenDressUpPanel()
    {
        // 1. Update shared topicPanel text and hide its Continue button until 4 items are equipped
        if (WeldingTopicController.Instance != null)
        {
            if (WeldingTopicController.Instance.titleText != null)
            {
                WeldingTopicController.Instance.titleText.text = "PPE DRESS-UP — GET READY TO WELD";
            }

            if (WeldingTopicController.Instance.bodyText != null)
            {
                WeldingTopicController.Instance.bodyText.text =
                    "Equip your PPE in the correct order before striking the arc.<br><br>" +
                    "<b>Correct order:</b><br>" +
                    "●<indent=2em><b>Step 1: Safety Boots</b> — always first. Never walk around without boots.</indent><br>" +
                    "●<indent=2em><b>Step 2: Apron</b> — tie securely. Bib up to the collar. No gaps.</indent><br>" +
                    "●<indent=2em><b>Step 3: Gloves</b> — pull fully on. Gauntlet cuff over sleeve.</indent><br>" +
                    "●<indent=2em><b>Step 4: Helmet</b> — position on head, headband adjusted. Lens down.</indent><br><br>" +
                    "Tap each item below in sequence to gear up.";
            }

            if (WeldingTopicController.Instance.stepIndicatorText != null)
            {
                WeldingTopicController.Instance.stepIndicatorText.text = "Interactive Activity";
            }

            if (WeldingTopicController.Instance.scrollRect != null)
            {
                WeldingTopicController.Instance.scrollRect.normalizedPosition = new Vector2(0, 1);
                Canvas.ForceUpdateCanvases();
            }

            if (WeldingTopicController.Instance.topicPanel != null)
            {
                WeldingTopicController.Instance.topicPanel.SetActive(true);
            }

            if (WeldingTopicController.Instance.continueButton != null)
            {
                WeldingTopicController.Instance.continueButton.gameObject.SetActive(false);
            }

            if (WeldingTopicController.Instance.defaultModel != null)
            {
                WeldingTopicController.Instance.defaultModel.SetActive(false);
            }
        }

        // 2. Reset Dress-Up UI state
        ResetDressUpState();

        // 3. Open Dress-Up UI panel and character base model
        if (dressUpPanelRoot != null)
            dressUpPanelRoot.SetActive(true);

        if (characterBaseModel != null)
            characterBaseModel.SetActive(true);

        // 4. Reset camera framing
        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }

        // 5. Play Audio index 23 when PPE Dress-Up activity opens
        if (AudioManager_AMD.instance != null)
        {
            AudioManager_AMD.instance.Play(23);
        }
    }

    /// <summary>
    /// Closes the PPE Dress-Up panel, turns off all character sub-models,
    /// and automatically resets the dress-up state for future replay.
    /// </summary>
    public void CloseDressUpPanel()
    {
        if (dressUpPanelRoot != null)
            dressUpPanelRoot.SetActive(false);

        HideAllEquipModels();

        if (characterBaseModel != null)
            characterBaseModel.SetActive(false);

        // Automatically reset state for next time
        ResetDressUpState();
    }

    /// <summary>
    /// Direct click handler for finishing the PPE Dress-Up activity.
    /// Closes dress-up panel, character models, topic panel, shows default model, and resets button visuals.
    /// </summary>
    public void OnFinishDressUpClicked()
    {
        CloseDressUpPanel();

        if (WeldingTopicController.Instance != null)
        {
            WeldingTopicController.Instance.CloseCurrentTopic();

            if (WeldingTopicController.Instance.defaultModel != null)
            {
                WeldingTopicController.Instance.defaultModel.SetActive(true);
            }
        }

        if (Menu_AMD.Instance != null)
        {
            Menu_AMD.Instance.ResetAllWeldingButtonVisuals();
        }

        if (AudioManager_AMD.instance != null)
        {
            AudioManager_AMD.instance.StopAudioToBePlayedFromLanguageChange();
        }

        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }
    }

    /// <summary>
    /// Resets the Dress-Up activity to initial state:
    /// Boots unlocked, Apron/Gloves/Helmet locked, all sub-models off, checklist cleared, Continue hidden.
    /// </summary>
    public void ResetDressUpState()
    {
        currentEquipStep = 0;

        // Hide all sub-models
        HideAllEquipModels();

        // Initial Speech bubble text
        if (speechBubbleText != null)
            speechBubbleText.text = "Tap an item to equip it. Tap the \"Helmet\" last.";

        // Hide checkmark overlays on buttons
        if (bootsEquippedOverlay != null) bootsEquippedOverlay.SetActive(false);
        if (apronEquippedOverlay != null) apronEquippedOverlay.SetActive(false);
        if (glovesEquippedOverlay != null) glovesEquippedOverlay.SetActive(false);
        if (helmetEquippedOverlay != null) helmetEquippedOverlay.SetActive(false);

        // Hide checklist checkmarks
        if (bootsCheckmarkIcon != null) bootsCheckmarkIcon.SetActive(false);
        if (apronCheckmarkIcon != null) apronCheckmarkIcon.SetActive(false);
        if (glovesCheckmarkIcon != null) glovesCheckmarkIcon.SetActive(false);
        if (helmetCheckmarkIcon != null) helmetCheckmarkIcon.SetActive(false);

        if (dressUpContinueButton != null) dressUpContinueButton.gameObject.SetActive(false);

        // Interactivity locking rules:
        // Only Boots button is interactable; Apron, Gloves, Helmet are non-interactable.
        SetButtonState(bootsButton, true);
        SetButtonState(apronButton, false);
        SetButtonState(glovesButton, false);
        SetButtonState(helmetButton, false);
    }

    // ─────────────────────────────────────────────
    // Button Tap Handlers (Strict Sequence Enforcement)
    // ─────────────────────────────────────────────

    public void OnTapBoots()
    {
        if (currentEquipStep != 0) return; // Only allowed as step 1

        currentEquipStep = 1;

        // 1. Enable Boots 3D model on character
        if (bootsEquippedModel != null) bootsEquippedModel.SetActive(true);

        // 2. Mark Boots row in top-right checklist
        if (bootsCheckmarkIcon != null) bootsCheckmarkIcon.SetActive(true);

        // 3. Show green checkmark overlay on Boots button
        if (bootsEquippedOverlay != null) bootsEquippedOverlay.SetActive(true);

        // 4. Lock Boots button, Unlock Apron button
        SetButtonState(bootsButton, false);
        SetButtonState(apronButton, true);

        Debug.Log("[PPEDressUpController] Safety Boots equipped successfully.");
    }

    public void OnTapApron()
    {
        if (currentEquipStep != 1) return; // Only allowed after Boots

        currentEquipStep = 2;

        // 1. Enable Apron 3D model on character
        if (apronEquippedModel != null) apronEquippedModel.SetActive(true);

        // 2. Mark Apron row in top-right checklist
        if (apronCheckmarkIcon != null) apronCheckmarkIcon.SetActive(true);

        // 3. Show green checkmark overlay on Apron button
        if (apronEquippedOverlay != null) apronEquippedOverlay.SetActive(true);

        // 4. Lock Apron button, Unlock Gloves button
        SetButtonState(apronButton, false);
        SetButtonState(glovesButton, true);

        Debug.Log("[PPEDressUpController] Leather Apron equipped successfully.");
    }

    public void OnTapGloves()
    {
        if (currentEquipStep != 2) return; // Only allowed after Apron

        currentEquipStep = 3;

        // 1. Enable Gloves 3D model on character
        if (glovesEquippedModel != null) glovesEquippedModel.SetActive(true);

        // 2. Mark Gloves row in top-right checklist
        if (glovesCheckmarkIcon != null) glovesCheckmarkIcon.SetActive(true);

        // 3. Show green checkmark overlay on Gloves button
        if (glovesEquippedOverlay != null) glovesEquippedOverlay.SetActive(true);

        // 4. Lock Gloves button, Unlock Helmet button
        SetButtonState(glovesButton, false);
        SetButtonState(helmetButton, true);

        Debug.Log("[PPEDressUpController] Welding Gloves equipped successfully.");
    }

    public void OnTapHelmet()
    {
        if (currentEquipStep != 3) return; // Only allowed after Gloves (final item)

        currentEquipStep = 4;

        // 1. Enable Helmet 3D model on character
        if (helmetEquippedModel != null) helmetEquippedModel.SetActive(true);

        // 2. Mark Helmet row in top-right checklist
        if (helmetCheckmarkIcon != null) helmetCheckmarkIcon.SetActive(true);

        // 3. Show green checkmark overlay on Helmet button
        if (helmetEquippedOverlay != null) helmetEquippedOverlay.SetActive(true);

        // 4. Lock Helmet button
        SetButtonState(helmetButton, false);

        // 5. Update speech bubble text
        if (speechBubbleText != null)
            speechBubbleText.text = "PPE fully equipped! Click Close to complete.";

        // Update body text on topic panel to confirm completion
        if (WeldingTopicController.Instance != null && WeldingTopicController.Instance.bodyText != null)
        {
            WeldingTopicController.Instance.bodyText.text =
                "<b>Boots checked</b><br>" +
                "<b>Apron checked</b><br>" +
                "<b>Gloves checked</b><br>" +
                "<b>Helmet checked</b><br><br>" +
                "<color=#00FF66><b>[COMPLETE]</b></color><br>" +
                "PPE fully equipped. You are ready to approach the welding station.<br>" +
                "Click <b>Close</b> to complete the PPE module.";
        }

        // 6. Turn ON the shared intro topicPanel Continue button with "Close" text
        if (WeldingTopicController.Instance != null && WeldingTopicController.Instance.continueButton != null)
        {
            var btnText = WeldingTopicController.Instance.continueButton.GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                btnText.text = "Close";
            }
            WeldingTopicController.Instance.continueButton.gameObject.SetActive(true);
        }

        if (dressUpContinueButton != null)
        {
            var btnText = dressUpContinueButton.GetComponentInChildren<TMP_Text>();
            if (btnText != null)
            {
                btnText.text = "Close";
            }
            dressUpContinueButton.gameObject.SetActive(true);
        }

        Debug.Log("[PPEDressUpController] Welding Helmet equipped! Shared Continue button unlocked.");
    }

    // ─────────────────────────────────────────────
    // Helper Methods
    // ─────────────────────────────────────────────

    private void SetButtonState(Button btn, bool interactable)
    {
        if (btn == null) return;
        btn.interactable = interactable;

        var canvasGroup = btn.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = interactable ? 1.0f : 0.5f;
        }
    }

    public void HideAllEquipModels()
    {
        if (bootsEquippedModel != null) bootsEquippedModel.SetActive(false);
        if (apronEquippedModel != null) apronEquippedModel.SetActive(false);
        if (glovesEquippedModel != null) glovesEquippedModel.SetActive(false);
        if (helmetEquippedModel != null) helmetEquippedModel.SetActive(false);
    }
}
