using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class LoginManager : MonoBehaviour
{
    [Header("UI Inputs")]
    public TMP_InputField nameInputField;
    public Button createButton;
    public Transform playerListContent;
    public GameObject playerButtonPrefab; // Must contain a child button named "DeleteButton"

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
        string rawName = nameInputField.text;
        string cleanName = rawName.Trim();

        // VALIDATION CHECKS
        if (string.IsNullOrEmpty(cleanName))
        {
            ShowWarning("Type a name to add!");
            return;
        }

        if (rawName.EndsWith(" "))
        {
            ShowWarning("Remove space after the name!");
            return;
        }

        List<PlayerProfile> existingProfiles = DataPersistence.Instance.GetAllProfiles();
        if (existingProfiles.Any(p => p.playerName == cleanName))
        {
            ShowWarning($"'{cleanName}' already exists!");
            return;
        }

        // CREATE
        DataPersistence.Instance.CreatePlayer(cleanName);

        // REFRESH & NAVIGATE
        RefreshPlayerList();
        nameInputField.text = "";

        ShowWarning("Player Added!");
        ProceedToMainMenu();
    }

    void OnDeleteClicked(string playerId)
    {
        DataPersistence.Instance.DeletePlayer(playerId);
        RefreshPlayerList();
        ShowWarning("Player Deleted.");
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
        // Clear old list
        foreach (Transform child in playerListContent) Destroy(child.gameObject);

        List<PlayerProfile> profiles = DataPersistence.Instance.GetAllProfiles();
        string activeId = DataPersistence.Instance.ActivePlayer?.id;

        foreach (var profile in profiles)
        {
            GameObject btnObj = Instantiate(playerButtonPrefab, playerListContent);

            // 1. Set Name Text
            TextMeshProUGUI label = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = $"{profile.playerName} (Score: {profile.totalScore})";

            // 2. Set Green/White Color
            Image btnImage = btnObj.GetComponent<Image>();
            if (btnImage != null)
            {
                btnImage.color = (activeId == profile.id) ? selectedColor : defaultColor;
            }

            // 3. Main Click (Login)
            Button mainBtn = btnObj.GetComponent<Button>();
            string capturedId = profile.id;
            mainBtn.onClick.AddListener(() => OnPlayerSelected(capturedId));

            // 4. Delete Button Logic
            Transform deleteTransform = btnObj.transform.Find("DeleteButton");
            if (deleteTransform != null)
            {
                Button deleteBtn = deleteTransform.GetComponent<Button>();
                if (deleteBtn != null)
                {
                    deleteBtn.onClick.RemoveAllListeners();
                    deleteBtn.onClick.AddListener(() => OnDeleteClicked(capturedId));
                }
            }
        }
    }

    void ShowWarning(string msg)
    {
        if (FeedbackUI.Instance != null) FeedbackUI.Instance.ShowWarning(msg);
        else Debug.LogWarning($"[LoginManager]: {msg}");
    }
}