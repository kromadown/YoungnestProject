using System.Collections.Generic;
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

        [Header("Finances")] 
        [SerializeField, Min(0)] private int assessedLoss = 15000;
        [SerializeField, Min(0)] private int deductible = 1500;
        [SerializeField, Min(0)] private int depreciation;
        
        private VisualElement _insuranceScreen;
        private VisualElement _insuranceBadge;
        private VisualElement _claimContent;
        private VisualElement _summaryContent;

        private Button _uploadButton;
        private Button _confirmButton;
        
        private Label _statusLabel;
        private Label _assessedLossValue;
        private Label _deductibleValue;
        private Label _depreciationValue;
        private Label _compensationValue;

        private Toggle _photoRequirement;
        private Toggle _receiptRequirement;
        private Toggle _accidentRequirement;
        
        private int compensation => Mathf.Max(0, assessedLoss - deductible - depreciation);
        
        private enum InsuranceState
        {
            Idle,
            PendingUpload,
            Summary,
            Submitted
        }
        
        private InsuranceState _currentState = InsuranceState.Idle;
        public bool IsSubmitted => _currentState == InsuranceState.Submitted;

        private readonly HashSet<InsuranceRequirement> _completedRequirements = new();

        private bool AllRequirementsMet => 
            _completedRequirements.Contains(InsuranceRequirement.Photo) &&
            _completedRequirements.Contains(InsuranceRequirement.Receipt) &&
            _completedRequirements.Contains(InsuranceRequirement.AccidentDetails);

        private bool CanUpload => _currentState == InsuranceState.PendingUpload && AllRequirementsMet;

        #region Lifecycle

            private void OnEnable()
            {
                if (!TryAssignReferences())
                {
                    enabled = false;
                    return;
                }
                
                SubscribeEvents();
                CloseInsurance();
                RefreshUI();
            }

            private void OnDisable()
            {
                UnSubscribeEvents();
            }

        #endregion

        #region Initialization

            private bool TryAssignReferences()
            {
                AssignUIElements();
                    
                if (_insuranceScreen == null ||
                    _insuranceBadge == null ||
                    _uploadButton == null ||
                    _statusLabel == null ||
                    _photoRequirement == null ||
                    _receiptRequirement == null ||
                    _accidentRequirement == null ||
                    _claimContent == null ||
                    _summaryContent == null ||
                    _assessedLossValue == null ||
                    _deductibleValue == null ||
                    _compensationValue == null ||
                    _confirmButton == null)
                {
                    Debug.LogError("Insurance UI elements are missing.", this);
                    return false;
                }
                
                _photoRequirement.SetEnabled(false);
                _receiptRequirement.SetEnabled(false);
                _accidentRequirement.SetEnabled(false);
                    
                return true;
            }
                
            private void AssignUIElements()
            {
                var root = GetComponent<UIDocument>().rootVisualElement;
                
                _insuranceScreen = root.Q<VisualElement>("InsuranceScreen");
                _insuranceBadge = root.Q<VisualElement>("InsuranceBadge");
                _claimContent = root.Q<VisualElement>("InsuranceClaimContent");
                _summaryContent = root.Q<VisualElement>("InsuranceSummaryContent");
                
                _uploadButton = root.Q<Button>("InsuranceUploadButton");
                _confirmButton = root.Q<Button>("InsuranceConfirmButton");
                
                _statusLabel = root.Q<Label>("InsuranceStatus");
                _assessedLossValue = root.Q<Label>("AssessedLossValue");
                _deductibleValue = root.Q<Label>("DeductibleValue");
                _depreciationValue = root.Q<Label>("DepreciationValue");
                _compensationValue = root.Q<Label>("CompensationValue");
                
                _photoRequirement = root.Q<Toggle>("PhotoRequirement");
                _receiptRequirement = root.Q<Toggle>("ReceiptRequirement");
                _accidentRequirement = root.Q<Toggle>("AccidentRequirement");
            }

            private void SubscribeEvents()
            {
                if (_uploadButton != null)
                {
                    _uploadButton.clicked += UploadDetails;
                }
                
                if (_confirmButton != null)
                {
                    _confirmButton.clicked += ConfirmSummary;
                }
            }

            private void UnSubscribeEvents()
            {
                if (_uploadButton != null)
                {
                    _uploadButton.clicked -= UploadDetails;
                }
                
                if (_confirmButton != null)
                {
                    _confirmButton.clicked -= ConfirmSummary;
                }
            }

        #endregion
        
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
            if (_currentState != InsuranceState.Idle) return;
            
            _completedRequirements.Clear();
            _currentState = InsuranceState.PendingUpload;
            
            RefreshUI();
        }

        private void UploadDetails()
        {
            if (!CanUpload) return;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsPlaying) return;
            
            _currentState =  InsuranceState.Summary;
            
            RefreshUI();
        }

        public void CompleteRequirement(InsuranceRequirement requirement)
        {
            if (_currentState != InsuranceState.PendingUpload) return;
            
            _completedRequirements.Add(requirement);
            RefreshUI();
        }

        private void ConfirmSummary()
        {
            if (_currentState != InsuranceState.Summary) return;

            _currentState = InsuranceState.Submitted;
            
            RefreshUI();
        }

        #region Refreshers

            private void RefreshRequirements()
            {
                _photoRequirement.SetValueWithoutNotify(
                    _completedRequirements.Contains(InsuranceRequirement.Photo));
                
                _receiptRequirement.SetValueWithoutNotify(
                    _completedRequirements.Contains(InsuranceRequirement.Receipt));
                
                _accidentRequirement.SetValueWithoutNotify(
                    _completedRequirements.Contains(InsuranceRequirement.AccidentDetails));
            }

            private void RefreshUI()
            {
                var pending = 
                    _currentState == InsuranceState.PendingUpload || 
                    _currentState == InsuranceState.Summary;
                
                _insuranceBadge.style.display = pending ? DisplayStyle.Flex : DisplayStyle.None;
                
                _uploadButton.SetEnabled(CanUpload);
                RefreshRequirements();
                
                _uploadButton.text = IsSubmitted ? submittedButtonText : idleButtonText;

                _statusLabel.text = _currentState switch
                {
                    InsuranceState.Idle => idleStatusText,
                    InsuranceState.PendingUpload => pendingUploadStatusText,
                    InsuranceState.Submitted => submittedStatusText,
                    _ => string.Empty
                };
                
                RefreshScreen();
            }
            
            private void RefreshScreen()
            {
                var showSummary = _currentState == InsuranceState.Summary;
                
                _claimContent.style.display = showSummary ? DisplayStyle.None : DisplayStyle.Flex;
                _summaryContent.style.display = showSummary ? DisplayStyle.Flex : DisplayStyle.None;

                if (showSummary)
                {
                    RefreshSummary();
                }
            }
            
            private void RefreshSummary()
            {
                _assessedLossValue.text = $"{assessedLoss:N0} kr";
                _deductibleValue.text = $"{deductible:N0} kr";
                _depreciationValue.text = $"{depreciation:N0} kr";
                _compensationValue.text = $"{compensation:N0} kr";
            }

        #endregion
        
        [ContextMenu("Debug/Complete All Requirements")]
        private void DebugCompleteRequirements()
        {
            CompleteRequirement(InsuranceRequirement.Photo);
            CompleteRequirement(InsuranceRequirement.Receipt);
            CompleteRequirement(InsuranceRequirement.AccidentDetails);
        }
        
    }
}
