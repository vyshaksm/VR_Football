using UnityEngine;
using UnityEngine.Video;

[CreateAssetMenu(menuName = "Training/ExerciseData")]
public class ExerciseData : ScriptableObject
{
    public string id; // unique id
    public string questionText;
    public VideoClip[] videoClips; // length 4 expected
    public int correctIndex; // 0..3
    public GameObject animationPrefab; // animation to play if correct
    public GameObject wrongAnimationPrefab; // optional
    public float timeLimit = 10f; // seconds
    public int basePoints = 100; // points if instant
}