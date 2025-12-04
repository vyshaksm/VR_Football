using UnityEngine;
using UnityEngine.Video;
using System;

[CreateAssetMenu(menuName = "Training/ExerciseData")]
public class ExerciseData : ScriptableObject
{
    [Header("Basic")]
    public string id;
    [TextArea]
    public string questionText;
    public AudioClip questionVoiceClip;

    [Header("Video Options")]
    public VideoClip[] videoClips;          // n video clips (options)
    public int correctIndex = 0;            // index of correct clip (0..n-1)

    [Header("Scoring")]
    public float timeLimit = 10f;
    public int basePoints = 100;

    [Header("Per-clip Animation Prefabs")]
    [Tooltip("One animation prefab per video clip. Each prefab should contain an Animator (with clips) or an Animation component.")]
    public GameObject[] clipAnimationPrefabs; // length should match videoClips length

    // Safety helpers
    public int ClipCount => videoClips != null ? videoClips.Length : 0;

    public GameObject GetPrefabForClip(int index)
    {
        if (clipAnimationPrefabs == null) return null;
        if (index < 0 || index >= clipAnimationPrefabs.Length) return null;
        return clipAnimationPrefabs[index];
    }
}
