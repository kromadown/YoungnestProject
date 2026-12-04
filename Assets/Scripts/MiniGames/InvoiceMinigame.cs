using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniGames
{
    public class InvoiceMinigame : MonoBehaviour
    {
        [SerializeField] private DraggablePaper[] papers;
        [SerializeField] private RectTransform requirementArea;
        [SerializeField] private Image requirementImage;
        [SerializeField] private Sprite requirementDoneSprite;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private Button nextButton;
        [SerializeField, TextArea] private string startMessage = "Find the invoice and drag it into the Insurance Requirements folder.";
        [SerializeField, TextArea] private string wrongMessage = "That's not the invoice. Try another paper.";
        [SerializeField, TextArea] private string doneMessage = "Invoice saved!";
        [SerializeField] private Color normalColor = new(0.1843f, 0.2824f, 0.3451f);
        [SerializeField] private Color errorColor = new(0.82f, 0.18f, 0.18f);
        [SerializeField] private Color doneColor = new(0.18f, 0.55f, 0.27f);
        [SerializeField, Min(0)] private float errorSeconds = 2f;
        [SerializeField, Min(0)] private float closeFolderDelay = 0.6f;
        [SerializeField] private UnityEvent onCompleted;
        [SerializeField] private UnityEvent onNext;

        private Coroutine _hintRoutine;
        private Coroutine _completeRoutine;
        private PaperState[] _startStates;
        private Sprite _startRequirementSprite;

        private struct PaperState
        {
            public Vector2 position;
            public Quaternion rotation;
            public int siblingIndex;
        }

        public event Action Completed;
        public event Action NextPressed;

        public bool IsDone { get; private set; }

        private void OnEnable()
        {
            foreach (var paper in papers)
                if (paper != null) paper.Dropped += OnDropped;
            if (nextButton != null) nextButton.onClick.AddListener(OnNext);
        }

        private void OnDisable()
        {
            foreach (var paper in papers)
                if (paper != null) paper.Dropped -= OnDropped;
            if (nextButton != null) nextButton.onClick.RemoveListener(OnNext);
        }

        private void Start()
        {
            _startStates = new PaperState[papers.Length];
            for (int i = 0; i < papers.Length; i++)
            {
                if (papers[i] == null) continue;

                var rect = papers[i].Rect;
                _startStates[i] = new PaperState
                {
                    position = rect.anchoredPosition,
                    rotation = rect.localRotation,
                    siblingIndex = rect.GetSiblingIndex()
                };
            }
            if (requirementImage != null) _startRequirementSprite = requirementImage.sprite;

            SetNextEnabled(false);
            ShowHint(startMessage, normalColor);
        }

        [ContextMenu("Reset Game")]
        public void ResetGame()
        {
            if (_startStates == null) return;

            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            if (_completeRoutine != null) StopCoroutine(_completeRoutine);
            _hintRoutine = null;
            _completeRoutine = null;

            for (int i = 0; i < papers.Length; i++)
            {
                if (papers[i] == null) continue;

                var rect = papers[i].Rect;
                papers[i].gameObject.SetActive(true);
                papers[i].Locked = false;
                rect.anchoredPosition = _startStates[i].position;
                rect.localRotation = _startStates[i].rotation;
            }
            for (int i = 0; i < papers.Length; i++)
                if (papers[i] != null) papers[i].Rect.SetSiblingIndex(_startStates[i].siblingIndex);

            if (requirementImage != null) requirementImage.sprite = _startRequirementSprite;
            IsDone = false;
            SetNextEnabled(false);
            ShowHint(startMessage, normalColor);
        }

        private void OnDropped(DraggablePaper paper, PointerEventData eventData)
        {
            if (IsDone || requirementArea == null) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(requirementArea, eventData.position, eventData.pressEventCamera)) return;

            if (!paper.IsInvoice)
            {
                paper.ReturnToDragStart();
                if (_hintRoutine != null) StopCoroutine(_hintRoutine);
                _hintRoutine = StartCoroutine(ShowError());
                return;
            }

            _completeRoutine = StartCoroutine(Complete(paper));
        }

        private IEnumerator ShowError()
        {
            ShowHint(wrongMessage, errorColor);
            yield return new WaitForSecondsRealtime(errorSeconds);
            if (!IsDone) ShowHint(startMessage, normalColor);
            _hintRoutine = null;
        }

        private IEnumerator Complete(DraggablePaper invoice)
        {
            IsDone = true;
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            foreach (var paper in papers)
                if (paper != null) paper.Locked = true;

            invoice.Rect.position = requirementArea.position;
            invoice.Rect.localRotation = Quaternion.identity;
            ShowHint(doneMessage, doneColor);

            yield return new WaitForSecondsRealtime(closeFolderDelay);

            if (requirementImage != null && requirementDoneSprite != null)
            {
                invoice.gameObject.SetActive(false);
                requirementImage.sprite = requirementDoneSprite;
            }

            _completeRoutine = null;
            SetNextEnabled(true);
            onCompleted?.Invoke();
            Completed?.Invoke();
        }

        private void OnNext()
        {
            if (!IsDone) return;

            onNext?.Invoke();
            NextPressed?.Invoke();
        }

        private void SetNextEnabled(bool enabled)
        {
            if (nextButton != null) nextButton.interactable = enabled;
        }

        private void ShowHint(string message, Color color)
        {
            if (hint == null) return;

            hint.text = message;
            hint.color = color;
        }
    }
}
