
using System;
using UnityEngine;

[Serializable]
public class RiddleData
{
    [Header("Riddle Information")]
    public string levelName;

    [TextArea(2, 4)]
    public string question;

    [Header("Four Possible Answers")]
    public string[] answers = new string[4];

    [Range(0, 3)]
    public int correctAnswerIndex;

    [Header("Clue")]
    [TextArea(2, 4)]
    public string clue;
}
