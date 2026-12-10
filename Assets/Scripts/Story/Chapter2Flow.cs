using System;
using System.Collections;
using System.Collections.Generic;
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
using Room.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Story
{
    public class Chapter2Flow : MonoBehaviour
    {
        private enum Chapter1Result
        {
            FromSave,
            Insured,
            Uninsured
        }

        private const string Chapter1InsuranceKey = "insurance";
        private const string InsuranceKey = "insurance_ch2";
        private const string EvidenceKey = "evidence";
        private const string PayoutKey = "ch2_payout";
        private const string LearnMoreKey = "insurance_learn";
        private const string Bought = "bought";
        private const string Kept = "taken";

        [Header("Testing")]
        [SerializeField] private Chapter1Result chapter1Result = Chapter1Result.FromSave;
        [SerializeField, Min(0)] private int testMoneyInsured = 13500;
        [SerializeField, Min(0)] private int testMoneyUninsured = 4500;

        [Header("Opening")]
        [SerializeField, Min(0)] private float startDelay = 1f;
        [SerializeField] private GameObject friend;
        [SerializeField] private Vector2 playerTablePosition = new(1f, -1.35f);
        [SerializeField] private Vector2 friendTablePosition = new(-0.4f, -1.7f);
        [SerializeField] private DialogueData openingUninsured;
        [SerializeField] private DialogueData openingInsured;
        [SerializeField] private string dadMessageCue = "dad_message";

        [Header("Dad's Message")]
        [SerializeField] private MessageManager messageManager;
        [SerializeField] private PhoneMessageSequence dadMessageUninsured;
        [SerializeField] private PhoneMessageSequence dadMessageInsured;
        [SerializeField, Min(0)] private float dadReplyDelay = 4f;
        [SerializeField] private DialogueData dadReply;
        [SerializeField, Min(0)] private int dadAllowance = 15000;

        [Header("Insurance")]
        [SerializeField] private DialogueData insuranceChoice;
        [SerializeField, Min(0)] private int insurancePrice = 1500;
        [SerializeField] private DialogueData dadReminderInsured;
        [SerializeField] private DialogueData alreadyCovered;
        [SerializeField] private LearnMorePopup learnMore;

        [Header("Evidence")]
        [SerializeField] private DialogueData evidenceChoice;
        [SerializeField] private bool waitForPhotoMinigame;
        [SerializeField] private PhotoTarget laptopPhotoTarget;
        [SerializeField] private DialogueData invoiceReminder;
        [SerializeField] private InvoiceMinigame invoiceMinigame;
        [SerializeField] private bool waitForInvoiceMinigame;

        [Header("Night")]
        [SerializeField] private DialogueData friendLeaves;
        [SerializeField] private string friendLeavesCue = "friend_leaves";
        [SerializeField] private DialogueData goodnight;
        [SerializeField] private Interactable bed;
        [SerializeField] private Transform wakeUpPoint;
        [SerializeField] private string nextDayText = "Next day";
        [SerializeField, Min(0)] private float nextDaySeconds = 2.5f;
        [SerializeField, Min(0.01f)] private float nextDayFadeSeconds = 0.5f;

        [Header("Next Morning")]
        [SerializeField] private GameObject laptop;
        [SerializeField] private GameObject messyDesk;
        [SerializeField] private GameObject[] hideNextMorning;
        [SerializeField] private DialogueData morning;

        [Header("Endings")]
        [SerializeField] private bool waitForPoliceReport;
        [SerializeField] private bool waitForInsuranceClaim;
        [SerializeField] private DialogueData[] completeBeforePolice;
        [SerializeField] private DialogueData[] completeBeforeClaim;
        [SerializeField] private DialogueData[] completeAfterClaim;
        [SerializeField, Min(0)] private int completePayout = 13500;
        [SerializeField] private DialogueData[] incompleteBeforePolice;
        [SerializeField] private DialogueData[] incompleteBeforeClaim;
        [SerializeField] private DialogueData[] incompleteAfterClaim;
        [SerializeField, Min(0)] private int incompletePayout = 7500;
        [SerializeField] private DialogueData uninsuredEnding;
        [SerializeField] private PhoneInsuranceUI insuranceUI;
        [SerializeField] private PhoneUIController phoneUIController;

        [Header("Notes App Objectives")]
        [SerializeField] private ObjectiveManager objectiveManager;
        [SerializeField] private ObjectiveData readDadObjective;
        [SerializeField] private ObjectiveData photographLaptopObjective;
        [SerializeField] private ObjectiveData sleepObjective;
        [SerializeField] private ObjectiveData learnMoreObjective;
        [SerializeField] private ObjectiveData policeReportObjective;
        [SerializeField] private ObjectiveData stolenListObjective;
        [SerializeField] private ObjectiveData receiptsObjective;
        [SerializeField] private ObjectiveData proofOfValueObjective;

        private bool _wasInsured;
        private bool _insured;
        private bool _evidence;
        private bool _dadMessageSent;
        private bool _invoiceDone;
        private bool _policeDone;
        private bool _claimDone;

        private PhoneMessageSequence DadMessage => _wasInsured ? dadMessageInsured : dadMessageUninsured;

        private void Start()
        {
            StartCoroutine(Run());
        }

        private void OnDisable()
        {
            DialogueManager.CueFired -= OnCue;
        }

        private IEnumerator Run()
        {
            // Start from a clean slate on a replay, so the Chapter Complete screen
            // doesn't show an answer from the last time this chapter was played.
            StoryChoices.Forget(InsuranceKey);
            StoryChoices.Forget(EvidenceKey);
            StoryChoices.Forget(PayoutKey);

            _wasInsured = chapter1Result == Chapter1Result.FromSave
                ? StoryChoices.Is(Chapter1InsuranceKey, Bought)
                : chapter1Result == Chapter1Result.Insured;
            _insured = _wasInsured;
            if (chapter1Result != Chapter1Result.FromSave)
                PlayerProfile.SetMoney(_wasInsured ? testMoneyInsured : testMoneyUninsured);
            if (friend == null)
            {
                var found = FindFirstObjectByType<FriendAppearance>(FindObjectsInactive.Include);
                if (found != null) friend = found.gameObject;
            }
            if (friend != null) friend.SetActive(true);
            PlaceAtTable();
            SetDay(1);
            if (learnMore != null) learnMore.SetChapter(1);

            yield return new WaitForSeconds(startDelay);

            DialogueManager.CueFired += OnCue;
            yield return Play(_wasInsured ? openingInsured : openingUninsured);
            DialogueManager.CueFired -= OnCue;

            yield return DadMessageAndReply();
            
            if (_wasInsured)
            {
                yield return ReadLearnMoreFirst(dadReminderInsured);
                yield return Play(alreadyCovered);
                yield return AskEvidence();
            }
            else
            {
                string picked = null;
                yield return Ask(insuranceChoice, InsuranceKey, v => picked = v, true);
                _insured = picked == Bought;
                if (_insured)
                {
                    if (!PlayerProfile.TrySpend(insurancePrice))
                        Debug.LogWarning($"Bought insurance but the wallet has only {PlayerProfile.Money}.", this);
                    yield return AskEvidence();
                }
            }

            DialogueManager.CueFired += OnCue;
            yield return Play(friendLeaves);
            DialogueManager.CueFired -= OnCue;
            FriendLeaves();
            yield return Play(goodnight);

            ActivateObjective(sleepObjective);
            string bedText = bed != null ? bed.ClickText : null;
            if (bed != null)
            {
                bed.SetClickText(null);
                bed.SetPulse(true);
            }
            yield return WaitForClick(bed);
            if (bed != null)
            {
                bed.SetPulse(false);
                bed.SetClickText(bedText);
            }
            CompleteObjective(sleepObjective);

            yield return NextDayScreen(NextMorning);

            yield return Play(morning);

            ActivateObjective(learnMoreObjective);
            yield return WaitForLearnMoreRead();
            CompleteObjective(learnMoreObjective);

            if (_insured)
            {
                ActivateObjective(policeReportObjective);
                ActivateObjective(stolenListObjective);

                if (_evidence)
                {
                    ActivateObjective(receiptsObjective);
                    ActivateObjective(proofOfValueObjective);
                }
            }

            yield return Ending();

            StoryChoices.Set("chapter2", "done");
            ChapterCompleteScreen.Finish();
        }

        private IEnumerator DadMessageAndReply()
        {
            if (messageManager == null || DadMessage == null) yield break;

            ActivateObjective(readDadObjective);
            SendDadMessage();
            yield return new WaitUntil(DadMessageRead);
            CompleteObjective(readDadObjective);
            yield return new WaitForSeconds(dadReplyDelay);
            yield return Play(dadReply, DadMessage.Sender);

            if (!_wasInsured) PlayerProfile.AddMoney(dadAllowance);
        }

        private IEnumerator AskEvidence()
        {
            string picked = null;
            yield return Ask(evidenceChoice, EvidenceKey, v => picked = v);
            _evidence = picked == Kept;
            if (!_evidence) yield break;

            if (waitForPhotoMinigame && laptopPhotoTarget != null)
            {
                bool photographed = false;
                void OnPhotographed() => photographed = true;
                laptopPhotoTarget.Photographed += OnPhotographed;
                ActivateObjective(photographLaptopObjective);
                yield return new WaitUntil(() => photographed);
                laptopPhotoTarget.Photographed -= OnPhotographed;
                CompleteObjective(photographLaptopObjective);
                PressPhoneHome();
            }

            yield return Play(invoiceReminder);
            if (invoiceMinigame != null) yield return PlayInvoiceMinigame();
            else if (waitForInvoiceMinigame) yield return new WaitUntil(() => _invoiceDone);
        }

        private IEnumerator PlayInvoiceMinigame()
        {
            bool next = false;
            void OnNext() => next = true;
            invoiceMinigame.NextPressed += OnNext;
            invoiceMinigame.gameObject.SetActive(true);
            yield return new WaitUntil(() => next);
            invoiceMinigame.NextPressed -= OnNext;
            invoiceMinigame.gameObject.SetActive(false);
            _invoiceDone = true;
        }

        private IEnumerator Ending()
        {
            if (!_insured)
            {
                yield return Play(uninsuredEnding);
                yield break;
            }
            
            var payout = _evidence ? completePayout : incompletePayout;

            yield return PlayAll(_evidence ? completeBeforePolice : incompleteBeforePolice);
            if (waitForPoliceReport) yield return new WaitUntil(() => _policeDone);
            CompleteObjective(policeReportObjective);
            
            yield return PlayAll(_evidence ? completeBeforeClaim : incompleteBeforeClaim);
            if (waitForInsuranceClaim)
            {
                yield return WaitForInsuranceUpload(payout);
            }
            else
            {
                GiveCompensation(payout);
            }
            
            CompleteObjective(stolenListObjective);

            if (_evidence)
            {
                CompleteObjective(receiptsObjective);
                CompleteObjective(proofOfValueObjective);
            }
            
            yield return PlayAll(_evidence ? completeAfterClaim : incompleteAfterClaim);
        }

        private IEnumerator Ask(DialogueData dialogue, string key, Action<string> onPicked, bool learnMoreFirst = false)
        {
            var manager = DialogueManager.Instance;
            if (dialogue == null || manager == null) yield break;

            string picked = null;
            bool wantsLearnMore = false;
            void OnChoice(DialogueChoice choice)
            {
                if (choice.rememberKey == LearnMoreKey) wantsLearnMore = true;
                else if (choice.rememberKey == key) picked = choice.rememberValue;
            }

            var choicesOnly = ChoicesOnly(dialogue);
            manager.ChoiceMade += OnChoice;
            if (learnMoreFirst)
            {
                yield return ReadLearnMoreFirst(dialogue);
                wantsLearnMore = false;
            }
            else
            {
                yield return Play(dialogue);
            }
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

            onPicked?.Invoke(picked);
        }

        private IEnumerator ReadLearnMoreFirst(DialogueData dialogue)
        {
            if (dialogue == null) yield break;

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

        private IEnumerator WaitForLearnMoreRead()
        {
            if (learnMore == null) yield break;

            learnMore.SetChapter(2);
            yield return new WaitUntil(() => learnMore.IsOpen);
            yield return new WaitUntil(() => !learnMore.IsOpen);
        }

        private IEnumerator OpenLearnMore()
        {
            if (learnMore == null) yield break;

            learnMore.Open();
            yield return new WaitUntil(() => !learnMore.IsOpen);
        }

        private static void PressPhoneHome()
        {
            var phone = FindFirstObjectByType<Phone.PhoneUIController>();
            var document = phone != null ? phone.GetComponent<UnityEngine.UIElements.UIDocument>() : null;
            var home = document != null && document.rootVisualElement != null
                ? UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(document.rootVisualElement, "HomeIndicator")
                : null;
            if (home == null) return;

            using var press = UnityEngine.UIElements.NavigationSubmitEvent.GetPooled();
            press.target = home;
            home.SendEvent(press);
        }

        private void NextMorning()
        {
            SetDay(2);
            var player = FindFirstObjectByType<PlayerAppearance>();
            var playerMover = player != null ? player.GetComponent<PlayerMover>() : null;
            if (playerMover != null && wakeUpPoint != null)
            {
                var point = wakeUpPoint.position;
                playerMover.transform.position = new Vector3(point.x, point.y, playerMover.transform.position.z);
                playerMover.FaceTowards(playerMover.transform.position + Vector3.down);
            }
            if (laptop != null) laptop.SetActive(false);
            if (messyDesk != null) messyDesk.SetActive(true);
            if (hideNextMorning == null) return;
            foreach (var target in hideNextMorning)
                if (target != null) target.SetActive(false);
        }

        private void PlaceAtTable()
        {
            var player = FindFirstObjectByType<PlayerAppearance>();
            var playerMover = player != null ? player.GetComponent<PlayerMover>() : null;
            var friendMover = friend != null ? friend.GetComponent<PlayerMover>() : null;
            if (playerMover != null) playerMover.transform.position = InRoom(playerMover, playerTablePosition);
            if (friendMover != null) friendMover.transform.position = InRoom(friendMover, friendTablePosition);
            if (playerMover != null && friendMover != null)
            {
                playerMover.FaceTowards(friendMover.transform.position);
                friendMover.FaceTowards(playerMover.transform.position);
            }
        }

        private static Vector3 InRoom(PlayerMover mover, Vector2 roomPosition)
        {
            var room = mover.transform.parent;
            return room != null ? room.TransformPoint(roomPosition) : (Vector3)roomPosition;
        }

        private void FriendLeaves()
        {
            if (friend != null) friend.SetActive(false);
        }

        private void OnCue(string cue)
        {
            if (cue == dadMessageCue) SendDadMessage();
            else if (cue == friendLeavesCue) FriendLeaves();
        }

        private void SendDadMessage()
        {
            if (_dadMessageSent || messageManager == null || DadMessage == null) return;

            _dadMessageSent = true;
            messageManager.DeliverSequence(DadMessage);
        }

        private bool DadMessageRead()
        {
            var sender = DadMessage.Sender;
            return messageManager.GetConversation(sender).Count >= DadMessage.Messages.Count &&
                   messageManager.GetUnreadCount(sender) == 0;
        }

        [ContextMenu("Complete Invoice Minigame")]
        public void CompleteInvoiceMinigame()
        {
            _invoiceDone = true;
        }

        [ContextMenu("Complete Police Report")]
        public void CompletePoliceReport()
        {
            _policeDone = true;
        }

        [ContextMenu("Complete Insurance Claim")]
        public void CompleteInsuranceClaim()
        {
            _claimDone = true;
        }

        private static DialogueData ChoicesOnly(DialogueData dialogue)
        {
            var copy = Instantiate(dialogue);
            JsonUtility.FromJsonOverwrite("{\"lines\":[]}", copy);
            return copy;
        }

        private IEnumerator NextDayScreen(Action whileHidden)
        {
            var root = new GameObject("NextDayScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var group = root.GetComponent<CanvasGroup>();
            group.alpha = 0f;

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(root.transform, false);
            Stretch((RectTransform)background.transform);
            background.GetComponent<Image>().color = Color.black;

            var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(root.transform, false);
            Stretch((RectTransform)label.transform);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = nextDayText;
            text.fontSize = 64;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;

            yield return FadeGroup(group, 0f, 1f);
            whileHidden?.Invoke();
            yield return new WaitForSecondsRealtime(nextDaySeconds);
            yield return FadeGroup(group, 1f, 0f);
            Destroy(root);
        }

        private IEnumerator FadeGroup(CanvasGroup group, float from, float to)
        {
            for (float t = 0f; t < nextDayFadeSeconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / nextDayFadeSeconds);
                yield return null;
            }
            group.alpha = to;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetDay(int day)
        {
            var hud = FindFirstObjectByType<RoomHUD>();
            if (hud != null) hud.SetDay(day);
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

        private static IEnumerator PlayAll(DialogueData[] dialogues)
        {
            if (dialogues == null) yield break;

            foreach (var dialogue in dialogues) yield return Play(dialogue);
        }

        private static IEnumerator Play(DialogueData dialogue, PhoneContact contact = null)
        {
            if (dialogue == null) yield break;

            var router = DialogueRouter.Instance;
            if (router == null)
            {
                Debug.LogWarning("Chapter2Flow: DialogueRouter is missing.");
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

        private IEnumerator WaitForInsuranceUpload(int payout)
        {
            insuranceUI.RequestTheftClaim(_evidence, payout, completePayout);

            yield return new WaitUntil(() => insuranceUI.IsUploaded);
            
            GiveCompensation(payout);
            
            yield return new WaitUntil(() => insuranceUI.IsSubmitted);
            
            phoneUIController.GoHome();
            phoneUIController.CloseForRoomDialogue();
        }

        private void GiveCompensation(int payout)
        {
            PlayerProfile.AddMoney(payout);
            
            StoryChoices.Set(
                PayoutKey, 
                payout.ToString("N0", 
                    System.Globalization.CultureInfo.InvariantCulture)
                );
        }
    }
}
