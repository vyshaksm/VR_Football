using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq; // Needed for 'Any' (Check for duplicates)

public class LoginManager : MonoBehaviour
{
    [Header("UI Inputs")]
    public TMP_InputField nameInputField;
    public Button createButton;
    public Transform playerListContent;
    public GameObject playerButtonPrefab;

    [Header("Panel Navigation")]
    public GameObject loginPanel;
    public GameObject mainMenuPanel;

    private Color selectedColor = new Color(0.6f, 1f, 0.6f, 1f); // Light Green
    private Color defaultColor = Color.white;

    void Start()
    {
        if (createButton != null)
        {
            createButton.onClick.RemoveAllListeners();
            createButton.onClick.AddListener(OnCreateClicked);
            createButton.interactable = true;
        }

        RefreshPlayerList();
    }

    void OnCreateClicked()
    {
        // Get raw input to check for spaces specifically
        string rawName = nameInputField.text;
        string cleanName = rawName.Trim();

        // 1. CHECK: Empty Input
        if (string.IsNullOrEmpty(cleanName))
        {
            ShowWarning("Type a name to add!");
            return;
        }

        // 2. CHECK: Trailing Spaces (User Requirement)
        // If the raw text length is different from trimmed, they added spaces.
        if (rawName.EndsWith(" "))
        {
            ShowWarning("Remove space after the name!");
            return;
        }

        // 3. CHECK: Duplicate Name
        List<PlayerProfile> existingProfiles = DataPersistence.Instance.GetAllProfiles();
        if (existingProfiles.Any(p => p.playerName == cleanName))
        {
            ShowWarning($"'{cleanName}' already exists!");
            return;
        }

        // --- IF ALL CHECKS PASS ---

        // 4. Create Player
        DataPersistence.Instance.CreatePlayer(cleanName);

        // 5. Refresh List (to set colors internally)
        RefreshPlayerList();

        // 6. Clear Input
        nameInputField.text = "";

        // 7. Show Success & Move to Main Panel immediately
        ShowWarning("Player Added!"); // Optional, might flash briefly before panel closes
        ProceedToMainMenu();
    }

    void OnPlayerSelected(string playerId)
    {
        DataPersistence.Instance.SelectPlayer(playerId);
        RefreshPlayerList();
        ProceedToMainMenu();
    }

    void ProceedToMainMenu()
    {
        if (loginPanel != null) loginPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }

    public void RefreshPlayerList()
    {
        foreach (Transform child in playerListContent) Destroy(child.gameObject);

        List<PlayerProfile> profiles = DataPersistence.Instance.GetAllProfiles();
        string activeId = DataPersistence.Instance.ActivePlayer?.id;

        foreach (var profile in profiles)
        {
            GameObject btnObj = Instantiate(playerButtonPrefab, playerListContent);

            TextMeshProUGUI label = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = $"{profile.playerName}";

            // Color Logic
            Image btnImage = btnObj.GetComponent<Image>();
            if (btnImage != null)
            {
                if (!string.IsNullOrEmpty(activeId) && profile.id == activeId)
                    btnImage.color = selectedColor;
                else
                    btnImage.color = defaultColor;
            }

            Button btn = btnObj.GetComponent<Button>();
            string capturedId = profile.id;
            btn.onClick.AddListener(() => OnPlayerSelected(capturedId));
        }
    }

    // Helper to safely call FeedbackUI
    void ShowWarning(string msg)
    {
        if (FeedbackUI.Instance != null)
            FeedbackUI.Instance.ShowWarning(msg);
        else
            Debug.LogWarning($"[LoginManager Warning]: {msg}");
    }
}