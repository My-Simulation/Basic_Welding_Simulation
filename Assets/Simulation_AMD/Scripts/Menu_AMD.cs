using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static QuizManager_AMD;

public class Menu_AMD : MonoBehaviour, IMenu
{

    [SerializeField] Sprite[] ButtonSprites;
    [SerializeField] Sprite[] MenuSprites;

    [SerializeField] Button _menuButton;
    [SerializeField] Button _introductionButton;
    [SerializeField] Button _labelButton;
    [SerializeField] Button _activityButton;
    [SerializeField] Button _activity1Button;
    [SerializeField] Button _quizButton;
    [SerializeField] Button _dragAndDrop;
    [SerializeField] Button _summaryButton  ;

    [Header("Welding Topic Buttons")]
    [SerializeField] Button _historyButton;
    [SerializeField] Button _typesButton;
    [SerializeField] Button _componentsButton;
    [SerializeField] Button _ppeButton;
    [SerializeField] Button _hookButton;

    /// <summary>List of the 4 welding menu buttons for visual state tracking.</summary>
    [HideInInspector] public List<Button> WeldingAllButtons = new List<Button>();

    [Header("Welding Hamburger Menu Button Fonts")]
    public TMP_FontAsset menuButtonDefaultFont;   // Light / Regular font asset for unselected topic buttons
    public TMP_FontAsset menuButtonSelectedFont;  // SemiBold font asset for selected topic button
    public Button MenuButton { get => _menuButton; set => _menuButton = value; }
    public Button IntroductionButton { get => _introductionButton; set => _introductionButton = value; }
    public Button LabelButton { get => _labelButton; set => _labelButton = value; }
    public Button ActivityButton { get => _activityButton; set => _activityButton = value; }
    public Button Activity1Button { get => _activity1Button; set => _activity1Button = value; }
    public Button QuizButton { get => _quizButton; set => _quizButton = value; }
    public Button DragAndDropButton { get => _dragAndDrop; set => _dragAndDrop = value; }
    public Button SummaryButton { get => _summaryButton; set => _summaryButton = value; }

    public List<Button> AllButtons = new List<Button>();

    public GameObject[] gameObjOn;
    public GameObject[] gameObjOff;


    public GameObject MainModel_Charge;
    public GameObject Activity1Model;
    public GameObject Activity2Model;

    public static Menu_AMD Instance;

    

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        MenuButton.onClick.AddListener(OnClick_MenuButton);
        IntroductionButton.onClick.AddListener(OnClick_IntroductionButton);
        ActivityButton.onClick.AddListener(OnClick_ActivityButton);
        Activity1Button.onClick.AddListener(OnClick_Activity1Button);
        QuizButton.onClick.AddListener(OnClick_QuizButton);
        LabelButton.onClick.AddListener(OnClick_LabelButton);
        _audioButton.onClick.AddListener(OnClick_AudioButton);
        _dragAndDrop.onClick.AddListener(OnClick_DragAndDrop);
        _summaryButton.onClick.AddListener(OnClick_Summary);
        AllButtons.Add(IntroductionButton);
        AllButtons.Add(ActivityButton);
        AllButtons.Add(Activity1Button);
        AllButtons.Add(QuizButton);
        AllButtons.Add(LabelButton);
        AllButtons.Add(DragAndDropButton);
        AllButtons.Add(SummaryButton);

        // ── Welding topic buttons ──
        if (_historyButton != null)
        {
            _historyButton.onClick.AddListener(OnClick_HistoryButton);
            WeldingAllButtons.Add(_historyButton);
        }
        if (_typesButton != null)
        {
            _typesButton.onClick.AddListener(OnClick_TypesButton);
            WeldingAllButtons.Add(_typesButton);
        }
        if (_componentsButton != null)
        {
            _componentsButton.onClick.AddListener(OnClick_ComponentsButton);
            WeldingAllButtons.Add(_componentsButton);
        }
        if (_ppeButton != null)
        {
            _ppeButton.onClick.AddListener(OnClick_PPEButton);
            WeldingAllButtons.Add(_ppeButton);
        }
        if (_hookButton != null)
        {
            _hookButton.onClick.AddListener(OnClick_HookButton);
        }

        Mute();
      //  initialRotation = rotatingRig.rotation;
     //   currentAngle = 0f;

