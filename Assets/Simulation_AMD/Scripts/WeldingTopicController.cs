using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Central state controller for the welding simulation.
/// Manages topic switching, step sequencing, 3D model show/hide logic,
/// default model management, and menu button interactivity rules.
/// </summary>
public class WeldingTopicController : MonoBehaviour
{
    public static WeldingTopicController Instance;

    // ─────────────────────────────────────────────
    // Inspector — Topic Data (optional ScriptableObjects)
    // ─────────────────────────────────────────────
    [Header("Topic Data (leave null to use built-in content)")]
    public WeldingTopicData hookData;
    public WeldingTopicData historyData;
    public WeldingTopicData typesData;
    public WeldingTopicData componentsData;
    public WeldingTopicData ppeData;

    // ─────────────────────────────────────────────
    // Inspector — Shared Topic Panel UI
    // ─────────────────────────────────────────────
    [Header("Shared Topic Panel")]
    public GameObject topicPanel;            // The panel root (enable/disable)
    public TMP_Text titleText;               // Title label
    public TMP_Text bodyText;                // Body content (inside ScrollView)
    public TMP_Text stepIndicatorText;       // "Step 2 of 7" label
    public Button continueButton;            // The Continue button
    public ScrollRect scrollRect;            // ScrollView for body text reset

    [Header("Hook Activity Panel (Separate Panel for Hook)")]
    public GameObject hookTopicPanel;        // Dedicated Hook panel root
    public TMP_Text hookTitleText;           // Dedicated Hook title label
    public TMP_Text hookBodyText;            // Dedicated Hook body content
    public TMP_Text hookStepIndicatorText;   // Dedicated Hook "Step X of Y" label
    public Button hookContinueButton;        // Dedicated Hook Continue button
    public ScrollRect hookScrollRect;        // Dedicated Hook ScrollView

    [Header("3D Default Model View")]
    public GameObject defaultModel;          // Default welding model view

    // ─────────────────────────────────────────────
    // Inspector — Dedicated Step Models per Section
    // Assign your 3D models directly in these fields in the Unity Inspector!
    // ─────────────────────────────────────────────

    [Header("Hook Activity Step Models")]
    public GameObject hookModel1; // Step 1: Two metal plates horizontal
    public GameObject hookModel2; // Step 2: Plates joined by bolts & rivets
    public GameObject hookModel3; // Step 3: Plates with adhesives
    public GameObject hookModel4; // Step 4: Fused/welded plates

    [Header("History of Welding Step Models")]
    public GameObject historyModel1; // Panel 1: 2D journey timeline model/image
    public GameObject historyModel2; // Panel 2: What is Welding 3D model

    [Header("Types of Welding Step Models")]
    public GameObject typesModel1; // Step 1: Welding Family Tree model/image
    public GameObject typesModel2; // Step 2: Arc Welding overview model
    public GameObject typesModel3; // Step 3: Gas Welding overview model
    public GameObject typesModel4; // Step 4: Resistance Welding overview model

    [Header("Component Tab Step Models")]
    public GameObject componentsImage1;        // Step 1: Six Elements Overview Image/Object
    public GameObject componentsBaseMetalModel; // Step 2: Base Metal Material Types Model
    public GameObject powerArcModel;           // Step 6: Power & Fuel Supply Arc Model
    public GameObject powerGasModel;           // Step 7: Power & Fuel Supply Gas Model
    public GameObject powerResistanceModel;    // Step 8: Power & Fuel Supply Resistance Model

    [Header("PPE Section Step Models")]
    public GameObject ppeHazardsModel; // Step 1: Welding Hazards Overview Model
    public GameObject ppeHelmetModel;  // Step 2: PPE Item 1 — Welding Helmet Model
    public GameObject ppeGlovesModel;  // Step 3: PPE Item 2 — Welding Gloves Model
    public GameObject ppeApronModel;   // Step 4: PPE Item 3 — Welding Apron Model
    public GameObject ppeBootsModel;   // Step 5: PPE Item 4 — Safety Boots Model

    [Header("AngleConfig")]
    public YatOrbitAngleConfig labelConfig;
    public Transform targetObject;

    [Header("Drag & Drop Activity (Types of Welding)")]
    public WeldingDragDropManager dragDropManager;
    public GameObject dragDropPanel;

    // ─────────────────────────────────────────────
    // State
    // ─────────────────────────────────────────────
    private WeldingTopicType currentTopic = WeldingTopicType.None;
    private int currentStepIndex = 0;
    private Dictionary<WeldingTopicType, WeldingTopicData> topicDataMap;
    private bool hookCompleted = false;
    private Coroutine continueButtonDelayCoroutine;

    private int lastContinueFrame = -1;

    public WeldingTopicType CurrentTopic => currentTopic;
    public bool HookCompleted => hookCompleted;

    // ─────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────
    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Build topic data map — use Inspector-assigned data or fallback
        topicDataMap = new Dictionary<WeldingTopicType, WeldingTopicData>();

        RegisterTopic(WeldingTopicType.Hook, hookData, BuildHookFallback);
        RegisterTopic(WeldingTopicType.History, historyData, BuildHistoryFallback);
        RegisterTopic(WeldingTopicType.Types, typesData, BuildTypesFallback);
        RegisterTopic(WeldingTopicType.Components, componentsData, BuildComponentsFallback);
        RegisterTopic(WeldingTopicType.PPE, ppeData, BuildPPEFallback);

