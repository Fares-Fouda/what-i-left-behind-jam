using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Manages the Main Menu bottom-right Exotic Box developer modal and bottom-left Credits modal
    /// with Inspector-editable multi-line text bodies.
    /// </summary>
    public class MainMenuModals : MonoBehaviour
    {
        [Header("Corner Buttons")]
        [SerializeField] private Button developerLogoButton;
        [SerializeField] private Button creditsButton;

        [Header("Developer (Exotic Box) Modal")]
        [SerializeField] private GameObject developerModal;
        [SerializeField] private Button developerCloseButton;
        [SerializeField] private Button developerBackdropButton;
        [SerializeField] private TMP_Text developerBodyText;
        [SerializeField, TextArea(4, 10)] private string developerPopupBody =
            "Developed by:\nFares Fouda\nMohamed Waleed";

        [Header("Credits Modal")]
        [SerializeField] private GameObject creditsModal;
        [SerializeField] private Button creditsCloseButton;
        [SerializeField] private Button creditsBackdropButton;
        [SerializeField] private TMP_Text creditsBodyText;
        [SerializeField, TextArea(4, 10)] private string creditsPopupBody =
            "Sprites & Art:\n\u2022 Knight Sprite Inspiration \u2014 Mattz Art\n\u2022 Custom Dungeon Tilesets, UI & VFX\n\nMusic & Audio:\n\u2022 \"Falling Deeper\" \u2014 Rob Cawley\n\u2022 \"Sketchbook 2024-02-14\" \u2014 Abstraction (Tallbeard Studios)\n\u2022 Custom Retro Sound Effects";

        [Header("Coordination")]
        [SerializeField] private MainMenuController mainMenuController;

        public bool IsDeveloperModalOpen => developerModal != null && developerModal.activeSelf;
        public bool IsCreditsModalOpen => creditsModal != null && creditsModal.activeSelf;

        private void Start()
        {
            if (mainMenuController == null)
            {
                mainMenuController = FindAnyObjectByType<MainMenuController>();
            }

            SyncBodyText();
            CloseModals();

            if (developerLogoButton != null)
            {
                developerLogoButton.onClick.RemoveAllListeners();
                developerLogoButton.onClick.AddListener(OpenDeveloperModal);
            }

            if (creditsButton != null)
            {
                creditsButton.onClick.RemoveAllListeners();
                creditsButton.onClick.AddListener(OpenCreditsModal);
            }

            if (developerCloseButton != null)
            {
                developerCloseButton.onClick.RemoveAllListeners();
                developerCloseButton.onClick.AddListener(CloseModals);
            }

            if (developerBackdropButton != null)
            {
                developerBackdropButton.onClick.RemoveAllListeners();
                developerBackdropButton.onClick.AddListener(CloseModals);
            }

            if (creditsCloseButton != null)
            {
                creditsCloseButton.onClick.RemoveAllListeners();
                creditsCloseButton.onClick.AddListener(CloseModals);
            }

            if (creditsBackdropButton != null)
            {
                creditsBackdropButton.onClick.RemoveAllListeners();
                creditsBackdropButton.onClick.AddListener(CloseModals);
            }
        }

        private void OnValidate()
        {
            SyncBodyText();
        }

        public void OpenDeveloperModal()
        {
            if (mainMenuController != null)
            {
                mainMenuController.ClosePopups();
            }

            if (creditsModal != null)
            {
                creditsModal.SetActive(false);
            }

            SyncBodyText();
            if (developerModal != null)
            {
                bool open = !developerModal.activeSelf;
                developerModal.SetActive(open);
                if (open && developerCloseButton != null)
                {
                    GameInput.SelectUIObject(developerCloseButton.gameObject);
                }
                else if (mainMenuController != null)
                {
                    mainMenuController.SelectDefaultButton();
                }
            }
        }

        public void OpenCreditsModal()
        {
            if (mainMenuController != null)
            {
                mainMenuController.ClosePopups();
            }

            if (developerModal != null)
            {
                developerModal.SetActive(false);
            }

            SyncBodyText();
            if (creditsModal != null)
            {
                bool open = !creditsModal.activeSelf;
                creditsModal.SetActive(open);
                if (open && creditsCloseButton != null)
                {
                    GameInput.SelectUIObject(creditsCloseButton.gameObject);
                }
                else if (mainMenuController != null)
                {
                    mainMenuController.SelectDefaultButton();
                }
            }
        }

        public void CloseModals()
        {
            if (developerModal != null)
            {
                developerModal.SetActive(false);
            }

            if (creditsModal != null)
            {
                creditsModal.SetActive(false);
            }

            if (mainMenuController != null)
            {
                mainMenuController.SelectDefaultButton();
            }
        }

        private void SyncBodyText()
        {
            if (developerBodyText != null)
            {
                developerBodyText.text = developerPopupBody;
            }

            if (creditsBodyText != null)
            {
                creditsBodyText.text = creditsPopupBody;
            }
        }
    }
}
