using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class KeyboardGenerator : MonoBehaviour
{
    [Header("Settings")]
    public Transform keysParent;       // The Grid to hold A-Z buttons
    public GameObject keyButtonPrefab; // Prefab for A-Z buttons
    public TMP_InputField targetInput; // The field to type into

    void Start()
    {
        GenerateKeys();
    }

    void GenerateKeys()
    {
        // Clear existing keys in the grid to prevent duplicates
        foreach (Transform child in keysParent)
        {
            Destroy(child.gameObject);
        }

        // Loop from 'A' to 'Z'
        for (char c = 'A'; c <= 'Z'; c++)
        {
            string letter = c.ToString();
            CreateKey(letter);
        }
    }

    void CreateKey(string letter)
    {
        GameObject newKey = Instantiate(keyButtonPrefab, keysParent);
        newKey.name = "Key_" + letter;

        TextMeshProUGUI buttonText = newKey.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null) buttonText.text = letter;

        Button btn = newKey.GetComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(() => TypeLetter(letter));
    }

    // --- TYPING FUNCTIONS ---

    public void TypeLetter(string letter)
    {
        if (targetInput != null)
        {
            targetInput.text += letter;
        }
    }

    // Connect this to your Space Bar button
    public void TypeSpace()
    {
        if (targetInput != null)
        {
            targetInput.text += " ";
        }
    }

    // Connect this to your Backspace button
    public void Backspace()
    {
        if (targetInput != null && targetInput.text.Length > 0)
        {
            targetInput.text = targetInput.text.Substring(0, targetInput.text.Length - 1);
        }
    }

    // Connect this to your Clear All button
    public void ClearAll()
    {
        if (targetInput != null)
        {
            targetInput.text = "";
        }
    }
}