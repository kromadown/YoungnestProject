using System.Collections;
using Dialogue;
using LearnMore;
using MiniGames;
using Phone.Messages;
using Phone.Objectives;
using Room.Interaction;
using Room.Movement;
using Room.Rendering;
using UnityEngine;

namespace Story
{
    public class Chapter3Flow : MonoBehaviour
    {
        [Header("Opening")]
        [SerializeField, Min(0)] private float startDelay = 1f;
        [SerializeField, Min(0)] private float knockDelay = 1f;
        [SerializeField] private DialogueData knock;
        [SerializeField] private Interactable door;
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Sprite doorOpenSprite;
        [SerializeField] private CameraFocus cameraFocus;
        [SerializeField, Min(0.1f)] private float knockFocusSize = 3f;
        [SerializeField] private GameObject friend;
        [SerializeField] private DialogueData friendArrives;
        [SerializeField] private Vector2 playerTablePosition = new(1f, -1.35f);
        [SerializeField] private Vector2 friendTablePosition = new(-0.4f, -1.7f);
        [SerializeField, Min(1f)] private float maxWalkSeconds = 10f;

        [Header("Select Contract")]
        [SerializeField] private DialogueData askInsurance;
        [SerializeField] private ContractMinigame contractMinigame;
        [SerializeField] private DialogueData liability;
        [SerializeField] private LearnMorePopup learnMore;

        [Header("Steps")]
        [SerializeField] private DialogueData howTo;
        [SerializeField] private StepSequencingMinigame stepMinigame;
        [SerializeField] private DialogueData sendReminder;
        [SerializeField] private PhoneContact friendContact;
        [SerializeField] private DialogueData sendSteps;
        [SerializeField] private string[] stepMessages =
        {
            "1. Open the insurance app and start the claim.",
            "2. Report the incident: fire at home, neighbour's property damaged.",
            "3. Upload photos of the fire and the damage.",
            "4. Fill in the claim form with the policy number and incident details.",
            "5. Submit and wait for the adjuster's assessment."
        };
        [SerializeField, Min(0)] private float stepMessageDelay = 0.6f;
        [SerializeField] private DialogueData thanks;

        [Header("Objectives")]
        [SerializeField] private ObjectiveManager objectiveManager;
        [SerializeField] private ObjectiveData doorObjective;
        [SerializeField] private ObjectiveData sendStepsObjective;

        private PlayerMover _playerMover;
        private PlayerMover _friendMover;

        private void Start()
        {
            if (friend == null)
            {
                var found = FindFirstObjectByType<FriendAppearance>(FindObjectsInactive.Include);
                if (found != null) friend = found.gameObject;
            }

            var player = FindFirstObjectByType<PlayerAppearance>();
            if (player != null) _playerMover = player.GetComponent<PlayerMover>();
            if (friend != null)
            {
                _friendMover = friend.GetComponent<PlayerMover>();
                friend.SetActive(false);
            }
            if (contractMinigame != null) contractMinigame.gameObject.SetActive(false);
            if (stepMinigame != null) stepMinigame.gameObject.SetActive(false);
            if (learnMore != null) learnMore.SetChapter(2);

            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(startDelay);
            yield return new WaitForSeconds(knockDelay);

            FocusOnDoor();
            yield return Play(knock);
            if (cameraFocus != null) cameraFocus.Release();

            ActivateObjective(doorObjective);
            if (door != null) door.SetPulse(true);
            yield return WaitForClick(door);
            if (door != null) door.SetPulse(false);
            CompleteObjective(doorObjective);

            if (doorRenderer != null && doorOpenSprite != null) doorRenderer.sprite = doorOpenSprite;
            if (friend != null) friend.SetActive(true);
            if (_playerMover != null && friend != null) _playerMover.FaceTowards(friend.transform.position);
            yield return Play(friendArrives);

            yield return WalkToTable();

            yield return Play(askInsurance);
            yield return PlayContractMinigame();
            yield return Play(liability);

            yield return Play(howTo);
            yield return PlayStepMinigame();
            yield return Play(sendReminder);

            ActivateObjective(sendStepsObjective);
            yield return Play(sendSteps, friendContact);
            yield return SendStepMessages();
            CompleteObjective(sendStepsObjective);

            yield return Play(thanks);

            StoryChoices.Set("chapter3", "done");
            ChapterCompleteScreen.Finish();
        }

