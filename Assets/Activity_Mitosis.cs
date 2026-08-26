using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class Activity_Mitosis : MonoBehaviour, IActivity
{
    #region UI Elements
    public GameObject instructionPanel;
    public TMP_Text instructionText;

    [Header("OST / Explanation Panel")]
    public GameObject ostPanel;
    public TMP_Text ostText;
    public Button okButton;

    public GameObject ActivityPanel;
    #endregion

    #region Tab Buttons (Karyokinesis / Cytokinesis)
    [Header("Tab Buttons")]
    public GameObject karyokinesisTabButton;   // Clickable model/button -> OnKaryokinesisClicked()
    public GameObject cytokinesisTabButton;    // Appears in place of Karyokinesis button after Telophase
    #endregion

    #region Phase Menu Buttons
    [Header("Phase Menu")]
    public GameObject phaseMenuPanel;          // Parent holding the 4 phase buttons

    public Button prophaseButton;
    public Button metaphaseButton;
    public Button anaphaseButton;
    public Button telophaseButton;

    public Sprite defaultPhaseSprite;
    public Sprite selectedPhaseSprite;
    #endregion


    #region Chromosome Zoom Interaction (now baked inside the master animation)
[Header("Chromosome Zoom")]
public GameObject chromosomeObject;        // Has OnModelClick -> OnChromosomeClicked()

[Header("Chromosome GameObjects (4 pairs) - ON from start, OFF after zoom ends")]
public List<GameObject> chromosomeObjects = new List<GameObject>();

  
    #endregion

    #region Master Mitosis Animation (single continuous clip on Animal Cell)
    [Header("Mitosis Animation (single clip)")]
    public Animator mitosisAnimator;
    public string animatorStateName = "Take001";
    public float frameRate = 24f;   // matches "Samples" in your Animation window

    [Header("Animation Checkpoints (in FRAMES) - fill exact values once animation is final")]
    public float frame_ProphaseCondenseEnd = 120f;   // chromatin -> chromosomes, ready to click chromosome
    public float frame_ProphaseFullEnd = 360f;       // zoom-in + 8s hold + auto-hide + centrosomes to poles + envelope gone
    public float frame_MetaphaseEnd = 600f;
    public float frame_AnaphaseEnd = 840f;
    public float frame_TelophaseEnd = 1080f;
    public float frame_CytokinesisEnd = 1445f;

    private Coroutine mitosisPlayRoutine;
    #endregion

    #region Plant Cytokinesis (separate, handled later)
    [Header("Plant Cytokinesis")]
    public Animator plantCytokinesisAnimator;
    #endregion

    #region Labels (shown/hidden like arrow pointers)
    [Header("Labels")]
    public GameObject nucleusLabel;
    public GameObject nucleolusLabel;
    public GameObject centrosomeLabel;
    public GameObject chromatinFibresLabel;
    public GameObject chromosomeLabel;

    public GameObject kinetochoreLabel;
    public GameObject centromereLabel;
    public GameObject sisterChromatidsLabel;

    public GameObject metaphasePlateLabel;
    public GameObject spindleFibresLabel;

    public GameObject monadChromosomesLabel;
    public GameObject nuclearEnvelopeLabel;
    public GameObject daughterNucleusLabel;

    public GameObject actinFilamentRingLabel;
    public GameObject cleavageFurrowLabel;
    public GameObject daughterCellLabel;

    public GameObject cellPlateLabel;
    #endregion

    #region Cell Models (Animal / Plant switch)
    [Header("Cell Models")]
    public GameObject animalCellModel;
    public GameObject plantCellModel;
    #endregion

    #region State Management
    private enum ActivityStep
    {
        ClickKaryokinesis,
        ShowOST1,
        ClickProphase,
        ShowOST2,
        ClickChromosome,
        ShowOST3,
        ClickMetaphase,
        ShowOST4,
        ClickAnaphase,
        ShowOST5,
        ClickTelophase,
        ShowOST6,
        ClickCytokinesis,
        ShowOST7,
        ShowOST8,
        Finished
    }

    private ActivityStep currentStep = ActivityStep.ClickKaryokinesis;
    public bool isActivityTabActive = false;
    #endregion

    #region IActivity
    public void StartActivity()
    {
        ResetAllStates();
        isActivityTabActive = true;
        ActivityPanel.SetActive(true);

        ShowInstruction(1);
        PlayVO(1);

        if (karyokinesisTabButton) karyokinesisTabButton.SetActive(true);
        ShowLabel(nucleusLabel, true);
        ShowLabel(nucleolusLabel, true);
        ShowLabel(centrosomeLabel, true);
        ShowLabel(chromatinFibresLabel, true);

         SetChromosomeObjectsActive(true);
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
        currentStep = ActivityStep.ClickKaryokinesis;
        CancelInvoke();
        StopAllCoroutines();
        mitosisPlayRoutine = null;

        instructionPanel.SetActive(true);
        ostPanel.SetActive(false);
        okButton.gameObject.SetActive(false);

        if (phaseMenuPanel) phaseMenuPanel.SetActive(false);

        if (karyokinesisTabButton) karyokinesisTabButton.SetActive(false);
        if (cytokinesisTabButton) cytokinesisTabButton.SetActive(false);

        ResetPhaseButtonSprites();

        // Reset the single master animation back to frame 0 and freeze it there
        if (mitosisAnimator)
        {
            mitosisAnimator.Play(animatorStateName, 0, 0f);
            mitosisAnimator.Update(0f);
            mitosisAnimator.speed = 0f;
        }

        RebindAnimator(plantCytokinesisAnimator);

        HideAllLabels();

        if (animalCellModel) animalCellModel.SetActive(true);
        if (plantCellModel) plantCellModel.SetActive(false);

        SetChromosomeObjectsActive(true);
        chromosomeObject.SetActive(false);
    }

    private void RebindAnimator(Animator anim)
    {
        if (anim == null) return;
        anim.Rebind();
        anim.Update(0f);
    }
    #endregion

    #region Master Animation Control
    private IEnumerator PlayAnimatorToFrame(float targetFrame)
    {
        if (mitosisAnimator == null) yield break;

        float targetTimeSeconds = targetFrame / frameRate;
        mitosisAnimator.speed = 1f;

        AnimatorStateInfo info = mitosisAnimator.GetCurrentAnimatorStateInfo(0);
        while (info.normalizedTime * info.length < targetTimeSeconds)
        {
            yield return null;
            info = mitosisAnimator.GetCurrentAnimatorStateInfo(0);
        }

        mitosisAnimator.speed = 0f;

        // Snap exactly to the target frame so every run stops at the identical spot
        float normalized = info.length > 0f ? targetTimeSeconds / info.length : 0f;
        mitosisAnimator.Play(animatorStateName, 0, normalized);
        mitosisAnimator.Update(0f);
    }

private void SetChromosomeObjectsActive(bool state)
{
    foreach (var obj in chromosomeObjects)
    {
        if (obj) obj.SetActive(state);
    }
}
    private void PlayTo(float targetFrame)
    {
        if (mitosisPlayRoutine != null) StopCoroutine(mitosisPlayRoutine);
        mitosisPlayRoutine = StartCoroutine(PlayAnimatorToFrame(targetFrame));
    }
    #endregion

    #region Step 1 - Karyokinesis
    public void OnKaryokinesisClicked()
    {
        if (currentStep != ActivityStep.ClickKaryokinesis) return;
        karyokinesisTabButton.SetActive(false);

        ShowOST(1);
        PlayVO(2);
        currentStep = ActivityStep.ShowOST1;
    }
    #endregion

    #region Step 2 - Phase Menu Appears
    private void ShowPhaseMenu()
    {
        if (phaseMenuPanel) phaseMenuPanel.SetActive(true);
        ShowInstruction(2);
        PlayVO(3);
        currentStep = ActivityStep.ClickProphase;
    }
    #endregion

    #region Step 3 - Prophase
    public void OnProphaseClicked()
    {
        if (currentStep != ActivityStep.ClickProphase) return;

        HighlightPhaseButton(prophaseButton);
        PlayTo(frame_ProphaseCondenseEnd);

        ShowLabel(chromosomeLabel, true);
        ShowLabel(chromatinFibresLabel, false);

        ShowOST(2);
        PlayVO(4);
        currentStep = ActivityStep.ShowOST2;
    }
    #endregion

    #region Step 4 - Chromosome Zoom (baked into master animation)
    private void ShowChromosomeZoomStep()
    {
        if (chromosomeObject) chromosomeObject.SetActive(true);
        ShowInstruction(3);
        PlayVO(5);
        currentStep = ActivityStep.ClickChromosome;
    }

    public void OnChromosomeClicked()
    {
        if (currentStep != ActivityStep.ClickChromosome) return;
        chromosomeObject.SetActive(false);
        StartCoroutine(ChromosomeZoomSequence());
    }

    private IEnumerator ChromosomeZoomSequence()
    {
        ShowLabel(kinetochoreLabel, true);
        ShowLabel(centromereLabel, true);
        ShowLabel(sisterChromatidsLabel, true);

        // The animation itself handles zoom-in, the 8s hold, and hiding the
        // chromosome again - we just play the master clip up to that point.
        yield return StartCoroutine(PlayAnimatorToFrame(frame_ProphaseFullEnd));

        ShowLabel(kinetochoreLabel, false);
        ShowLabel(centromereLabel, false);
        ShowLabel(sisterChromatidsLabel, false);

        EndChromosomeZoom();
    }

    private void EndChromosomeZoom()
    {

        SetChromosomeObjectsActive(false);
        // End of prophase: centrosomes move to poles, nuclear envelope disappears
        ShowLabel(centrosomeLabel, true);
        ShowLabel(nucleolusLabel, false);

        ShowOST(3);
        PlayVO(6);
        currentStep = ActivityStep.ShowOST3;
    }
    #endregion

    #region Step 5 - Metaphase
    private void ShowMetaphaseStep()
    {
        ShowInstruction(4);
        PlayVO(7);
        currentStep = ActivityStep.ClickMetaphase;
    }

    public void OnMetaphaseClicked()
    {
        if (currentStep != ActivityStep.ClickMetaphase) return;

        HighlightPhaseButton(metaphaseButton);
        PlayTo(frame_MetaphaseEnd);

        ShowLabel(metaphasePlateLabel, true);
        ShowLabel(spindleFibresLabel, true);

        ShowOST(4);
        PlayVO(8);
        currentStep = ActivityStep.ShowOST4;
    }
    #endregion

    #region Step 6 - Anaphase
    private void ShowAnaphaseStep()
    {
        ShowInstruction(5);
        PlayVO(9);
        currentStep = ActivityStep.ClickAnaphase;
    }

    public void OnAnaphaseClicked()
    {
        if (currentStep != ActivityStep.ClickAnaphase) return;

        HighlightPhaseButton(anaphaseButton);
        PlayTo(frame_AnaphaseEnd);

        ShowLabel(metaphasePlateLabel, false);
        ShowLabel(monadChromosomesLabel, true);
        ShowLabel(spindleFibresLabel, true);

        ShowOST(5);
        PlayVO(10);
        currentStep = ActivityStep.ShowOST5;
    }
    #endregion

    #region Step 7 - Telophase
    private void ShowTelophaseStep()
    {
        ShowInstruction(6);
        PlayVO(11);
        currentStep = ActivityStep.ClickTelophase;
    }

    public void OnTelophaseClicked()
    {
        if (currentStep != ActivityStep.ClickTelophase) return;

        HighlightPhaseButton(telophaseButton);
        PlayTo(frame_TelophaseEnd);

        // Progressive labels are ideally driven by Animation Events
        // (OnTelophase_ChromatinReforms, etc.) placed on the master clip
        // at the exact frames. This call covers the first sub-step as a fallback.
        ShowLabel(monadChromosomesLabel, true);

        ShowOST(6);
        PlayVO(12);
        currentStep = ActivityStep.ShowOST6;
    }

    // Hook these to Animation Events on the master mitosis clip for accurate timing
    public void OnTelophase_ChromosomesReachedPoles()
    {
        ShowLabel(monadChromosomesLabel, true);
    }

    public void OnTelophase_ChromatinReforms()
    {
        ShowLabel(monadChromosomesLabel, false);
        ShowLabel(chromatinFibresLabel, true);
    }

    public void OnTelophase_NuclearEnvelopeReforms()
    {
        ShowLabel(nuclearEnvelopeLabel, true);
    }

    public void OnTelophase_NucleolusReappears()
    {
        ShowLabel(nucleolusLabel, true);
    }

    public void OnTelophase_DaughterNucleiFormed()
    {
        ShowLabel(nuclearEnvelopeLabel, false);
        ShowLabel(daughterNucleusLabel, true);
    }
    #endregion

    #region Step 8 - Switch to Cytokinesis Tab
    private void ShowCytokinesisTabStep()
    {
        if (karyokinesisTabButton) karyokinesisTabButton.SetActive(false);
        if (cytokinesisTabButton) cytokinesisTabButton.SetActive(true);
        if (phaseMenuPanel) phaseMenuPanel.SetActive(false);

        ShowInstruction(7);
        PlayVO(13);
        currentStep = ActivityStep.ClickCytokinesis;
    }

    public void OnCytokinesisClicked()
    {
        if (currentStep != ActivityStep.ClickCytokinesis) return;

        PlayTo(frame_CytokinesisEnd);

        ShowOST(7);
        PlayVO(14);
        currentStep = ActivityStep.ShowOST7;
    }

    // Hook to Animation Event when the furrow is clearly visible
    public void OnAnimalCytokinesis_FurrowVisible()
    {
        ShowLabel(actinFilamentRingLabel, true);
        ShowLabel(cleavageFurrowLabel, true);
    }

    // Hook to Animation Event when cytokinesis completes
    public void OnAnimalCytokinesis_Complete()
    {
        ShowLabel(daughterCellLabel, true);
    }
    #endregion

    #region Step 9 - Plant Cell Cytokinesis (auto plays after OST7 Ok)
    private void ShowPlantCytokinesisStep()
    {
        if (animalCellModel) animalCellModel.SetActive(false);
        if (plantCellModel) plantCellModel.SetActive(true);

        if (plantCytokinesisAnimator) plantCytokinesisAnimator.Play("PlantCytokinesis");

        ShowLabel(cellPlateLabel, true);

        ShowOST(8);
        PlayVO(15);
        currentStep = ActivityStep.ShowOST8;
    }

    // Hook to Animation Event once the new cell wall/daughter cells form
    public void OnPlantCytokinesis_Complete()
    {
        ShowLabel(daughterNucleusLabel, true);
    }
    #endregion

    #region OK Button - Central Flow Control
    public void OnOkClicked()
    {
        ostPanel.SetActive(false);

        switch (currentStep)
        {
            case ActivityStep.ShowOST1:
                ShowPhaseMenu();
                break;

            case ActivityStep.ShowOST2:
                ShowChromosomeZoomStep();
                break;

            case ActivityStep.ShowOST3:
                ShowMetaphaseStep();
                break;

            case ActivityStep.ShowOST4:
                ShowAnaphaseStep();
                break;

            case ActivityStep.ShowOST5:
                ShowTelophaseStep();
                break;

            case ActivityStep.ShowOST6:
                ShowCytokinesisTabStep();
                break;

            case ActivityStep.ShowOST7:
                ShowPlantCytokinesisStep();
                break;

            case ActivityStep.ShowOST8:
                ShowInstruction(8);
                PlayVO(16);
                currentStep = ActivityStep.Finished;
                break;
        }
    }
    #endregion

    #region Phase Button Sprite Handling
    private void HighlightPhaseButton(Button selected)
    {
        ResetPhaseButtonSprites();
        if (selected != null && selectedPhaseSprite != null)
            selected.image.sprite = selectedPhaseSprite;
    }

    private void ResetPhaseButtonSprites()
    {
        if (prophaseButton && defaultPhaseSprite) prophaseButton.image.sprite = defaultPhaseSprite;
        if (metaphaseButton && defaultPhaseSprite) metaphaseButton.image.sprite = defaultPhaseSprite;
        if (anaphaseButton && defaultPhaseSprite) anaphaseButton.image.sprite = defaultPhaseSprite;
        if (telophaseButton && defaultPhaseSprite) telophaseButton.image.sprite = defaultPhaseSprite;
    }
    #endregion

    #region Label Helpers
    private void ShowLabel(GameObject label, bool state)
    {
        if (label) label.SetActive(state);
    }

    private void HideAllLabels()
    {
        ShowLabel(nucleusLabel, false);
        ShowLabel(nucleolusLabel, false);
        ShowLabel(centrosomeLabel, false);
        ShowLabel(chromatinFibresLabel, false);
        ShowLabel(chromosomeLabel, false);

        ShowLabel(kinetochoreLabel, false);
        ShowLabel(centromereLabel, false);
        ShowLabel(sisterChromatidsLabel, false);

        ShowLabel(metaphasePlateLabel, false);
        ShowLabel(spindleFibresLabel, false);

        ShowLabel(monadChromosomesLabel, false);
        ShowLabel(nuclearEnvelopeLabel, false);
        ShowLabel(daughterNucleusLabel, false);

        ShowLabel(actinFilamentRingLabel, false);
        ShowLabel(cleavageFurrowLabel, false);
        ShowLabel(daughterCellLabel, false);

        ShowLabel(cellPlateLabel, false);
    }
    #endregion

    #region Instruction / OST Text
    private void ShowInstruction(int num)
    {
        instructionPanel.SetActive(true);

        string text = num switch
        {
            1 => "Click on the Karyokinesis button to begin mitosis.",
            2 => "Click on the Prophase button.",
            3 => "Click on the chromosome to zoom in.",
            4 => "Click on the Metaphase button.",
            5 => "Click on the Anaphase button.",
            6 => "Click on the Telophase button.",
            7 => "Click on the Cytokinesis button to complete the process of cell division.",
            8 => "The activity is complete. Click on the bottom left corner of your screen for more.",
            _ => ""
        };
        instructionText.text = text;
    }

    private void ShowOST(int num)
    {
        instructionPanel.SetActive(false);
        ostPanel.SetActive(true);
        okButton.gameObject.SetActive(true);

        string text = num switch
        {
            1 => "Karyokinesis is the division of the nucleus during mitosis, resulting in the separation of daughter chromosomes. It occurs in four stages: Prophase, Metaphase, Anaphase, and Telophase.",
            2 => "● <indent=2em>In the Prophase stage, the <b>chromosomal material condenses</b> to form <b>compact mitotic chromosomes</b>.</indent><br>● <indent=2em>Each chromosome becomes visible as <>two chromatids attached at the centromere</b>.</indent>",
            3 => "● <indent=2em><b>Centrosomes</b> which had undergone duplication during interphase, begin to move towards opposite poles of the cell.</indent><br>● <indent=2em>Each centrosome radiates out <b>microtubules called asters</b>. The two asters together with <b>spindle fibres</b> form the mitotic apparatus.</indent><br>● <indent=2em>The <b>nucleolus and nuclear envelope</b> disappear.</indent>",
            4 => "● <indent=2em>During <b>metaphase</b>, chromosomes become <b>fully condensed</b> and clearly visible.</indent><br>● <indent=2em><b>Spindle fibres attach to kinetochores</b> present at the <b>centromeres</b>.</indent><br>● <indent=2em>Chromosomes <b>move towards the centre</b> of the cell.</indent><br>● <indent=2em>Chromosomes <b>align at the equator</b>, forming the <b>metaphase plate</b>.</indent>",
            5 => "● <indent=2em>During anaphase, the <b>centromeres split simultaneously</b>, separating the sister chromatids.</indent><br>● <indent=2em>The separated chromatids are now called <b>daughter chromosomes</b>.</indent><br> ● <indent=2em>The <b>daughter chromosomes move towards opposite poles</b> of the cell.</indent><br> ● <indent=2em>During movement, the <b>centromere remains directed towards the pole</b>, and the arms trail behind.</indent>",
            6 => "● <indent=2em>In <b>telophase</b>, the <b>chromosomes reach opposite poles</b> of the cell.</indent><br>● <indent=2em>The chromosomes begin to <b>decondense</b> and lose their individuality, becoming chromatin again.</indent><br> ● <indent=2em>A <b>nuclear envelope develops</b> around each group of chromosomes, forming <b>two daughter nuclei</b>.</indent><br> ● <indent=2em>The <b>nucleolus, Golgi complex, and endoplasmic reticulum are reformed</b> in each daughter cell.</indent>",
            7 => "● <indent=2em>In this stage, a <b>furrow</b> appears in the plasma membrane of the animal cell.</indent><br>● <indent=2em>The <b>furrow gradually deepens towards the centre of the cell</b>.</indent><br>● <indent=2em>The cytoplasm divides into two, forming two daughter cells.</indent><br>● <indent=2em>During division, cell organelles <b>get distributed</b> between the daughter cells.</indent>",
            8 => "● <indent=2em>In plant cells, wall formation begins at the centre of the cell.</indent><br>● <indent=2em>A <b>cell plate</b> forms at the centre of the cell.</indent><br>● <indent=2em>The cell plate grows outward towards the existing cell walls.</indent><br>● <indent=2em>The new cell wall divides the cytoplasm, forming two daughter cells.</indent><br>● <indent=2em>During division, cell organelles get distributed between the daughter cells.</indent>",
            _ => ""
        };
        ostText.text = text;
    }
    #endregion

    #region Audio
    private void PlayVO(int num)
    {
        Debug.Log($"Playing VO{num}");
        AudioManager_AMD.instance.Play(num);
    }
    #endregion
}