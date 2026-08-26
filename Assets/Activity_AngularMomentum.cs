

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class Activity_AngularMomentum : MonoBehaviour, IActivity
{
    #region UI Elements
    public GameObject instructionPanel;
    public TMP_Text instructionText;

    public GameObject ActivityPanel;
    #endregion

    #region Info Panel (Message1 / Observation - shared panel like OST)
    [Header("Info Panel (Message / Observation)")]
    public GameObject infoPanel;
    public TMP_Text infoTitleText;   // "Message" / "Observation" header
    public TMP_Text infoText;
    public Button infoOkButton;
    #endregion

    #region Calculation Panel (updates live as arm length changes)
    [Header("Calculation Panel")]
    public GameObject calculationPanel;
    public TMP_Text initialMomentumText;   // L1 = m r1^2 w1 = ... = ... kg m^2 s^-1
    public TMP_Text finalMomentumText;     // L2 = m r2^2 w2 = ... = ... kg m^2 s^-1
    public Button calculationOkButton;     // appears once user has moved arm slider at least once
    #endregion

    #region World Labels (above the 3D man - PURE on/off, no text is ever set on these)
    [Header("World Labels (simple on/off only, no text updates)")]
    public GameObject labelR;
    public GameObject labelOmega1;   // visible from Play click until the 2nd arm-length change
    public GameObject labelOmega2;   // takes over from the 2nd arm-length change onwards
    public GameObject labelL1;
    public GameObject labelL2;
    #endregion

    #region Label Positioning (driven by arm length, mass scale, and angular velocity - independent of the rotating ring)
    // IMPORTANT: all "armLengthTo..." curves below were originally tuned against
    // the values {1, 1.5, 2, 2.5, 3}. We now display/calculate physics using
    // {0.5, 1, 1.5, 2, 2.5} instead, but these curves are evaluated using
    // "curveArmLength" (see Physics State region) which maps back to the SAME
    // index positions on the ORIGINAL {1,1.5,2,2.5,3} scale - so none of these
    // curves or anchors need to be re-tuned.
    [Header("R1 Label Parent Position (per arm length, at default mass)")]
    public Transform labelRParent;
    public Vector3 labelRAnchor = Vector3.zero;
    public AnimationCurve armLengthToLabelRPosX = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToLabelRPosY = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToLabelRPosZ = AnimationCurve.Linear(3f, 0f, 1f, 0f);

    [Header("Red Radius Line - Point B (stable, does NOT rotate with the ring)")]
    public Transform radiusLinePointB;
    public Vector3 pointBAnchor = Vector3.zero;
    public AnimationCurve armLengthToPointBPosX = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToPointBPosY = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToPointBPosZ = AnimationCurve.Linear(3f, 0f, 1f, 0f);

    [Header("Red Radius Line - Point A (stable center) - Position Per Mass (index 0=50kg, 1=65kg, 2=80kg)")]
    public Transform radiusLinePointA;
    public Vector3[] pointAPositionByMass = new Vector3[3];

    [Header("L1 / L2 Shared Parent Position (Y only = arm-length offset + angular-velocity offset, then scaled by mass together)")]
    public Transform labelL1L2Parent;
    public Vector3 labelL1L2Anchor = Vector3.zero;
    public AnimationCurve armLengthToLabelL1L2PosY = AnimationCurve.Linear(3f, 0f, 1f, 0f);

    [Header("L1/L2 Angular-Velocity Extra-Y Curve - a dedicated curve per arm-length INDEX (0-4)")]
    public AnimationCurve angularExtraYAtArm3 = AnimationCurve.Linear(10f, 0f, 15f, 0f);     // index 4 (originally "arm=3")
    public AnimationCurve angularExtraYAtArm2_5 = AnimationCurve.Linear(10f, 0f, 15f, 0f);   // index 3 (originally "arm=2.5")
    public AnimationCurve angularExtraYAtArm2 = AnimationCurve.Linear(10f, 0f, 15f, 0f);     // index 2 (originally "arm=2")
    public AnimationCurve angularExtraYAtArm1_5 = AnimationCurve.Linear(10f, 0f, 15f, 0f);   // index 1 (originally "arm=1.5")
    public AnimationCurve angularExtraYAtArm1 = AnimationCurve.Linear(10f, 0f, 15f, 0f);     // index 0 (originally "arm=1")

    [Header("W1 / W2 Shared Parent Position (per arm length, at default mass)")]
    public Transform labelW1W2Parent;
    public Vector3 labelW1W2Anchor = Vector3.zero;
    public AnimationCurve armLengthToLabelW1W2PosX = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToLabelW1W2PosY = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    public AnimationCurve armLengthToLabelW1W2PosZ = AnimationCurve.Linear(3f, 0f, 1f, 0f);
    #endregion

    #region Sliders (fixed-step / discrete values, no in-between decimals)
    [Header("Mass Slider")]
    public Slider massSlider;                 // Inspector: Whole Numbers = ON, Min = 0, Max = massValues.Length - 1
    public TMP_Text massValueText;
    public float[] massValues = { 50f, 65f, 80f };
    public int massDefaultIndex = 1;          // 65 kg

    [Header("Arm Length Slider")]
    // These are the REAL physical arm-length values now shown/used in physics
    // calculations. Ordered low -> high so the slider handle sits FULL/right
    // at the default (fully stretched) index.
    public Slider armLengthSlider;             // Inspector: Whole Numbers = ON, Min = 0, Max = armLengthValues.Length - 1
    public TMP_Text armLengthValueText;
    public float[] armLengthValues = { 0.5f, 1f, 1.5f, 2f, 2.5f };
    public int armLengthDefaultIndex = 4;      // index 4 = 2.5 m (fully stretched, slider shown full)

    // Every "armLengthTo..." curve/anchor in this script was tuned against
    // these ORIGINAL reference values {1, 1.5, 2, 2.5, 3}. curveArmLength
    // (set below whenever the slider changes) maps the CURRENT index back to
    // this same reference scale, so all curves/positions/animations keep
    // working exactly as before without needing to be re-tuned.
    private static readonly float[] curveArmLengthByIndex = { 1f, 1.5f, 2f, 2.5f, 3f };
    private float curveArmLength;

    [Header("Arm Length -> Ring Scale")]
    public AnimationCurve armLengthToRingScale = AnimationCurve.Linear(3f, 1f, 1f, 0.3f);
    public Transform trailRing;

    [Header("Angular Velocity Slider")]
    public Slider angularVelocitySlider;       // Inspector: Whole Numbers = ON, Min = 0, Max = angularVelocityValues.Length - 1
    public TMP_Text angularVelocityValueText;
    public float[] angularVelocityValues = { 10f, 11f, 12f, 13f, 14f, 15f };
    public int angularVelocityDefaultIndex = 0; // 10 rad/s
    #endregion

    #region Curves (drive visuals from actual slider values)
    [Header("Mass -> Model Scale")]
    public AnimationCurve massToScaleCurve = AnimationCurve.Linear(50f, 1.1f, 80f, 1.3f);
    public Transform manModelTransform;

    // Arm Length -> Arm Animation (normalized 0-1)
    // Exact keyframes based on the Take01 clip (Samples = 24, last key at frame 96):
    //   3.0 m -> frame 0   -> 0.0000
    //   2.5 m -> frame 26  -> 0.2708
    //   2.0 m -> frame 46  -> 0.4792
    //   1.5 m -> frame 71  -> 0.7396
    //   1.0 m -> frame 96  -> 1.0000
    // NOTE: keyed by the ORIGINAL reference arm length (curveArmLength), not
    // the new real values, so it does not need to be re-tuned.
    [Header("Arm Length -> Arm Animation (normalized 0-1)")]
    public AnimationCurve armLengthToNormalizedTime = new AnimationCurve(
        new Keyframe(3.0f, 0.0000f),
        new Keyframe(2.5f, 0.2708f),
        new Keyframe(2.0f, 0.4792f),
        new Keyframe(1.5f, 0.7396f),
        new Keyframe(1.0f, 1.0000f)
    );
    public Animator armAnimator;
    public string armAnimatorStateName = "ArmBend";

    [Header("Angular Velocity -> Arrow Indicator (only Y scale changes, X/Z stay original)")]
    public AnimationCurve angularVelocityToArrowScale = AnimationCurve.Linear(10f, 0.5f, 15f, 1.5f);
    public Transform angularVelocityArrow;
    private Vector3 angularVelocityArrowOriginalScale;
    #endregion

    [Header("Arm Length -> Rotation Speed Factor (edit this curve to smooth the ramp) - keyed on curveArmLength")]
    public AnimationCurve armLengthToSpeedFactor = new AnimationCurve(
        new Keyframe(3.0f, 1.0f),
        new Keyframe(2.5f, 1.5f),
        new Keyframe(2.0f, 2.5f),
        new Keyframe(1.5f, 4.5f),
        new Keyframe(1.0f, 7.0f)
    );

    #region Rotation (Script-Driven, smooth & continuous - no keyframe/loop-seam jerk possible)
    [Header("Rotation (Script-Driven)")]
    [Tooltip("Single parent Transform containing the man + stool + ring - this is what actually spins")]
    public Transform rotatingRig;
    [Tooltip("Degrees per second when speedFactor = 1 (i.e. at the initial arm length). Tune this until the base spin feels right.")]
    public float baseRotationSpeed = 60f;
    private bool isRotating = false;
    private bool isPaused = false;

    // --- BACKUP (not used anymore) - the old Animator-driven rotation approach. ---
    [Header("BACKUP ONLY - Animation-Driven Rotation (currently unused)")]
    public Animator rotateAnimator;
    public string rotateAnimatorStateName = "Rotate";
    #endregion

    #region Buttons
    [Header("Buttons")]
    public Button playButton;
    public Button pauseButton;
    public Button resetButton;
    #endregion

    #region Physics State
    private float currentMass;
    private int currentMassIndex;   // 0=50kg, 1=65kg, 2=80kg - used for per-mass arrays like pointAPositionByMass
    private float currentArmLength; // REAL physical arm length (0.5 - 2.5) - used for display + physics calculations
    private int currentArmIndex;    // 0..4, matches armLengthValues order
    private float currentAngularVelocity;   // recalculated (conservation of L) as arm length changes during the demo

    // Tracks whatever value the ANGULAR VELOCITY ARROW is currently visually
    // based on - separate from currentAngularVelocity because after Play,
    // currentAngularVelocity gets recalculated by the conservation formula
    // (for L2's math) but the arrow itself stays visually frozen.
    private float arrowDisplayAngularVelocity;

    private float initialMass;
    private float initialArmLength;
    private float initialAngularVelocity;
    private float initialAngularMomentum; // L1, fixed once Play is clicked

    private bool hasAdjustedMass = false;
    private bool hasAdjustedArmLength = false;
    private bool hasAdjustedAngularVelocity = false;
    private bool hasMovedArmDuringDemo = false;
    private bool hasShownPlayButton = false;   // ensures the Play-button reveal (instruction+VO) only fires once

    private int armChangeCountDuringDemo = 0;
    #endregion
    [Header("Stool - Position Per Mass (index 0=50kg, 1=65kg, 2=80kg)")]
public Transform stoolTransform;
public Vector3[] stoolPositionByMass = new Vector3[3];

[Header("Base - Position Per Mass (index 0=50kg, 1=65kg, 2=80kg)")]
public Transform baseTransform;
public Vector3[] basePositionByMass = new Vector3[3];
    [Header("AngleConfig")]
    public YatOrbitAngleConfig labelConfig;
    public Transform targetObject;   // fallback if a per-mass target below is left empty

    [Header("Camera Target Per Mass (index 0 = 50kg, 1 = 65kg, 2 = 80kg)")]
    public Transform[] targetObjectsByMass = new Transform[3];

    #region State Management
    private enum ActivityStep
    {
        AdjustSliders,
        ShowMessage1,
        AdjustArmDemo,
        ShowObservation,
        Finished
    }

    private ActivityStep currentStep = ActivityStep.AdjustSliders;
    public bool isActivityTabActive = false;
    #endregion

    private void Awake()
    {
        if (angularVelocityArrow != null)
            angularVelocityArrowOriginalScale = angularVelocityArrow.localScale;
    }

    void Start()
    {
        // StartActivity();
    }

    #region IActivity
    public void StartActivity()
    {
        ResetAllStates();
        isActivityTabActive = true;
        ActivityPanel.SetActive(true);

        ShowInstruction(1);
        PlayVO(1);
        ShowWorldLabels(true, true, false, true, false);
    }

    public void ResetActivity()
    {
        ResetAllStates();
        isActivityTabActive = false;
        ActivityPanel.SetActive(false);
        instructionPanel.SetActive(false);
    }

    private void ResetAllStates()
    {
        currentStep = ActivityStep.AdjustSliders;

        isRotating = false;
        isPaused = false;

        hasAdjustedMass = false;
        hasAdjustedArmLength = false;
        hasAdjustedAngularVelocity = false;
        hasMovedArmDuringDemo = false;
        hasShownPlayButton = false;
        armChangeCountDuringDemo = 0;

        instructionPanel.SetActive(true);
        infoPanel.SetActive(false);
        calculationPanel.SetActive(false);
        calculationOkButton.gameObject.SetActive(false);

        playButton.gameObject.SetActive(false);
        pauseButton.gameObject.SetActive(false);
        resetButton.gameObject.SetActive(false);

        pauseButton.GetComponentInChildren<TMP_Text>().text = "Pause";

        // Re-enable sliders (they get locked during the demo phase)
        massSlider.interactable = true;
        angularVelocitySlider.interactable = true;

        // Reset sliders to default index (this will fire OnValueChanged, but
        // currentStep is AdjustSliders so no demo-only logic runs early)
        massSlider.value = massDefaultIndex;
        armLengthSlider.value = armLengthDefaultIndex;
        angularVelocitySlider.value = angularVelocityDefaultIndex;

        currentMassIndex = massDefaultIndex;
        currentMass = massValues[massDefaultIndex];

        currentArmIndex = armLengthDefaultIndex;
        currentArmLength = armLengthValues[armLengthDefaultIndex];
        curveArmLength = curveArmLengthByIndex[armLengthDefaultIndex];

        currentAngularVelocity = angularVelocityValues[angularVelocityDefaultIndex];
        arrowDisplayAngularVelocity = currentAngularVelocity;

        UpdateMassVisuals();
        UpdateArmVisuals();
        UpdateAngularVelocityVisuals();
        UpdatePointAPosition();
        UpdateStoolAndBasePosition();

        // Freeze the arm animator so it never auto-plays; we scrub it manually.
        if (armAnimator) armAnimator.speed = 0f;

        // Stop and reset the rotation completely (script-driven approach).
        if (rotatingRig) rotatingRig.rotation = Quaternion.identity;

        // --- BACKUP (Animation-Driven Rotation) - uncomment to switch back ---
        // if (rotateAnimator)
        // {
        //     rotateAnimator.speed = 0f;
        //     rotateAnimator.Play(rotateAnimatorStateName, 0, 0f);
        //     rotateAnimator.Update(0f);
        // }

        Ykt_CameraMovement.Instance.ResetToDefault();
        ShowWorldLabels(false, false, false, false, false);
    }
    #endregion

    #region Slider Handlers
    public void OnMassSliderChanged()
    {
        int index = Mathf.Clamp((int)massSlider.value, 0, massValues.Length - 1);
        currentMassIndex = index;
        currentMass = massValues[index];
        hasAdjustedMass = true;

        UpdateMassVisuals();
        UpdatePositionedLabels();   // mass changed -> re-scale the R/RedLine/L1L2/W1W2 positions too
        UpdatePointAPosition();     // mass changed -> Point A jumps to its position for this specific mass
        UpdateStoolAndBasePosition();
        CheckAllSlidersAdjusted();

        if (currentStep == ActivityStep.AdjustArmDemo)
            RecalculateAndDisplayMomentum();
    }

    public void OnArmLengthSliderChanged()
    {
        int index = Mathf.Clamp((int)armLengthSlider.value, 0, armLengthValues.Length - 1);
        currentArmIndex = index;
        currentArmLength = armLengthValues[index];        // REAL physical value (0.5 - 2.5) - used for display/physics
        curveArmLength = curveArmLengthByIndex[index];     // reference value (1 - 3) - used for all existing curves/positions
        hasAdjustedArmLength = true;

        UpdateArmVisuals();
        CheckAllSlidersAdjusted();

        if (currentStep == ActivityStep.AdjustArmDemo)
        {
            armChangeCountDuringDemo++;

            // Conservation of angular momentum: L1 is fixed, so omega must update
            // as r changes, to keep L2 always equal to L1. Uses the REAL arm length.
            currentAngularVelocity = initialAngularMomentum / (currentMass * currentArmLength * currentArmLength);

            RecalculateAndDisplayMomentum();

            // From the 2nd arm-length change onward, swap the omega indicator.
            if (armChangeCountDuringDemo >= 2)
            {
                if (labelOmega1) labelOmega1.SetActive(false);
                if (labelOmega2) labelOmega2.SetActive(true);
            }

            hasMovedArmDuringDemo = true;
            if (!calculationOkButton.gameObject.activeSelf)
                calculationOkButton.gameObject.SetActive(true);
        }
    }

    public void OnAngularVelocitySliderChanged()
    {
        int index = Mathf.Clamp((int)angularVelocitySlider.value, 0, angularVelocityValues.Length - 1);
        currentAngularVelocity = angularVelocityValues[index];
        arrowDisplayAngularVelocity = currentAngularVelocity;   // keep the arrow's tracked value in sync
        hasAdjustedAngularVelocity = true;

        UpdateAngularVelocityVisuals();
        UpdatePositionedLabels();   // L1/L2 needs to shift immediately to match the new arrow height
        CheckAllSlidersAdjusted();
    }

    private void CheckAllSlidersAdjusted()
    {
        if (currentStep != ActivityStep.AdjustSliders) return;
        if (hasShownPlayButton) return;   // only reveal the Play button + instruction + VO once

        if (hasAdjustedMass && hasAdjustedArmLength && hasAdjustedAngularVelocity)
        {
            hasShownPlayButton = true;
            playButton.gameObject.SetActive(true);
            ShowInstruction(2);
            PlayVO(2);
        }
    }
    #endregion

    #region Visual Update Helpers
    private void UpdateMassVisuals()
    {
        massValueText.text = currentMass.ToString("F0");

        if (manModelTransform)
        {
            float scale = massToScaleCurve.Evaluate(currentMass);
            manModelTransform.localScale = Vector3.one * scale;
        }
    }

    private void UpdateArmVisuals()
    {
        armLengthValueText.text = currentArmLength.ToString("F1");   // shows the REAL value (0.5-2.5)

        if (armAnimator)
        {
            float normalizedTime = armLengthToNormalizedTime.Evaluate(curveArmLength);   // curveArmLength, not currentArmLength
            armAnimator.Play(armAnimatorStateName, 0, normalizedTime);
            armAnimator.Update(0f);
        }

        if (trailRing)
        {
            float ringScale = armLengthToRingScale.Evaluate(curveArmLength);   // curveArmLength
            trailRing.localScale = Vector3.one * ringScale;
        }

        UpdatePositionedLabels();
    }

    // Returns how much bigger/smaller MainModel currently is RELATIVE to its
    // scale at the default mass - so this factor is exactly 1.0 at default
    // mass (your manually-tuned positions stay untouched there), and only
    // shifts proportionally at the other two masses.
    private float GetMassScaleFactor()
    {
        float currentScale = massToScaleCurve.Evaluate(currentMass);
        float defaultScale = massToScaleCurve.Evaluate(massValues[massDefaultIndex]);
        if (Mathf.Approximately(defaultScale, 0f)) return 1f;
        return currentScale / defaultScale;
    }

    // Selects L1/L2's dedicated angular-velocity curve based on the current
    // arm-length INDEX (reliable, no float-comparison issues), matching the
    // ORIGINAL reference arm lengths each curve was tuned for.
    private AnimationCurve GetAngularExtraYCurveForL1L2()
    {
        switch (currentArmIndex)
        {
            case 4: return angularExtraYAtArm3;    // 2.5m (real) == originally tuned for 3m
            case 3: return angularExtraYAtArm2_5;  // 2m (real)   == originally tuned for 2.5m
            case 2: return angularExtraYAtArm2;    // 1.5m (real) == originally tuned for 2m
            case 1: return angularExtraYAtArm1_5;  // 1m (real)   == originally tuned for 1.5m
            case 0: return angularExtraYAtArm1;    // 0.5m (real) == originally tuned for 1m
            default: return angularExtraYAtArm3;
        }
    }

    // Positions the R label, red-line Point B, L1/L2 parent, and W1/W2 parent.
    // Rule for combining multiple influences (arm length + angular velocity)
    // on the SAME axis: add up all the raw/un-scaled offsets FIRST, then apply
    // the mass-scale to the whole combined distance from the anchor ONCE.
    // This keeps everything correctly proportional no matter what order the
    // sliders are changed in (arm first, mass first, angular first - all give
    // the same correct final result).
    private void UpdatePositionedLabels()
    {
        float massScale = GetMassScaleFactor();

        if (labelRParent)
        {
            Vector3 basePos = new Vector3(
                armLengthToLabelRPosX.Evaluate(curveArmLength),
                armLengthToLabelRPosY.Evaluate(curveArmLength),
                armLengthToLabelRPosZ.Evaluate(curveArmLength)
            );
            labelRParent.localPosition = labelRAnchor + (basePos - labelRAnchor) * massScale;
        }

        if (radiusLinePointB)
        {
            Vector3 basePos = new Vector3(
                armLengthToPointBPosX.Evaluate(curveArmLength),
                armLengthToPointBPosY.Evaluate(curveArmLength),
                armLengthToPointBPosZ.Evaluate(curveArmLength)
            );
            radiusLinePointB.localPosition = pointBAnchor + (basePos - pointBAnchor) * massScale;
        }

        if (labelL1L2Parent)
        {
            float baseArmY = armLengthToLabelL1L2PosY.Evaluate(curveArmLength);

            AnimationCurve angularCurve = GetAngularExtraYCurveForL1L2();
            float angularOffset = angularCurve.Evaluate(arrowDisplayAngularVelocity);

            // Combine BOTH raw (un-scaled) contributions first...
            float combinedBaseY = baseArmY + angularOffset;

            // ...then apply mass-scale to the WHOLE combined distance from the anchor.
            float finalY = labelL1L2Anchor.y + (combinedBaseY - labelL1L2Anchor.y) * massScale;

            Vector3 p = labelL1L2Parent.localPosition;
            p.y = finalY;
            labelL1L2Parent.localPosition = p;
        }

        if (labelW1W2Parent)
        {
            Vector3 basePos = new Vector3(
                armLengthToLabelW1W2PosX.Evaluate(curveArmLength),
                armLengthToLabelW1W2PosY.Evaluate(curveArmLength),
                armLengthToLabelW1W2PosZ.Evaluate(curveArmLength)
            );
            labelW1W2Parent.localPosition = labelW1W2Anchor + (basePos - labelW1W2Anchor) * massScale;
        }
    }

    // Point A (the stable center reference for the red radius line) gets a
    // dedicated, directly-entered position for each of the 3 masses - since
    // there are only 3 discrete mass options, a curve isn't needed here,
    // just one exact position per mass index.
    private void UpdatePointAPosition()
    {
        if (radiusLinePointA == null) return;
        if (pointAPositionByMass == null || pointAPositionByMass.Length <= currentMassIndex) return;

        radiusLinePointA.localPosition = pointAPositionByMass[currentMassIndex];
    }
    // Same pattern as Point A - stool and base each get a direct, manually-tested
// position per mass (only 3 discrete masses, so no curve interpolation needed).
private void UpdateStoolAndBasePosition()
{
    if (stoolTransform != null && stoolPositionByMass != null && stoolPositionByMass.Length > currentMassIndex)
    {
        stoolTransform.localPosition = stoolPositionByMass[currentMassIndex];
    }

    if (baseTransform != null && basePositionByMass != null && basePositionByMass.Length > currentMassIndex)
    {
        baseTransform.localPosition = basePositionByMass[currentMassIndex];
    }
}

    private void UpdateAngularVelocityVisuals()
    {
        angularVelocityValueText.text = currentAngularVelocity.ToString("F1");

        if (angularVelocityArrow)
        {
            float scale = angularVelocityToArrowScale.Evaluate(currentAngularVelocity);
            Vector3 s = angularVelocityArrowOriginalScale;   // always start from the original X/Z
            s.y = scale;
            angularVelocityArrow.localScale = s;
        }
    }
    #endregion

    #region Rotation (Update loop - continuous, smooth, speed recalculated live every frame)
    private void Update()
    {
        if (!isRotating || isPaused || rotatingRig == null) return;

        float speedFactor = armLengthToSpeedFactor.Evaluate(curveArmLength);   // curveArmLength
        float degreesPerSecond = baseRotationSpeed * -speedFactor;

        // Only clamp when there's a genuine spike (e.g. the frame where Play was
        // clicked and panels/camera also moved). A normal frame at 30-60 FPS has
        // deltaTime around 0.016-0.033, so this only catches real lag spikes,
        // not everyday frame-rate dips - normal speed is unaffected.
        float safeDeltaTime = Mathf.Min(Time.deltaTime, 0.05f);

        rotatingRig.Rotate(Vector3.up, degreesPerSecond * safeDeltaTime, Space.World);
    }
    #endregion

    #region Step 1 -> Play Clicked
    public void OnPlayClicked()
    {
        if (currentStep != ActivityStep.AdjustSliders) return;

        // Lock in the initial conditions for L1 - uses the REAL arm length
        initialMass = currentMass;
        initialArmLength = currentArmLength;
        initialAngularVelocity = currentAngularVelocity;
        initialAngularMomentum = initialMass * initialArmLength * initialArmLength * initialAngularVelocity;

        playButton.gameObject.SetActive(false);
        pauseButton.gameObject.SetActive(true);
        resetButton.gameObject.SetActive(true);

        // Mass and angular velocity are now fixed/read-only for the rest of the demo
        massSlider.interactable = false;
        angularVelocitySlider.interactable = false;

        isRotating = true;
        isPaused = false;

        if (rotatingRig) rotatingRig.rotation = Quaternion.identity;

        // --- BACKUP (Animation-Driven Rotation) - uncomment to switch back ---
        // if (rotateAnimator)
        // {
        //     rotateAnimator.Play(rotateAnimatorStateName, 0, 0f);
        //     rotateAnimator.speed = 1f;
        // }

        // Turn on: r, L1, L2, omega1 (omega2 stays off until the 2nd arm change)
        ShowWorldLabels(true, true, false, true, true);

        // Pick the camera target that matches whichever mass was selected before Play
        int massIndex = Mathf.Clamp((int)massSlider.value, 0, targetObjectsByMass.Length - 1);
        Transform selectedTarget = targetObjectsByMass[massIndex] != null ? targetObjectsByMass[massIndex] : targetObject;
        Ykt_CameraMovement.Instance.SetNewAngleAndTarget(labelConfig, selectedTarget);
        instructionPanel.SetActive(false);
        ShowInfo("Message", 1);
        PlayVO(3);
        currentStep = ActivityStep.ShowMessage1;
    }
    #endregion

    #region Step 2 -> Message1 Ok -> Adjust Arm Demo
    private void OnMessage1OkClicked()
    {
        infoPanel.SetActive(false);

        calculationPanel.SetActive(true);
        RecalculateAndDisplayMomentum();

        ShowInstruction(3);
        PlayVO(4);
        currentStep = ActivityStep.AdjustArmDemo;
    }

    private void RecalculateAndDisplayMomentum()
    {
        // Uses currentArmLength (the REAL value) for all displayed physics.
        float finalMomentum = currentMass * currentArmLength * currentArmLength * currentAngularVelocity;

        initialMomentumText.text =
            
            $"L<sub>1</sub> = m r<sub>1</sub><sup>2</sup> ω<sub>1</sub><br>" +
            $"L<sub>1</sub> = {initialMass:F0} × {initialArmLength:F1}<sup>2</sup> × {initialAngularVelocity:F1}<br>" +
            $"L<sub>1</sub> = {initialAngularMomentum:F1} kg m<sup>2</sup> s<sup>-1</sup>";

        finalMomentumText.text =
          
            $"L<sub>2</sub> = m r<sub>2</sub><sup>2</sup> ω<sub>2</sub><br>" +
            $"L<sub>2</sub> = {currentMass:F0} × {currentArmLength:F1}<sup>2</sup> × {currentAngularVelocity:F1}<br>" +
            $"L<sub>2</sub> = {finalMomentum:F1} kg m<sup>2</sup> s<sup>-1</sup>";
    }

    // Pure on/off toggler - no text is ever assigned to any of these labels.
    private void ShowWorldLabels(bool r, bool omega1, bool omega2, bool l1, bool l2)
    {
        if (labelR) labelR.SetActive(r);
        if (labelOmega1) labelOmega1.SetActive(omega1);
        if (labelOmega2) labelOmega2.SetActive(omega2);
        if (labelL1) labelL1.SetActive(l1);
        if (labelL2) labelL2.SetActive(l2);
    }
    #endregion

    #region Step 3 -> Calculation Ok -> Show Observation
    public void OnCalculationOkClicked()
    {
        if (currentStep != ActivityStep.AdjustArmDemo) return;
        if (!hasMovedArmDuringDemo) return;

        calculationOkButton.gameObject.SetActive(false);

        ShowInfo("Observation", 2);
        PlayVO(5);
        currentStep = ActivityStep.ShowObservation;
    }
    #endregion

    #region Step 4 -> Observation Ok -> Finished
    private void OnObservationOkClicked()
    {
        infoPanel.SetActive(false);

        ShowInstruction(4);
        PlayVO(6);
        currentStep = ActivityStep.Finished;
    }
    #endregion

    #region Shared Info Ok Button - Central Flow Control
    public void OnInfoOkClicked()
    {
        switch (currentStep)
        {
            case ActivityStep.ShowMessage1:
                OnMessage1OkClicked();
                break;

            case ActivityStep.ShowObservation:
                OnObservationOkClicked();
                break;
        }
    }
    #endregion

    #region Pause / Reset
    public void OnPauseClicked()
    {
        if (!isRotating) return;
        isPaused = !isPaused;
        pauseButton.GetComponentInChildren<TMP_Text>().text = isPaused ? "Resume" : "Pause";
        // No extra work needed - Update() already checks isPaused every frame.
    }

    public void OnResetClicked()
    {
        ResetAllStates();
        StartActivity();
    }
    #endregion

    #region Instruction / Info Text
    private void ShowInstruction(int num)
    {
        instructionPanel.SetActive(true);

        string text = num switch
        {
            1 => "Select the man's mass, arm length, and chair's angular velocity using the sliders.",
            2 => "Click on the Play button.",
            3 => "Change the Arm Length (r) using the slider and observe the angular velocity and angular momentum of the man.",
            4 => "The activity is complete. Click the Reset button to repeat the activity, or click on the bottom-left corner of your screen for more.",
            _ => ""
        };
        instructionText.text = text;
    }

    private void ShowInfo(string title, int num)
    {
        infoPanel.SetActive(true);
        infoTitleText.text = title;

        string text = num switch
        {
            1 => "The Law of Conservation of Angular Momentum can be observed using a rotating chair experiment. When no external torque acts on the system, angular momentum remains constant.",
            2 => "● <indent=2em>With <b>arms stretched out</b>, the person continues spinning at a steady speed as long as no external torque acts on the system.</indent><br>● <indent=2em>When the <b>arms are pulled inward</b>, the person's moment of inertia decreases, causing the spinning speed (angular velocity) to increase.</indent><br>● <indent=2em>This demonstrates the <b>law of conservation of angular momentum</b>: in the absence of external torque, angular momentum remains constant, so a decrease in moment of inertia results in an increase in angular velocity.</indent>",
            _ => ""
        };
        infoText.text = text;
    }
    #endregion

    #region Audio
    private void PlayVO(int num)
    {
        Debug.Log($"Playing VO{num}");
        AudioManager_AMD.instance.Play(num + 12);
    }
    #endregion
}