        private IEnumerator PlayContractMinigame()
        {
            if (learnMore != null) learnMore.SetChapter(3);
            if (contractMinigame == null) yield break;

            bool next = false;
            void OnNext() => next = true;
            void OnLearnMore()
            {
                if (learnMore != null) learnMore.Open();
            }

            contractMinigame.NextPressed += OnNext;
            contractMinigame.LearnMorePressed += OnLearnMore;
            contractMinigame.gameObject.SetActive(true);
            yield return new WaitUntil(() => next);
            contractMinigame.NextPressed -= OnNext;
            contractMinigame.LearnMorePressed -= OnLearnMore;
            contractMinigame.gameObject.SetActive(false);
        }

        private IEnumerator PlayStepMinigame()
        {
            if (stepMinigame == null) yield break;

            bool next = false;
            void OnNext() => next = true;

            stepMinigame.NextPressed += OnNext;
            stepMinigame.gameObject.SetActive(true);
            yield return new WaitUntil(() => next);
            stepMinigame.NextPressed -= OnNext;
            stepMinigame.gameObject.SetActive(false);
        }

        private IEnumerator SendStepMessages()
        {
            var messages = FindFirstObjectByType<MessageManager>();
            if (messages == null || friendContact == null) yield break;

            foreach (var step in stepMessages)
            {
                yield return new WaitForSeconds(stepMessageDelay);
                messages.SendMessage(friendContact, step);
            }
        }

        private IEnumerator WalkToTable()
        {
            if (_playerMover != null) _playerMover.MoveTo(InRoom(_playerMover, playerTablePosition));
            if (_friendMover != null && friend.activeInHierarchy)
                _friendMover.MoveTo(InRoom(_friendMover, friendTablePosition));

            var elapsed = 0f;
            while (elapsed < maxWalkSeconds &&
                   ((_playerMover != null && _playerMover.IsMoving) || (_friendMover != null && _friendMover.IsMoving)))
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (_playerMover != null && _friendMover != null)
            {
                _playerMover.FaceTowards(_friendMover.transform.position);
                _friendMover.FaceTowards(_playerMover.transform.position);
            }
        }

        private void FocusOnDoor()
        {
            if (cameraFocus == null) return;

            Vector3 point = doorRenderer != null ? doorRenderer.bounds.center
                : door != null ? door.transform.position
                : cameraFocus.transform.position;
            cameraFocus.FocusOn(point, knockFocusSize);
        }

        private static Vector3 InRoom(PlayerMover mover, Vector2 roomPosition)
        {
            var room = mover.transform.parent;
            return room != null ? room.TransformPoint(roomPosition) : (Vector3)roomPosition;
        }

        private static IEnumerator WaitForClick(Interactable target)
        {
            if (target == null)
            {
                yield return new WaitForSeconds(1f);
                yield break;
            }

            bool clicked = false;
            void OnClicked() => clicked = true;

            target.Clicked += OnClicked;
            yield return new WaitUntil(() => clicked);
            target.Clicked -= OnClicked;
        }

        private static IEnumerator Play(DialogueData dialogue, PhoneContact contact = null)
        {
            if (dialogue == null) yield break;

            var router = DialogueRouter.Instance;
            if (router == null)
            {
                Debug.LogWarning("Chapter3Flow: DialogueRouter is missing.");
                yield break;
            }

            if (dialogue.Presentation == DialoguePresentation.Phone && contact == null)
            {
                Debug.LogWarning($"Phone dialogue '{dialogue.name}' is missing a contact.");
                yield break;
            }

            bool done = false;
            router.Play(dialogue, () => done = true, contact);
            yield return new WaitUntil(() => done);
        }

        private void ActivateObjective(ObjectiveData objective)
        {
            if (objectiveManager == null || objective == null) return;

            objectiveManager.ActivateObjective(objective);
        }

        private void CompleteObjective(ObjectiveData objective)
        {
            if (objectiveManager == null || objective == null) return;

            objectiveManager.CompleteObjective(objective);
        }
    }
}
