using TMPro;
using UnityEngine;

public class AcornCounter : MonoBehaviour
{
    [SerializeField] private TMP_Text countText;

    public void ShowCount(int remaining)
    {
        countText.text = $"× {remaining}";
    }
}