using TMPro;
using UnityEngine;

/// <summary>
/// POLISH (UI): shows the saved best score (PlayerPrefs "HighScore") on the main menu.
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class UiBestScore : MonoBehaviour
{
    public string format = "BEST  {0}";

    private void OnEnable()
    {
        GetComponent<TextMeshProUGUI>().text = string.Format(format, PlayerPrefs.GetInt("HighScore", 0));
    }
}
