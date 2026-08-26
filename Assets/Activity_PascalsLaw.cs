using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Activity_PascalsLaw : MonoBehaviour, IActivity
{
    // =========================================================================
    //  SHARED / OUTER SHELL
    // =========================================================================
    #region Shared UI
    [Header("=== SHARED UI ===")]
    public GameObject ActivityPanel;           // root panel for the whole activity

    [Header("Tab Buttons")]
    public Button activity1TabButton;
    public Button activity2TabButton;
    public Sprite tabSelectedSprite;
    public Sprite tabDefaultSprite;

    [Header("Activity Root GameObjects (toggled on tab switch)")]
    public GameObject activity1Root;           // parent GO holding all Act-1 UI + 3D refs
    public GameObject activity2Root;           // parent GO holding all Act-2 UI + 3D refs

    [Header("3D Models")]
    public GameObject hydraulicLiftModel;      // Activity-1 model
    public GameObject pascalFlaskModel;        // Activity-2 model

    [Header("Instruction Panel (shared)")]
    public GameObject instructionPanel;
    public TMP_Text instructionText;
    #endregion

    // =========================================================================
    //  ACTIVITY 1 — HYDRAULIC LIFT
    // =========================================================================
    #region Activity 1 — Inspector Fields
    [Header("=== ACTIVITY 1: Hydraulic Lift ===")]

    [Header("A1 Sliders")]
    public Slider a1Slider;                    // Area of Piston A  (index-based)
    public TMP_Text a1ValueText;
    public float[] a1Values = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f };
    public int a1DefaultIndex = 0;

    public Slider a2Slider;                    // Area of Piston B  (index-based)
    public TMP_Text a2ValueText;
    public float[] a2Values = { 1f, 2f, 3f, 4f, 5f };
    public int a2DefaultIndex = 0;

    public Slider f1Slider;                    // Force on Piston A (direct integer value)
    public TMP_Text f1ValueText;
    public int f1Min = 1;
    public int f1Max = 100;
    public int f1Default = 1;

    [Header("A1 Play / Reset")]
    public Button a1PlayButton;
    public Button a1ResetButton;

    [Header("A1 Piston Animators / Transforms")]
    public Animator pistonAAnimator;           // drives piston-A down animation
    public Animator pistonBAnimator;           // drives piston-B up  animation
    public string pistonAAnimStateName = "PistonADown";
    public string pistonBAnimStateName = "PistonBUp";

    [Header("A1 Force Labels (world-space, on/off only)")]
    public GameObject labelF1;
    public GameObject labelF2;

    [Header("A1 Message Panel (OST1)")]
    public GameObject a1MessagePanel;
    public TMP_Text a1MessageText;
    public Button a1MessageOkButton;

    [Header("A1 Calculation Panel")]
    public GameObject a1CalculationPanel;
    public TMP_Text a1CalcFormulaText;         // "F₂ = (F₁/A₁) × A₂"
    public TMP_Text a1CalcValueText;           // "F₂ = 166.66 N"

    [Header("A1 Observation Table")]
    public Button a1StoreDataButton;
    public Button a1TableResetButton;          // shows after 5 entries

    [System.Serializable]
    public struct ObservationRow
    {
        public TMP_Text F1Text;                // Force on Piston A (N)
        public TMP_Text PressureText;          // P₁ = F₁/A₁ (N/m²)
        public TMP_Text F2Text;                // F₂ = P₁ × A₂ (N)
    }
    public List<ObservationRow> a1ObservationRows = new List<ObservationRow>();
    #endregion

    #region Activity 1 — Private State
    private enum A1Step
    {
        SetAreas,          // itext1 — adjust A1 & A2
        SetForceAndPlay,   // itext2 — adjust F1, then Play
        ShowMessage,       // OST1  — Pascal's Law message, Ok
        StoreData,         // itext3 — Store Data, Calculation, Table
        Finished           // itext4 — complete
    }
    private A1Step a1Step;

    private float currentA1, currentA2;
    private int currentA1Index, currentA2Index;
    private int currentF1;
    private float currentF2;
    private float currentPressure;

    private bool a1HasAdjustedA1;
    private bool a1HasAdjustedA2;
    private bool a1AnimationComplete;

    private HashSet<string> a1StoredKeys = new HashSet<string>();
    private int a1ObservationCount;

    private Coroutine a1AnimCoroutine;
    #endregion

    // =========================================================================
    //  ACTIVITY 2 — PASCAL'S FLASK
    // =========================================================================
    #region Activity 2 — Inspector Fields
    [Header("=== ACTIVITY 2: Pascal's Flask ===")]

    [Header("A2 Slider (Up-Down plunger)")]
    public Slider a2PlungerSlider;             // whole-number, -5 to 5, default 0
    public TMP_Text a2PlungerValueText;
    public int a2PlungerMin = -5;
    public int a2PlungerMax = 5;
    public int a2PlungerDefault = 0;

    [Header("A2 Plunger & Fluid Transforms")]
    public Transform plungerTransform;
    public AnimationCurve plungerPositionCurve = AnimationCurve.Linear(-5f, -0.5f, 5f, 0.5f);
    public Transform[] sideTubeLiquidTransforms;   // liquid levels in side tubes
    public AnimationCurve sideTubeLevelCurve = AnimationCurve.Linear(-5f, 0.5f, 5f, -0.5f);
    public Transform mainFluidTransform;           // main vessel liquid level
    public AnimationCurve mainFluidLevelCurve = AnimationCurve.Linear(-5f, 0.3f, 5f, -0.3f);

    [Header("A2 Embedded Quiz")]
    public GameObject a2QuizPanel;
    public QuizManager_AMD a2QuizManager;
    public List<QuizManager_AMD.Question> a2EmbeddedQuestions;
    #endregion

    #region Activity 2 — Private State
    private enum A2Step
    {
        SliderInteract,    // itext1 — slide plunger up/down
        EmbeddedQuiz,      // 5.2 — quiz question
        Finished           // itext2 — complete
    }
    private A2Step a2Step;
    private bool a2HasMovedSlider;
    #endregion

    // =========================================================================
    //  ACTIVE TAB TRACKING
    // =========================================================================
    private enum ActiveTab { Activity1, Activity2 }
    private ActiveTab activeTab = ActiveTab.Activity1;
    public bool isActivityTabActive = false;

    // =========================================================================
    //  UNITY LIFECYCLE
    // =========================================================================
    private void Start()
    {
        // Wire tab buttons
        if (activity1TabButton) activity1TabButton.onClick.AddListener(OnTabActivity1Clicked);
        if (activity2TabButton) activity2TabButton.onClick.AddListener(OnTabActivity2Clicked);

        // Wire Activity 1 buttons
        if (a1PlayButton) a1PlayButton.onClick.AddListener(OnA1PlayClicked);
        if (a1ResetButton) a1ResetButton.onClick.AddListener(OnA1ResetClicked);
        if (a1MessageOkButton) a1MessageOkButton.onClick.AddListener(OnA1MessageOkClicked);
        if (a1StoreDataButton) a1StoreDataButton.onClick.AddListener(OnA1StoreData);
        if (a1TableResetButton) a1TableResetButton.onClick.AddListener(OnA1ResetClicked);

        // Wire Activity 1 sliders
        if (a1Slider) a1Slider.onValueChanged.AddListener(_ => OnA1SliderChanged());
        if (a2Slider) a2Slider.onValueChanged.AddListener(_ => OnA2SliderChanged());
        if (f1Slider) f1Slider.onValueChanged.AddListener(_ => OnF1SliderChanged());

        // Wire Activity 2 slider
        if (a2PlungerSlider) a2PlungerSlider.onValueChanged.AddListener(_ => OnPlungerSliderChanged());
    }

    // =========================================================================
    //  IActivity INTERFACE
    // =========================================================================
    #region IActivity
    public void StartActivity()
    {
        isActivityTabActive = true;
        if (ActivityPanel) ActivityPanel.SetActive(true);
        SwitchToTab(ActiveTab.Activity1);
    }

    public void ResetActivity()
    {
        isActivityTabActive = false;
        ResetActivity1();
        ResetActivity2();
        if (ActivityPanel) ActivityPanel.SetActive(false);
        if (instructionPanel) instructionPanel.SetActive(false);
    }
    #endregion

    // =========================================================================
    //  TAB SWITCHING
    // =========================================================================
    #region Tab Switching
    public void OnTabActivity1Clicked()
    {
        SwitchToTab(ActiveTab.Activity1);
    }

    public void OnTabActivity2Clicked()
    {
        SwitchToTab(ActiveTab.Activity2);
    }

    private void SwitchToTab(ActiveTab tab)
    {
        activeTab = tab;

        // Reset BOTH activities fully on every tab switch
        ResetActivity1();
        ResetActivity2();

        // Update tab sprites
        if (activity1TabButton)
            activity1TabButton.GetComponent<Image>().sprite = (tab == ActiveTab.Activity1) ? tabSelectedSprite : tabDefaultSprite;
        if (activity2TabButton)
            activity2TabButton.GetComponent<Image>().sprite = (tab == ActiveTab.Activity2) ? tabSelectedSprite : tabDefaultSprite;

        // Toggle roots & models
        if (activity1Root) activity1Root.SetActive(tab == ActiveTab.Activity1);
        if (activity2Root) activity2Root.SetActive(tab == ActiveTab.Activity2);
        if (hydraulicLiftModel) hydraulicLiftModel.SetActive(tab == ActiveTab.Activity1);
        if (pascalFlaskModel) pascalFlaskModel.SetActive(tab == ActiveTab.Activity2);

        // Start the selected activity
        if (tab == ActiveTab.Activity1)
            StartActivity1();
        else
            StartActivity2();
    }
    #endregion

    // =========================================================================
    //  ACTIVITY 1 — LOGIC
    // =========================================================================
    #region Activity 1 — Start / Reset
    private void StartActivity1()
    {
        a1Step = A1Step.SetAreas;
        ShowA1Instruction(1);
        PlayVO(1); // VO1: Set the cross-sectional area...

        // Enable A1 & A2 sliders, hide F1 slider + Play
        SetSliderInteractable(a1Slider, true);
        SetSliderInteractable(a2Slider, true);
        SetSliderInteractable(f1Slider, false);
        if (f1Slider) f1Slider.gameObject.SetActive(false);

        if (a1PlayButton) a1PlayButton.gameObject.SetActive(false);
        if (a1ResetButton) a1ResetButton.gameObject.SetActive(false);

        ShowA1Labels(false, false);
        if (a1MessagePanel) a1MessagePanel.SetActive(false);
        if (a1CalculationPanel) a1CalculationPanel.SetActive(false);
        if (a1StoreDataButton) a1StoreDataButton.gameObject.SetActive(false);
        if (a1TableResetButton) a1TableResetButton.gameObject.SetActive(false);
    }

    private void ResetActivity1()
    {
        if (a1AnimCoroutine != null) { StopCoroutine(a1AnimCoroutine); a1AnimCoroutine = null; }

        a1Step = A1Step.SetAreas;
        a1HasAdjustedA1 = false;
        a1HasAdjustedA2 = false;
        a1AnimationComplete = false;
        a1StoredKeys.Clear();
        a1ObservationCount = 0;

        // Reset sliders to defaults
        if (a1Slider) { a1Slider.value = a1DefaultIndex; }
        if (a2Slider) { a2Slider.value = a2DefaultIndex; }
        if (f1Slider) { f1Slider.value = f1Default; f1Slider.gameObject.SetActive(false); }

        currentA1Index = a1DefaultIndex;
        currentA1 = a1Values[a1DefaultIndex];
        currentA2Index = a2DefaultIndex;
        currentA2 = a2Values[a2DefaultIndex];
        currentF1 = f1Default;
        currentF2 = 0f;
        currentPressure = 0f;

        UpdateA1ValueDisplay();
        UpdateA2ValueDisplay();
        UpdateF1ValueDisplay();

        // Hide all A1 panels
        if (a1PlayButton) a1PlayButton.gameObject.SetActive(false);
        if (a1ResetButton) a1ResetButton.gameObject.SetActive(false);
        if (a1MessagePanel) a1MessagePanel.SetActive(false);
        if (a1CalculationPanel) a1CalculationPanel.SetActive(false);
        if (a1StoreDataButton) a1StoreDataButton.gameObject.SetActive(false);
        if (a1TableResetButton) a1TableResetButton.gameObject.SetActive(false);
        ShowA1Labels(false, false);

        // Reset animators
        ResetPistonAnimators();

        // Reset observation table
        ResetA1ObservationTable();
    }
    #endregion

    #region Activity 1 — Slider Handlers
    public void OnA1SliderChanged()
    {
        int idx = Mathf.Clamp((int)a1Slider.value, 0, a1Values.Length - 1);
        currentA1Index = idx;
        currentA1 = a1Values[idx];
        a1HasAdjustedA1 = true;
        UpdateA1ValueDisplay();
        CheckA1AreasSet();

        // Live update: piston A cross-section size change (handled in Unity via model scaling)
    }

    public void OnA2SliderChanged()
    {
        int idx = Mathf.Clamp((int)a2Slider.value, 0, a2Values.Length - 1);
        currentA2Index = idx;
        currentA2 = a2Values[idx];
        a1HasAdjustedA2 = true;
        UpdateA2ValueDisplay();
        CheckA1AreasSet();

        // Live update: piston B cross-section size change
    }

    public void OnF1SliderChanged()
    {
        currentF1 = Mathf.Clamp((int)f1Slider.value, f1Min, f1Max);
        UpdateF1ValueDisplay();
    }

    private void CheckA1AreasSet()
    {
        if (a1Step != A1Step.SetAreas) return;
        if (!a1HasAdjustedA1 || !a1HasAdjustedA2) return;

        // Both areas touched → move to itext2, enable F1 + Play
        a1Step = A1Step.SetForceAndPlay;
        ShowA1Instruction(2);
        PlayVO(2);

        if (f1Slider) { f1Slider.gameObject.SetActive(true); SetSliderInteractable(f1Slider, true); }
        if (a1PlayButton) a1PlayButton.gameObject.SetActive(true);
    }
    #endregion

    #region Activity 1 — Play / Animation
    public void OnA1PlayClicked()
    {
        if (a1Step != A1Step.SetForceAndPlay) return;

        // Lock sliders
        SetSliderInteractable(a1Slider, false);
        SetSliderInteractable(a2Slider, false);
        SetSliderInteractable(f1Slider, false);
        if (a1PlayButton) a1PlayButton.gameObject.SetActive(false);

        // Calculate F2
        currentPressure = (currentA1 > 0.001f) ? currentF1 / currentA1 : 0f;
        currentF2 = currentPressure * currentA2;

        // Play piston animation
        a1AnimCoroutine = StartCoroutine(PlayPistonAnimation());
    }

    private IEnumerator PlayPistonAnimation()
    {
        // Trigger piston A going down
        if (pistonAAnimator)
        {
            pistonAAnimator.enabled = true;
            pistonAAnimator.Play(pistonAAnimStateName, 0, 0f);
        }
        // Trigger piston B going up
        if (pistonBAnimator)
        {
            pistonBAnimator.enabled = true;
            pistonBAnimator.Play(pistonBAnimStateName, 0, 0f);
        }

        // Wait for animation to finish (approx duration)
        yield return new WaitForSeconds(2f);

        a1AnimationComplete = true;

        // Show F1 and F2 labels
        ShowA1Labels(true, true);

        // Move to Message step
        a1Step = A1Step.ShowMessage;
        ShowA1Message();
        PlayVO(3);
    }
    #endregion

    #region Activity 1 — Message (OST1)
    private void ShowA1Message()
    {
        if (instructionPanel) instructionPanel.SetActive(false);
        if (a1MessagePanel) a1MessagePanel.SetActive(true);
        if (a1MessageText)
        {
            a1MessageText.text = "According to Pascal's Law, the pressure produced by applying force on Piston A is transmitted equally and without any loss throughout the enclosed fluid. This transmitted pressure acts on Piston B, producing an upward force that depends on the area of Piston B.";
        }
    }

    public void OnA1MessageOkClicked()
    {
        if (a1Step != A1Step.ShowMessage) return;

        if (a1MessagePanel) a1MessagePanel.SetActive(false);

        // Show calculation panel + store data
        a1Step = A1Step.StoreData;
        ShowA1Instruction(3);
        PlayVO(4);

        UpdateA1Calculation();
        if (a1CalculationPanel) a1CalculationPanel.SetActive(true);
        if (a1StoreDataButton) a1StoreDataButton.gameObject.SetActive(true);
        if (a1ResetButton) a1ResetButton.gameObject.SetActive(true);
    }
    #endregion

    #region Activity 1 — Store Data / Table
    public void OnA1StoreData()
    {
        if (a1Step != A1Step.StoreData) return;

        string key = $"{currentF1}-{currentA1:F1}-{currentA2:F1}";
        if (a1StoredKeys.Contains(key))
        {
            Debug.LogWarning("Duplicate observation, not stored.");
            return;
        }
        if (a1ObservationCount >= a1ObservationRows.Count)
        {
            Debug.LogWarning("Table full.");
            return;
        }

        // Store row
        var row = a1ObservationRows[a1ObservationCount];
        if (row.F1Text) row.F1Text.text = currentF1.ToString();
        if (row.PressureText) row.PressureText.text = currentPressure.ToString("F2");
        if (row.F2Text) row.F2Text.text = currentF2.ToString("F2");

        a1StoredKeys.Add(key);
        a1ObservationCount++;

        // After 5 entries show reset button
        if (a1ObservationCount >= 5)
        {
            if (a1StoreDataButton) a1StoreDataButton.gameObject.SetActive(false);
            if (a1TableResetButton) a1TableResetButton.gameObject.SetActive(true);

            // Move to finished
            a1Step = A1Step.Finished;
            ShowA1Instruction(4);
            PlayVO(5);
        }
        else
        {
            // Allow user to change values and store more
            ResetPistonAnimators();
            ShowA1Labels(false, false);
            a1AnimationComplete = false;

            // Re-enable sliders for new experiment
            SetSliderInteractable(a1Slider, true);
            SetSliderInteractable(a2Slider, true);
            SetSliderInteractable(f1Slider, true);
            if (a1PlayButton) a1PlayButton.gameObject.SetActive(true);

            a1HasAdjustedA1 = false;
            a1HasAdjustedA2 = false;
            a1Step = A1Step.SetAreas;
            ShowA1Instruction(1);
        }
    }

    public void OnA1ResetClicked()
    {
        ResetActivity1();
        StartActivity1();
    }
    #endregion

    #region Activity 1 — Helpers
    private void UpdateA1ValueDisplay()
    {
        if (a1ValueText) a1ValueText.text = currentA1.ToString("F1");
    }
    private void UpdateA2ValueDisplay()
    {
        if (a2ValueText) a2ValueText.text = currentA2.ToString("F0");
    }
    private void UpdateF1ValueDisplay()
    {
        if (f1ValueText) f1ValueText.text = currentF1.ToString();
    }

    private void UpdateA1Calculation()
    {
        if (a1CalcFormulaText)
        {
            a1CalcFormulaText.text =
                $"Force applied by fluid on piston B:\n" +
                $"F<sub>2</sub> = <size=80%>F<sub>1</sub></size>/<size=80%>A<sub>1</sub></size> × A<sub>2</sub>";
        }
        if (a1CalcValueText)
        {
            a1CalcValueText.text = $"F<sub>2</sub> = {currentF2:F2} N";
        }
    }

    private void ShowA1Labels(bool f1, bool f2)
    {
        if (labelF1) labelF1.SetActive(f1);
        if (labelF2) labelF2.SetActive(f2);
    }

    private void ResetPistonAnimators()
    {
        if (pistonAAnimator)
        {
            pistonAAnimator.Play(pistonAAnimStateName, 0, 0f);
            pistonAAnimator.Update(0f);
            pistonAAnimator.enabled = false;
        }
        if (pistonBAnimator)
        {
            pistonBAnimator.Play(pistonBAnimStateName, 0, 0f);
            pistonBAnimator.Update(0f);
            pistonBAnimator.enabled = false;
        }
    }

    private void ResetA1ObservationTable()
    {
        a1StoredKeys.Clear();
        a1ObservationCount = 0;
        foreach (var row in a1ObservationRows)
        {
            if (row.F1Text) row.F1Text.text = "---";
            if (row.PressureText) row.PressureText.text = "---";
            if (row.F2Text) row.F2Text.text = "---";
        }
    }

    private void ShowA1Instruction(int num)
    {
        if (instructionPanel) instructionPanel.SetActive(true);
        string text = num switch
        {
            1 => "Set the cross-sectional area of Piston A and Piston B using the sliders.",
            2 => "Set the force on Piston A using the slider. Then click the Play button and observe the force produced on Piston B.",
            3 => "Click on the store data button.",
            4 => "Activity 1 is complete. Click the Reset button to repeat the activity, or click on the bottom-left corner of your screen for more.",
            _ => ""
        };
        if (instructionText) instructionText.text = text;
    }
    #endregion

    // =========================================================================
    //  ACTIVITY 2 — LOGIC
    // =========================================================================
    #region Activity 2 — Start / Reset
    private void StartActivity2()
    {
        a2Step = A2Step.SliderInteract;
        a2HasMovedSlider = false;
        ShowA2Instruction(1);
        PlayVO(6); // VO1: Using a slider, move the piston up and down...

        SetSliderInteractable(a2PlungerSlider, true);
        if (a2QuizPanel) a2QuizPanel.SetActive(false);
    }

    private void ResetActivity2()
    {
        a2Step = A2Step.SliderInteract;
        a2HasMovedSlider = false;

        if (a2PlungerSlider) a2PlungerSlider.value = a2PlungerDefault;
        UpdatePlungerVisuals(a2PlungerDefault);
        if (a2PlungerValueText) a2PlungerValueText.text = a2PlungerDefault.ToString();

        if (a2QuizPanel) a2QuizPanel.SetActive(false);
    }
    #endregion

    #region Activity 2 — Plunger Slider
    public void OnPlungerSliderChanged()
    {
        if (activeTab != ActiveTab.Activity2) return;

        int val = (int)a2PlungerSlider.value;
        if (a2PlungerValueText) a2PlungerValueText.text = val.ToString();
        UpdatePlungerVisuals(val);

        if (!a2HasMovedSlider && a2Step == A2Step.SliderInteract)
        {
            a2HasMovedSlider = true;
            // After first interaction, show embedded quiz
            StartCoroutine(ShowA2QuizAfterDelay(1.5f));
        }
    }

    private void UpdatePlungerVisuals(int sliderValue)
    {
        // Move plunger
        if (plungerTransform)
        {
            Vector3 pos = plungerTransform.localPosition;
            pos.y = plungerPositionCurve.Evaluate(sliderValue);
            plungerTransform.localPosition = pos;
        }

        // Update side tube liquid levels
        if (sideTubeLiquidTransforms != null)
        {
            foreach (var tube in sideTubeLiquidTransforms)
            {
                if (tube == null) continue;
                Vector3 pos = tube.localPosition;
                pos.y = sideTubeLevelCurve.Evaluate(sliderValue);
                tube.localPosition = pos;
            }
        }

        // Update main fluid level
        if (mainFluidTransform)
        {
            Vector3 pos = mainFluidTransform.localPosition;
            pos.y = mainFluidLevelCurve.Evaluate(sliderValue);
            mainFluidTransform.localPosition = pos;
        }
    }

    private IEnumerator ShowA2QuizAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (a2Step != A2Step.SliderInteract) yield break;

        a2Step = A2Step.EmbeddedQuiz;
        PlayVO(7); // VO2: quiz question

        if (a2QuizPanel && a2QuizManager && a2EmbeddedQuestions != null)
        {
            a2QuizPanel.SetActive(true);
            a2QuizManager.Initialize(a2EmbeddedQuestions, OnA2QuizCompleted);
        }
    }

    private void OnA2QuizCompleted()
    {
        if (a2QuizPanel) a2QuizPanel.SetActive(false);
        a2Step = A2Step.Finished;
        ShowA2Instruction(2);
        PlayVO(8); // VO5: Activity complete
    }
    #endregion

    #region Activity 2 — Helpers
    private void ShowA2Instruction(int num)
    {
        if (instructionPanel) instructionPanel.SetActive(true);
        string text = num switch
        {
            1 => "Using a slider, move the piston up and down and observe the change in the level of liquid in the side tubes.",
            2 => "The activity is complete. Click on the bottom-left corner of your screen for more.",
            _ => ""
        };
        if (instructionText) instructionText.text = text;
    }
    #endregion

    // =========================================================================
    //  SHARED UTILITIES
    // =========================================================================
    #region Utilities
    private void SetSliderInteractable(Slider slider, bool state)
    {
        if (slider) slider.interactable = state;
    }

    private void PlayVO(int num)
    {
        Debug.Log($"[PascalsLaw] Playing VO{num}");
        // Map to AudioManager indices — adjust offsets when audio clips are assigned
        // For now using a base offset; update once audio slots are finalised
        if (AudioManager_AMD.instance != null)
        {
            AudioManager_AMD.instance.Play(num);
        }
    }
    #endregion
}
