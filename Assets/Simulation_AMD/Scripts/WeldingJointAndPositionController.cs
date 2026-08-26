using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controller for Component Tab interactive panels:
/// 1. Types of Joint (5 joint buttons, shared Play button, supports 1 or 2 welding animations e.g. T-Fillet Joint)
/// 2. Position of Welding (4 position buttons: 1G..4G, shared Play button, supports 1 or 2 welding animations)
/// 3. Heat Source (3 buttons: Arc, Flame, Resistance)
/// 
/// Updates selection button sprites to show active/selected state vs default state.
/// </summary>
public class WeldingJointAndPositionController : MonoBehaviour
{
    [System.Serializable]
    public class JointModelEntry
    {
        public string jointName;           // Butt Joint, Lap Joint, T-fillet Joint, Corner Joint, Edge Joint
        public Button selectionButton;
        public GameObject modelObject;     // Parent joint model

        [Header("Button Sprites (Optional Override)")]
        public Sprite defaultSprite;
        public Sprite selectedSprite;

        [Header("Primary Animation")]
        public GameObject weldingObject;   // Primary "welding" child GameObject with Animator attached
        public Animator modelAnimator;
        public string animationStateName = "Play";

        [Header("Secondary Animation (Optional - e.g. T-Fillet Joint)")]
        public GameObject weldingObject2;  // Secondary "welding" child GameObject for 2-weld joints
        public Animator modelAnimator2;
        public string animationStateName2 = "Play";
    }

    [System.Serializable]
    public class PositionModelEntry
    {
        public string positionName;        // 1G, 2G, 3G, 4G
        public Button selectionButton;
        public GameObject modelObject;     // Parent position model

        [Header("Button Sprites (Optional Override)")]
        public Sprite defaultSprite;
        public Sprite selectedSprite;

        [Header("Camera Config (Optional Override)")]
        public YatOrbitAngleConfig customAngleConfig;
        public Transform customTarget;

        [Header("Primary Animation")]
        public GameObject weldingObject;   // Primary "welding" child GameObject with Animator attached
        public Animator modelAnimator;
        public string animationStateName = "Play";

        [Header("Secondary Animation (Optional)")]
        public GameObject weldingObject2;  // Secondary "welding" child GameObject if needed
        public Animator modelAnimator2;
        public string animationStateName2 = "Play";
    }

    [System.Serializable]
    public class HeatSourceModelEntry
    {
        public string heatSourceName;      // Arc, Combustion Flame, Resistance
        public Button selectionButton;
        public GameObject modelObject;

        [Header("Button Sprites (Optional Override)")]
        public Sprite defaultSprite;
        public Sprite selectedSprite;
    }

    [Header("Global Selection Button Sprites")]
    public Sprite defaultButtonSprite;
    public Sprite selectedButtonSprite;

    [Header("Joint Types Setup")]
    public GameObject jointPanelRoot;
    public List<JointModelEntry> jointEntries = new List<JointModelEntry>();
    public Button jointPlayButton;
    public Button jointContinueButton;

    [Header("Welding Positions Setup")]
    public GameObject positionPanelRoot;
    public List<PositionModelEntry> positionEntries = new List<PositionModelEntry>();
    public Button positionPlayButton;
    public Button positionContinueButton;

    [Header("4G Position AngleConfig")]
    public YatOrbitAngleConfig position4GAngleConfig;
    public Transform position4GTargetObject;

    [Header("Heat Source Setup")]
    public GameObject heatSourcePanelRoot;
    public List<HeatSourceModelEntry> heatSourceEntries = new List<HeatSourceModelEntry>();

