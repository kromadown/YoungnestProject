using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MiniGames
{
    public class StepSequencingMinigame : MonoBehaviour
    {
        [SerializeField] private RectTransform[] slots;
        [SerializeField] private DraggablePaper[] steps;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button resetButton;
        [SerializeField, TextArea] private string startMessage = "Drag each step into the right place.";
        [SerializeField, TextArea] private string wrongMessage = "That step doesn't go there. Try again.";
        [SerializeField, TextArea] private string doneMessage = "All steps are in order!";
        [SerializeField] private Color normalColor = new(0.1843f, 0.2824f, 0.3451f);
        [SerializeField] private Color errorColor = new(0.82f, 0.18f, 0.18f);
        [SerializeField] private Color doneColor = new(0.18f, 0.55f, 0.27f);
        [SerializeField, Min(0)] private float errorSeconds = 2f;
        [SerializeField] private UnityEvent onCompleted;
        [SerializeField] private UnityEvent onNext;

        private Vector2[] _startPositions;
        private bool[] _placed;
        private Coroutine _hintRoutine;

        public event Action Completed;
        public event Action NextPressed;

        public bool IsDone { get; private set; }

        private void Awake()
        {
            _startPositions = new Vector2[steps.Length];
            _placed = new bool[steps.Length];
        }

        private void OnEnable()
        {
            foreach (var step in steps)
                if (step != null) step.Dropped += OnDropped;
            if (nextButton != null) nextButton.onClick.AddListener(OnNext);
            if (resetButton != null) resetButton.onClick.AddListener(ResetGame);
        }

        private void OnDisable()
        {
            foreach (var step in steps)
                if (step != null) step.Dropped -= OnDropped;
            if (nextButton != null) nextButton.onClick.RemoveListener(OnNext);
            if (resetButton != null) resetButton.onClick.RemoveListener(ResetGame);
        }

        private void Start()
        {
            for (int i = 0; i < steps.Length; i++)
                if (steps[i] != null) _startPositions[i] = steps[i].Rect.anchoredPosition;

            ResetGame();
        }

        [ContextMenu("Reset Game")]
        public void ResetGame()
        {
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            _hintRoutine = null;

            for (int i = 0; i < steps.Length; i++)
            {
                _placed[i] = false;
                if (steps[i] == null) continue;

                steps[i].Locked = false;
                steps[i].Rect.anchoredPosition = _startPositions[i];
            }

            IsDone = false;
            SetNextEnabled(false);
            ShowHint(startMessage, normalColor);
        }

        private void OnDropped(DraggablePaper step, PointerEventData eventData)
        {
            if (IsDone) return;

            int stepIndex = Array.IndexOf(steps, step);
            int slotIndex = SlotUnder(eventData);
            if (slotIndex < 0)
            {
                step.ReturnToDragStart();
                return;
            }

            if (slotIndex != stepIndex || _placed[slotIndex])
            {
                step.ReturnToDragStart();
                if (_hintRoutine != null) StopCoroutine(_hintRoutine);
                _hintRoutine = StartCoroutine(ShowError());
                return;
            }

            step.Rect.position = slots[slotIndex].position;
            step.Locked = true;
            _placed[slotIndex] = true;

            if (Array.TrueForAll(_placed, placed => placed)) Complete();
        }

        private int SlotUnder(PointerEventData eventData)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(slots[i], eventData.position, eventData.pressEventCamera))
                    return i;
            }
            return -1;
        }

        private void Complete()
        {
            IsDone = true;
            if (_hintRoutine != null) StopCoroutine(_hintRoutine);
            _hintRoutine = null;
            ShowHint(doneMessage, doneColor);
            SetNextEnabled(true);
            onCompleted?.Invoke();
            Completed?.Invoke();
        }

        private IEnumerator ShowError()
        {
            ShowHint(wrongMessage, errorColor);
            yield return new WaitForSecondsRealtime(errorSeconds);
            if (!IsDone) ShowHint(startMessage, normalColor);
            _hintRoutine = null;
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
