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

        private bool _isTheftClaim;
        private bool _hasEvidence = true;
        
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
                    _confirmButton == null ||
                    _depreciationValue == null ||
                    _assessedLossLabel == null ||
                    _deductibleLabel == null ||
                    _depreciationRow == null)
                {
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
                if (_uploadButton != null)
                {
                    _uploadButton.clicked += UploadDetails;
                }
                
                if (_confirmButton != null)
                {
                    _confirmButton.clicked += ConfirmSummary;
                }

                _photoRequirement?.RegisterValueChangedCallback(OnRequirementChanged);
                _receiptRequirement?.RegisterValueChangedCallback(OnRequirementChanged);
                _accidentRequirement?.RegisterValueChangedCallback(OnRequirementChanged);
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
            BeginUpload(false, true, null);
        }

        public void RequestTheftClaim(bool hasEvidence, int payout, int fullPayout)
        {
            _fullClaimPayout = fullPayout;
            BeginUpload(true, hasEvidence, payout);
        }

        private void BeginUpload(bool isTheftClaim, bool hasEvidence, int? payout)
        {
            if (_currentState is InsuranceState.PendingUpload or InsuranceState.Summary) return;

            _isTheftClaim = isTheftClaim;
            _hasEvidence = hasEvidence;
            _claimPayout = payout;
            
            _photoRequirement.SetValueWithoutNotify(false);
            _receiptRequirement.SetValueWithoutNotify(false);
            _accidentRequirement.SetValueWithoutNotify(false);
            
            _photoRequirement.label = hasEvidence ? "Photo of the item" : "Photo of item unavailable";
            _receiptRequirement.label = hasEvidence ? "Receipt information" : "Receipt unavailable";
            
            _accidentRequirement.label = isTheftClaim ? "Details of the theft" : "Details of the accident";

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

        private void ConfirmSummary()
        {
            if (_currentState != InsuranceState.Summary) return;

            _currentState = InsuranceState.Submitted;
            
            RefreshUI();
        }

        #region Refreshers

            private void RefreshUI()
            {
                var pending = 
                    _currentState == InsuranceState.PendingUpload || 
                    _currentState == InsuranceState.Summary;
                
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
                _depreciationRow.style.display = _isTheftClaim 
                    ? DisplayStyle.None 
                    : DisplayStyle.Flex;

                if (_isTheftClaim)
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
                _confirmButton.text = _isTheftClaim && !_hasEvidence 
                    ? incompleteEvidenceButtonText 
                    : confirmButtonText;
            }

        #endregion
        
    }
}
