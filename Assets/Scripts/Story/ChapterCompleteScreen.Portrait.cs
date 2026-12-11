using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Story
{
    // The Chapter Complete screen when the phone is held upright. It's shown in two steps:
    // first the player's choices with a Next button, then "What You Learned" with Next Chapter
    // and Back to Level Select. Tabs at the top show the step and can be tapped to go back
    // (the second tab only once the player has pressed Next).
    // The existing pieces are moved around in code and put back exactly in landscape.
    public partial class ChapterCompleteScreen
    {
        [Header("Portrait (phone held upright)")]
        [SerializeField] private string portraitChoicesTab = "Your Choices";
        [SerializeField] private string portraitLearnedTab = "What You Learned";
        [SerializeField] private string portraitNextStepText = "Next";

        private static readonly Color Orange = new(1f, 0.5059f, 0.1843f);
        private static readonly Color Slate = new(0.1843f, 0.2824f, 0.3451f);
        private static readonly Color Muted = new(0.4196f, 0.4863f, 0.5294f);
        private static readonly Color TabBar = new(0.9098f, 0.9333f, 0.949f);

        private const float SidePad = 64f;
        private const float TopPad = 90f;
        private const float BottomPad = 64f;
        private const float HeaderHeight = 190f;
        private const float TabHeight = 120f;
        private const float ButtonHeight = 150f;
        private const float ButtonGap = 30f;

        private struct RectState
        {
            public Vector2 AnchorMin, AnchorMax, Pivot, Position, Size;

            public static RectState Of(RectTransform r) => new()
            {
                AnchorMin = r.anchorMin, AnchorMax = r.anchorMax, Pivot = r.pivot,
                Position = r.anchoredPosition, Size = r.sizeDelta
            };

            public void ApplyTo(RectTransform r)
            {
                r.anchorMin = AnchorMin; r.anchorMax = AnchorMax; r.pivot = Pivot;
                r.anchoredPosition = Position; r.sizeDelta = Size;
            }
        }

        private readonly Dictionary<RectTransform, RectState> _landscapeRects = new();
        private readonly Dictionary<TMP_Text, (float size, TextAlignmentOptions align)> _landscapeText = new();
        private bool? _portraitShown;
        private int _step;
        private bool _reachedLearned;
        private bool _hasGoals;
        private bool _hasNext;

        private RectTransform _content, _header, _body;
        private HorizontalOrVerticalLayoutGroup _headerLayout;
        private GameObject _learnedHeader;
        private GameObject _learnedUnderline;
        private ContentSizeFitter _learnedFitter;
        private RectTransform _tabs;
        private Button _choicesTab, _learnedTab;
        private Button _stepButton;

        private static bool IsPortrait => Screen.height > Screen.width;

        private void Update()
        {
            if (!panel.activeInHierarchy) return;
            if (_portraitShown != IsPortrait) ApplyOrientation();
        }

        // Called from Awake: remember the landscape layout before anything moves.
        private void CaptureLandscape()
        {
            _content = (RectTransform)titleText.transform.parent.parent;
            _header = (RectTransform)titleText.transform.parent;
            _body = (RectTransform)choiceList.parent;
            _headerLayout = _header.GetComponent<HorizontalOrVerticalLayoutGroup>();
            var learnedHeader = learnedSection.transform.Find("LearnedHeader");
            _learnedHeader = learnedHeader != null ? learnedHeader.gameObject : null;
            var underline = learnedSection.transform.Find("LearnedUnderline");
            _learnedUnderline = underline != null ? underline.gameObject : null;

            foreach (var r in new[]
                     {
                         _content, _header, _body, choiceList, (RectTransform)learnedSection.transform,
                         (RectTransform)titleText.transform, (RectTransform)subtitleText.transform,
                         (RectTransform)backButton.transform, (RectTransform)nextButton.transform
                     })
                _landscapeRects[r] = RectState.Of(r);

            foreach (var text in new[] { titleText, subtitleText, ButtonText(backButton), ButtonText(nextButton) })
                if (text != null) _landscapeText[text] = (text.fontSize, text.alignment);

            var main = CardText(choiceCardTemplate, "Text");
            var sub = CardText(choiceCardTemplate, "SubText");
            if (main != null) _landscapeText[main] = (main.fontSize, main.alignment);
            if (sub != null) _landscapeText[sub] = (sub.fontSize, sub.alignment);
            _landscapeText[learnItemTemplate] = (learnItemTemplate.fontSize, learnItemTemplate.alignment);
        }

        // Called at the end of Show(): portrait always starts on the choices.
        private void ShowForOrientation(bool hasGoals, bool hasNext)
        {
            _hasGoals = hasGoals;
            _hasNext = hasNext;
            _step = 0;
            _reachedLearned = false;
            _portraitShown = null;
            ApplyOrientation();
        }

        private void ApplyOrientation()
        {
            var portrait = IsPortrait;
            _portraitShown = portrait;

            if (portrait && _tabs == null) BuildPortraitPieces();

            if (portrait) LayoutPortrait();
            else LayoutLandscape();

            ApplyFontSizes(portrait);
        }

        private void LayoutLandscape()
        {
            if (_learnedFitter != null) _learnedFitter.enabled = false;
            foreach (var pair in _landscapeRects) pair.Value.ApplyTo(pair.Key);
            if (_headerLayout != null) _headerLayout.enabled = true;
            if (_learnedHeader != null) _learnedHeader.SetActive(true);
            if (_learnedUnderline != null) _learnedUnderline.SetActive(true);
            if (_tabs != null) _tabs.gameObject.SetActive(false);
            if (_stepButton != null) _stepButton.gameObject.SetActive(false);

            choiceList.gameObject.SetActive(true);
            learnedSection.SetActive(_hasGoals);
            backButton.gameObject.SetActive(true);
            nextButton.gameObject.SetActive(_hasNext);
            LayoutRebuilder.MarkLayoutForRebuild(_content);
        }

        private void LayoutPortrait()
        {
            Stretch(_content, SidePad, BottomPad, SidePad, TopPad);

            // Title above the subtitle, centred.
            if (_headerLayout != null) _headerLayout.enabled = false;
            AnchorTop(_header, 0f, HeaderHeight);
            AnchorTop((RectTransform)titleText.transform, 0f, 112f);
            AnchorTop((RectTransform)subtitleText.transform, 118f, 70f);

            // Tabs under the title. Without learning goals there is only one step, so no tabs.
            var twoSteps = _hasGoals;
            _tabs.gameObject.SetActive(twoSteps);
            AnchorTop(_tabs, HeaderHeight + 40f, TabHeight);

            var onChoices = !twoSteps || _step == 0;
            var buttonsHeight = onChoices && twoSteps
                ? ButtonHeight
                : ButtonHeight + (_hasNext ? ButtonHeight + ButtonGap : 0f);
            var bodyTop = twoSteps ? HeaderHeight + 40f + TabHeight + 50f : HeaderHeight + 40f;
            Stretch(_body, 0f, buttonsHeight + 50f, 0f, bodyTop);

            // The choices fill the area; the learned box is only as tall as its goals.
            Stretch(choiceList, 0f, 0f, 0f, 0f);
            var learned = (RectTransform)learnedSection.transform;
            learned.anchorMin = new Vector2(0f, 1f);
            learned.anchorMax = new Vector2(1f, 1f);
            learned.pivot = new Vector2(0.5f, 1f);
            learned.anchoredPosition = Vector2.zero;
            learned.sizeDelta = new Vector2(0f, learned.sizeDelta.y);
            _learnedFitter.enabled = true;
            // The tab already says "What You Learned", so the box's own title is hidden here.
            if (_learnedHeader != null) _learnedHeader.SetActive(false);
            if (_learnedUnderline != null) _learnedUnderline.SetActive(false);

            choiceList.gameObject.SetActive(onChoices);
            learnedSection.SetActive(!onChoices && _hasGoals);

            // Buttons: Next on the choices step; Next Chapter and Back on the last step.
            _stepButton.gameObject.SetActive(onChoices && twoSteps);
            AnchorBottom((RectTransform)_stepButton.transform, 0f, ButtonHeight);

            backButton.gameObject.SetActive(!onChoices || !twoSteps);
            AnchorBottom((RectTransform)backButton.transform, 0f, ButtonHeight);
            nextButton.gameObject.SetActive((!onChoices || !twoSteps) && _hasNext);
            AnchorBottom((RectTransform)nextButton.transform, ButtonHeight + ButtonGap, ButtonHeight);

            RefreshTabs();
            LayoutRebuilder.MarkLayoutForRebuild(_content);
        }

        private void GoToStep(int step)
        {
            if (step == 1 && !_reachedLearned) return;
            _step = step;
            LayoutPortrait();
        }

        private void OnNextStep()
        {
            _reachedLearned = true;
            GoToStep(1);
        }

        private void RefreshTabs()
        {
            StyleTab(_choicesTab, _step == 0, true);
            StyleTab(_learnedTab, _step == 1, _reachedLearned);
        }

        private static void StyleTab(Button tab, bool on, bool canTap)
        {
            var image = (Image)tab.targetGraphic;
            image.color = on ? Color.white : TabBar;
            tab.interactable = canTap && !on;
            var shadow = tab.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = on;

            var text = tab.GetComponentInChildren<TMP_Text>(true);
            text.color = on ? Slate : Muted;
            text.fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }

        private void ApplyFontSizes(bool portrait)
        {
            SetSize(titleText, portrait, 96f, TextAlignmentOptions.Center);
            SetSize(subtitleText, portrait, 58f, TextAlignmentOptions.Center);
            SetSize(ButtonText(backButton), portrait, 56f);
            SetSize(ButtonText(nextButton), portrait, 56f);

            // The cards and goals already on screen, and the templates for the next time.
            var templateMain = CardText(choiceCardTemplate, "Text");
            var templateSub = CardText(choiceCardTemplate, "SubText");
            foreach (Transform card in choiceList)
            {
                SetSize(CardText(card.gameObject, "Text"), portrait, 52f, null, templateMain);
                SetSize(CardText(card.gameObject, "SubText"), portrait, 42f, null, templateSub);
            }

            foreach (Transform item in learnList)
                SetSize(item.GetComponent<TMP_Text>(), portrait, 50f, null, learnItemTemplate);
        }

        // Portrait size, or the landscape size remembered for this text (or for the template it came from).
        private void SetSize(TMP_Text text, bool portrait, float portraitSize,
            TextAlignmentOptions? portraitAlign = null, TMP_Text template = null)
        {
            if (text == null) return;
            var key = _landscapeText.ContainsKey(text) ? text : template;
            if (key == null || !_landscapeText.TryGetValue(key, out var landscape)) return;

            text.fontSize = portrait ? portraitSize : landscape.size;
            if (portraitAlign.HasValue) text.alignment = portrait ? portraitAlign.Value : landscape.align;
        }

        private static TMP_Text ButtonText(Button button) =>
            button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;

        private static TMP_Text CardText(GameObject card, string child)
        {
            var t = card != null ? card.transform.Find(child) : null;
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        // ---------- Pieces that only exist in portrait ----------

        private void BuildPortraitPieces()
        {
            var sprite = backButton.image != null ? backButton.image.sprite : null;
            var font = titleText.font;

            _learnedFitter = learnedSection.GetComponent<ContentSizeFitter>();
            if (_learnedFitter == null) _learnedFitter = learnedSection.AddComponent<ContentSizeFitter>();
            _learnedFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            _learnedFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _learnedFitter.enabled = false;

            // Tab bar: a grey rounded strip with two tabs; the current one is white.
            var bar = new GameObject("PortraitTabs", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            _tabs = (RectTransform)bar.transform;
            _tabs.SetParent(_content, false);
            var barImage = bar.GetComponent<Image>();
            barImage.sprite = sprite;
            barImage.type = Image.Type.Sliced;
            barImage.color = TabBar;
            var barLayout = bar.GetComponent<HorizontalLayoutGroup>();
            barLayout.padding = new RectOffset(10, 10, 10, 10);
            barLayout.spacing = 10f;
            barLayout.childControlWidth = barLayout.childControlHeight = true;
            barLayout.childForceExpandWidth = barLayout.childForceExpandHeight = true;

            _choicesTab = NewTab("ChoicesTab", portraitChoicesTab, sprite, font);
            _learnedTab = NewTab("LearnedTab", portraitLearnedTab, sprite, font);
            _choicesTab.onClick.AddListener(() => GoToStep(0));
            _learnedTab.onClick.AddListener(() => GoToStep(1));

            // "Next" on the choices step: a copy of the orange Next Chapter button.
            var step = Instantiate(nextButton.gameObject, nextButton.transform.parent);
            step.name = "PortraitNextStepButton";
            _stepButton = step.GetComponent<Button>();
            _stepButton.onClick.RemoveAllListeners();
            _stepButton.onClick.AddListener(OnNextStep);
            var stepText = ButtonText(_stepButton);
            if (stepText != null)
            {
                stepText.text = portraitNextStepText;
                stepText.fontSize = 56f;
            }
        }

        private Button NewTab(string name, string label, Sprite sprite, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Shadow));
            go.transform.SetParent(_tabs, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            var shadow = go.GetComponent<Shadow>();
            shadow.effectColor = new Color(Slate.r, Slate.g, Slate.b, 0.15f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;

            var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            Stretch((RectTransform)textGo.transform, 0f, 0f, 0f, 0f);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.text = label;
            text.fontSize = 48f;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return button;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void AnchorTop(RectTransform rect, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(0f, -top - height);
            rect.offsetMax = new Vector2(0f, -top);
        }

        private static void AnchorBottom(RectTransform rect, float bottom, float height)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(0f, bottom);
            rect.offsetMax = new Vector2(0f, bottom + height);
        }
    }
}
