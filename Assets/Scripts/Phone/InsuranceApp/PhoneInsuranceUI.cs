using Dialogue;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phone.InsuranceApp
{
    [RequireComponent(typeof(UIDocument))]
    public class PhoneInsuranceUI : MonoBehaviour
    {
        [Header("Button text")] 
        [SerializeField] private string idleButtonText = "Upload details";
        [SerializeField] private string submittedButtonText = "Submitted";
        
        [Header("Status text")]
        [SerializeField] private string idleStatusText = "No details requested";
        [SerializeField] private string pendingUploadStatusText = "Details required";
        [SerializeField] private string submittedStatusText = "Details submitted";
        
        private VisualElement _insuranceScreen;
        private VisualElement _insuranceBadge;

        private Button _uploadButton;
        
        private Label _statusLabel;
        
        private enum InsuranceState
        {
            Idle,
            PendingUpload,
            Submitted
        }
        
        private InsuranceState _currentState = InsuranceState.Idle;
        public bool IsSubmitted => _currentState == InsuranceState.Submitted;

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            
            _insuranceScreen = root.Q<VisualElement>("InsuranceScreen");
            _insuranceBadge = root.Q<VisualElement>("InsuranceBadge");
            
            _uploadButton = root.Q<Button>("InsuranceUploadButton");
            
            _statusLabel = root.Q<Label>("InsuranceStatus");

            if (_insuranceScreen == null ||
                _insuranceBadge == null ||
                _uploadButton == null ||
                _statusLabel == null)
            {
                Debug.LogError("Insurance UI elements are missing.", this);
                enabled = false;
                return;
            }

            _uploadButton.clicked += UploadDetails;

            CloseInsurance();
            RefreshUI();
        }

        private void OnDisable()
        {
            if (_uploadButton != null)
            {
                _uploadButton.clicked -= UploadDetails;
            }
        }

        public void OpenInsurance()
        {
            _insuranceScreen.style.display = DisplayStyle.Flex;
        }
        
        public void CloseInsurance()
        {
            _insuranceScreen.style.display = DisplayStyle.None;
        }
        
        public void RequestUpload()
        {
            _currentState = InsuranceState.PendingUpload;
            
            RefreshUI();
        }

        private void UploadDetails()
        {
            if (_currentState != InsuranceState.PendingUpload) return;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsPlaying) return;
            
            _currentState =  InsuranceState.Submitted;
            
            RefreshUI();
        }

        private void RefreshUI()
        {
            var pending = _currentState == InsuranceState.PendingUpload;
            
            _insuranceBadge.style.display = pending ? DisplayStyle.Flex : DisplayStyle.None;
            
            _uploadButton.SetEnabled(pending);
            _uploadButton.text = IsSubmitted ? submittedButtonText : idleButtonText;

            _statusLabel.text = _currentState switch
            {
                InsuranceState.Idle => idleStatusText,
                InsuranceState.PendingUpload => pendingUploadStatusText,
                InsuranceState.Submitted => submittedStatusText,
                _ => string.Empty
            };
        }
    }
}
