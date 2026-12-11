using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Dialogue;
using LearnMore;
using MiniGames;
using Phone;
using Phone.CameraApp;
using Phone.InsuranceApp;
using Phone.Messages;
using Phone.Objectives;
using Player;
using Room.Interaction;
using Room.Movement;
using Room.Rendering;
using UnityEngine;

namespace Story
{
    public class Chapter1Flow : MonoBehaviour
    {
        private const string InsuranceKey = "insurance";
        private const string Bought = "bought";
        private const string LearnMoreKey = "insurance_learn";

        [Header("1.1 A Message from Mom")]
        [SerializeField, Min(0)] private float startDelay = 1f;
        [SerializeField, Min(0)] private int startingMoney = 0;
        [SerializeField] private DialogueData arrival;
        [SerializeField] private MessageManager messageManager;
        [SerializeField] private PhoneMessageSequence momMessage;
        [SerializeField] private string momMessageCue = "mom_message";
        [Tooltip("Seconds to wait after the player has opened Mom's chat (and all her messages are in) before Mom Reply plays, so they can read it.")]
        [SerializeField, Min(0)] private float momReplyDelay = 4f;
        [SerializeField] private DialogueData momReply;
        [SerializeField, Min(0)] private int momAllowance = 15000;
        [SerializeField] private DialogueData insuranceChoice;
        [SerializeField, Min(0)] private int insurancePrice = 1500;
        [SerializeField] private DialogueData insuranceBought;
        [SerializeField] private PhotoTarget laptopPhotoTarget;
        [SerializeField] private DialogueData invoiceReminder;
        [SerializeField] private DialogueData allSet;
        [SerializeField] private DialogueData insuranceSkipped;
        [SerializeField] private LearnMorePopup learnMore;

        [Header("1.2 A Friend Arrives with Coffee")]
        [SerializeField, Min(0)] private float knockDelay = 3f;
        [SerializeField] private DialogueData knock;
        [SerializeField] private Interactable door;
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Sprite doorOpenSprite;
        [SerializeField, Min(0.1f)] private float knockFocusSize = 3f;
        [Tooltip("Optional: when empty, the room's Friend (the object with FriendAppearance) is used.")]
        [SerializeField] private GameObject friend;
        [SerializeField] private DialogueData friendArrives;
        [Tooltip("Where the player walks after the friend comes in. Same numbers as the Player's Position " +
                 "in the inspector (measured from the room, not the scene).")]
        [SerializeField] private Vector2 playerTablePosition = new(1f, -1.35f);
        [Tooltip("Where the friend walks after coming in. Same numbers as the Friend's Position in the " +
                 "inspector (measured from the room, not the scene).")]
        [SerializeField] private Vector2 friendTablePosition = new(-0.4f, -1.7f);
        [Tooltip("Gives up waiting for the walk to the table after this many seconds.")]
        [SerializeField, Min(1f)] private float maxWalkSeconds = 10f;

        [Header("1.3 The Vlog Camera Turns On")]
        [SerializeField] private DialogueData lookForCamera;
        [SerializeField] private Interactable vlogCamera;
        [SerializeField] private string recordingText = "It's still recording.";
        [SerializeField] private DialogueData chat;

        [Header("1.4 The Coffee Spills on the Laptop")]
        [SerializeField] private DialogueData spill;
        [SerializeField] private string spillCue = "coffee_spill";
        [SerializeField] private GameObject spilledCoffee;
        [SerializeField] private SpriteRenderer laptopRenderer;
        [SerializeField] private Sprite brokenLaptopSprite;
        [SerializeField] private CameraFocus cameraFocus;
        [SerializeField, Min(0.1f)] private float spillFocusSize = 2.5f;
        [SerializeField] private DialogueData insuredOutcome;
        [SerializeField] private DialogueData uninsuredOutcome;
        [Tooltip("Paid from the wallet when the player has no insurance. Shown on the Chapter Complete screen as {laptop_cost}.")]
        [SerializeField, Min(0)] private int laptopRepairCost = 12000;
        [SerializeField, Min(0)] private int friendCompensation = 1500;
        [SerializeField] private InvoiceMinigame invoiceMinigame;
        [SerializeField] private bool waitForInsuranceClaim;
        [SerializeField] private string friendLeavesCue = "friend_leaves";