    private static WeldingJointAndPositionController _instance;
    public static WeldingJointAndPositionController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<WeldingJointAndPositionController>(true);
            }
            return _instance;
        }
        set => _instance = value;
    }

    private int selectedJointIndex = 0;
    private int selectedPositionIndex = 0;
    private int selectedHeatSourceIndex = 0;

    public bool IsJointPanelActive => jointPanelRoot != null && jointPanelRoot.activeInHierarchy;
    public bool IsPositionPanelActive => positionPanelRoot != null && positionPanelRoot.activeInHierarchy;
    public bool IsHeatSourcePanelActive => heatSourcePanelRoot != null && heatSourcePanelRoot.activeInHierarchy;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    private void Start()
    {
        // Wire Joint selection buttons
        for (int i = 0; i < jointEntries.Count; i++)
        {
            int index = i;
            if (jointEntries[i].selectionButton != null)
            {
                jointEntries[i].selectionButton.onClick.RemoveAllListeners();
                jointEntries[i].selectionButton.onClick.AddListener(() => SelectJoint(index));
            }
        }
        if (jointPlayButton != null)
        {
            jointPlayButton.onClick.RemoveAllListeners();
            jointPlayButton.onClick.AddListener(PlayJointAnimation);
        }
        if (jointContinueButton != null)
        {
            jointContinueButton.onClick.RemoveAllListeners();
            jointContinueButton.onClick.AddListener(() => {
                if (WeldingTopicController.Instance != null)
                    WeldingTopicController.Instance.OnContinueClicked();
            });
        }

        // Wire Position selection buttons
        for (int i = 0; i < positionEntries.Count; i++)
        {
            int index = i;
            if (positionEntries[i].selectionButton != null)
            {
                positionEntries[i].selectionButton.onClick.RemoveAllListeners();
                positionEntries[i].selectionButton.onClick.AddListener(() => SelectPosition(index));
            }
        }
        if (positionPlayButton != null)
        {
            positionPlayButton.onClick.RemoveAllListeners();
            positionPlayButton.onClick.AddListener(PlayPositionAnimation);
        }
        if (positionContinueButton != null)
        {
            positionContinueButton.onClick.RemoveAllListeners();
            positionContinueButton.onClick.AddListener(() => {
                if (WeldingTopicController.Instance != null)
                    WeldingTopicController.Instance.OnContinueClicked();
            });
        }

        // Wire Heat Source selection buttons
        for (int i = 0; i < heatSourceEntries.Count; i++)
        {
            int index = i;
            if (heatSourceEntries[i].selectionButton != null)
            {
                heatSourceEntries[i].selectionButton.onClick.RemoveAllListeners();
                heatSourceEntries[i].selectionButton.onClick.AddListener(() => SelectHeatSource(index));
            }
        }
    }

    #region Helper Methods

    private GameObject GetWeldingObject1(JointModelEntry entry)
    {
        if (entry == null) return null;
        if (entry.weldingObject != null) return entry.weldingObject;
        if (entry.modelAnimator != null) return entry.modelAnimator.gameObject;
        return null;
    }

    private GameObject GetWeldingObject2(JointModelEntry entry)
    {
        if (entry == null) return null;
        if (entry.weldingObject2 != null) return entry.weldingObject2;
        if (entry.modelAnimator2 != null) return entry.modelAnimator2.gameObject;
        return null;
    }

    private GameObject GetWeldingObject1(PositionModelEntry entry)
    {
        if (entry == null) return null;
        if (entry.weldingObject != null) return entry.weldingObject;
        if (entry.modelAnimator != null) return entry.modelAnimator.gameObject;
        return null;
    }

    private GameObject GetWeldingObject2(PositionModelEntry entry)
    {
        if (entry == null) return null;
        if (entry.weldingObject2 != null) return entry.weldingObject2;
        if (entry.modelAnimator2 != null) return entry.modelAnimator2.gameObject;
        return null;
    }

    private void UpdateButtonVisual(Button btn, bool isSelected, Sprite customDefault, Sprite customSelected)
    {
        if (btn == null) return;
        Image img = btn.image;
        if (img == null) img = btn.GetComponent<Image>();
        if (img == null) return;

        Sprite sel = (customSelected != null) ? customSelected : selectedButtonSprite;
        Sprite def = (customDefault != null) ? customDefault : defaultButtonSprite;

        if (isSelected && sel != null)
        {
            img.sprite = sel;
        }
        else if (!isSelected && def != null)
        {
            img.sprite = def;
        }
    }

    #endregion

    #region Joint Types Logic

    public void OpenJointPanel()
    {
        if (jointPanelRoot != null) jointPanelRoot.SetActive(true);
        if (WeldingTopicController.Instance != null && WeldingTopicController.Instance.defaultModel != null)
        {
            WeldingTopicController.Instance.defaultModel.SetActive(false);
        }
        SelectJoint(0); // Default to Butt Joint (index 0)
    }

    public void CloseJointPanel()
    {
        if (jointPanelRoot != null) jointPanelRoot.SetActive(false);
        ResetJointAnimation();
        HideAllJointModels();
    }

    public void SelectJoint(int index)
    {
        if (index < 0 || index >= jointEntries.Count) return;

        selectedJointIndex = index;

        for (int i = 0; i < jointEntries.Count; i++)
        {
            bool isSelected = (i == index);
            if (jointEntries[i].modelObject != null)
            {
                jointEntries[i].modelObject.SetActive(isSelected);
            }

            // Update button sprite for selected vs default
            UpdateButtonVisual(jointEntries[i].selectionButton, isSelected,
                               jointEntries[i].defaultSprite, jointEntries[i].selectedSprite);

            // Ensure all welding animator children are OFF before play button is clicked
            GameObject w1 = GetWeldingObject1(jointEntries[i]);
            if (w1 != null) w1.SetActive(false);

            GameObject w2 = GetWeldingObject2(jointEntries[i]);
            if (w2 != null) w2.SetActive(false);
        }

        // Automatic animation rewind to frame 0 when switching joints
        ResetJointAnimation();

        // Automatic camera reset on every joint selection
        ResetCamera();
    }

    private Coroutine jointAnimationCoroutine;
    private Coroutine positionAnimationCoroutine;

    public void PlayJointAnimation()
    {
        if (selectedJointIndex < 0 || selectedJointIndex >= jointEntries.Count) return;
        var entry = jointEntries[selectedJointIndex];

        if (jointAnimationCoroutine != null)
        {
            StopCoroutine(jointAnimationCoroutine);
            jointAnimationCoroutine = null;
        }

        jointAnimationCoroutine = StartCoroutine(PlaySequentialJointAnimationCoroutine(entry));
    }

    private IEnumerator PlaySequentialJointAnimationCoroutine(JointModelEntry entry)
    {
        GameObject w1 = GetWeldingObject1(entry);
        GameObject w2 = GetWeldingObject2(entry);

        // Turn off secondary animation object initially
        if (w2 != null) w2.SetActive(false);

        // Turn on and play primary animation
        if (w1 != null) w1.SetActive(true);

        float primaryDuration = 1.0f; // Default fallback

        if (entry.modelAnimator != null)
        {
            entry.modelAnimator.enabled = true;
            entry.modelAnimator.speed = 1f;
            entry.modelAnimator.Play(entry.animationStateName, 0, 0f);
            entry.modelAnimator.Update(0f);

            // Wait a frame so animator transitions into the state
            yield return null;

            AnimatorStateInfo stateInfo = entry.modelAnimator.GetCurrentAnimatorStateInfo(0);
            primaryDuration = stateInfo.length;

            // Wait for remaining duration of primary animation
            float elapsed = 0f;
            while (elapsed < primaryDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(primaryDuration);
        }

        // 2. Play Secondary Animation (if present, e.g. T-Fillet Joint second weld)
        if (w2 != null) w2.SetActive(true);

        if (entry.modelAnimator2 != null)
        {
            entry.modelAnimator2.enabled = true;
            entry.modelAnimator2.speed = 1f;
            string state2 = string.IsNullOrEmpty(entry.animationStateName2) ? entry.animationStateName : entry.animationStateName2;
            entry.modelAnimator2.Play(state2, 0, 0f);
            entry.modelAnimator2.Update(0f);
        }

        jointAnimationCoroutine = null;
    }

    public void ResetJointAnimation()
    {
        if (jointAnimationCoroutine != null)
        {
            StopCoroutine(jointAnimationCoroutine);
            jointAnimationCoroutine = null;
        }

        for (int i = 0; i < jointEntries.Count; i++)
        {
            var entry = jointEntries[i];

            // Primary
            GameObject w1 = GetWeldingObject1(entry);
            if (w1 != null) w1.SetActive(false);

            if (entry.modelAnimator != null)
            {
                entry.modelAnimator.Play(entry.animationStateName, 0, 0f);
                entry.modelAnimator.Update(0f);
                entry.modelAnimator.speed = 0f;
            }

            // Secondary
            GameObject w2 = GetWeldingObject2(entry);
            if (w2 != null) w2.SetActive(false);

            if (entry.modelAnimator2 != null)
            {
                string state2 = string.IsNullOrEmpty(entry.animationStateName2) ? entry.animationStateName : entry.animationStateName2;
                entry.modelAnimator2.Play(state2, 0, 0f);
                entry.modelAnimator2.Update(0f);
                entry.modelAnimator2.speed = 0f;
            }
        }
    }

    private void HideAllJointModels()
    {
        if (jointAnimationCoroutine != null)
        {
            StopCoroutine(jointAnimationCoroutine);
            jointAnimationCoroutine = null;
        }

        foreach (var entry in jointEntries)
        {
            if (entry.modelObject != null) entry.modelObject.SetActive(false);

            GameObject w1 = GetWeldingObject1(entry);
            if (w1 != null) w1.SetActive(false);

            GameObject w2 = GetWeldingObject2(entry);
            if (w2 != null) w2.SetActive(false);
        }
    }

    #endregion

    #region Welding Positions Logic

    public void OpenPositionPanel()
    {
        if (positionPanelRoot != null) positionPanelRoot.SetActive(true);
        if (WeldingTopicController.Instance != null && WeldingTopicController.Instance.defaultModel != null)
        {
            WeldingTopicController.Instance.defaultModel.SetActive(false);
        }
        SelectPosition(0); // Default to 1G
    }

    public void ClosePositionPanel()
    {
        if (positionPanelRoot != null) positionPanelRoot.SetActive(false);
        ResetPositionAnimation();
        HideAllPositionModels();
    }

    public void SelectPosition(int index)
    {
        if (index < 0 || index >= positionEntries.Count) return;

        selectedPositionIndex = index;

        for (int i = 0; i < positionEntries.Count; i++)
        {
            bool isSelected = (i == index);
            if (positionEntries[i].modelObject != null)
            {
                positionEntries[i].modelObject.SetActive(isSelected);
            }

            // Update button sprite for selected vs default
            UpdateButtonVisual(positionEntries[i].selectionButton, isSelected,
                               positionEntries[i].defaultSprite, positionEntries[i].selectedSprite);

            // Ensure all welding animator children are OFF before play button is clicked
            GameObject w1 = GetWeldingObject1(positionEntries[i]);
            if (w1 != null) w1.SetActive(false);

            GameObject w2 = GetWeldingObject2(positionEntries[i]);
            if (w2 != null) w2.SetActive(false);
        }

        // Automatic animation rewind to frame 0 when switching positions
        ResetPositionAnimation();

        // 1. Automatic camera reset to default for all positions
        ResetCamera();

        // 2. If 4G position is selected, apply custom 4G AngleConfig after reset
        var entry = positionEntries[index];
        bool is4G = (entry != null && !string.IsNullOrEmpty(entry.positionName) && entry.positionName.ToUpper().Contains("4G")) || index == 3;

        YatOrbitAngleConfig configToApply = null;
        Transform targetToApply = null;

        if (entry != null && entry.customAngleConfig != null)
        {
            configToApply = entry.customAngleConfig;
            targetToApply = entry.customTarget != null ? entry.customTarget : position4GTargetObject;
        }
        else if (is4G && position4GAngleConfig != null)
        {
            configToApply = position4GAngleConfig;
            targetToApply = position4GTargetObject;
        }

        if (configToApply != null && Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.SetNewAngleAndTarget(configToApply, targetToApply);
        }
    }

    public void PlayPositionAnimation()
    {
        if (selectedPositionIndex < 0 || selectedPositionIndex >= positionEntries.Count) return;
        var entry = positionEntries[selectedPositionIndex];

        if (positionAnimationCoroutine != null)
        {
            StopCoroutine(positionAnimationCoroutine);
            positionAnimationCoroutine = null;
        }

        positionAnimationCoroutine = StartCoroutine(PlaySequentialPositionAnimationCoroutine(entry));
    }

    private IEnumerator PlaySequentialPositionAnimationCoroutine(PositionModelEntry entry)
    {
        GameObject w1 = GetWeldingObject1(entry);
        GameObject w2 = GetWeldingObject2(entry);

        if (w2 != null) w2.SetActive(false);
        if (w1 != null) w1.SetActive(true);

        float primaryDuration = 1.0f;

        if (entry.modelAnimator != null)
        {
            entry.modelAnimator.enabled = true;
            entry.modelAnimator.speed = 1f;
            entry.modelAnimator.Play(entry.animationStateName, 0, 0f);
            entry.modelAnimator.Update(0f);

            yield return null;

            AnimatorStateInfo stateInfo = entry.modelAnimator.GetCurrentAnimatorStateInfo(0);
            primaryDuration = stateInfo.length;

            float elapsed = 0f;
            while (elapsed < primaryDuration)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(primaryDuration);
        }

        if (w2 != null) w2.SetActive(true);

        if (entry.modelAnimator2 != null)
        {
            entry.modelAnimator2.enabled = true;
            entry.modelAnimator2.speed = 1f;
            string state2 = string.IsNullOrEmpty(entry.animationStateName2) ? entry.animationStateName : entry.animationStateName2;
            entry.modelAnimator2.Play(state2, 0, 0f);
            entry.modelAnimator2.Update(0f);
        }

        positionAnimationCoroutine = null;
    }

    public void ResetPositionAnimation()
    {
        if (positionAnimationCoroutine != null)
        {
            StopCoroutine(positionAnimationCoroutine);
            positionAnimationCoroutine = null;
        }

        for (int i = 0; i < positionEntries.Count; i++)
        {
            var entry = positionEntries[i];

            // Primary
            GameObject w1 = GetWeldingObject1(entry);
            if (w1 != null) w1.SetActive(false);

            if (entry.modelAnimator != null)
            {
                entry.modelAnimator.Play(entry.animationStateName, 0, 0f);
                entry.modelAnimator.Update(0f);
                entry.modelAnimator.speed = 0f;
            }

            // Secondary
            GameObject w2 = GetWeldingObject2(entry);
            if (w2 != null) w2.SetActive(false);

            if (entry.modelAnimator2 != null)
            {
                string state2 = string.IsNullOrEmpty(entry.animationStateName2) ? entry.animationStateName : entry.animationStateName2;
                entry.modelAnimator2.Play(state2, 0, 0f);
                entry.modelAnimator2.Update(0f);
                entry.modelAnimator2.speed = 0f;
            }
        }
    }

    private void HideAllPositionModels()
    {
        if (positionAnimationCoroutine != null)
        {
            StopCoroutine(positionAnimationCoroutine);
            positionAnimationCoroutine = null;
        }

        foreach (var entry in positionEntries)
        {
            if (entry.modelObject != null) entry.modelObject.SetActive(false);

            GameObject w1 = GetWeldingObject1(entry);
            if (w1 != null) w1.SetActive(false);

            GameObject w2 = GetWeldingObject2(entry);
            if (w2 != null) w2.SetActive(false);
        }
    }

    #endregion

    #region Heat Source Logic

    public void OpenHeatSourcePanel()
    {
        if (heatSourcePanelRoot != null) heatSourcePanelRoot.SetActive(true);
        SelectHeatSource(0);
    }

    public void CloseHeatSourcePanel()
    {
        if (heatSourcePanelRoot != null) heatSourcePanelRoot.SetActive(false);
        HideAllHeatSourceModels();
    }

    public void SelectHeatSource(int index)
    {
        if (index < 0 || index >= heatSourceEntries.Count) return;

        selectedHeatSourceIndex = index;

        for (int i = 0; i < heatSourceEntries.Count; i++)
        {
            bool isSelected = (i == index);
            if (heatSourceEntries[i].modelObject != null)
            {
                heatSourceEntries[i].modelObject.SetActive(isSelected);
            }

            // Update button sprite for selected vs default
            UpdateButtonVisual(heatSourceEntries[i].selectionButton, isSelected,
                               heatSourceEntries[i].defaultSprite, heatSourceEntries[i].selectedSprite);
        }

        // Automatic camera reset on every heat source selection
        ResetCamera();
    }

    private void HideAllHeatSourceModels()
    {
        foreach (var entry in heatSourceEntries)
        {
            if (entry.modelObject != null) entry.modelObject.SetActive(false);
        }
    }

    #endregion

    #region Common Camera Reset

    /// <summary>
    /// Resets camera to default framing via Ykt_CameraMovement.Instance.ResetToDefault().
    /// </summary>
    public void ResetCamera()
    {
        if (Ykt_CameraMovement.Instance != null)
        {
            Ykt_CameraMovement.Instance.ResetToDefault();
        }
    }

    #endregion
}
