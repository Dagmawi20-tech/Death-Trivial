using UnityEngine;

public class AnswerTrigger : MonoBehaviour
{
    public RiddleUI riddleUI;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerMovement>() != null)
        {
            riddleUI.ResolveAnswer();
        }
    }
}