        // Rule: Menu button starts non-interactable until Hook flow completes
        if (MenuButton != null)
        {
            MenuButton.interactable = false;
        }
    }
    public GameObject summaryPanel  ;
    public GameObject headPanel;
    #region ResetRegion
    public void ResetOthers(Button btn)
    {
        // FindObjectOfType<Activity_AMD>().ClearAllPreviousLabelInfos();
        isDragButtonOn = false;
        if (GameManager_Microorganisms.instance != null)
        {
            GameManager_Microorganisms.instance.ClearAllPreviousLabelInfos();
        }
        QuizPanel.SetActive(false);
        DragAndDropPanel.SetActive(false);
        DragAndDropLabelsHolder.SetActive(false);
        CameraFocusManager.Instance.enabled = false;
        summaryPanel.SetActive(false);
        HeaderObservation.SetActive(false);
        headPanel.SetActive(false);
        StopAllCoroutines();    
        //CameraController_LOR.instance.enabled = false;
        Ykt_CameraMovement.Instance.enabled = true;
        foreach (var b in AllButtons)
        {
            if (b != btn)
            {
                UnBoldMe(b);
                if (b.GetComponent<Image>().sprite == ButtonSprites[1])
                {
                    //we need to reset this part and then move forward
                    if (b == IntroductionButton)
                    {
                        IntroductionPanel.SetActive(false);
                       // Activity2Model.SetActive(false);
                      //  MainModel_Charge.SetActive(true);
                    }
                    else if (b == ActivityButton)
                    {
                        Activity.ResetActivity();
                        Activity1Model.SetActive(false);
                        MainModel_Charge.SetActive(true);
                    }
                    else if (b == Activity1Button)
                    {
                        Activity1.ResetActivity();
                        Activity2Model.SetActive(false);
                        MainModel_Charge.SetActive(true);
                    }
                    else if (b == QuizButton)
                    {
                        QuizPanel.SetActive(false);

                        Activity2Model.SetActive(false);
                        MainModel_Charge.SetActive(true);
                    }
                    else if (b == SummaryButton)
                    {
                        summaryPanel.SetActive(false);
                        Activity2Model.SetActive(false);
                        MainModel_Charge.SetActive(true);
                       
                    }
                    else if (b == LabelButton)
                    {
                        LabelsHolder.SetActive(false);
                        Ykt_CameraMovement.Instance.ResetToDefault();
                        //CameraController_AMD.instance.ResetFocus();
                    }
                    else if (b == DragAndDropButton)
                    {
                        DragAndDropPanel.SetActive(false);
                        DragAndDropLabelsHolder.SetActive(false);
                        // CameraController_LOR.instance.ResetFocus();
                        Ykt_CameraMovement.Instance.ResetToDefault();
                        foreach (var v in sphere2)
                        {
                            // v.gameObject.SetActive(false);
                        }
                    }
                    b.GetComponent<Image>().sprite = ButtonSprites[0];
                    b.transform.GetChild(0).gameObject.GetComponent<TMPro.TMP_Text>().fontStyle = TMPro.FontStyles.Normal;
                    //  CameraController_LOR.instance.ResetFocus();
                    Ykt_CameraMovement.Instance.ResetToDefault();
                }
            }
        }
    }
    public GameObject DragAndDropPanel;
    public GameObject HeaderObservation;

      public Scrollbar scrollbar;          // Reference to the Scrollbar component
    public ScrollRect scrollRect;        // Reference to the ScrollRect component
    public GameObject textTabPanel;      // Reference to the tab/panel containing the ScrollView

    private bool wasPreviouslyActive = false;
    void ResetScrollView()
    {
        if (scrollRect != null)
        {
            // Set scrollbar value to 1 (top for vertical scrollbar)
            if (scrollbar != null)
            {
                scrollbar.value = 1f;
            }

            // Force the content to the top by setting normalized position
            scrollRect.normalizedPosition = new Vector2(0, 1); // Top for vertical ScrollView

            // Ensure the layout is updated
            Canvas.ForceUpdateCanvases();
        }
    }
    //public GameObject calculationPanel;
    //public GameObject voltagePanel;
        
    public GameObject DragAndDropLabelsHolder;
    #endregion

    #region Button Clicks
    public IActivity Activity;
    public IActivity Activity1;
    public bool isInteractable;
    public bool isDragButtonOn;
    [Header("Activity----")]
    public YatOrbitAngleConfig activityConfig;
    public Transform target;
    public void OnClick_ActivityButton()
    {
        Activity = FindObjectOfType<Activity_TypesOfCharges>();
        OnClick_MenuButton();
        ResetOthers(ActivityButton);
         isInteractable = false;
          Activity2Model.SetActive(false);
        MainModel_Charge.SetActive(true);
        Activity1Model.SetActive(true);
        ActivityButton.GetComponent<Image>().sprite = ButtonSprites[1];
        Activity.ResetActivity();
        Activity.StartActivity();
       // AudioManager_AMD.instance.Play(6);
        BoldMe(ActivityButton);
        TipsManager.instance.ResetBool();

        foreach (var obj in gameObjOn)
        {
            obj.SetActive(false);
        }
        //Ykt_CameraMovement.Instance.ResetToDefault();
       // Ykt_CameraMovement.Instance.SetNewAngleAndTarget(activityConfig, target);
        Ykt_CameraMovement.Instance.ResetToDefault();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
    }
    public void OnClick_Activity1Button()
    {
        Activity1 = FindObjectOfType<Activity_AngularMomentum>();
        OnClick_MenuButton();
        ResetOthers(Activity1Button);
         isInteractable = false;
        Activity2Model.SetActive(true);
        MainModel_Charge.SetActive(true);
        Activity1Model.SetActive(true);
        Activity1Button.GetComponent<Image>().sprite = ButtonSprites[1];
        Activity1.ResetActivity();
        Activity1.StartActivity();
       // AudioManager_AMD.instance.Play(6);
        BoldMe(Activity1Button);
        TipsManager.instance.ResetBool();

        foreach (var obj in gameObjOn)
        {
            obj.SetActive(false);
        }
        //Ykt_CameraMovement.Instance.ResetToDefault();
       // Ykt_CameraMovement.Instance.SetNewAngleAndTarget(activityConfig, target);
        Ykt_CameraMovement.Instance.ResetToDefault();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
        ResetAllButtonsVisual();
        UpdateButtonFonts(_activity1Button);
    }

    public GameObject IntroductionPanel;
    private Activity_MotionGraph activity_Ohm;
    public void OnClick_IntroductionButton()
    {
        OnClick_MenuButton();
        ResetOthers(IntroductionButton);
         isInteractable = true;
        Activity2Model.SetActive(false);
                        MainModel_Charge.SetActive(true);
        IntroductionButton.GetComponent<Image>().sprite = ButtonSprites[1];
        IntroductionPanel.SetActive(true);
        AudioManager_AMD.instance.Play(7);
        TipsManager.instance.ResetBool();
        Ykt_CameraMovement.Instance.ResetToDefault();
        //activity_Ohm = FindObjectOfType<Activity_OhmsLaw>();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
        foreach (var obj in gameObjOn)
        {
            obj.SetActive(true);
        }
        // activity_AMD.CleanTable();

    }
    public void OnClickContinueIntro()
    {
        AudioManager_AMD.instance.StopAudioToBePlayedFromLanguageChange();
        IntroductionPanel.SetActive(false);
        IntroductionButton.GetComponent<Image>().sprite = ButtonSprites[0];
        UnBoldMe(IntroductionButton);
        OnClick_HeadPanel("Click on the bottom left corner of your screen for more");
        AudioManager_AMD.instance.Play(8);
        ResetAllButtonsVisual();
    }
    public GameObject LabelsHolder;
    public void OnClick_LabelButton()
    {
        ResetOthers(LabelButton);
        OnClick_MenuButton();
         isInteractable = true;
        LabelButton.GetComponent<Image>().sprite = ButtonSprites[1];
        LabelsHolder.SetActive(true);
        AudioManager_AMD.instance.Play(3);
        OnClick_HeadPanel("Click on any label to zoom in and read about it.");
        BoldMe(LabelButton);
        TipsManager.instance.ResetAllLabels();
        TipsManager.instance.ResetBool();
        Ykt_CameraMovement.Instance.ResetToDefault();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
        foreach (var obj in gameObjOn)
        {
            obj.SetActive(true);
        }
        //activity_AMD = FindObjectOfType<Activity_AMD>();
        //activity_AMD.CleanTable();

    }

    [SerializeField] GameObject EssentialsPanel;
    public void OnClick_MenuButton()
    {
        if (MenuButton.GetComponent<Image>().sprite == MenuSprites[0])
        {
            MenuButton.GetComponent<Image>().sprite = MenuSprites[1];
            isInteractable = true;
            //Do the actual thing here
            EssentialsPanel.SetActive(true);
            if (STATIC.FindObjectByName("HeaderPopup").activeInHierarchy)
            {
               // STATIC.FindObjectByName("HeaderPopup").SetActive(false);
            }
        }
        else
        {
            MenuButton.GetComponent<Image>().sprite = MenuSprites[0];
            EssentialsPanel.SetActive(false);
            isInteractable = false;
        }
    }

    public List<Question> QuizQuestions;
  //  public List<Question> HookQuestion_1;
    public GameObject QuizPanel;
    public void OnClick_QuizButton()
    {
        OnClick_MenuButton();
        ResetOthers(QuizButton);
         isInteractable = true;

        Activity2Model.SetActive(true);
       // MainModel_Charge.SetActive(false);
        QuizButton.GetComponent<Image>().sprite = ButtonSprites[1];
        QuizPanel.SetActive(true);
        QuizPanel.GetComponent<QuizManager_AMD>().Initialize(QuizQuestions, null);
        AudioManager_AMD.instance.Play(9);
        BoldMe(QuizButton);
        TipsManager.instance.ResetBool();
        //activity_AMD = FindObjectOfType<Activity_AMD>();
        //activity_AMD.CleanTable();
        if (SceneManager.GetActiveScene().name == "Simulation_AMD")
        {
            FindFirstObjectByType<Activity_AMD>().ObservationPanel.SetActive(false);
            UnBoldMe(FindFirstObjectByType<Activity_AMD>().ObservationButton.GetComponent<Button>());
            FindFirstObjectByType<Activity_AMD>().ObservationButton.GetComponent<Image>().sprite = ButtonSprites[0];
        }
        Ykt_CameraMovement.Instance.ResetToDefault();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
        foreach (var obj in gameObjOn)
        {
            obj.SetActive(true);
        }
        ResetAllButtonsVisual();
        UpdateButtonFonts(_quizButton);
    }
    public void OnClick_Summary()
    {
        OnClick_MenuButton();
        ResetOthers(SummaryButton);
         isInteractable = true;
        Activity2Model.SetActive(true);
       // MainModel_Charge.SetActive(false);
        // FindObjectOfType<Activity_OhmsLaw>().ResetObservationTable();
        SummaryButton.GetComponent<Image>().sprite = ButtonSprites[1];
        summaryPanel.SetActive(true);
       // HeaderObservation.SetActive(true);
        // QuizPanel.GetComponent<QuizManager_AMD>().Initialize(QuizQuestions, null);
        //  AudioManager_AMD.instance.Play(4);
        BoldMe(SummaryButton);
        TipsManager.instance.ResetBool();
        //activity_AMD = FindObjectOfType<Activity_AMD>();
        //activity_AMD.CleanTable();
        if (SceneManager.GetActiveScene().name == "Simulation_AMD")
        {
           // FindFirstObjectByType<Activity_AMD>().ObservationPanel.SetActive(false);
          //  UnBoldMe(FindFirstObjectByType<Activity_AMD>().ObservationButton.GetComponent<Button>());
         //   FindFirstObjectByType<Activity_AMD>().ObservationButton.GetComponent<Image>().sprite = ButtonSprites[0];
        }
        AudioManager_AMD.instance.Play(10);

     // cr1 =  StartCoroutine(PlayAudioSequence());
        Ykt_CameraMovement.Instance.ResetToDefault();
        Ykt_CameraMovement.Instance.isUIClicked = false;
        Ykt_CameraMovement.Instance.isfreezeCamera = false;
        Ykt_CameraMovement.Instance.stopOrbit = false;
        foreach (var obj in gameObjOn)
        {
            obj.SetActive(true);
        }
        ResetAllButtonsVisual();
        UpdateButtonFonts(_summaryButton);

    }

    Coroutine cr1;
    private IEnumerator PlayAudioSequence()
    {
        // Play audio with index 2
        AudioManager_AMD.instance.Play(10);

        // Get the AudioSource for the audio at index 2
        AudioManager_AMD.Sound sound = AudioManager_AMD.instance.sounds[10];
        if (sound == null || sound.source == null)
        {
            Debug.LogWarning("Audio at index 2 not found or has no AudioSource!");
            yield break;
        }

        // Wait until the audio with index 2 finishes
        while (sound.source.isPlaying)
        {
            yield return null; // Wait for the next frame
        }

        // After audio 2 finishes, set and play audio with index 10
        // AudioManager.instance.audioIndex = 10;
        AudioManager_AMD.instance.Play(11);
    }
      private IEnumerator PlayAudioSequence1()
    {
        // Play audio with index 2
        AudioManager_AMD.instance.Play(15);

        // Get the AudioSource for the audio at index 2``
        AudioManager_AMD.Sound sound = AudioManager_AMD.instance.sounds[15];
        if (sound == null || sound.source == null)
        {
            Debug.LogWarning("Audio at index 2 not found or has no AudioSource!");
            yield break;
        }

        // Wait until the audio with index 2 finishes
        while (sound.source.isPlaying)
        {
            yield return null; // Wait for the next frame
        }

        // After audio 2 finishes, set and play audio with index 10
        // AudioManager.instance.audioIndex = 10;
        AudioManager_AMD.instance.Play(23);
        instructionPanelHook.SetActive(true);

    }
     private IEnumerator PlayAudioSequence2(int index ,int index1 , string str)
    {
        // Play audio with index 2
        AudioManager_AMD.instance.Play(index);

        // Get the AudioSource for the audio at index 2``
        AudioManager_AMD.Sound sound = AudioManager_AMD.instance.sounds[index];
        if (sound == null || sound.source == null)
        {
            Debug.LogWarning("Audio at index 2 not found or has no AudioSource!");
            yield break;
        }

        // Wait until the audio with index 2 finishes
        while (sound.source.isPlaying)
        {
            yield return null; // Wait for the next frame
        }

        // After audio 2 finishes, set and play audio with index 10
        // AudioManager.instance.audioIndex = 10;
        AudioManager_AMD.instance.Play(index1);
        OnClick_HeadPanel(str);

    }
    public GameObject instructionPanelHook;
    public void OnClick_DragAndDrop()
    {
        OnClick_MenuButton();
        isInteractable = true;
        ResetOthers(DragAndDropButton);
        if (DragAndDropButton.GetComponent<Image>().sprite == ButtonSprites[0])
        {
            DragAndDropButton.GetComponent<Image>().sprite = ButtonSprites[1];
            ResetActivity();
            CameraFocusManager.Instance.enabled = true;
            // CameraController_LOR.instance.enabled = false;
            Ykt_CameraMovement.Instance.enabled = false;
            if (FindObjectOfType<ActivityFocus>() != null)
            {
                FindObjectOfType<ActivityFocus>().goToFirst();
                FindObjectOfType<ActivityFocus>().ResetActivityFocus();
            }
            isDragButtonOn = true;
            //Do the actual thing here
            DragAndDropPanel.SetActive(true);
            DragAndDropLabelsHolder.SetActive(true);
           // AudioManager.instance.Play(9);
              AudioManager_AMD.instance.Play(5);
           // DragAndDropButton.transform.GetChild(0).gameObject.GetComponent<TMPro.TMP_Text>().fontStyle = TMPro.FontStyles.Bold;
        }
        else
        {
            ResetActivity();
            CameraFocusManager.Instance.enabled = true;
            //CameraController_LOR.instance.enabled = false;
            Ykt_CameraMovement.Instance.enabled = false;
            if (FindObjectOfType<ActivityFocus>() != null)
            {
                FindObjectOfType<ActivityFocus>().goToFirst();
                FindObjectOfType<ActivityFocus>().ResetActivityFocus();
            }
            isDragButtonOn = true;
            DragAndDropPanel.SetActive(true);
            DragAndDropLabelsHolder.SetActive(true);
               AudioManager_AMD.instance.Play(5);
            //  QuizButton.GetComponent<Image>().sprite = ButtonSprites[0];
            // QuizPanel.SetActive(true);
          //  AudioManager.instance.Play(9);
           // DragAndDropButton.transform.GetChild(0).gameObject.GetComponent<TMPro.TMP_Text>().fontStyle = TMPro.FontStyles.Bold;
        }
        foreach (var v in sphere2)
        {
            v.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Clean entry point that ONLY opens the Drag and Drop UI panel for the drag activity.
    /// Does not alter 3D camera focus or trigger hamburger menu button toggles.
    /// </summary>
    public void StartDragAndDropActivityPanel()
    {
        isInteractable = true;
        isDragButtonOn = true;

        if (DragAndDropPanel != null)
        {
            DragAndDropPanel.SetActive(true);
        }
        if (DragAndDropLabelsHolder != null)
        {
            DragAndDropLabelsHolder.SetActive(true);
        }

        // Reset item positions and clear any existing target texts
        ResetActivity();
    }

    [Header("Drag and Drop Completion UI")]
    public GameObject dragDropCompletionPanel; // Optional completion panel (assign in Inspector)

    public void OnDragAndDropCompleted()
    {
        OnClick_HeadPanel("Great job! You have correctly classified all the welding processes into their respective families.");
        if (dragDropCompletionPanel != null)
        {
            dragDropCompletionPanel.SetActive(true);
        }
    }

    public GameObject[] sphere2;
    public Vector3 scaleInitial;
    public GameObject[] targetImageItem;
    private ActivityFocus activityFocus;
    public void ResetActivity()
    {
        if (FindObjectOfType<ActivityFocus>() != null)
        {
            foreach (var v in FindObjectOfType<ActivityFocus>().sphere)
            {
                v.SetActive(false);
            }
        }
        if (targetImageItem != null)
        {
            foreach (GameObject target in targetImageItem)
            {
                if (target == null) continue;
                foreach (Transform child in target.transform)
                {
                    Destroy(child.gameObject);
                }
                target.transform.localScale = scaleInitial;
            }
        }
        DraggableImage.ResetAllInScene();
        if (FindObjectOfType<ActivityFocus>() != null)
            FindObjectOfType<ActivityFocus>().ResetActivityFocus();

        if (FindObjectOfType<CameraFocusManager>() != null)
        {
            if (FindObjectOfType<CameraFocusManager>().focusCoroutine != null)
                StopCoroutine(FindObjectOfType<CameraFocusManager>().focusCoroutine);
        }
    }
    public void ResetAllMenuButtons()
    {
        //Not implemented
    }

    // ════════════════════════════════════════════════════════
    // WELDING TOPIC BUTTON HANDLERS
    // ════════════════════════════════════════════════════════
    #region Welding Topic Buttons

    /// <summary>
    /// Closes the hamburger menu if it is currently open.
    /// Called by WeldingTopicController.ResetSimulationState().
    /// Unlike OnClick_MenuButton(), this does NOT toggle — it only closes.
    /// </summary>
    public void CloseMenuIfOpen()
    {
        if (MenuButton.GetComponent<Image>().sprite == MenuSprites[1])
        {
            MenuButton.GetComponent<Image>().sprite = MenuSprites[0];
            EssentialsPanel.SetActive(false);
            isInteractable = false;
        }
    }

    /// <summary>
    /// Resets all welding menu button visuals to unselected state (Normal font style).
    /// Called by WeldingTopicController when a topic panel closes.
    /// </summary>
    public void ResetAllWeldingButtonVisuals()
    {
        foreach (var btn in WeldingAllButtons)
        {
            if (btn == null) continue;
            btn.GetComponent<Image>().sprite = ButtonSprites[0];
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.fontStyle = FontStyles.Normal;
            }
        }
    }

    /// <summary>
    /// Highlights a single welding button as selected (using Bold font style) and un-highlights all others.
    /// </summary>
    private void SelectWeldingButton(Button selected)
    {
        ResetAllWeldingButtonVisuals();
        if (selected != null)
        {
            selected.GetComponent<Image>().sprite = ButtonSprites[1];
            TMP_Text txt = selected.GetComponentInChildren<TMP_Text>();
            if (txt != null)
            {
                txt.fontStyle = FontStyles.Bold;
            }
        }
    }

    public void OnClick_HistoryButton()
    {
        OnClick_MenuButton(); // close hamburger menu
        ResetOthers(null);    // reset all old buttons
        if (headPanel != null) headPanel.SetActive(false);
        if (instructionPanelHook != null) instructionPanelHook.SetActive(false);
        SelectWeldingButton(_historyButton);
        WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.History);
    }

    public void OnClick_TypesButton()
    {
        OnClick_MenuButton();
        ResetOthers(null);
        if (headPanel != null) headPanel.SetActive(false);
        if (instructionPanelHook != null) instructionPanelHook.SetActive(false);
        SelectWeldingButton(_typesButton);
        WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.Types);
    }

    public void OnClick_ComponentsButton()
    {
        OnClick_MenuButton();
        ResetOthers(null);
        if (headPanel != null) headPanel.SetActive(false);
        if (instructionPanelHook != null) instructionPanelHook.SetActive(false);
        SelectWeldingButton(_componentsButton);
        WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.Components);
    }

    public void OnClick_PPEButton()
    {
        OnClick_MenuButton();
        ResetOthers(null);
        if (headPanel != null) headPanel.SetActive(false);
        if (instructionPanelHook != null) instructionPanelHook.SetActive(false);
        SelectWeldingButton(_ppeButton);
        WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.PPE);
    }

    public void OnClick_HookButton()
    {
        if (headPanel != null) headPanel.SetActive(false);
        if (instructionPanelHook != null) instructionPanelHook.SetActive(false);
        WeldingTopicController.Instance.SwitchTopic(WeldingTopicType.Hook);
    }

    #endregion
    #endregion

    #region Camera Focuses
    public void CameraFocusForActivity()
    {

    }

    public void CameraFocusForIntroduction()
    {

    }

    public void CameraFocusForLabel()
    {

    }

    public void CameraFocusForMenu()
    {

    }

    public void CameraFocusForQuiz()
    {

    }
    #endregion

    #region Audio
    public Button NextClickButtonOnHook;
    public Button NextClickButtonOnHook1;
    private Coroutine myCoroutine;
    public void WelcomeAudio()
    {
        NextClickButtonOnHook.gameObject.SetActive(false);
        StartCoroutine(PlayQuiz());

      //  myCoroutine =StartCoroutine(PlayWelcomeHook());
    }
