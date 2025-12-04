using UnityEngine;

[CreateAssetMenu(menuName = "Training/LessonData")]
public class LessonData : ScriptableObject
{
    public string lessonName;
    public ExerciseData[] exercises; // length 4 expected
}