        // Wire Continue buttons (remove previous listeners first to avoid duplication)
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueClicked);
        }
        if (hookContinueButton != null)
        {
            hookContinueButton.onClick.RemoveAllListeners();
            hookContinueButton.onClick.AddListener(OnContinueClicked);
        }

        // Ensure panels start hidden
        if (topicPanel != null)
            topicPanel.SetActive(false);
        if (hookTopicPanel != null)
            hookTopicPanel.SetActive(false);

        // Rule: Menu button starts non-interactable until Hook flow completes
        if (Menu_AMD.Instance != null && Menu_AMD.Instance.MenuButton != null)
        {
            Menu_AMD.Instance.MenuButton.interactable = hookCompleted;
        }

        // Start Hook Activity on initial launch
       // SwitchTopic(WeldingTopicType.Hook);
    }

    private void RegisterTopic(WeldingTopicType type, WeldingTopicData inspectorData,
                                System.Func<WeldingTopicData> fallbackBuilder)
    {
        if (inspectorData != null)
            topicDataMap[type] = inspectorData;
        else
            topicDataMap[type] = fallbackBuilder();
    }

    // ─────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────

    /// <summary>
    /// Switch to a new topic (resets to step 0).
    /// </summary>
    public void SwitchTopic(WeldingTopicType newTopic)
    {
        // 1. Fully tear down current topic
        CloseCurrentTopic();

        // 2. Shared simulation state reset
        ResetSimulationState();

        // 3. Open the new topic at step 0
        currentTopic = newTopic;
        currentStepIndex = 0;

        if (topicDataMap.ContainsKey(newTopic) && topicDataMap[newTopic].steps.Count > 0)
        {
            ShowCurrentStep();
        }
        else
        {
            Debug.LogWarning($"[WeldingTopicController] No data for topic {newTopic}");
        }
    }

    /// <summary>
    /// Called when the Continue button is clicked.
    /// Advances to next step, or closes topic on final step.
    /// </summary>
    public void OnContinueClicked()
    {
        if (Time.frameCount == lastContinueFrame) return; // Prevent duplicate execution in same frame
        lastContinueFrame = Time.frameCount;

        // 1. If PPE Dress-Up activity is currently active on screen
        if (currentTopic == WeldingTopicType.PPE && PPEDressUpController.Instance != null && PPEDressUpController.Instance.IsDressUpActive)
        {
            if (PPEDressUpController.Instance.IsDressUpCompleted)
            {
                // Finalize PPE Topic: close dress-up, topic panel, show default model, reset visuals
                PPEDressUpController.Instance.CloseDressUpPanel();
                CloseCurrentTopic();
                currentTopic = WeldingTopicType.None;
                currentStepIndex = 0;

                if (defaultModel != null) defaultModel.SetActive(true);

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

                return;
            }
            else
            {
                // Not completed yet
                return;
            }
        }

        // 2. If Drag & Drop activity is currently active on screen
        if (currentTopic == WeldingTopicType.Types && WeldingDragDropManager.Instance != null && WeldingDragDropManager.Instance.IsDragDropActive)
        {
            if (WeldingDragDropManager.Instance.IsCompleted)
            {
                WeldingDragDropManager.Instance.CloseDragDropPanel();
                CloseCurrentTopic();
                currentTopic = WeldingTopicType.None;
                currentStepIndex = 0;

                if (defaultModel != null) defaultModel.SetActive(true);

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

                return;
            }
            else
            {
                return;
            }
        }

        // Auto-detect active topic if currentTopic is unset
        if (currentTopic == WeldingTopicType.None)
        {
            if (hookTopicPanel != null && hookTopicPanel.activeInHierarchy)
            {
                currentTopic = WeldingTopicType.Hook;
            }
            else if (WeldingJointAndPositionController.Instance != null &&
                     (WeldingJointAndPositionController.Instance.IsJointPanelActive ||
                      WeldingJointAndPositionController.Instance.IsPositionPanelActive ||
                      WeldingJointAndPositionController.Instance.IsHeatSourcePanelActive))
            {
                currentTopic = WeldingTopicType.Components;
                if (WeldingJointAndPositionController.Instance.IsJointPanelActive) currentStepIndex = 2;
                else if (WeldingJointAndPositionController.Instance.IsPositionPanelActive) currentStepIndex = 3;
            }
            else if (topicPanel != null && topicPanel.activeInHierarchy)
            {
                currentTopic = WeldingTopicType.Components;
            }
            else
            {
                return;
            }
        }
        if (!topicDataMap.ContainsKey(currentTopic)) return;

        var data = topicDataMap[currentTopic];

        // If we're on the last step of the current topic, complete it
        if (currentStepIndex >= data.steps.Count - 1)
        {
            WeldingTopicType finishedTopic = currentTopic;

            // If Types sequential OST steps complete (after 4th OST), launch interactive Drag & Drop activity!
            if (finishedTopic == WeldingTopicType.Types)
            {
                var dd = (dragDropManager != null) ? dragDropManager : WeldingDragDropManager.Instance;
                if (dd != null && !dd.IsCompleted)
                {
                    HideAllStepModels();
                    if (topicPanel != null) topicPanel.SetActive(false);
                    if (defaultModel != null) defaultModel.SetActive(false);
                    dd.OpenDragDropPanel();
                    return;
                }
                else if (dragDropPanel != null && (dd == null || !dd.IsCompleted))
                {
                    HideAllStepModels();
                    if (topicPanel != null) topicPanel.SetActive(false);
                    if (defaultModel != null) defaultModel.SetActive(false);
                    dragDropPanel.SetActive(true);
                    return;
                }
            }

            // If PPE sequential OST steps complete, launch interactive PPE Dress-Up activity!
            if (finishedTopic == WeldingTopicType.PPE)
            {
                var ppe = PPEDressUpController.Instance;
                if (ppe != null && !ppe.IsDressUpCompleted)
                {
                    HideAllStepModels(); // Ensures ppeBootsModel is set to false!
                    if (defaultModel != null) defaultModel.SetActive(false);
                    ppe.OpenDressUpPanel();
                    return;
                }
            }

            // First close current topic step panel and stop previous step audio
            CloseCurrentTopic();
            currentTopic = WeldingTopicType.None;
            currentStepIndex = 0;

            // Show default model view
            if (defaultModel != null) defaultModel.SetActive(true);

            // Notify Menu_AMD to reset button visuals
            if (Menu_AMD.Instance != null)
            {
                Menu_AMD.Instance.ResetAllWeldingButtonVisuals();
            }

            // Handle completion per topic
            if (finishedTopic == WeldingTopicType.Hook)
            {
                hookCompleted = true;
                // Enable Menu button on completion of Hook flow
                if (Menu_AMD.Instance != null)
                {
                    if (Menu_AMD.Instance.MenuButton != null)
                    {
                        Menu_AMD.Instance.MenuButton.interactable = true;
                    }

                    // Turn ON instruction panel after Hook completes
                    if (Menu_AMD.Instance.instructionPanelHook != null)
                    {
                        Menu_AMD.Instance.instructionPanelHook.SetActive(true);
                    }
                    else if (Menu_AMD.Instance.headPanel != null)
                    {
                        Menu_AMD.Instance.OnClick_HeadPanel("Click on the menu button at top-left corner to navigate topics.");
                    }
                }

                if (AudioManager_AMD.instance != null)
                {
                    AudioManager_AMD.instance.Play(4);
                }
            }

            return;
        }

        // Advance to next step
        currentStepIndex++;
        ShowCurrentStep();
    }

    /// <summary>
    /// Force-close whatever topic/sub-panel is currently active.
    /// </summary>
    public void CloseCurrentTopic()
    {
        if (continueButtonDelayCoroutine != null)
        {
            StopCoroutine(continueButtonDelayCoroutine);
            continueButtonDelayCoroutine = null;
        }

        if (topicPanel != null) topicPanel.SetActive(false);
        if (hookTopicPanel != null) hookTopicPanel.SetActive(false);

        // Reset continue button visibility
        if (continueButton != null) continueButton.gameObject.SetActive(true);
        if (hookContinueButton != null) hookContinueButton.gameObject.SetActive(true);

        // Close sub-panels if active
        if (WeldingJointAndPositionController.Instance != null)
        {
            WeldingJointAndPositionController.Instance.CloseJointPanel();
            WeldingJointAndPositionController.Instance.ClosePositionPanel();
            WeldingJointAndPositionController.Instance.CloseHeatSourcePanel();
        }

        if (PPEDressUpController.Instance != null)
        {
            PPEDressUpController.Instance.CloseDressUpPanel();
        }

        if (WeldingDragDropManager.Instance != null)
        {
            WeldingDragDropManager.Instance.CloseDragDropPanel();
        }

        // Hide active step models
        HideAllStepModels();

        // Stop any playing audio
        if (AudioManager_AMD.instance != null)
        {
            AudioManager_AMD.instance.StopAudioToBePlayedFromLanguageChange();
        }
    }

    /// <summary>
    /// Consolidated reset: audio, camera, menu close.
    /// </summary>
    public void ResetSimulationState()
    {
        if (AudioManager_AMD.instance != null)
            AudioManager_AMD.instance.StopAudioToBePlayedFromLanguageChange();

        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
            Ykt_CameraMovement.Instance.isUIClicked = false;
            Ykt_CameraMovement.Instance.isfreezeCamera = false;
            Ykt_CameraMovement.Instance.stopOrbit = false;
            Ykt_CameraMovement.Instance.enabled = true;
        }

        if (Menu_AMD.Instance != null)
        {
            Menu_AMD.Instance.CloseMenuIfOpen();
        }

        if (defaultModel != null)
            defaultModel.SetActive(true);
    }

    // ─────────────────────────────────────────────
    // Internal — Panel Display & Sub-panel Coordination
    // ─────────────────────────────────────────────

    private void ShowCurrentStep()
    {
        if (!topicDataMap.ContainsKey(currentTopic)) return;
        var data = topicDataMap[currentTopic];
        if (currentStepIndex < 0 || currentStepIndex >= data.steps.Count) return;

        var step = data.steps[currentStepIndex];

        // Rule: Automatically reset camera framing on every step transition
        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }

        // Apply custom AngleConfig & Target for 2D diagram/image steps (applied after reset to ensure it is not overwritten)
        bool shouldUseLabelConfig = false;
        if (currentTopic == WeldingTopicType.History && currentStepIndex == 0)
        {
            shouldUseLabelConfig = true; // History of Welding first OST
        }
        else if (currentTopic == WeldingTopicType.Types && currentStepIndex >= 0 && currentStepIndex <= 3)
        {
            shouldUseLabelConfig = true; // All four tabs in Types of Welding
        }
        else if (currentTopic == WeldingTopicType.Components && currentStepIndex == 0)
        {
            shouldUseLabelConfig = true; // First tab of Component (Six elements)
        }
        else if (currentTopic == WeldingTopicType.Components && (currentStepIndex == 5 || currentStepIndex == 6))
        {
            shouldUseLabelConfig = true; // Last two Fuel & Power tabs in Component (Gas and Resistance)
        }

        if (shouldUseLabelConfig && labelConfig != null && Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.SetNewAngleAndTarget(labelConfig, targetObject);
        }

        // Ensure Component Tab step models match the active 7-step sequence
        if (currentTopic == WeldingTopicType.Components)
        {
            if (currentStepIndex == 0 && componentsImage1 != null) step.stepModel = componentsImage1;
            else if (currentStepIndex == 1 && componentsBaseMetalModel != null) step.stepModel = componentsBaseMetalModel;
            else if (currentStepIndex == 4 && powerArcModel != null) step.stepModel = powerArcModel;
            else if (currentStepIndex == 5 && powerGasModel != null) step.stepModel = powerGasModel;
            else if (currentStepIndex == 6 && powerResistanceModel != null) step.stepModel = powerResistanceModel;
        }

        // 1. Close sub-panels first so their cleanup methods don't override step model activation below
        if (currentTopic == WeldingTopicType.Components && WeldingJointAndPositionController.Instance != null)
        {
            WeldingJointAndPositionController.Instance.CloseJointPanel();
            WeldingJointAndPositionController.Instance.ClosePositionPanel();
            WeldingJointAndPositionController.Instance.CloseHeatSourcePanel();
        }

        // 2. Hide previous step models and manage default model visibility
        HideAllStepModels();
        if (step.stepModel != null)
        {
            if (defaultModel != null) defaultModel.SetActive(false);
            step.stepModel.SetActive(true);
        }
        else
        {
            if (defaultModel != null) defaultModel.SetActive(true);
        }

        // 3. Open sub-panels if active for joint/position steps
        if (currentTopic == WeldingTopicType.Components && WeldingJointAndPositionController.Instance != null)
        {
            if (currentStepIndex == 2) // Step 3: Types of Joint
            {
                if (defaultModel != null) defaultModel.SetActive(false);
                WeldingJointAndPositionController.Instance.OpenJointPanel();
            }
            else if (currentStepIndex == 3) // Step 4: Position of Welding
            {
                if (defaultModel != null) defaultModel.SetActive(false);
                WeldingJointAndPositionController.Instance.OpenPositionPanel();
            }
        }

        bool useHookPanel = (currentTopic == WeldingTopicType.Hook && hookTopicPanel != null);

        if (useHookPanel)
        {
            if (topicPanel != null) topicPanel.SetActive(false);

            if (hookTitleText != null) hookTitleText.text = step.title;
            if (hookBodyText != null) hookBodyText.text = step.bodyText;
            if (hookStepIndicatorText != null) hookStepIndicatorText.text = $"Step {currentStepIndex + 1} of {data.steps.Count}";

            if (hookContinueButton != null)
            {
                var btnText = hookContinueButton.GetComponentInChildren<TMP_Text>();
                if (btnText != null)
                {
                    btnText.text = (currentStepIndex >= data.steps.Count - 1) ? "Close" : "Continue";
                }
                hookContinueButton.gameObject.SetActive(true);
                hookContinueButton.interactable = true;
            }

            if (hookScrollRect != null)
            {
                hookScrollRect.normalizedPosition = new Vector2(0, 1);
                Canvas.ForceUpdateCanvases();
            }

            hookTopicPanel.SetActive(true);
            StartContinueButtonDelay(true);
        }
        else
        {
            if (hookTopicPanel != null) hookTopicPanel.SetActive(false);

            if (titleText != null) titleText.text = step.title;
            if (bodyText != null) bodyText.text = step.bodyText;
            if (stepIndicatorText != null) stepIndicatorText.text = $"Step {currentStepIndex + 1} of {data.steps.Count}";

            if (continueButton != null)
            {
                var btnText = continueButton.GetComponentInChildren<TMP_Text>();
                if (btnText != null)
                {
                    bool isTypesFollowUp = (currentTopic == WeldingTopicType.Types && currentStepIndex >= data.steps.Count - 1);
                    bool isPPEFollowUp = (currentTopic == WeldingTopicType.PPE && currentStepIndex >= data.steps.Count - 1);

                    if (isTypesFollowUp || isPPEFollowUp)
                    {
                        btnText.text = "Continue";
                    }
                    else if (currentStepIndex >= data.steps.Count - 1)
                    {
                        btnText.text = "Close";
                    }
                    else
                    {
                        btnText.text = "Continue";
                    }
                }
            }

            if (scrollRect != null)
            {
                scrollRect.normalizedPosition = new Vector2(0, 1);
                Canvas.ForceUpdateCanvases();
            }

            if (topicPanel != null)
            {
                topicPanel.SetActive(true);
            }
            StartContinueButtonDelay(false);
        }

        if (step.audioIndex >= 0 && AudioManager_AMD.instance != null)
        {
            AudioManager_AMD.instance.Play(step.audioIndex);
        }
    }

    private void StartContinueButtonDelay(bool isHookPanel)
    {
        if (continueButtonDelayCoroutine != null)
        {
            StopCoroutine(continueButtonDelayCoroutine);
            continueButtonDelayCoroutine = null;
        }

        continueButtonDelayCoroutine = StartCoroutine(ShowContinueButtonAfterDelay(5f, isHookPanel));
    }

    private System.Collections.IEnumerator ShowContinueButtonAfterDelay(float delaySeconds, bool isHookPanel)
    {
        if (isHookPanel)
        {
            if (hookContinueButton != null)
                hookContinueButton.gameObject.SetActive(false);
        }
        else
        {
            if (continueButton != null)
                continueButton.gameObject.SetActive(false);
        }

        yield return new UnityEngine.WaitForSeconds(delaySeconds);

        if (isHookPanel)
        {
            if (hookTopicPanel != null && hookTopicPanel.activeInHierarchy && hookContinueButton != null)
            {
                hookContinueButton.gameObject.SetActive(true);
                hookContinueButton.interactable = true;
            }
        }
        else
        {
            if (topicPanel != null && topicPanel.activeInHierarchy && continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
                continueButton.interactable = true;
            }
        }

        continueButtonDelayCoroutine = null;
    }

    public void HideAllStepModels()
    {
        // Hide direct inspector models
        if (hookModel1 != null) hookModel1.SetActive(false);
        if (hookModel2 != null) hookModel2.SetActive(false);
        if (hookModel3 != null) hookModel3.SetActive(false);
        if (hookModel4 != null) hookModel4.SetActive(false);

        if (historyModel1 != null) historyModel1.SetActive(false);
        if (historyModel2 != null) historyModel2.SetActive(false);

        if (typesModel1 != null) typesModel1.SetActive(false);
        if (typesModel2 != null) typesModel2.SetActive(false);
        if (typesModel3 != null) typesModel3.SetActive(false);
        if (typesModel4 != null) typesModel4.SetActive(false);

        if (componentsImage1 != null) componentsImage1.SetActive(false);
        if (componentsBaseMetalModel != null) componentsBaseMetalModel.SetActive(false);
        if (powerArcModel != null) powerArcModel.SetActive(false);
        if (powerGasModel != null) powerGasModel.SetActive(false);
        if (powerResistanceModel != null) powerResistanceModel.SetActive(false);

        if (ppeHazardsModel != null) ppeHazardsModel.SetActive(false);
        if (ppeHelmetModel != null) ppeHelmetModel.SetActive(false);
        if (ppeGlovesModel != null) ppeGlovesModel.SetActive(false);
        if (ppeApronModel != null) ppeApronModel.SetActive(false);
        if (ppeBootsModel != null) ppeBootsModel.SetActive(false);

        // Also check any scriptable object steps
        foreach (var pair in topicDataMap)
        {
            if (pair.Value == null || pair.Value.steps == null) continue;
            foreach (var step in pair.Value.steps)
            {
                if (step.stepModel != null) step.stepModel.SetActive(false);
                if (step.stepImage != null) step.stepImage.SetActive(false);
            }
        }
    }

    // ═════════════════════════════════════════════
    // FALLBACK DATA BUILDERS (Verbatim from Assets/Welding/ document)
    // ═════════════════════════════════════════════

    #region Fallback Data Builders

    private WeldingTopicData BuildHookFallback()
    {
        var data = ScriptableObject.CreateInstance<WeldingTopicData>();
        data.topicType = WeldingTopicType.Hook;
        data.topicDisplayName = "Hook Activity";
        data.steps = new List<TopicStep>
        {
            new TopicStep
            {
                title = "Let us discuss",
                bodyText = "For thousands of years, builders faced a challenge: how do you join two pieces of metal permanently?",
                audioIndex = 0,
                stepModel = hookModel1
            },
            new TopicStep
            {
                title = "Mechanical Joining",
                bodyText = "Bolts and rivets create mechanical joints — strong, but the parts can still be separated.",
                audioIndex = 1,
                stepModel = hookModel2
            },
            new TopicStep
            {
                title = "Adhesive Joining",
                bodyText = "Adhesives bind surfaces together — but heat or stress can break the bond.<br><br>None of these create a true continuous piece of metal.",
                audioIndex = 2,
                stepModel = hookModel3
            },
            new TopicStep
            {
                title = "The Welding Solution",
                bodyText = "Welding solves this by doing something different: it melts the metals at the joint and fuses them into a single, continuous, inseparable piece.<br><br>A welded joint is not two parts 'held together' — it is one part.",
                audioIndex = 3,
                stepModel = hookModel4
            }
        };
        return data;
    }

    private WeldingTopicData BuildHistoryFallback()
    {
        var data = ScriptableObject.CreateInstance<WeldingTopicData>();
        data.topicType = WeldingTopicType.History;
        data.topicDisplayName = "History of Welding";
        data.steps = new List<TopicStep>
        {
            new TopicStep
            {
                title = "WELDING THROUGH TIME",
                bodyText =
                    "●<indent=2em><b>3000 BC — Forge Welding</b><br>Hammer-beaten metal joints used in ancient Egypt and Mesopotamia.</indent><br>" +
                    "●<indent=2em><b>1800 — Electric Arc Discovered</b><br>Sir Humphry Davy creates an electric arc between two carbon rods and conventional arc welding was pioneered by him.</indent><br>" +
                    "●<indent=2em><b>1881 — First Arc Welding</b><br>Auguste de Méritens welds lead battery plates using a carbon arc.</indent><br>" +
                    "●<indent=2em><b>1900s — Oxy-Acetylene Welding</b><br>Edmond Fouché's gas torch makes portable welding possible in the field.</indent><br>" +
                    "●<indent=2em><b>1920s — SMAW (Stick Welding)</b><br>Flux-coated metal electrodes make arc welding practical for industry.</indent><br>" +
                    "●<indent=2em><b>1940s — GTAW & GMAW</b><br>Gas-shielded welding enables precision work on aluminium and alloys.</indent><br>" +
                    "●<indent=2em><b>Today — Laser, Plasma & Robotic Welding</b><br>Automated and energy-beam processes used across aerospace and manufacturing.</indent>",
                audioIndex = 5,
                stepModel = historyModel1
            },
            new TopicStep
            {
                title = "WHAT IS WELDING?",
                bodyText =
                    "Welding is a fabrication process that permanently joins two or more pieces of metal by melting them together at the joint — typically with a heat source and often with a filler material added.<br><br>" +
                    "<b>Key characteristics:</b><br>" +
                    "●<indent=2em>Heat melts the base metals (and filler, if used) at the joint.</indent><br>" +
                    "●<indent=2em>Molten metals flow together and mix.</indent><br>" +
                    "●<indent=2em>On cooling, they solidify into a single, continuous piece.</indent><br>" +
                    "●<indent=2em>The bond formed is metallurgical — the atoms of both pieces bond together.</indent><br><br>" +
                    "<b>This is different from mechanical fastening:</b><br>" +
                    "●<indent=2em>Bolts, rivets, clamps → the parts stay separate; the fastener holds them.</indent><br>" +
                    "●<indent=2em>Welding → the parts become ONE piece; no fastener involved.</indent><br><br>" +
                    "A well-made weld is as strong as — or stronger than — the base metal itself.",
                audioIndex = 6,
                stepModel = historyModel2
            }
        };
        return data;
    }

    private WeldingTopicData BuildTypesFallback()
    {
        var data = ScriptableObject.CreateInstance<WeldingTopicData>();
        data.topicType = WeldingTopicType.Types;
        data.topicDisplayName = "Types of Welding";
        data.steps = new List<TopicStep>
        {
            new TopicStep
            {
                title = "THE WELDING FAMILY TREE",
                bodyText =
                    "All welding processes can be grouped into families based on how they generate heat and how they join the metal.<br><br>" +
                    "In this simulation, we cover three major families:<br><br>" +
                    "●<indent=2em><b>ARC WELDING</b><br>Heat source: Electric arc between electrode and workpiece.<br>Key question: How is the weld pool shielded from air?</indent><br>" +
                    "●<indent=2em><b>GAS WELDING</b><br>Heat source: Combustion flame from burning fuel gas.<br>Key question: What gas mixture is burned?</indent><br>" +
                    "●<indent=2em><b>RESISTANCE WELDING</b><br>Heat source: Electrical resistance (I<sup>2</sup>R heating) at the joint, combined with mechanical pressure.<br>Key question: Where exactly is the contact point?</indent><br><br>" +
                    "Each family has multiple subtypes — different ways of applying the same core principle.",
                audioIndex = 7,
                stepModel = typesModel1
            },
            new TopicStep
            {
                title = "Arc Welding — Family Overview & Subtypes",
                bodyText =
                    "Definition: Uses an electric arc as the heat source. The arc forms between an electrode and the workpiece, reaching 3,500–6,500°C.<br><br>" +
                    "<b>SUBTYPES:</b><br><br>" +
                    "●<indent=2em><b>SMAW — Shielded Metal Arc Welding (Stick Welding)</b><br>Consumable flux-coated electrode. Shielded by flux gas + slag. Manual. Most widely used globally.</indent><br>" +
                    "●<indent=2em><b>GMAW — Gas Metal Arc Welding (MIG Welding)</b><br>Consumable continuous wire electrode fed from a spool. Shielded by external inert/active gas. Semi-automatic.</indent><br>" +
                    "●<indent=2em><b>FCAW — Flux-Cored Arc Welding</b><br>Consumable tubular wire with flux inside. Shielded by flux and/or gas. Semi-automatic, high deposition rate.</indent><br>" +
                    "●<indent=2em><b>GTAW — Gas Tungsten Arc Welding (TIG Welding)</b><br>Non-consumable tungsten electrode. Separate filler rod added by hand. Gas-shielded. High precision, manual.</indent><br>" +
                    "●<indent=2em><b>SAW — Submerged Arc Welding</b><br>Consumable wire electrode submerged under granular flux blanket. Fully shielded. Automated/mechanized.</indent><br>" +
                    "●<indent=2em><b>PAW — Plasma Arc Welding</b><br>Non-consumable tungsten electrode. Arc constricted into a plasma jet through a nozzle. Gas-shielded. Precision.</indent>",
                audioIndex = 8,
                stepModel = typesModel2
            },
            new TopicStep
            {
                title = "Gas Welding — Family Overview & Subtypes",
                bodyText =
                    "Definition: Uses the heat of a combustion flame, produced by burning a fuel gas mixed with oxygen or air, to melt the base metal and filler rod.<br><br>" +
                    "<b>SUBTYPES:</b><br><br>" +
                    "●<indent=2em><b>OAW — Oxy-Acetylene Welding</b><br>Fuel: Acetylene (C<sub>2</sub>H<sub>2</sub>) + Oxygen. Flame temp: ~3,500°C. The most common gas welding process.<br>Used for: thin sheet metal, pipe welding, brazing, cutting, and heating.<br>Produces three flame types: neutral (balanced), carburising (excess fuel), oxidising (excess O<sub>2</sub>).</indent><br>" +
                    "●<indent=2em><b>Air-Acetylene Welding</b><br>Fuel: Acetylene + air (no separate oxygen cylinder). Lower flame temperature (~2,300°C).<br>Used for: plumbing, soldering, light brazing — not for thick structural metals.</indent><br>" +
                    "●<indent=2em><b>Oxy-Hydrogen Welding</b><br>Fuel: Hydrogen (H<sub>2</sub>) + Oxygen. Very clean flame — combustion product is only water vapour.<br>Used for: platinum jewellery, lead welding, underwater cutting — where carbon contamination must be avoided.</indent>",
                audioIndex = 9,
                stepModel = typesModel3
            },
            new TopicStep
            {
                title = "Resistance Welding — Family Overview & Subtypes",
                bodyText =
                    "Definition: Uses electrical resistance at the contact point between two workpieces, combined with mechanical pressure, to generate heat and fuse the metal. No filler material needed — pressure forces the molten surfaces together.<br><br>" +
                    "<b>SUBTYPES:</b><br><br>" +
                    "●<indent=2em><b>RSW — Resistance Spot Welding</b><br>Two copper electrodes press sheets together and pass current → a 'nugget' of fused metal forms. Creates individual spot welds.<br>Used for: automotive body panels, sheet metal fabrication.</indent><br>" +
                    "●<indent=2em><b>RSEW — Resistance Seam Welding</b><br>Wheel-shaped electrodes roll continuously along the joint, creating overlapping spot welds forming a sealed seam.<br>Used for: fuel tanks, pipes, airtight containers.</indent><br>" +
                    "●<indent=2em><b>Projection Welding</b><br>One workpiece has stamped raised projections (bumps). Current concentrates at projections — they collapse under pressure and fuse.<br>Used for: nuts, bolts, and fasteners welded onto sheet metal.</indent><br>" +
                    "●<indent=2em><b>Flash Butt Welding</b><br>Two ends are brought together under current — arcing and 'flashing' heats the surfaces — then pressed together under high force.<br>Used for: railway rails, wire joining, chain links.</indent>",
                audioIndex = 10,
                stepModel = typesModel4
            }
        };
        return data;
    }

    private WeldingTopicData BuildComponentsFallback()
    {
        var data = ScriptableObject.CreateInstance<WeldingTopicData>();
        data.topicType = WeldingTopicType.Components;
        data.topicDisplayName = "Components Across All Welding Types";
        data.steps = new List<TopicStep>
        {
            new TopicStep
            {
                title = "SIX ELEMENTS IN EVERY WELDING PROCESS",
                bodyText =
                    "No matter which welding process is used — SMAW, MIG, oxy-acetylene, spot welding — every weld involves these six elements:<br><br>" +
                    "●<indent=2em><b>1. HEAT SOURCE</b><br>How the energy to melt the metal is delivered.</indent><br>" +
                    "●<indent=2em><b>2. BASE METAL (WORKPIECE)</b><br>The material being joined — its type, thickness, and condition matter.</indent><br>" +
                    "●<indent=2em><b>3. FILLER MATERIAL</b><br>Added metal to fill the joint (absent in autogenous welding).</indent><br>" +
                    "●<indent=2em><b>4. SHIELDING MECHANISM</b><br>Protection of the molten pool from atmospheric contamination.</indent><br>" +
                    "●<indent=2em><b>5. POWER / FUEL SUPPLY</b><br>The energy source that drives the heat — electricity, gas, or mechanical force.</indent><br>" +
                    "●<indent=2em><b>6. JOINT DESIGN</b><br>The geometry of how the two pieces are prepared and positioned before welding.</indent><br><br>" +
                    "Here we will learn about four main elements in detail out of these six.",
                audioIndex = 11,
                stepModel = componentsImage1
            },
            new TopicStep
            {
                title = "BASE METAL: MATERIAL TYPES",
                bodyText =
                    "The base metal is the material being joined. Its material type determines which welding process, current, and filler are compatible.<br><br>" +
                    "<b>MATERIAL TYPES:</b><br>" +
                    "●<indent=2em><b>Carbon steel (mild steel)</b> — the most commonly welded material; compatible with most welding processes without special precautions.</indent><br>" +
                    "●<indent=2em><b>Stainless steel</b> — requires special electrodes and shielding gas to prevent contamination and preserve corrosion resistance.</indent><br>" +
                    "●<indent=2em><b>Aluminium</b> — requires AC current (GTAW) or MIG with inert gas, due to its oxide layer and high thermal conductivity.</indent><br>" +
                    "●<indent=2em><b>Cast iron</b> — requires pre-heating before welding to prevent cracking, due to its brittleness and high carbon content.</indent>",
                audioIndex = 12,
                stepModel = componentsBaseMetalModel
            },
            new TopicStep
            {
                title = "Types of Joint",
                bodyText =
                    "The joint type describes how two pieces of base metal are positioned relative to each other before welding. Joint geometry affects accessibility, strength, and technique.<br><br>" +
                    "<b>FIVE STANDARD JOINT TYPES:</b><br>" +
                    "●<indent=2em><b>Butt joint</b> — plates placed edge-to-edge. Used in: pipes, structural beams.</indent><br>" +
                    "●<indent=2em><b>Lap joint</b> — one plate overlaps another. Used in: sheet metal, lightweight structures.</indent><br>" +
                    "●<indent=2em><b>T-fillet joint</b> — one plate perpendicular to another. Used in: beams, brackets, frames.</indent><br>" +
                    "●<indent=2em><b>Corner joint</b> — two plates meet at a right angle. Used in: box sections, frames.</indent><br>" +
                    "●<indent=2em><b>Edge joint</b> — two parallel plates, welded at the top edge. Used in: thin sheet, tanks.</indent>",
                audioIndex = 13,
                stepModel = null // Joint sub-panel handled by WeldingJointAndPositionController
            },
            new TopicStep
            {
                title = "WELDING POSITIONS",
                bodyText =
                    "The welding position describes the orientation of the joint in space during welding. Position affects difficulty, how gravity influences the weld pool, and the skill required.<br><br>" +
                    "<b>WELDING POSITIONS:</b><br>" +
                    "●<indent=2em><b>1G — Flat:</b> joint lies horizontal, welded from above. Easiest position — gravity helps hold the pool in place.</indent><br>" +
                    "●<indent=2em><b>2G — Horizontal:</b> joint is vertical, weld progresses horizontally. Gravity begins pulling the pool downward.</indent><br>" +
                    "●<indent=2em><b>3G — Vertical:</b> joint is vertical, weld progresses up or down. Requires controlling a pool gravity constantly pulls on.</indent><br>" +
                    "●<indent=2em><b>4G — Overhead:</b> joint is horizontal, welded from below looking up. Hardest position — gravity works directly against the welder.</indent>",
                audioIndex = 14,
                stepModel = null // Position sub-panel handled by WeldingJointAndPositionController
            },
            new TopicStep
            {
                title = "POWER & FUEL SUPPLY: ARC WELDING",
                bodyText =
                    "The power supply is what drives the heat source.<br><br>" +
                    "<b>ARC WELDING — WELDING MACHINE</b><br>" +
                    "●<indent=2em><b>Input:</b> 230V or 415V AC mains (or a generator in the field).</indent><br>" +
                    "●<indent=2em><b>Output:</b> Controlled DC or AC welding current, typically 20–400A.</indent><br>" +
                    "●<indent=2em><b>Machine types:</b> Transformer (AC), Rectifier (DC), Inverter (lightweight DC).</indent><br>" +
                    "●<indent=2em><b>Key control:</b> Amperage dial — increasing amperage increases heat input.</indent><br>" +
                    "●<indent=2em><b>Polarity:</b> DCEP (electrode positive) or DCEN (electrode negative) — affects penetration.</indent>",
                audioIndex = 15,
                stepModel = powerArcModel
            },
            new TopicStep
            {
                title = "POWER & FUEL SUPPLY: GAS WELDING",
                bodyText =
                    "Gas welding runs on stored chemical energy in pressurized cylinders, regulated down to a safe working pressure.<br><br>" +
                    "<b>GAS WELDING — GAS CYLINDERS</b><br>" +
                    "●<indent=2em><b>Fuel gas (acetylene):</b> Stored in porous-filled yellow cylinder at ~15 bar.</indent><br>" +
                    "●<indent=2em><b>Oxygen:</b> Stored as compressed gas in black cylinder at ~150 bar.</indent><br>" +
                    "●<indent=2em>Regulators reduce cylinder pressure to working pressure at the torch.</indent><br>" +
                    "●<indent=2em><b>Key safety rule:</b> Never use acetylene above 1 bar working pressure — explosion risk.</indent>",
                audioIndex = 16,
                stepModel = powerGasModel
            },
            new TopicStep
            {
                title = "POWER & FUEL SUPPLY: RESISTANCE WELDING",
                bodyText =
                    "Resistance welding runs on an extreme, very brief pulse of current — the opposite profile from arc or gas welding.<br><br>" +
                    "<b>RESISTANCE WELDING — HIGH-AMPERAGE TRANSFORMER</b><br>" +
                    "●<indent=2em><b>Current:</b> 1,000–100,000 A (very high).</indent><br>" +
                    "●<indent=2em><b>Voltage:</b> 1–25 V (very low).</indent><br>" +
                    "●<indent=2em>Energy delivered in milliseconds — a short, timed pulse controlled by the machine.</indent><br>" +
                    "●<indent=2em>The high current + contact resistance = the nugget.</indent><br><br>" +
                    "<b>CRITICAL SAFETY NOTE:</b><br>" +
                    "These power sources are NOT interchangeable. You cannot run an arc welder off gas cylinders, and a standard arc welder cannot provide the extremely high current pulses needed for spot welding.",
                audioIndex = 17,
                stepModel = powerResistanceModel
            }
        };
        return data;
    }

    private WeldingTopicData BuildPPEFallback()
    {
        var data = ScriptableObject.CreateInstance<WeldingTopicData>();
        data.topicType = WeldingTopicType.PPE;
        data.topicDisplayName = "PPE Matters";
        data.steps = new List<TopicStep>
        {
            new TopicStep
            {
                title = "WELDING HAZARDS — WHAT YOU'RE PROTECTING AGAINST",
                bodyText =
                    "Welding creates five categories of hazard simultaneously:<br><br>" +
                    "●<indent=2em><b>1. ULTRAVIOLET & INFRARED RADIATION (Arc Flash)</b><br>Without protection: arc eye (photokeratitis) occurs after 1–2 seconds.</indent><br>" +
                    "●<indent=2em><b>2. MOLTEN SPATTER</b><br>Droplets up to 1,600°C cause deep burns and ignite clothing.</indent><br>" +
                    "●<indent=2em><b>3. WELDING FUMES</b><br>Vaporised metal oxides cause dizziness and lung disease.</indent><br>" +
                    "●<indent=2em><b>4. HOT SLAG FRAGMENTS</b><br>Flying slag pieces shatter and can embed in eyes or boots.</indent><br>" +
                    "●<indent=2em><b>5. ELECTRIC SHOCK</b><br>Damaged cables or wet conditions create shock risks.</indent><br><br>" +
                    "PPE does not eliminate these hazards. It protects the welder while the hazard is present.",
                audioIndex = 18,
                stepModel = ppeHazardsModel
            },
            new TopicStep
            {
                title = "PPE ITEM 1 — WELDING HELMET",
                bodyText =
                    "Purpose: Protects eyes and face from arc flash (UV/IR radiation), molten spatter, and slag fragment impact.<br><br>" +
                    "<b>KEY COMPONENTS:</b><br>" +
                    "●<indent=2em><b>Outer shell:</b> Hard, heat-resistant shell deflects spatter and fragments.</indent><br>" +
                    "●<indent=2em><b>Filter lens / Auto-darkening lens (ADL):</b> Shade 9–14 rating. Reacts in &lt;1/25,000 second to arc-on event.</indent><br>" +
                    "●<indent=2em><b>Headgear / Ratchet:</b> Secure, comfortable fit — must not shift during overhead welding.</indent><br><br>" +
                    "Never look at the arc with an unprotected eye — even briefly.",
                audioIndex = 19,
                stepModel = ppeHelmetModel
            },
            new TopicStep
            {
                title = "PPE ITEM 2 — WELDING GLOVES (Gauntlets)",
                bodyText =
                    "Purpose: Protects hands and lower forearms from molten spatter, conducted heat, and radiant heat.<br><br>" +
                    "<b>KEY FEATURES:</b><br>" +
                    "●<indent=2em><b>Material:</b> Genuine leather (cowhide or goatskin). Never synthetic — synthetic melts and sticks to skin.</indent><br>" +
                    "●<indent=2em><b>Gauntlet cuff:</b> Extended cuff overlaps jacket/apron sleeve (no bare wrist gap).</indent><br>" +
                    "●<indent=2em><b>Insulated lining:</b> Multi-layer interior insulates conducted heat from the electrode holder.</indent>",
                audioIndex = 20,
                stepModel = ppeGlovesModel
            },
            new TopicStep
            {
                title = "PPE ITEM 3 — WELDING APRON / JACKET",
                bodyText =
                    "Purpose: Protects chest, torso, and upper legs from molten spatter impact and radiant heat.<br><br>" +
                    "<b>TYPES & FEATURES:</b><br>" +
                    "●<indent=2em><b>Leather Apron:</b> Covers front body from chest to mid-thigh. Standard for flat/horizontal welding.</indent><br>" +
                    "●<indent=2em><b>Leather Jacket:</b> Full sleeve coverage. Required for 3G/4G overhead welding where spatter falls upward onto arms and shoulders.</indent><br>" +
                    "●<indent=2em><b>Coverage:</b> Must overlap gloves and trouser top — no exposed skin gaps.</indent>",
                audioIndex = 21,
                stepModel = ppeApronModel
            },
            new TopicStep
            {
                title = "PPE ITEM 4 — SAFETY BOOTS",
                bodyText =
                    "Purpose: Protects feet and ankles from falling metal plates, hot slag fragments, molten spatter, and electric shock.<br><br>" +
                    "<b>KEY FEATURES:</b><br>" +
                    "●<indent=2em><b>Steel toe cap:</b> 200 Joule impact rating.</indent><br>" +
                    "●<indent=2em><b>Leather upper (full-height):</b> Ankle-height or higher — stops spatter cold.</indent><br>" +
                    "●<indent=2em><b>Heat-resistant sole:</b> Non-slip grip; does not transfer heat from floor.</indent><br><br>" +
                    "Always tuck trouser legs outside the boot collar, not inside.",
                audioIndex = 22,
                stepModel = ppeBootsModel
            }
        };
        return data;
    }

    #endregion
}