IEnumerator OnNext1()
    {
        yield return new WaitForSeconds(3.5f);
        NextClickButtonOnHook1.gameObject.SetActive(true);
        NextClickButtonOnHook1.interactable = true;
    }
    public Animator Hookanim;
    public List<Question> HookQuestion_1;
    public GameObject DescriptionBox;
    public GameObject DescriptionBox_2;
    public TMP_Text DescriptionText;
    public TMP_Text DescriptionText_2;

    public int QuizCount = 0;
     IEnumerator PlayQuiz()
    {
        //Let do the hook activity here.
        yield return new WaitForSeconds(1);
        QuizPanel.SetActive(true);

        QuizPanel.GetComponent<QuizManager_AMD>().Initialize(HookQuestion_1, HookQuiz_1_Completed);
        yield return new WaitForSeconds(1);
        OnClick_HeadPanel("Select the correct option and click submit.");
      //   AudioManager_AMD.instance.Play(0);
    }
    void HookQuiz_1_Completed()
    {
        headPanel.SetActive(false);
        QuizCount = 1;
        DescriptionBox_2.SetActive(true);
        DescriptionText_2.text = "Angular momentum depends on the moment of inertia and angular velocity of a rotating body.";
       StartCoroutine( PlayAudioSequence2(1,2, "Click Next to learn more"));
       StartCoroutine(OnNext1());
        
    }

    int count = 0;

    public bool isHookActivity = true;
    public GameObject MainHeader;
    bool isClickaudio = false;
    public void HookActivity()
    {
        NextClickButtonOnHook1.gameObject.SetActive(true);
        if(count == 0){
        StopAllCoroutines();
        headPanel.SetActive(false);
      //  Hookanim.Play(hookAnimStateName, 0, 0f);
    Hookanim.Update(0f);
    Hookanim.enabled = true;

       
        count = 1;
        myCoroutine = StartCoroutine(PlayWelcomeAudio());}
        else if(count == 1){
       EnableMenuButton();
       
        }
    }
 public void HookActivity1()
    {
        StopAllCoroutines();
        headPanel.SetActive(false);
         if (Hookanim != null)
    {
       // Hookanim.Play(hookAnimStateName, 0, 0f);
       // Hookanim.Update(0f);
        Hookanim.enabled = false;
    }
   // isArmAnimRamping = false; 
          DescriptionBox_2.SetActive(true);
     // float remainder = currentAngle % 360f;

   
        DescriptionText_2.text = "When a person pulls their arms inward, their moment of inertia decreases, causing them to spin faster to conserve angular momentum.";
       StartCoroutine( PlayAudioSequence2(5,2, "Click Next to learn more"));

       StartCoroutine(OnNext1());
       Ykt_CameraMovement.Instance.ResetToDefault();
       
    }
    IEnumerator PlayWelcomeAudio()
    {
        
        yield return new WaitForSeconds(0.5f);
        DescriptionBox.SetActive(true);
       
        StartCoroutine( PlayAudioSequence2(3 ,4, "Click Next"));
        StartCoroutine(OnNext());
        
    }
    IEnumerator OnNext()
    {
        yield return new WaitForSeconds(3.5f);
        NextClickButtonOnHook.gameObject.SetActive(true);
        NextClickButtonOnHook.interactable = true;
    }
    
    public GameObject MainModel;
    public GameObject HookModel;
    public void EnableMenuButton()
    {
         StopAllCoroutines();
        headPanel.SetActive(false);
        MainHeader.SetActive(true);
        HookModel.SetActive(false);
        MainModel.SetActive(true);
       AudioManager_AMD.instance.Play(6);
        MenuButton.interactable = true;
        Ykt_CameraMovement.Instance.ResetToDefault();

    }
    IEnumerator WaitAndRun(System.Action action, float delay)
    {
        yield return new WaitForSeconds(delay);
        action();
    }
    #endregion

    #region AudioButton Handling
    public Sprite[] AudioSprites;
    public Button _audioButton;
    public Slider _audioSlider;
    bool isMute;
    public void OnClick_AudioButton()
    {
        if (isMute)
        {
            if (isHookActivity)
            {
               // StopCoroutine(myCoroutine);
               // WelcomeAudio();
            }
            _audioButton.GetComponent<Image>().sprite = AudioSprites[0];
            AudioManager_AMD.instance.Unmute();
            //if(AudioManager_AMD.instance.lastPlayedAudio>=0 && !isHookActivity)
                AudioManager_AMD.instance.Play(AudioManager_AMD.instance.audioIndex);
            _audioSlider.interactable = true;
            isMute = false;
          //  _audioButton.GetComponent<Hover>().enabled = true;
        }
        else
        {
            Mute();
        }
    }

    private void Mute()
    {
        _audioButton.GetComponent<Image>().sprite = AudioSprites[1];
        _audioSlider.interactable = false;
        AudioManager_AMD.instance.Mute();
        isMute = true;
        _audioButton.GetComponent<Hover>().enabled = false;
    }
    #endregion

    public void BoldMe(Button b)
    {
      //  b.transform.GetChild(0).GetComponent<TMP_Text>().fontStyle = FontStyles.Bold;
    }
    public void UnBoldMe(Button b)
    {
        b.transform.GetChild(0).GetComponent<TMP_Text>().fontStyle = FontStyles.Normal;
    }
    public void OnClick_HeadPanel(string txt)
    {
        headPanel.SetActive(true);
        headPanel.transform.GetChild(0).gameObject.GetComponent<TMPro.TMP_Text>().text = txt;
    }

    public GameObject LangDropdown;
    public GameObject LangPanel;
    public GameObject Arrow;
    public void OnClick_LangButton()
    {
        LangDropdown.SetActive(!LangDropdown.activeInHierarchy);
        LangPanel.SetActive(!LangPanel.activeInHierarchy);
        if (LangDropdown.activeInHierarchy)
        {
            Arrow.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 0));
        }
        else
        {
            Arrow.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 180));
        }
    }
    [Header("English Fonts")]
    public TMP_FontAsset EnglishRegular;
    public TMP_FontAsset EnglishBold;

    [Header("Hindi/Marathi Fonts")]
    public TMP_FontAsset DevanagariRegular;
    public TMP_FontAsset DevanagariBold;

    [Header("Gujarati Fonts")]
    public TMP_FontAsset GujaratiRegular;
    public TMP_FontAsset GujaratiBold;

    [Header("Telugu Fonts")]
    public TMP_FontAsset TeluguRegular;
    public TMP_FontAsset TeluguBold;

     [Header("Telugu Fonts")]
    public TMP_FontAsset OdiaRegular;
    public TMP_FontAsset OdiaBold;

    void GetFontsByLanguage(out TMP_FontAsset normalFont, out TMP_FontAsset boldFont)
    {
        string lang = LocalizationManager.instance.ActiveLanguage;

        switch (lang)
        {
            case "English":
                normalFont = EnglishRegular;
                boldFont = EnglishBold;
                break;

            case "Hindi":
            case "Marathi":
                normalFont = DevanagariRegular;
                boldFont = DevanagariBold;
                break;

            case "Gujarati":
                normalFont = GujaratiRegular;
                boldFont = GujaratiBold;
                break;

            case "Telugu":
                normalFont = TeluguRegular;
                boldFont = TeluguBold;
                break;

            case "Odia":
                normalFont = OdiaRegular;
                boldFont = OdiaBold;
                break;

            default:
                normalFont = EnglishRegular;
                boldFont = EnglishBold;
                break;
        }
    }


    public UnityEvent<bool> OnClickLabel;
   // public Button _quizButton;
     public Button _practiceButton;

    private Button currentSelectedButton;
    void UpdateButtonFonts(Button clickedButton)
    {
        GetFontsByLanguage(out TMP_FontAsset normalFont, out TMP_FontAsset boldFont);

        // Introduction always normal
        _introductionButton.transform.GetChild(0)
            .GetComponent<TMP_Text>().font = normalFont;

        if (clickedButton == _introductionButton)
        {
            currentSelectedButton = null;
            ResetAllButtonsVisual();
            return;
        }

        currentSelectedButton = clickedButton;

        Button[] selectableButtons =
        {
        _quizButton,
        _labelButton,
        _practiceButton,
        _activity1Button,
        //_dragAndDrop,
        //_observation,
        _summaryButton,
     _introductionButton,
    };

        // All normal first
        foreach (Button btn in selectableButtons)
        {
            btn.image.sprite = ButtonSprites[0];
            btn.transform.GetChild(0)
                .GetComponent<TMP_Text>().font = normalFont;
        }

        // Selected Bold
        if (currentSelectedButton != null)
        {
            currentSelectedButton.image.sprite = ButtonSprites[1];
            currentSelectedButton.transform.GetChild(0)
                .GetComponent<TMP_Text>().font = boldFont;
        }
    }


    void ResetAllButtonsVisual()
    {
        GetFontsByLanguage(out TMP_FontAsset normalFont, out _);

        Button[] allButtons =
        {
        _quizButton,
        _labelButton,
        _practiceButton,
        _activity1Button,
      //  _dragAndDrop,
       // _observation,
       _summaryButton,
     _introductionButton,
    };

        foreach (Button btn in allButtons)
        {
            btn.image.sprite = ButtonSprites[0];
            btn.transform.GetChild(0)
                .GetComponent<TMP_Text>().font = normalFont;
        }
    }


private void Update()
{

    if (textTabPanel.activeInHierarchy)
        {
            // If it was previously inactive, reset the ScrollView
            if (!wasPreviouslyActive)
            {
                ResetScrollView();
            }
            wasPreviouslyActive = true;
        }
        else
        {
            wasPreviouslyActive = false;
        }
    


}



    public void OnLanguageChanged()
    {
        UpdateButtonFonts(currentSelectedButton);
    }


   
}
