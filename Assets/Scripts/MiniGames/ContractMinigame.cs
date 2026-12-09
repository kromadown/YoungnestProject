using System;
using Story;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MiniGames
{
    public class ContractMinigame : MonoBehaviour
    {
        [Serializable]
        public class Contract
        {
            public Button button;
            public string value;
        }

        [SerializeField] private GameObject choosePage;
        [SerializeField] private GameObject checklistPage;
        [SerializeField] private Contract[] contracts;
        [SerializeField] private string rememberKey = "ch3_contract";
        [SerializeField] private Button learnMoreButton;
        [SerializeField] private Toggle[] checks;
        [SerializeField] private Button nailedItButton;
        [SerializeField] private UnityEvent onLearnMore;
        [SerializeField] private UnityEvent onNext;

        private UnityAction[] _listeners;

        public event Action LearnMorePressed;
        public event Action NextPressed;

        public string Chosen { get; private set; }
        public bool IsDone { get; private set; }

        private void OnEnable()
        {
            _listeners = new UnityAction[contracts.Length];
            for (int i = 0; i < contracts.Length; i++)
            {
                var contract = contracts[i];
                if (contract?.button == null) continue;

                _listeners[i] = () => Choose(contract);
                contract.button.onClick.AddListener(_listeners[i]);
            }
            foreach (var check in checks)
                if (check != null) check.onValueChanged.AddListener(OnCheckChanged);
            if (learnMoreButton != null) learnMoreButton.onClick.AddListener(OnLearnMore);
            if (nailedItButton != null) nailedItButton.onClick.AddListener(OnNext);

            ResetGame();
        }

        private void OnDisable()
        {
            for (int i = 0; i < contracts.Length; i++)
                if (contracts[i]?.button != null && _listeners[i] != null)
                    contracts[i].button.onClick.RemoveListener(_listeners[i]);
            foreach (var check in checks)
                if (check != null) check.onValueChanged.RemoveListener(OnCheckChanged);
            if (learnMoreButton != null) learnMoreButton.onClick.RemoveListener(OnLearnMore);
            if (nailedItButton != null) nailedItButton.onClick.RemoveListener(OnNext);
        }

        [ContextMenu("Reset Game")]
        public void ResetGame()
        {
            Chosen = null;
            IsDone = false;
            foreach (var check in checks)
                if (check != null) check.SetIsOnWithoutNotify(false);
            ShowPage(false);
            RefreshNailedIt();
        }

        private void Choose(Contract contract)
        {
            Chosen = contract.value;
            if (!string.IsNullOrWhiteSpace(rememberKey)) StoryChoices.Set(rememberKey, contract.value);
            ShowPage(true);
        }

        private void OnCheckChanged(bool _)
        {
            RefreshNailedIt();
        }

        private void RefreshNailedIt()
        {
            if (nailedItButton != null) nailedItButton.interactable = AllChecked();
        }

        private bool AllChecked()
        {
            foreach (var check in checks)
                if (check != null && !check.isOn) return false;
            return true;
        }

        private void OnLearnMore()
        {
            onLearnMore?.Invoke();
            LearnMorePressed?.Invoke();
        }

        private void OnNext()
        {
            if (Chosen == null || !AllChecked()) return;

            IsDone = true;
            onNext?.Invoke();
            NextPressed?.Invoke();
        }

        private void ShowPage(bool checklist)
        {
            if (choosePage != null) choosePage.SetActive(!checklist);
            if (checklistPage != null) checklistPage.SetActive(checklist);
        }
    }
}
