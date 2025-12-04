// PlayerListManager.cs (Simplified Color Logic)
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq; // Needed for OrderPlayersBySelection

public class PlayerListManager : MonoBehaviour
{
    public static PlayerListManager Instance { get; private set; }

    [Header("UI References")]
    public TMP_InputField nameInputField;
    public Transform playerButtonParent; // Content GameObject of the ScrollView

    [Header("Prefab & Colors")]
    public GameObject playerButtonPrefab;
    public Color selectedColor = new Color32(0, 180, 0, 255); // Green
    public Color normalColor = new Color32(255, 255, 255, 255); // White/Default

    // Key Reference: Holds the Image component of the currently green button.
    private Image currentSelectedImage = null;

    void Awake()
    {
        Instance = this;
    }

    public void RefreshPlayerList()
    {
        // 1. Clear old buttons and the stored image reference
        foreach (Transform child in playerButtonParent)
        {
            Destroy(child.gameObject);
        }
        // NOTE: We DO NOT clear currentSelectedImage here. It must be cleared 
        // because the associated GameObject is destroyed, but we don't need 
        // to worry about setting its color back to normal since it's gone.
        currentSelectedImage = null;

        // 2. Order the player list to put the CurrentPlayer first
        List<PlayerData> orderedPlayers = OrderPlayersBySelection(VRGameManager.Instance.AllPlayers, VRGameManager.Instance.CurrentPlayer);

        // 3. Create new buttons
        foreach (PlayerData player in orderedPlayers)
        {
            CreatePlayerButton(player);
        }
    }

    /// <summary>
    /// Orders the player list to place the currently selected player at the top.
    /// </summary>
    private List<PlayerData> OrderPlayersBySelection(List<PlayerData> players, PlayerData currentPlayer)
    {
        if (currentPlayer == null)
        {
            return new List<PlayerData>(players);
        }

        // Use LINQ for clean ordering: CurrentPlayer first, then all others
        List<PlayerData> sortedList = players
            .OrderByDescending(p => p.Name == currentPlayer.Name)
            .ToList();

        return sortedList;
    }

    private void CreatePlayerButton(PlayerData player)
    {
        GameObject buttonGO = Instantiate(playerButtonPrefab, playerButtonParent);

        // Get components
        Button selectButton = buttonGO.GetComponent<Button>();
        Image buttonImage = buttonGO.GetComponent<Image>();
        TMP_Text buttonText = buttonGO.GetComponentInChildren<TMP_Text>();

        // Setup Text
        if (buttonText != null)
        {
            buttonText.text = player.Name;
        }

        // Setup Select Button Action
        if (selectButton != null)
        {
            selectButton.onClick.AddListener(() => OnPlayerSelected(player, buttonImage));
        }

        // Setup Delete Button (unchanged)
        Button deleteButton = buttonGO.transform.Find("DeleteButton")?.GetComponent<Button>();
        if (deleteButton != null)
        {
            deleteButton.onClick.AddListener(() => VRGameManager.Instance.DeletePlayer(player.Name));
        }

        // ? NEW: Set color based on selection state immediately upon creation
        if (buttonImage != null)
        {
            if (VRGameManager.Instance.CurrentPlayer != null &&
                VRGameManager.Instance.CurrentPlayer.Name == player.Name)
            {
                buttonImage.color = selectedColor;
                // ? Important: Store this image reference since it's the currently active one
                currentSelectedImage = buttonImage;
            }
            else
            {
                buttonImage.color = normalColor;
            }
        }
    }

    /// <summary>
    /// Handles the click action of a player button, deselecting the old button and selecting the new one.
    /// </summary>
    private void OnPlayerSelected(PlayerData player, Image buttonImage)
    {
        // ? FIX: 1. Deselect the previously selected button's image.
        if (currentSelectedImage != null)
        {
            currentSelectedImage.color = normalColor;
        }

        // 2. Select the new player in the Game Manager (this transitions the panel)
        // This MUST be done before setting colors for persistence purposes, but the transition 
        // to StartPanel happens immediately, so the visual change below is fast but temporary.
        VRGameManager.Instance.SetCurrentPlayer(player);

        // 3. Highlight the current button
        buttonImage.color = selectedColor;

        // 4. Update the stored reference to the NEW image
        currentSelectedImage = buttonImage;
    }

    // ? NOTE: The HighlightButton method is now completely REMOVED.

    // ... (OnAddPlayerButtonClicked method remains the same) ...
    public void OnAddPlayerButtonClicked()
    {
        string rawPlayerName = nameInputField.text;
        string trimmedPlayerName = rawPlayerName.Trim();

        // Validation checks
        if (string.IsNullOrEmpty(trimmedPlayerName))
        {
            FeedbackUI.Instance?.ShowWarning("Please enter a player name.");
            return;
        }

        if (rawPlayerName != trimmedPlayerName)
        {
            FeedbackUI.Instance?.ShowWarning("Please remove the extra space from the beginning or end of the name.");
            return;
        }

        PlayerData existingPlayer = VRGameManager.Instance.GetPlayerByName(trimmedPlayerName);

        if (existingPlayer != null)
        {
            FeedbackUI.Instance?.ShowWarning($"Name '{trimmedPlayerName}' already exists. Select or choose another name.");
            return;
        }
        else
        {
            VRGameManager.Instance.AddNewPlayer(trimmedPlayerName);
        }

        nameInputField.text = "";
    }
}