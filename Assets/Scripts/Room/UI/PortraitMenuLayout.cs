using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Room.UI
{
    // Resizes menu pieces when the phone is held upright, and puts side-by-side rows underneath
    // each other. Everything goes back to how it was set up in the scene in landscape.
    // Use it together with OrientationCanvasScaler on the same canvas.
    public class PortraitMenuLayout : MonoBehaviour
    {
        [Serializable]
        public class SizeOverride
        {
            public RectTransform target;
            [Tooltip("Width and height in portrait.")]
            public Vector2 size;

            [NonSerialized] public Vector2 landscapeSize;
        }

        [Serializable]
        public class FontOverride
        {
            public TMP_Text target;
            public float fontSize;

            [NonSerialized] public float landscapeFontSize;
        }

        [Serializable]
        public class LayoutElementOverride
        {
            public LayoutElement target;
            [Tooltip("Min and preferred width and height in portrait.")]
            public Vector2 size;

            [NonSerialized] public Vector2 landscapeMin;
            [NonSerialized] public Vector2 landscapePreferred;
        }

        [Serializable]
        public class StackRow
        {
            [Tooltip("A row with a Horizontal Layout Group; in portrait its children go underneath each other.")]
            public RectTransform row;
            [Tooltip("Let the layout size the children (e.g. a logo and its title). Off keeps each child's own size.")]
            public bool controlChildSize;
            public float spacing = 24f;
        }

        [SerializeField] private bool portraitMode = true;
        [SerializeField] private List<SizeOverride> sizes = new();
        [SerializeField] private List<FontOverride> fonts = new();
        [SerializeField] private List<LayoutElementOverride> layoutElements = new();
        [SerializeField] private List<StackRow> stackRows = new();

        private bool? _appliedPortrait;
        private readonly Dictionary<RectTransform, Saved> _landscapeRows = new();

        private void Awake()
        {
            foreach (var s in sizes)
                if (s.target != null) s.landscapeSize = s.target.sizeDelta;

            foreach (var f in fonts)
                if (f.target != null) f.landscapeFontSize = f.target.fontSize;

            foreach (var e in layoutElements)
            {
                if (e.target == null) continue;
                e.landscapeMin = new Vector2(e.target.minWidth, e.target.minHeight);
                e.landscapePreferred = new Vector2(e.target.preferredWidth, e.target.preferredHeight);
            }

            // Remember each row's landscape layout (and its children's sizes) before anything changes.
            foreach (var r in stackRows)
            {
                if (r.row == null) continue;
                var group = r.row.GetComponent<HorizontalOrVerticalLayoutGroup>();
                if (group != null) _landscapeRows[r.row] = new Saved(group);
            }

            Apply();
        }

        private void Update()
        {
            Apply();
        }

        private void Apply()
        {
            var portrait = portraitMode && Screen.height > Screen.width;
            if (_appliedPortrait == portrait) return;
            _appliedPortrait = portrait;

            foreach (var s in sizes)
                if (s.target != null) s.target.sizeDelta = portrait ? s.size : s.landscapeSize;

            foreach (var f in fonts)
                if (f.target != null) f.target.fontSize = portrait ? f.fontSize : f.landscapeFontSize;

            foreach (var e in layoutElements)
            {
                if (e.target == null) continue;
                var min = portrait ? e.size : e.landscapeMin;
                var preferred = portrait ? e.size : e.landscapePreferred;
                e.target.minWidth = min.x;
                e.target.minHeight = min.y;
                e.target.preferredWidth = preferred.x;
                e.target.preferredHeight = preferred.y;
            }

            foreach (var r in stackRows)
                if (r.row != null) SetStacked(r, portrait);
        }

        // A GameObject can only have one layout group, so the row's group is swapped.
        private void SetStacked(StackRow r, bool stacked)
        {
            var go = r.row.gameObject;
            var current = go.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (stacked == current is VerticalLayoutGroup) return;

            var saved = current != null ? new Saved(current) : null;
            if (current != null) DestroyImmediate(current);

            HorizontalOrVerticalLayoutGroup group = stacked
                ? go.AddComponent<VerticalLayoutGroup>()
                : go.AddComponent<HorizontalLayoutGroup>();

            if (stacked)
            {
                group.padding = saved?.Padding ?? new RectOffset();
                group.spacing = r.spacing;
                group.childAlignment = TextAnchor.MiddleCenter;
                group.childControlWidth = group.childControlHeight = r.controlChildSize;
                group.childForceExpandWidth = group.childForceExpandHeight = false;
            }
            else
            {
                (_landscapeRows.TryGetValue(r.row, out var original) ? original : saved)?.ApplyTo(group);
            }

            LayoutRebuilder.MarkLayoutForRebuild(r.row);
        }

        // The landscape row's layout settings, to put back after portrait. The children's sizes are
        // kept too: in portrait the layout may resize them, and in landscape it might not set them back.
        private class Saved
        {
            public readonly RectOffset Padding;
            private readonly List<(RectTransform child, Vector2 size)> _childSizes = new();
            private readonly float _spacing;
            private readonly TextAnchor _alignment;
            private readonly bool _controlWidth, _controlHeight, _expandWidth, _expandHeight, _reverse;

            public Saved(HorizontalOrVerticalLayoutGroup g)
            {
                Padding = new RectOffset(g.padding.left, g.padding.right, g.padding.top, g.padding.bottom);
                _spacing = g.spacing;
                _alignment = g.childAlignment;
                _controlWidth = g.childControlWidth;
                _controlHeight = g.childControlHeight;
                _expandWidth = g.childForceExpandWidth;
                _expandHeight = g.childForceExpandHeight;
                _reverse = g.reverseArrangement;

                foreach (Transform child in g.transform)
                    if (child is RectTransform rect) _childSizes.Add((rect, rect.sizeDelta));
            }

            public void ApplyTo(HorizontalOrVerticalLayoutGroup g)
            {
                g.padding = new RectOffset(Padding.left, Padding.right, Padding.top, Padding.bottom);
                g.spacing = _spacing;
                g.childAlignment = _alignment;
                g.childControlWidth = _controlWidth;
                g.childControlHeight = _controlHeight;
                g.childForceExpandWidth = _expandWidth;
                g.childForceExpandHeight = _expandHeight;
                g.reverseArrangement = _reverse;

                foreach (var (child, size) in _childSizes)
                    if (child != null) child.sizeDelta = size;
            }
        }
    }
}
