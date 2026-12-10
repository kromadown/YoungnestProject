using System.Collections.Generic;
using Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MainMenu
{
    // The level select when the phone is held upright: one big card per chapter that the player
    // swipes through (or steps through with the ‹ › buttons), instead of the dropdown list.
    // The cards are built in code the first time portrait is shown, and use the same sprite and
    // font as the landscape screen, so nothing extra has to be set up in the scene.
    public partial class LevelSelectScreen
    {
        [Header("Portrait (phone held upright)")]
        [SerializeField] private Sprite portraitCircleSprite;
        [SerializeField] private Sprite portraitLockSprite;
        [SerializeField] private string portraitLevelFormat = "Level {0}";
        [SerializeField] private string portraitChapterFormat = "Chapter {0}";
        [SerializeField] private string portraitPlayText = "Play";
        [SerializeField] private string portraitReplayText = "Play again";
        [SerializeField] private string portraitLockedText = "Locked";
        [Tooltip("{0} is the number of the chapter to finish first.")]
        [SerializeField] private string portraitUnlockHintFormat = "Finish Chapter {0} to unlock.";
        [SerializeField] private string portraitCompletedText = "COMPLETED";
        [SerializeField] private string portraitBackText = "Back to Menu";
        [Tooltip("How far (in canvas units) a swipe has to travel to change chapter.")]
        [SerializeField, Min(10)] private float swipeDistance = 120f;

        private static readonly Color Orange = new(1f, 0.5059f, 0.1843f);
        private static readonly Color Slate = new(0.1843f, 0.2824f, 0.3451f);
        private static readonly Color Muted = new(0.4196f, 0.4863f, 0.5294f);
        private static readonly Color LockedPicture = new(0.3647f, 0.4275f, 0.4706f);
        private static readonly Color LockedButton = new(0.8941f, 0.9098f, 0.9216f);
        private static readonly Color LockedButtonText = new(0.5412f, 0.5922f, 0.6235f);
        private static readonly Color DotOff = new(0.8118f, 0.8471f, 0.8706f);

        private readonly List<ChapterData> _cards = new();
        private readonly List<int> _cardLevel = new();
        private readonly List<Image> _dots = new();
        private int _cardIndex;
        private bool? _portraitShown;
        private float _cardOffset;
        private bool _dragging;
        private float _laidOutHeight = -1f;
        private ChapterData _shownChapter;

        private RectTransform _portraitRoot;
        private RectTransform _card;
        private RectTransform _dotRow;
        private TMP_Text _levelText, _chapterText, _nameText, _descriptionText, _buttonText;
        private Image _picture, _buttonImage;
        private GameObject _ribbon, _lockBadge;
        private Button _cardButton, _prevButton, _nextButton;
        private Outline _buttonOutline;

        private const float CardPad = 48f;
        private const float CardButtonHeight = 140f;
        private const float MaxPictureHeight = 560f;

        private static bool IsPortrait => Screen.height > Screen.width;

        private void Update()
        {
            if (levelPanel == null || !levelPanel.activeInHierarchy) return;
            if (_portraitShown != IsPortrait) ApplyOrientation();

            // The canvas can change size a frame after rotating, so fit the card again.
            if (_card != null && _card.gameObject.activeInHierarchy && !Mathf.Approximately(_card.rect.height, _laidOutHeight))
                LayoutCard();

            // Slide the card back to the middle after a swipe or a page change.
            if (_card != null && !_dragging && !Mathf.Approximately(_cardOffset, 0f))
            {
                _cardOffset = Mathf.Lerp(_cardOffset, 0f, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                if (Mathf.Abs(_cardOffset) < 0.5f) _cardOffset = 0f;
                _card.anchoredPosition = new Vector2(_cardOffset, _card.anchoredPosition.y);
            }
        }

        // Shows the dropdown list in landscape and the swipe cards in portrait.
        // Turning the phone keeps the card the player was on; opening the screen starts at their next chapter.
        private void ApplyOrientation(bool startAtNextChapter = false)
        {
            var portrait = IsPortrait;
            _portraitShown = portrait;

            if (portrait && _portraitRoot == null) BuildPortrait();

            foreach (Transform child in levelPanel.transform)
            {
                if (_portraitRoot != null && child == _portraitRoot) continue;
                child.gameObject.SetActive(!portrait);
            }

            if (_portraitRoot != null) _portraitRoot.gameObject.SetActive(portrait);
            if (portrait) SetupCards(startAtNextChapter);
        }

        // Called by Show(): the cards always open at the player's next chapter.
        private void ShowForOrientation()
        {
            _portraitShown = null;
            _shownChapter = null;
            ApplyOrientation(startAtNextChapter: true);
        }

        private void SetupCards(bool startAtNextChapter)
        {
            _cards.Clear();
            _cardLevel.Clear();
            for (var l = 0; l < levels.Count; l++)
            {
                var level = levels[l];
                if (level == null) continue;
                foreach (var chapter in level.Chapters)
                {
                    if (chapter == null) continue;
                    _cards.Add(chapter);
                    _cardLevel.Add(l + 1);
                }
            }

            ChapterProgress.TryFindInProgress(levels, out _, out var current);
            if (current == null) ChapterProgress.TryFindNextToPlay(levels, out _, out current);

            _cardIndex = 0;
            if (!startAtNextChapter && _shownChapter != null && _cards.Contains(_shownChapter))
                _cardIndex = _cards.IndexOf(_shownChapter);
            else if (ChapterProgress.HasStarted && current != null && IsUnlocked(current))
                _cardIndex = Mathf.Max(0, _cards.IndexOf(current));

            _cardOffset = 0f;
            ShowCard();
        }

        private void ShowCard()
        {
            if (_cards.Count == 0)
            {
                _card.gameObject.SetActive(false);
                _prevButton.gameObject.SetActive(false);
                _nextButton.gameObject.SetActive(false);
                _levelText.text = "";
                return;
            }

            _card.gameObject.SetActive(true);
            LayoutCard();
            _card.anchoredPosition = new Vector2(_cardOffset, _card.anchoredPosition.y);

            var chapter = _cards[_cardIndex];
            _shownChapter = chapter;
            var unlocked = IsUnlocked(chapter);
            var completed = ChapterProgress.IsCompleted(chapter);
            var number = ChapterProgress.GetChapterNumber(chapter, levels);

            _levelText.text = string.Format(portraitLevelFormat, _cardLevel[_cardIndex]);
            _chapterText.text = string.Format(portraitChapterFormat, number);
            _nameText.text = chapter.DisplayName;

            if (unlocked)
            {
                _descriptionText.text = PlayerProfile.FillName(chapter.Description);
            }
            else
            {
                var previous = _cardIndex > 0 ? _cards[_cardIndex - 1] : null;
                var previousNumber = previous != null ? ChapterProgress.GetChapterNumber(previous, levels) : 0;
                _descriptionText.text = string.Format(portraitUnlockHintFormat, previousNumber);
            }

            // Picture: the chapter's screenshot, or the placeholder colour. Darkened when locked.
            var hasScreenshot = chapter.Screenshot != null;
            _picture.sprite = chapter.Screenshot;
            _picture.color = !unlocked
                ? (hasScreenshot ? new Color(0.45f, 0.45f, 0.45f) : LockedPicture)
                : (hasScreenshot ? Color.white : screenshotPlaceholderColor);
            _lockBadge.SetActive(!unlocked);
            _ribbon.SetActive(unlocked && completed);

            // Button: orange Play, outlined Play again, or a greyed-out Locked that can't be tapped.
            _cardButton.interactable = unlocked;
            _buttonOutline.enabled = unlocked && completed;
            if (!unlocked)
            {
                _buttonImage.color = LockedButton;
                _buttonText.text = portraitLockedText;
                _buttonText.color = LockedButtonText;
                _buttonText.fontStyle = FontStyles.Bold;
            }
            else if (completed)
            {
                _buttonImage.color = Color.white;
                _buttonText.text = portraitReplayText;
                _buttonText.color = Slate;
                _buttonText.fontStyle = FontStyles.Normal;
            }
            else
            {
                _buttonImage.color = Orange;
                _buttonText.text = portraitPlayText;
                _buttonText.color = Color.white;
                _buttonText.fontStyle = FontStyles.Bold;
            }

            _prevButton.gameObject.SetActive(_cardIndex > 0);
            _nextButton.gameObject.SetActive(_cardIndex < _cards.Count - 1);
            RefreshDots();
        }

        // The picture gets smaller on shorter screens (e.g. a tablet held upright) so the name,
        // description and button always fit.
        private void LayoutCard()
        {
            const float pictureTop = CardPad + 80f + 24f;
            // Everything on the card except the picture: name, a little description and the button.
            const float rest = pictureTop + 36f + 96f + 12f + 120f + 24f + CardButtonHeight + CardPad;

            _laidOutHeight = _card.rect.height;
            var pictureHeight = Mathf.Clamp(_card.rect.height - rest, 200f, MaxPictureHeight);
            AnchorTop(_picture.rectTransform, pictureTop, pictureHeight, CardPad);

            var nameTop = pictureTop + pictureHeight + 36f;
            AnchorTop(_nameText.rectTransform, nameTop, 96f, CardPad);
            Stretch(_descriptionText.rectTransform, CardPad, CardPad + CardButtonHeight + 24f, CardPad, nameTop + 96f + 12f);
        }

        // One dot per chapter in the current card's level.
        private void RefreshDots()
        {
            foreach (var dot in _dots) Destroy(dot.gameObject);
            _dots.Clear();

            var level = _cardLevel[_cardIndex];
            for (var i = 0; i < _cards.Count; i++)
            {
                if (_cardLevel[i] != level) continue;

                var dot = NewImage("Dot", _dotRow, portraitCircleSprite, i == _cardIndex ? Orange : DotOff);
                dot.type = Image.Type.Simple;
                dot.raycastTarget = false;
                var element = dot.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = element.preferredHeight = 28f;
                _dots.Add(dot);
            }
        }

        private void GoToCard(int index, float slideFrom)
        {
            if (index < 0 || index >= _cards.Count || index == _cardIndex) return;
            _cardIndex = index;
            _cardOffset = slideFrom;
            ShowCard();
        }

        private void OnCardButton()
        {
            if (_cards.Count == 0) return;
            _selectedChapter = _cards[_cardIndex];
            OnPlay();
        }

        private float CanvasScale()
        {
            var canvas = levelPanel.GetComponentInParent<Canvas>();
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }

        private void OnSwipeDragged(float pixels)
        {
            if (_cards.Count == 0) return;
            _dragging = true;
            _cardOffset = pixels / CanvasScale();
            _card.anchoredPosition = new Vector2(_cardOffset, _card.anchoredPosition.y);
        }

        private void OnSwipeReleased(float pixels)
        {
            _dragging = false;
            var distance = pixels / CanvasScale();
            if (distance <= -swipeDistance && _cardIndex < _cards.Count - 1) GoToCard(_cardIndex + 1, 400f);
            else if (distance >= swipeDistance && _cardIndex > 0) GoToCard(_cardIndex - 1, -400f);
        }

        // ---------- Building the portrait screen ----------

        private void BuildPortrait()
        {
            var roundSprite = playButton.image != null ? playButton.image.sprite : null;
            var font = breadcrumbText != null ? breadcrumbText.font : null;

            _portraitRoot = NewRect("PortraitLevelSelect", levelPanel.transform);
            Stretch(_portraitRoot, 0, 0, 0, 0);

            // Heading: "Level 1".
            _levelText = NewText("LevelText", _portraitRoot, font, 80, Slate, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorTop(_levelText.rectTransform, 0f, 120f);

            // Back to Menu, at the bottom.
            var back = NewButton("BackButton", _portraitRoot, roundSprite, Color.white, out var backText, font, 56);
            backText.text = portraitBackText;
            backText.color = Slate;
            back.gameObject.AddComponent<Outline>().effectColor = Slate;
            AnchorBottom((RectTransform)back.transform, 0f, 140f);
            back.onClick.AddListener(() => BackToMenuRequested?.Invoke());

            // Dots, above the Back button.
            _dotRow = NewRect("Dots", _portraitRoot);
            AnchorBottom(_dotRow, 180f, 30f);
            var dotLayout = _dotRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dotLayout.spacing = 24f;
            dotLayout.childAlignment = TextAnchor.MiddleCenter;
            dotLayout.childControlWidth = dotLayout.childControlHeight = true;
            dotLayout.childForceExpandWidth = dotLayout.childForceExpandHeight = false;

            // The card, between the heading and the dots.
            var cardImage = NewImage("Card", _portraitRoot, roundSprite, Color.white);
            _card = cardImage.rectTransform;
            Stretch(_card, 0f, 250f, 0f, 150f);
            var shadow = cardImage.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Slate.r, Slate.g, Slate.b, 0.18f);
            shadow.effectDistance = new Vector2(0f, -8f);
            var swipe = cardImage.gameObject.AddComponent<SwipeArea>();
            swipe.Dragged += OnSwipeDragged;
            swipe.Released += OnSwipeReleased;

            const float pad = CardPad;

            _chapterText = NewText("ChapterText", _card, font, 56, Orange, FontStyles.Bold, TextAlignmentOptions.Center);
            AnchorTop(_chapterText.rectTransform, pad, 80f, pad);

            _picture = NewImage("Picture", _card, roundSprite, screenshotPlaceholderColor);
            _picture.raycastTarget = false;
            _picture.gameObject.AddComponent<RectMask2D>();

            // "COMPLETED" ribbon across the picture's top-right corner.
            var ribbon = NewImage("CompletedRibbon", _picture.rectTransform, null, Orange);
            ribbon.raycastTarget = false;
            var ribbonRect = ribbon.rectTransform;
            ribbonRect.anchorMin = ribbonRect.anchorMax = new Vector2(1f, 1f);
            ribbonRect.sizeDelta = new Vector2(520f, 76f);
            ribbonRect.anchoredPosition = new Vector2(-110f, -110f);
            ribbonRect.localRotation = Quaternion.Euler(0f, 0f, -35f);
            var ribbonText = NewText("Text", ribbonRect, font, 38, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(ribbonText.rectTransform, 0, 0, 0, 0);
            ribbonText.text = portraitCompletedText;
            _ribbon = ribbon.gameObject;

            // Big lock in the middle of a darkened picture.
            var badge = NewImage("LockBadge", _picture.rectTransform, portraitCircleSprite, new Color(1f, 1f, 1f, 0.92f));
            badge.type = Image.Type.Simple;
            badge.raycastTarget = false;
            var badgeRect = badge.rectTransform;
            badgeRect.anchorMin = badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
            badgeRect.sizeDelta = new Vector2(210f, 210f);
            var lockIcon = NewImage("LockIcon", badgeRect, portraitLockSprite, Slate);
            lockIcon.type = Image.Type.Simple;
            lockIcon.preserveAspect = true;
            lockIcon.raycastTarget = false;
            lockIcon.rectTransform.anchorMin = lockIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            lockIcon.rectTransform.sizeDelta = new Vector2(120f, 120f);
            _lockBadge = badge.gameObject;

            _nameText = NewText("NameText", _card, font, 72, Slate, FontStyles.Bold, TextAlignmentOptions.TopLeft);

            _descriptionText = NewText("DescriptionText", _card, font, 46, Slate, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            _descriptionText.textWrappingMode = TextWrappingModes.Normal;
            _descriptionText.overflowMode = TextOverflowModes.Ellipsis;

            _cardButton = NewButton("PlayButton", _card, roundSprite, Orange, out _buttonText, font, 56);
            _buttonImage = (Image)_cardButton.targetGraphic;
            _buttonOutline = _cardButton.gameObject.AddComponent<Outline>();
            _buttonOutline.effectColor = Slate;
            AnchorBottom((RectTransform)_cardButton.transform, pad, CardButtonHeight, pad);
            var colors = _cardButton.colors;
            colors.disabledColor = Color.white;
            _cardButton.colors = colors;
            _cardButton.onClick.AddListener(OnCardButton);

            // ‹ › buttons on the card's sides, for players who don't swipe.
            _prevButton = NewArrow("PrevButton", "‹", 0f, roundSprite, font);
            _nextButton = NewArrow("NextButton", "›", 1f, roundSprite, font);
            _prevButton.onClick.AddListener(() => GoToCard(_cardIndex - 1, -400f));
            _nextButton.onClick.AddListener(() => GoToCard(_cardIndex + 1, 400f));
        }

        private Button NewArrow(string name, string label, float side, Sprite sprite, TMP_FontAsset font)
        {
            var button = NewButton(name, _portraitRoot, sprite, Color.white, out var text, font, 90);
            text.text = label;
            text.color = Slate;
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(side, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(96f, 150f);
            // The card's middle sits (250 - 150) / 2 above the panel's middle.
            rect.anchoredPosition = new Vector2(side < 0.5f ? 6f : -6f, 50f);
            var shadow = button.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(Slate.r, Slate.g, Slate.b, 0.25f);
            shadow.effectDistance = new Vector2(0f, -5f);
            return button;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return image;
        }

        private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, float size, Color color,
            FontStyles style, TextAlignmentOptions alignment)
        {
            var text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }

        private static Button NewButton(string name, Transform parent, Sprite sprite, Color color, out TMP_Text label,
            TMP_FontAsset font, float fontSize)
        {
            var image = NewImage(name, parent, sprite, color);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            label = NewText("Text", image.rectTransform, font, fontSize, Slate, FontStyles.Normal, TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 0, 0, 0, 0);
            return button;
        }

        // Fills the parent, inset by the given margins.
        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        // Full width (minus side margins), a fixed height, a set distance from the top.
        private static void AnchorTop(RectTransform rect, float top, float height, float sides = 0f)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(sides, -top - height);
            rect.offsetMax = new Vector2(-sides, -top);
        }

        // Full width (minus side margins), a fixed height, a set distance from the bottom.
        private static void AnchorBottom(RectTransform rect, float bottom, float height, float sides = 0f)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(sides, bottom);
            rect.offsetMax = new Vector2(-sides, bottom + height);
        }
    }
}