        [Header("1.5 The Reveal")]
        [SerializeField] private DialogueData insuredEnding;
        [SerializeField] private DialogueData uninsuredEnding;

        [Header("Insurance")] 
        [SerializeField] private PhoneInsuranceUI insuranceUI;
        [SerializeField] private PhoneUIController phoneUIController;
        
        [Header("Notes App Objectives")]
        [SerializeField] private ObjectiveManager objectiveManager;
        [SerializeField] private ObjectiveData readTextObjective;
        [SerializeField] private ObjectiveData insuranceObjective;
        [SerializeField] private ObjectiveData photographLaptopObjective;
        [SerializeField] private ObjectiveData doorObjective;
        [SerializeField] private ObjectiveData insuranceUploadObjective;
        [SerializeField] private ObjectiveData cameraObjective;
        

        private bool _insured;
        private bool _momMessageSent;
        
        private Sprite _doorClosedSprite;
        private PlayerMover _playerMover;
        private PlayerMover _friendMover;

        private void Start()
        {
            // The room prefab has a hidden Friend dressed as the character the player didn't pick.
            if (friend == null)
            {
                var found = FindFirstObjectByType<FriendAppearance>(FindObjectsInactive.Include);
                if (found != null) friend = found.gameObject;
            }

            var player = FindFirstObjectByType<PlayerAppearance>();
            if (player != null) _playerMover = player.GetComponent<PlayerMover>();
            if (friend != null) _friendMover = friend.GetComponent<PlayerMover>();

            PlayerProfile.SetMoney(startingMoney);
            StartCoroutine(Run());
        }

        private void OnDisable()
        {
            DialogueManager.CueFired -= OnCue;
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(startDelay);
            DialogueManager.CueFired += OnCue;
            yield return Play(arrival);
            DialogueManager.CueFired -= OnCue;

            if (messageManager != null && momMessage != null)
            {
                ActivateObjective(readTextObjective);
                SendMomMessage();
                yield return new WaitUntil(MomMessageRead);
                
                CompleteObjective(readTextObjective);
                yield return new WaitForSeconds(momReplyDelay);

                yield return Play(momReply, momMessage.Sender);
            }
            
            PlayerProfile.AddMoney(momAllowance);

            ActivateObjective(insuranceObjective);
            yield return AskInsurance();

            yield return new WaitForSeconds(knockDelay);
            FocusOnDoor();
            yield return Play(knock);
            if (cameraFocus != null) cameraFocus.Release();
            
            ActivateObjective(doorObjective);

            if (door != null) door.SetPulse(true);
            yield return WaitForClick(door);

            if (door != null)
            {
                door.SetPulse(false);
                CompleteObjective(doorObjective);
            }
            
            if (doorRenderer != null && doorOpenSprite != null)
            {
                _doorClosedSprite = doorRenderer.sprite;
                doorRenderer.sprite = doorOpenSprite;
            }
            if (friend != null) friend.SetActive(true);
            // The player has walked up to the door: turn to the friend standing in it.
            if (_playerMover != null && friend != null) _playerMover.FaceTowards(friend.transform.position);
            yield return Play(friendArrives);

            yield return WalkToTable();

            yield return Play(lookForCamera);
            
            ActivateObjective(cameraObjective);
            
            if (vlogCamera != null) vlogCamera.SetPulse(true);
            yield return WaitForClick(vlogCamera);
            
            StartRecording();

            if (vlogCamera != null) CompleteObjective(cameraObjective);
            
            yield return Play(chat);

            DialogueManager.CueFired += OnCue;
            yield return Play(spill);
            DialogueManager.CueFired -= OnCue;
            BreakLaptop();
            if (cameraFocus != null) cameraFocus.Release();

            DialogueManager.CueFired += OnCue;
            yield return Play(_insured ? insuredOutcome : uninsuredOutcome);
            DialogueManager.CueFired -= OnCue;

            if (_insured && waitForInsuranceClaim)
            {
                if (insuranceUI == null ||
                    !insuranceUI.isActiveAndEnabled ||
                    phoneUIController == null ||
                    !phoneUIController.isActiveAndEnabled)
                {
                    Debug.LogError("Insurance claim setup is not completed", this);
                    yield break;
                }

                yield return WaitForInsuranceUpload();
            }

            if (!_insured) PayForLaptop();

            yield return Play(_insured ? insuredEnding : uninsuredEnding);

            StoryChoices.Set("chapter1", "done");

            // Counts this chapter as finished (Level Select unlocks the next one) and shows the Chapter Complete screen.
            ChapterCompleteScreen.Finish();
        }

