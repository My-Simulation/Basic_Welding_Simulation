using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Enum identifying all welding topics (Hook + 4 menu topics).
/// </summary>
public enum WeldingTopicType
{
    None,
    Hook,
    History,
    Types,
    Components,
    PPE
}

/// <summary>
/// A single step within a welding topic.
/// Each step maps to one "Continue" click transition.
/// </summary>
[System.Serializable]
public class TopicStep
{
    public string title;
    [TextArea(5, 20)]
    public string bodyText;
    /// <summary>
    /// Audio index to play via AudioManager_AMD.instance.Play(audioIndex).
    /// Set to 0 as placeholder until real clips are imported.
    /// Set to -1 to skip audio for this step.
    /// </summary>
    public int audioIndex = 0;
    public GameObject stepModel;
    public GameObject stepImage;
}

/// <summary>
/// ScriptableObject holding all step-by-step content for a single welding topic.
/// Create via Assets menu: Welding/Topic Data.
/// </summary>
[CreateAssetMenu(fileName = "NewWeldingTopic", menuName = "Welding/Topic Data")]
public class WeldingTopicData : ScriptableObject
{
    public WeldingTopicType topicType;
    public string topicDisplayName;
    public List<TopicStep> steps = new List<TopicStep>();
}
