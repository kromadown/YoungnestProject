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
        [SerializeField] private string confirmButtonText = "Nailed it";
        [SerializeField] private string incompleteEvidenceButtonText = "You will need to wait and " + 
                                                                       "you will not receive full "+ 
                                                                       "compensation.";
        
        [Header("Status text")]
        [SerializeField] private string idleStatusText = "No details requested";
        [SerializeField] private string pendingUploadStatusText = "Details required";
        [SerializeField] private string submittedStatusText = "Details submitted";

        [Header("Finances")] 
        [SerializeField, Min(0)] private int assessedLoss = 15000;
        [SerializeField, Min(0)] private int deductible = 1500;
        [SerializeField, Min(0)] private int depreciation;
        
        private int? _claimPayout;
        private int _fullClaimPayout;
        
        private VisualElement _insuranceScreen;
        private VisualElement _insuranceBadge;
        private VisualElement _claimContent;
        private VisualElement _summaryContent;
        private VisualElement _depreciationRow;

        private Button _uploadButton;
        private Button _confirmButton;
        
        private Label _statusLabel;
        private Label _assessedLossLabel;
        private Label _assessedLossValue;
        private Label _deductibleLabel;
        private Label _deductibleValue;
        private Label _depreciationValue;
        private Label _compensationValue;

        private Toggle _photoRequirement;
        private Toggle _receiptRequirement;
        private Toggle _accidentRequirement;
        
        private bool _hasEvidence = true;
        
        private enum ClaimType
        {
            Accident, 
            Theft
        }
        
        private ClaimType _claimType;
        
        private int Compensation => _claimPayout ?? Mathf.Max(0, assessedLoss - deductible - depreciation);
        
        private enum InsuranceState
        {
            Idle,
            PendingUpload,
            Summary,
            Submitted
        }
        
        private InsuranceState _currentState = InsuranceState.Idle;
        public bool IsSubmitted => _currentState == InsuranceState.Submitted;
        public bool IsUploaded => _currentState is InsuranceState.Summary or InsuranceState.Submitted;

        private bool AllRequirementsMet =>
            _accidentRequirement.value &&
            (!_hasEvidence || 
             (_photoRequirement.value && 
              _receiptRequirement.value));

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
                UnsubscribeEvents();
            }

        #endregion

        #region Initialization

            private bool TryAssignReferences()
            {
                AssignUIElements();
                    
                return TryValidateElements(
                    _insuranceScreen,
                    _insuranceBadge,
                    _claimContent,
                    _summaryContent,
                    _depreciationRow,
                    _uploadButton,
                    _confirmButton,
                    _statusLabel,
                    _assessedLossLabel,
                    _assessedLossValue,
                    _deductibleLabel,
                    _deductibleValue,
                    _depreciationValue,
                    _compensationValue,
                    _photoRequirement,
                    _receiptRequirement,
                    _accidentRequirement
                );
            }

            private bool TryValidateElements(params VisualElement[] elements)
            {
                foreach (var element in elements)
                {
                    if (element != null) continue;
                    
                    Debug.LogError("Insurance UI elements are missing.", this);
                    return false;
                }

                return true;
            }
            
            private void AssignUIElements()
            {
                var root = GetComponent<UIDocument>().rootVisualElement;
                
                _insuranceScreen = root.Q<VisualElement>("InsuranceScreen");
                _insuranceBadge = root.Q<VisualElement>("InsuranceBadge");
                _claimContent = root.Q<VisualElement>("InsuranceClaimContent");
                _summaryContent = root.Q<VisualElement>("InsuranceSummaryContent");
                _depreciationRow = root.Q<VisualElement>("DepreciationRow");
                
                _uploadButton = root.Q<Button>("InsuranceUploadButton");
                _confirmButton = root.Q<Button>("InsuranceConfirmButton");
                
                _statusLabel = root.Q<Label>("InsuranceStatus");
                _assessedLossLabel = root.Q<Label>("AssessedLossLabel");
                _assessedLossValue = root.Q<Label>("AssessedLossValue");
                _deductibleLabel = root.Q<Label>("DeductibleLabel");
                _deductibleValue = root.Q<Label>("DeductibleValue");
                _depreciationValue = root.Q<Label>("DepreciationValue");
                _compensationValue = root.Q<Label>("CompensationValue");
                
                _photoRequirement = root.Q<Toggle>("PhotoRequirement");
                _receiptRequirement = root.Q<Toggle>("ReceiptRequirement");
                _accidentRequirement = root.Q<Toggle>("AccidentRequirement");
            }

            private void SubscribeEvents()
            {
                _uploadButton.clicked += UploadDetails;
                _confirmButton.clicked += ConfirmSummary;

                _photoRequirement.RegisterValueChangedCallback(OnRequirementChanged);
                _receiptRequirement.RegisterValueChangedCallback(OnRequirementChanged);
                _accidentRequirement.RegisterValueChangedCallback(OnRequirementChanged);
            }

            private void UnsubscribeEvents()
            {
                if (_uploadButton != null)
                {
                    _uploadButton.clicked -= UploadDetails;
                }
                
                if (_confirmButton != null)
                {
                    _confirmButton.clicked -= ConfirmSummary;
                }
                
                _photoRequirement?.UnregisterValueChangedCallback(OnRequirementChanged);
                _receiptRequirement?.UnregisterValueChangedCallback(OnRequirementChanged);
                _accidentRequirement?.UnregisterValueChangedCallback(OnRequirementChanged);
            }

        #endregion

        private void OnRequirementChanged(ChangeEvent<bool> evt)
        {
            _uploadButton.SetEnabled(CanUpload);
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
            BeginUpload(ClaimType.Accident, true);
        }

        public void RequestTheftClaim(bool hasEvidence, int payout, int fullPayout)
        {
            BeginUpload(ClaimType.Theft, hasEvidence, payout, fullPayout);
        }

        private void BeginUpload(
            ClaimType claimType, 
            bool hasEvidence, 
            int? payout = null, 
            int fullPayout = 0)
        {
            if (_currentState is InsuranceState.PendingUpload or InsuranceState.Summary) return;

            _claimType = claimType;
            _hasEvidence = hasEvidence;
            _claimPayout = payout;
            _fullClaimPayout = fullPayout;
            
            ResetChecklist();
            SetState(InsuranceState.PendingUpload);
        }

        private void UploadDetails()
        {
            if (!CanUpload) return;
            if (DialogueManager.Instance != null && DialogueManager.Instance.IsPlaying) return;
            
            SetState(InsuranceState.Summary);
        }

        private void ConfirmSummary()
        {
            if (_currentState != InsuranceState.Summary) return;
            
            SetState(InsuranceState.Submitted);
        }
        
        private void SetState(InsuranceState state)
        {
            _currentState = state;
            RefreshUI();
        }

        #region Refreshers

            private void RefreshUI()
            {
                var pending = _currentState is InsuranceState.PendingUpload or InsuranceState.Summary;
                
                _insuranceBadge.style.display = pending ? DisplayStyle.Flex : DisplayStyle.None;
                
                _uploadButton.SetEnabled(CanUpload);
                
                _uploadButton.text = IsSubmitted ? submittedButtonText : idleButtonText;

                _statusLabel.text = _currentState switch
                {
                    InsuranceState.Idle => idleStatusText,
                    InsuranceState.PendingUpload => pendingUploadStatusText,
                    InsuranceState.Submitted => submittedStatusText,
                    _ => string.Empty
                };
                
                RefreshRequirementInteractivity();
                RefreshScreen();
            }
            
            private void RefreshRequirementInteractivity()
            {
                var pending = _currentState == InsuranceState.PendingUpload;
                _photoRequirement.SetEnabled(pending && _hasEvidence);
                _receiptRequirement.SetEnabled(pending && _hasEvidence);
                _accidentRequirement.SetEnabled(pending);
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
                
                var isTheftClaim = _claimType == ClaimType.Theft;
                
                _depreciationRow.style.display = isTheftClaim 
                    ? DisplayStyle.None 
                    : DisplayStyle.Flex;

                if (isTheftClaim)
                {
                    var evidenceReduction = Mathf.Max(0, _fullClaimPayout - Compensation);
                    
                    _assessedLossLabel.text = "Possible compensation";
                    _deductibleLabel.text = "Missing evidence reduction";

                    _assessedLossValue.text = $"{_fullClaimPayout:N0} kr";
                    _deductibleValue.text = $"{evidenceReduction:N0} kr";
                }
                else
                {
                    _assessedLossLabel.text = "Assessed loss";
                    _deductibleLabel.text = "Deductible";
                    
                    _assessedLossValue.text = $"{assessedLoss:N0} kr";
                    _deductibleValue.text = $"{deductible:N0} kr";
                    _depreciationValue.text = $"{depreciation:N0} kr";
                }
                
                _compensationValue.text = $"{Compensation:N0} kr";
                _confirmButton.text = isTheftClaim && !_hasEvidence 
                    ? incompleteEvidenceButtonText 
                    : confirmButtonText;
            }
            
            private void ResetChecklist()
            {
                _photoRequirement.SetValueWithoutNotify(false);
                _receiptRequirement.SetValueWithoutNotify(false);
                _accidentRequirement.SetValueWithoutNotify(false);
            
                _photoRequirement.label = _hasEvidence ? "Photo of the item" : "Photo of item unavailable";
                _receiptRequirement.label = _hasEvidence ? "Receipt information" : "Receipt unavailable";
            
                _accidentRequirement.label = _claimType == ClaimType.Theft 
                    ? "Details of the theft" 
                    : "Details of the accident";
            }

        #endregion
    }
}