        private IEnumerator PlayInvoiceMinigame()
        {
            if (invoiceMinigame == null) yield break;

            bool next = false;
            void OnNext() => next = true;
            invoiceMinigame.NextPressed += OnNext;
            invoiceMinigame.gameObject.SetActive(true);
            yield return new WaitUntil(() => next);
            invoiceMinigame.NextPressed -= OnNext;
            invoiceMinigame.gameObject.SetActive(false);
        }

        private IEnumerator OpenLearnMore()
        {
            if (learnMore == null) yield break;

            learnMore.Open();
            yield return new WaitUntil(() => !learnMore.IsOpen);
        }

        private IEnumerator AskInsurance()
        {
            var manager = DialogueManager.Instance;
            if (insuranceChoice == null || manager == null) yield break;

            string picked = null;
            bool wantsLearnMore = false;
            void OnChoice(DialogueChoice choice)
            {
                if (choice.rememberKey == InsuranceKey) picked = choice.rememberValue;
                else if (choice.rememberKey == LearnMoreKey) wantsLearnMore = true;
            }

            var choicesOnly = ChoicesOnly(insuranceChoice);
            manager.ChoiceMade += OnChoice;
            yield return ReadLearnMoreFirst(insuranceChoice);
            wantsLearnMore = false;
            while (picked == null)
            {
                if (wantsLearnMore)
                {
                    wantsLearnMore = false;
                    yield return OpenLearnMore();
                }
                yield return Play(choicesOnly);
            }
            manager.ChoiceMade -= OnChoice;
            Destroy(choicesOnly);
            
            CompleteObjective(insuranceObjective);

            _insured = picked == Bought;
            if (!_insured)
            {
                yield return Play(insuranceSkipped);
                yield break;
            }

            if (!PlayerProfile.TrySpend(insurancePrice))
                Debug.LogWarning($"Bought insurance but the wallet has only {PlayerProfile.Money}.", this);
            yield return Play(insuranceBought);
            yield return WaitForLaptopPhoto();
            yield return Play(invoiceReminder);
            yield return PlayInvoiceMinigame();
            yield return Play(allSet);
        }

        private IEnumerator ReadLearnMoreFirst(DialogueData dialogue)
        {
            var learnMoreOnly = Instantiate(dialogue);
            var list = new ChoiceList();
            foreach (var choice in dialogue.Choices)
                if (choice.rememberKey == LearnMoreKey) list.choices.Add(choice);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(list), learnMoreOnly);
            yield return Play(learnMoreOnly);
            Destroy(learnMoreOnly);

            if (list.choices.Count > 0) yield return OpenLearnMore();
        }

        [Serializable]
        private class ChoiceList
        {
            public List<DialogueChoice> choices = new();
        }

        private IEnumerator WaitForLaptopPhoto()
        {
            if (laptopPhotoTarget == null) yield break;

            ActivateObjective(photographLaptopObjective);
            
            bool photographed = false;
            void OnPhotographed() => photographed = true;
            laptopPhotoTarget.Photographed += OnPhotographed;
            yield return new WaitUntil(() => photographed);
            laptopPhotoTarget.Photographed -= OnPhotographed;
            
            CompleteObjective(photographLaptopObjective);
            PressPhoneHome();
        }

