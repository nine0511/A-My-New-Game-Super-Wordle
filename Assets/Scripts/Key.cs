using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Image))]
public class Key : MonoBehaviour
{
    private Image image;
    private TextMeshProUGUI text;

    public Image Background => image;

    private void Awake()
    {
        image = GetComponent<Image>();
        text = GetComponentInChildren<TextMeshProUGUI>();
    }

    public char GetLetter()
    {
        return text.text.ToLower()[0];
    }
}