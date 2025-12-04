using UnityEngine;
using TMPro;

public class KeyboardManager : MonoBehaviour
{
    public static KeyboardManager Instance;

    // A public property to hold the currently selected input field.
    public TMP_InputField ActiveInputField { get; private set; }

    [SerializeField] GameObject virtualKeyboard; // Reference to your Keyboard GameObject

    private void Awake()
    {
        // Use Awake for singleton pattern to ensure it's set before Start methods of other scripts.
        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // Uncomment if you need it across scenes.
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Initialize the keyboard state
        HideKeyboard();
    }

    // New method to set the active input field when a UI input field is clicked.
    public void SelectInputField(TMP_InputField inputField)
    {
        ActiveInputField = inputField;
        ShowKeyboard();
    }

    // Helper methods to control the keyboard visibility
    public void ShowKeyboard()
    {
        if (virtualKeyboard != null)
        {
            virtualKeyboard.SetActive(true);
        }
    }

    public void HideKeyboard()
    {
        if (virtualKeyboard != null)
        {
            virtualKeyboard.SetActive(false);
            ActiveInputField = null; // Deselect the field when the keyboard hides
        }
    }

    public void DeleteLetter()
    {
        // Operate on the active input field
        if (ActiveInputField != null && ActiveInputField.text.Length != 0)
        {
            ActiveInputField.text = ActiveInputField.text.Remove(ActiveInputField.text.Length - 1, 1);
            // Manually set the caret position to the end of the updated text
            ActiveInputField.caretPosition = ActiveInputField.text.Length;
        }
    }

    public void AddLetter(string letter)
    {
        // Operate on the active input field
        if (ActiveInputField != null)
        {
            // Inserts the letter at the current caret position, allowing the user to type in the middle of text.
            ActiveInputField.text = ActiveInputField.text.Insert(ActiveInputField.caretPosition, letter);
            // Move the caret one position to the right after insertion.
            ActiveInputField.caretPosition++;
        }
    }

    public void SubmitWord()
    {
        if (ActiveInputField != null)
        {
            // For now, let's just log the submission and hide the keyboard.
            Debug.Log("Text submitted successfully: " + ActiveInputField.text);
            HideKeyboard();
        }
    }
}