        private static void PressPhoneHome()
        {
            var phone = FindFirstObjectByType<PhoneUIController>();
            var document = phone != null ? phone.GetComponent<UnityEngine.UIElements.UIDocument>() : null;
            var home = document != null && document.rootVisualElement != null
                ? UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(document.rootVisualElement, "HomeIndicator")
                : null;
            if (home == null) return;

            using var press = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled();
            press.target = home;
            home.SendEvent(press);
        }

        private static DialogueData ChoicesOnly(DialogueData dialogue)
        {
            var copy = Instantiate(dialogue);
            JsonUtility.FromJsonOverwrite("{\"lines\":[]}", copy);
            return copy;
        }

        private bool MomMessageRead()
        {
            var sender = momMessage.Sender;
            return messageManager.GetConversation(sender).Count >= momMessage.Messages.Count &&
                   messageManager.GetUnreadCount(sender) == 0;
        }

        private void OnCue(string cue)
        {
            if (cue == momMessageCue) SendMomMessage();
            else if (cue == spillCue)
            {
                BreakLaptop();
                FocusOnSpill();
            }
            else if (cue == friendLeavesCue) FriendLeaves();
        }

        private void SendMomMessage()
        {
            if (_momMessageSent || messageManager == null || momMessage == null) return;

            _momMessageSent = true;
            messageManager.DeliverSequence(momMessage);
        }

        private void StartRecording()
        {
            StoryChoices.Set("vlog_recording", "true");
            if (vlogCamera == null) return;

            vlogCamera.SetPulse(false);
            vlogCamera.AppendClickText(recordingText);
            if (vlogCamera.GetComponent<RecordingLight>() == null)
                vlogCamera.gameObject.AddComponent<RecordingLight>();
        }

        // No insurance: the player pays for the broken laptop themselves.
        // The amount is remembered so the Chapter Complete screen can show it.
        private void PayForLaptop()
        {
            int cost = Mathf.Max(0, laptopRepairCost - friendCompensation);
            if (!PlayerProfile.TrySpend(cost))
                Debug.LogWarning($"Laptop costs {cost} but the wallet has only {PlayerProfile.Money}.", this);

            StoryChoices.Set("laptop_cost", cost.ToString("N0", CultureInfo.InvariantCulture));
        }

        private void FriendLeaves()
        {
            if (friend != null) friend.SetActive(false);
            if (doorRenderer != null && _doorClosedSprite != null) doorRenderer.sprite = _doorClosedSprite;
        }

        private void FocusOnDoor()
        {
            if (cameraFocus == null) return;

            Vector3 point = doorRenderer != null ? doorRenderer.bounds.center
                : door != null ? door.transform.position
                : cameraFocus.transform.position;
            cameraFocus.FocusOn(point, knockFocusSize);
        }

        private void FocusOnSpill()
        {
            if (cameraFocus == null) return;

            Vector3 point = laptopRenderer != null ? laptopRenderer.bounds.center
                : spilledCoffee != null ? spilledCoffee.transform.position
                : cameraFocus.transform.position;
            cameraFocus.FocusOn(point, spillFocusSize);
        }

        private void BreakLaptop()
        {
            if (spilledCoffee != null) spilledCoffee.SetActive(true);
            if (laptopRenderer != null && brokenLaptopSprite != null) laptopRenderer.sprite = brokenLaptopSprite;
        }

        private static IEnumerator Play(DialogueData dialogue, PhoneContact contact = null)
        {
            if (dialogue == null) yield break;
            
            var router = DialogueRouter.Instance;

            if (router == null)
            {
                Debug.LogWarning("Chapter1Flow: DialogueRouter is missing.");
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

        // After the friend comes in, both walk over to the table, then turn to each other.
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

        // The room can be moved in the scene, so turn a position inside the room into a scene position.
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

        private IEnumerator WaitForInsuranceUpload()
        {
            ActivateObjective(insuranceUploadObjective);
            
            insuranceUI.RequestUpload();

            yield return new WaitUntil(() => insuranceUI.IsSubmitted);
            
            CompleteObjective(insuranceUploadObjective);
            
            phoneUIController.CloseForRoomDialogue();
        }
    }
}
