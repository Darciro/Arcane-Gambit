using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The commander's manual of the "11 · Como jogar" doc: the sections on the left and the open page on the right,
    /// an illustration on top and the text under it, split into Summary and How it works. The pages read, the last one
    /// open and the revision of each section seen are kept in PlayerPrefs. A section whose rules changed after the
    /// player last opened it gets a higher Revision here, and shows the "New" seal until it is opened again.
    /// </summary>
    public sealed class HowToPlay : MonoBehaviour
    {
        public const string SceneName = "HowToPlay";

        const float W = 1920f, H = 1080f;
        const string ReadKey = "howto.read", LastKey = "howto.last", RevisionKey = "howto.rev.";

        sealed class Section
        {
            public readonly string Id;
            public readonly int Pages, Revision;

            public Section(string id, int pages, int revision = 0)
            {
                Id = id;
                Pages = pages;
                Revision = revision;
            }

            public string Name => Loc.Get($"ui.manual.{Id}.name");
        }

        static readonly Section[] Sections =
        {
            new Section("Objective", 2), new Section("Pieces", 4), new Section("Turn", 3), new Section("Morale", 3),
            new Section("Captures", 3), new Section("Cards", 3), new Section("Kinds", 2), new Section("Weather", 2),
            new Section("Formations", 3, 1), new Section("Sovereign", 3, 1), new Section("Deck", 1),
        };

        // Lists that read better side by side, as the doc lays them out.
        static readonly HashSet<string> GridPages = new HashSet<string> { "Weather.2", "Formations.2" };

        static readonly Color NavHover = new Color(0.962f, 0.946f, 0.903f);
        static readonly Color NumberOn = Ui.Hex(0xF0B29E);
        static readonly Color CurrentMark = Ui.Hex(0xD9735C);
        static readonly Color SecondaryFill = new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.75f);

        public static int SectionCount => Sections.Length;

        static int PageCount
        {
            get
            {
                int n = 0;
                foreach (var s in Sections) n += s.Pages;
                return n;
            }
        }

        RectTransform _stage, _screen;
        readonly HashSet<string> _read = new HashSet<string>();
        int _section, _page;

        static string PageKey(int section, int page) => $"{Sections[section].Id}.{page}";

        void Start()
        {
            Time.timeScale = 1f;
            Ui.SetCursor(CursorKind.Default);
            GameAudio.PlayMusic(Playlist.Menu);
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            if (Camera.main != null) Camera.main.backgroundColor = Ui.Table;

            bool phone = UiProfile.Mobile;
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UiProfile.Apply(go.GetComponent<CanvasScaler>(), phone ? UiSize.Mobile : UiSize.Medium);
            var canvas = (RectTransform)go.transform;
            Ui.Stretch(Ui.Image(canvas, "Background", Ui.Art("Background"), 0, 0, 0, 0).rectTransform);
            var area = phone ? UiProfile.MobileArea : new Vector2(W, H);
            _stage = Ui.Rect(canvas, "Stage", 0, 0, area.x, area.y);
            _stage.anchorMin = _stage.anchorMax = _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.anchoredPosition = Vector2.zero;

            Load();
            Show(_section, _page);
        }

        void Update()
        {
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null) events.SetSelectedGameObject(null);

            var keys = Keyboard.current;
            if (keys == null || SceneTransition.Busy) return;
            if (keys.escapeKey.wasPressedThisFrame) Back();
            else if (keys.upArrowKey.wasPressedThisFrame && _section > 0) Show(_section - 1, 1);
            else if (keys.downArrowKey.wasPressedThisFrame && _section < Sections.Length - 1) Show(_section + 1, 1);
            else if (keys.leftArrowKey.wasPressedThisFrame) Previous();
            else if (keys.rightArrowKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Next();
        }

        static void Back() => MainMenu.ReturnToPlay();

        bool AtStart => _section == 0 && _page == 1;
        bool AtEnd => _section == Sections.Length - 1 && _page == Sections[_section].Pages;

        void Previous()
        {
            if (_page > 1) Show(_section, _page - 1);
            else if (_section > 0) Show(_section - 1, Sections[_section - 1].Pages);
        }

        void Next()
        {
            if (_page < Sections[_section].Pages) Show(_section, _page + 1);
            else if (_section < Sections.Length - 1) Show(_section + 1, 1);
        }

        void Load()
        {
            _read.Clear();
            foreach (string key in PlayerPrefs.GetString(ReadKey, "").Split(','))
                if (key.Length > 0) _read.Add(key);
            _section = 0;
            _page = 1;
            string[] last = PlayerPrefs.GetString(LastKey, "").Split('.');
            if (last.Length != 2 || !int.TryParse(last[1], out int page)) return;
            for (int i = 0; i < Sections.Length; i++)
                if (Sections[i].Id == last[0])
                {
                    _section = i;
                    _page = Mathf.Clamp(page, 1, Sections[i].Pages);
                }
        }

        void Show(int section, int page)
        {
            _section = section;
            _page = Mathf.Clamp(page, 1, Sections[section].Pages);
            string key = PageKey(_section, _page);
            _read.Add(key);
            PlayerPrefs.SetString(ReadKey, string.Join(",", _read));
            PlayerPrefs.SetString(LastKey, key);
            var s = Sections[_section];
            PlayerPrefs.SetInt(RevisionKey + s.Id, Mathf.Max(s.Revision, PlayerPrefs.GetInt(RevisionKey + s.Id, 0)));
            PlayerPrefs.Save();

            if (_screen != null) Destroy(_screen.gameObject);
            _screen = Ui.Rect(_stage, "Screen", 0, 0, _stage.sizeDelta.x, _stage.sizeDelta.y);
            if (UiProfile.Mobile) BuildMobile();
            else BuildDesktop();
        }

        bool IsNew(int section)
        {
            var s = Sections[section];
            return s.Revision > PlayerPrefs.GetInt(RevisionKey + s.Id, 0);
        }

        bool AllRead(int section)
        {
            for (int p = 1; p <= Sections[section].Pages; p++)
                if (!_read.Contains(PageKey(section, p))) return false;
            return true;
        }

        int ReadCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Sections.Length; i++)
                    for (int p = 1; p <= Sections[i].Pages; p++)
                        if (_read.Contains(PageKey(i, p))) n++;
                return n;
            }
        }

        string Kicker => $"{Ui.Roman(_section + 1)} · {Sections[_section].Name}";
        string PageText(string field) => Loc.Get($"ui.manual.{Sections[_section].Id}.{_page}.{field}");

        List<string> Items
        {
            get
            {
                var items = new List<string>();
                string prefix = $"ui.manual.{Sections[_section].Id}.{_page}.item";
                for (int i = 1; Loc.HasKey(prefix + i); i++) items.Add(Loc.Get(prefix + i));
                return items;
            }
        }

        string NextLabel => _page < Sections[_section].Pages ? Loc.Get("ui.manual.next")
            : !AtEnd ? Loc.Get("ui.manual.nextSection") : Loc.Get("ui.manual.end");

        string Illustration => $"HowTo_{Sections[_section].Id}_{_page:00}";

        void BuildDesktop()
        {
            var eyebrow = Ui.Text(_screen, Loc.Get("ui.manual.eyebrow"), Ui.TitleFont, 15f, Ui.Rubric, 72f, 42f, 560f, 20f);
            eyebrow.characterSpacing = 20f;
            Ui.Text(_screen, Ui.Initial(Loc.Get("ui.manual.title"), 125), Ui.TitleFont, 58f, Ui.InkText, 72f, 62f, 560f,
                66f, TextAlignmentOptions.BottomLeft).textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(_screen, Loc.Format("ui.manual.subtitle", Sections.Length, PageCount), Ui.ItalicFont, 20f, Ui.InkBody,
                72f, 136f, 560f, 26f).textWrappingMode = TextWrappingModes.NoWrap;

            for (int i = 0; i < Sections.Length; i++) NavButton(i, 72f, 196f + i * 68f);

            var label = Ui.Text(_screen, Loc.Get("ui.manual.read"), Ui.TitleFont, 16f, Ui.InkSoft, 72f, 950f, 300f, 22f,
                TextAlignmentOptions.BottomLeft);
            label.characterSpacing = 14f;
            Ui.Text(_screen, Loc.Format("ui.manual.readCount", ReadCount, PageCount), Ui.BodyFont, 18f, Ui.InkText, 272f,
                950f, 300f, 22f, TextAlignmentOptions.BottomRight);
            var bar = CareerUi.Bar(_screen, 72f, 981f, 500f, 10f);
            CareerUi.Segment(bar, 0f, (float)ReadCount / PageCount, Ui.Rubric);

            const float px = 640f, py = 48f, pw = 1216f, ph = 948f, pad = 34f;
            var panel = Ui.Modal(_screen, px, py, pw, ph);
            Page(panel, pad, pad, pw - pad * 2f, phone: false);
            PageFooter(panel, pad, ph - 26f - 54f, pw - pad * 2f, 54f, phone: false);
            KeysAndBack();
        }

        void NavButton(int index, float x, float y)
        {
            const float w = 500f, h = 60f;
            bool current = index == _section;
            var s = Sections[index];
            var root = Ui.Rect(_screen, s.Id, x + (current ? 10f : 0f), y, w, h);
            if (current)
            {
                var shadow = Ui.Sliced(root, "Shadow", Ui.Art("Card_Shadow"), -14f, 4f, w + 28f, h + 22f);
                shadow.pixelsPerUnitMultiplier = 60f / 18f;
            }
            var face = Ui.Sliced(root, "Face", current ? Ui.MenuButtonHover : Ui.MenuButton, 0f, 0f, w, h, raycast: true);
            Ui.Text(root, Ui.Roman(index + 1), Ui.TitleFont, 20f, current ? NumberOn : Ui.Rubric, 6f, 0f, 58f, h,
                TextAlignmentOptions.Center);
            var name = Ui.Text(root, s.Name, Ui.TitleFont, 25f, current ? Ui.Cream : Ui.InkText, 64f, 0f, w - 64f - 44f, h,
                TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 2f;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            if (current) Ui.Diamond(root, w - 31f, h * 0.5f, 10f, CurrentMark);
            else if (AllRead(index))
                Ui.Image(root, "Read", Ui.Art("Icon_Tick"), w - 18f - 24f, (h - 24f) * 0.5f, 24f, 24f).color = Ui.InkSoft;
            if (IsNew(index)) NewSeal(root, -12f, -12f, 14f);
            if (current) return;

            Ui.MakeButton(face, () => Show(index, 1)).transition = Selectable.Transition.None;
            Ui.OnHover(face.gameObject, () => Hover(true), () => Hover(false));

            void Hover(bool on)
            {
                face.color = on ? NavHover : Color.white;
                root.anchoredPosition = new Vector2(x + (on ? 3f : 0f), -y);
            }
        }

        static void NewSeal(RectTransform parent, float x, float y, float size)
        {
            string text = Loc.Get("ui.manual.new");
            float h = size + 9f;
            var seal = Ui.Rect(parent, "New", x, y, 0f, h);
            var face = Ui.Sliced(seal, "Face", Ui.Boxed(Ui.Rubric, Ui.RubricDark, 2, 0, 0), 0f, 0f, 0f, h);
            var label = Ui.Text(seal, text, Ui.TitleFont, size, Ui.Cream, 0f, 0f, 0f, h, TextAlignmentOptions.Center);
            label.characterSpacing = 10f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float w = label.GetPreferredValues(text).x + size * 1.4f;
            seal.sizeDelta = face.rectTransform.sizeDelta = label.rectTransform.sizeDelta = new Vector2(w, h);
            Ui.Centered(seal).localRotation = Quaternion.Euler(0f, 0f, 7f);
        }

        // The page component: kicker and page number, title, the illustration, then Summary and How it works.
        float Page(RectTransform parent, float x, float y, float w, bool phone)
        {
            float kick = phone ? 11f : 16f;
            var kicker = Ui.Text(parent, Kicker, Ui.TitleFont, kick, Ui.Rubric, x, y, w * 0.7f, kick * 1.35f,
                TextAlignmentOptions.BottomLeft);
            kicker.characterSpacing = 18f;
            kicker.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(parent, Loc.Format("ui.manual.page", _page, Sections[_section].Pages), Ui.ItalicFont, phone ? 12f : 17f,
                Ui.InkSoft, x + w * 0.5f, y, w * 0.5f, kick * 1.35f, TextAlignmentOptions.BottomRight);
            return phone ? y + kick * 1.35f : Body(parent, x, y + kick * 1.35f + 12f, w, false);
        }

        float Body(RectTransform parent, float x, float y, float w, bool phone)
        {
            float titleSize = phone ? 22f : 44f;
            var title = Ui.Text(parent, Ui.Initial(PageText("title"), 122), Ui.TitleFont, titleSize, Ui.InkText, x, y, w,
                titleSize * 1.15f, TextAlignmentOptions.BottomLeft);
            title.textWrappingMode = phone ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            float titleH = phone ? Mathf.Max(titleSize * 1.15f, Measure(title, w)) : titleSize * 1.15f;
            title.rectTransform.sizeDelta = new Vector2(w, titleH);
            y += titleH + (phone ? 10f : 16f);

            float figH = w * 400f / 1148f;
            Ui.Image(parent, "Illustration", Ui.Art(Illustration), x, y, w, figH).preserveAspect = true;
            y += figH + (phone ? 12f : 16f);

            float head = phone ? 12f : 17f, text = phone ? 13.5f : 19.5f, item = phone ? 13f : 18.5f;
            var items = Items;
            if (phone || GridPages.Contains(PageKey(_section, _page)))
            {
                y = Heading(parent, Loc.Get("ui.manual.summary"), x, y, w, head);
                y = Paragraph(parent, PageText("summary"), x, y + (phone ? 5f : 9f), w, text) + (phone ? 12f : 12f);
                y = Heading(parent, Loc.Get("ui.manual.how"), x, y, w, head);
                if (phone) return List(parent, items, 0, 1, x, y, w, item, phone);
                float colW = (w - 48f) * 0.5f;
                float left = y, right = y;
                for (int i = 0; i < items.Count; i += 2)
                {
                    float rowY = Mathf.Max(left, right);
                    left = List(parent, items, i, 1, x, rowY, colW, 18f, false);
                    right = i + 1 < items.Count ? List(parent, items, i + 1, 1, x + colW + 48f, rowY, colW, 18f, false) : rowY;
                }
                return Mathf.Max(left, right);
            }
            float col = (w - 48f) * 0.5f;
            float summaryEnd = Paragraph(parent, PageText("summary"), x, Heading(parent, Loc.Get("ui.manual.summary"), x, y,
                col, head) + 9f, col, text);
            float listEnd = List(parent, items, 0, items.Count, x + col + 48f,
                Heading(parent, Loc.Get("ui.manual.how"), x + col + 48f, y, col, head), col, item, false);
            return Mathf.Max(summaryEnd, listEnd);
        }

        static float Measure(TextMeshProUGUI text, float w) => text.GetPreferredValues(text.text, w, 0f).y;

        static float Heading(RectTransform parent, string title, float x, float y, float w, float size)
        {
            var head = Ui.Text(parent, title, Ui.TitleFont, size, Ui.InkSoft, x, y, w, size * 1.3f,
                TextAlignmentOptions.MidlineLeft);
            head.characterSpacing = 16f;
            head.textWrappingMode = TextWrappingModes.NoWrap;
            float tw = head.GetPreferredValues(title).x + 12f, mid = y + size * 0.65f;
            Ui.Line(parent, x + tw, mid - 1.5f, w - tw, 1f, 0.7f);
            Ui.Line(parent, x + tw, mid + 1.5f, w - tw, 0.6f, 0.45f);
            return y + size * 1.3f;
        }

        static float Paragraph(RectTransform parent, string text, float x, float y, float w, float size)
        {
            var p = Ui.Text(parent, text, Ui.BodyFont, size, Ui.InkText, x, y, w, 0f);
            p.lineSpacing = -4f;
            float h = Measure(p, w);
            p.rectTransform.sizeDelta = new Vector2(w, h);
            return y + h;
        }

        static float List(RectTransform parent, List<string> items, int from, int count, float x, float y, float w,
            float size, bool phone)
        {
            float indent = phone ? 16f : 22f, gap = phone ? 5f : 7f, mark = phone ? 5f : 7f;
            for (int i = from; i < from + count && i < items.Count; i++)
            {
                y += gap;
                Ui.Diamond(parent, x + 3f + mark * 0.5f, y + size * 0.62f, mark, Ui.Rubric);
                var line = Ui.Text(parent, items[i], Ui.BodyFont, size, Ui.InkText, x + indent, y, w - indent, 0f);
                line.lineSpacing = -6f;
                float h = Measure(line, w - indent);
                line.rectTransform.sizeDelta = new Vector2(w - indent, h);
                y += h;
            }
            return y;
        }

        // The diamonds of the section's pages, the note on what comes next and the Previous / Next pills.
        void PageFooter(RectTransform parent, float x, float y, float w, float h, bool phone)
        {
            var s = Sections[_section];
            float dotW = phone ? 26f : 30f;
            for (int p = 1; p <= s.Pages; p++)
            {
                int page = p;
                float cx = x + (p - 1) * (dotW + 2f) + dotW * 0.5f, cy = y + h * 0.5f;
                bool current = p == _page, seen = _read.Contains(PageKey(_section, p));
                if (current)
                {
                    Ui.Diamond(parent, cx, cy, phone ? 17f : 22f, new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b, 0.2f));
                    Ui.Diamond(parent, cx, cy, phone ? 12f : 16f, Ui.RubricDark);
                    Ui.Diamond(parent, cx, cy, phone ? 9f : 13f, Ui.Rubric);
                }
                else if (seen) Ui.Diamond(parent, cx, cy, phone ? 10f : 13f, Ui.InkSoft);
                else
                {
                    var hollow = Ui.Diamond(parent, cx, cy, phone ? 10f : 13f, Ui.Ink);
                    hollow.sprite = Ui.Boxed(Color.clear, Color.white, 2, 0, 0);
                    hollow.type = Image.Type.Sliced;
                    hollow.pixelsPerUnitMultiplier = 1.3f;
                }
                var hit = Ui.Image(parent, "Page " + p, Ui.Solid, cx - dotW * 0.5f, y, dotW, h, raycast: true);
                hit.color = Color.clear;
                if (!current) Ui.MakeButton(hit, () => Show(_section, page)).transition = Selectable.Transition.None;
            }

            float gap = phone ? 8f : 12f;
            var next = Pill(parent, NextLabel, true, x + w, y, h, phone, AtEnd ? null : Next);
            var prev = Pill(parent, phone ? "‹" : Loc.Get("ui.manual.prev"), false, next.anchoredPosition.x - gap, y, h,
                phone, AtStart ? null : Previous);
            if (phone) return;

            string note = _page < s.Pages ? "" : !AtEnd
                ? Loc.Format("ui.manual.upNext", Ui.Roman(_section + 2), Sections[_section + 1].Name)
                : Loc.Get("ui.manual.reachedEnd");
            float noteX = x + s.Pages * (dotW + 2f) + 14f;
            Ui.Text(parent, note, Ui.ItalicFont, 18f, Ui.InkBody, noteX, y, prev.anchoredPosition.x - 16f - noteX, h,
                TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;
        }

        // A pill whose right edge sits at <paramref name="right"/>; without an action it is drawn faded.
        static RectTransform Pill(RectTransform parent, string label, bool primary, float right, float y, float h,
            bool phone, UnityAction onClick)
        {
            float size = phone ? 16f : 22f;
            var text = Ui.Text(parent, label, Ui.TitleFont, size, primary ? Ui.Cream : Ui.InkText, 0f, 0f, 0f, h,
                TextAlignmentOptions.Center);
            text.characterSpacing = 4f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            float w = Mathf.Max(h, text.GetPreferredValues(label).x + (phone ? 32f : 56f));
            int radius = Mathf.RoundToInt(h * 0.5f);
            var face = Ui.Sliced(parent, label, primary ? Ui.Pill(Ui.Rubric, Ui.RubricDark, radius, 2f)
                : Ui.Pill(SecondaryFill, Ui.Ink, radius, 1.5f), right - w, y, w, h, raycast: true);
            text.transform.SetParent(face.transform, false);
            text.rectTransform.anchoredPosition = Vector2.zero;
            text.rectTransform.sizeDelta = new Vector2(w, h);
            if (onClick != null) Ui.MakeButton(face, onClick);
            else face.gameObject.AddComponent<CanvasGroup>().alpha = 0.42f;
            return face.rectTransform;
        }

        void KeysAndBack()
        {
            const float y = 1012f, h = 50f;
            float right = W - 64f;
            var back = Ui.Sliced(_screen, "Back", Ui.Pill(Ui.Ink, Ui.Ink, 25, 1.5f), 0f, y, 0f, h, raycast: true);
            Ui.MakeButton(back, Back);
            var label = Ui.Text(back.transform, Loc.Get("ui.manual.back"), Ui.TitleFont, 21f, Ui.Cream, 0f, 0f, 0f, h,
                TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 3f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float keyW = KeyCap(back.transform, 12f, (h - 28f) * 0.5f, Loc.Get("ui.menu.esc"), Ui.Cream);
            float labelX = 12f + keyW + 12f, labelW = label.GetPreferredValues(label.text).x + 4f;
            label.rectTransform.anchoredPosition = new Vector2(labelX, 0f);
            label.rectTransform.sizeDelta = new Vector2(labelW, h);
            float backW = labelX + labelW + 18f;
            back.rectTransform.anchoredPosition = new Vector2(right - backW, -y);
            back.rectTransform.sizeDelta = new Vector2(backW, h);

            float x = right - backW - 26f;
            float keyY = y + (h - 28f) * 0.5f;
            x = Hint(x, Loc.Get("ui.manual.keyPages"));
            x = ArrowKey(x, 0f) - 8f;
            x = ArrowKey(x, 180f) - 22f;
            x = Hint(x, Loc.Get("ui.manual.keySections"));
            x = ArrowKey(x, -90f) - 8f;
            ArrowKey(x, 90f);

            float Hint(float r, string text)
            {
                var t = Ui.Text(_screen, text, Ui.BodyFont, 18f, Ui.Ink, 0f, y, 0f, h, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                float tw = t.GetPreferredValues(text).x + 2f;
                t.rectTransform.anchoredPosition = new Vector2(r - tw, -y);
                t.rectTransform.sizeDelta = new Vector2(tw, h);
                return r - tw - 8f;
            }

            float ArrowKey(float r, float angle)
            {
                const float kw = 30f;
                KeyCap(_screen, r - kw, keyY, "", Ui.Parchment);
                var glyph = Ui.Centered(Ui.Rect(_screen, "Arrow", r - kw, keyY, kw, 28f));
                glyph.localRotation = Quaternion.Euler(0f, 0f, angle);
                Ui.Stroke(glyph, kw * 0.5f, 14f, 13f, 0f, Ui.InkText, 1.6f);
                Ui.Chevron(glyph, kw * 0.5f + 4f, 14f, 6f, 1, Ui.InkText);
                return r - kw;
            }
        }

        static float KeyCap(Transform parent, float x, float y, string text, Color fill)
        {
            const float h = 28f;
            var label = Ui.Text(parent, text, Ui.TitleFont, 15f, Ui.InkText, 0f, 0f, 0f, h, TextAlignmentOptions.Center);
            float w = Mathf.Max(30f, label.GetPreferredValues(text).x + 12f);
            Ui.Sliced(parent, "Key Shadow", Ui.Pill(Ui.Ink, Ui.Ink, 4, 0f), x, y + 2f, w, h);
            var face = Ui.Sliced(parent, "Key", Ui.Pill(fill, Ui.Ink, 4, 1.5f), x, y, w, h);
            label.transform.SetParent(face.transform, false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(w, h);
            return w;
        }

        // The landscape phone has no board for the manual: the sections become a narrow scrolling column, and the
        // page text scrolls under its illustration.
        void BuildMobile()
        {
            float side = Mathf.Max(47f, UiProfile.SideInset), stageW = UiProfile.MobileArea.x;
            float stageH = UiProfile.MobileArea.y;
            var back = Ui.IconButton(_screen, side, 6f, Back);
            Ui.Chevron(back.transform, 20f, 22f, 8f, -1, Ui.Ink);
            Ui.Text(_screen, Ui.Initial(Loc.Get("ui.manual.title"), 125), Ui.TitleFont, 26f, Ui.InkText, side + 56f, 6f,
                300f, 44f, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;

            const float barW = 160f;
            float barX = stageW - side - barW;
            var label = Ui.Text(_screen, Loc.Get("ui.manual.read"), Ui.TitleFont, 11f, Ui.InkSoft, barX, 14f, barW, 16f,
                TextAlignmentOptions.BottomLeft);
            label.characterSpacing = 10f;
            Ui.Text(_screen, Loc.Format("ui.manual.readCount", ReadCount, PageCount), Ui.BodyFont, 13f, Ui.InkText, barX,
                14f, barW, 16f, TextAlignmentOptions.BottomRight);
            var bar = CareerUi.Bar(_screen, barX, 34f, barW, 6f);
            CareerUi.Segment(bar, 0f, (float)ReadCount / PageCount, Ui.Rubric);

            const float listW = 206f, top = 60f, rowH = 44f, rowGap = 4f;
            float bottom = stageH - 12f;
            var list = Ui.Scroll(_screen, side, top, listW + 18f, bottom - top);
            for (int i = 0; i < Sections.Length; i++) MobileNav(list.content, i, i * (rowH + rowGap), listW, rowH);
            float listH = Sections.Length * (rowH + rowGap) - rowGap, view = bottom - top;
            list.content.sizeDelta = new Vector2(0f, listH);
            float focus = _section * (rowH + rowGap) - (view - rowH) * 0.5f;
            list.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(focus, 0f, Mathf.Max(0f, listH - view)));

            float px = side + listW + 18f + 8f, pw = stageW - side - px;
            var panel = Ui.Panel(_screen, "Page", px, top, pw, bottom - top).rectTransform;
            const float pad = 12f, footer = 44f;
            float inner = pw - pad * 2f;
            float y = Page(panel, pad, 8f, inner, phone: true) + 6f;
            var scroll = Ui.Scroll(panel, pad, y, inner + 18f, bottom - top - y - footer - pad - 6f);
            float end = Body(scroll.content, 0f, 0f, inner, phone: true);
            scroll.content.sizeDelta = new Vector2(0f, end + 8f);
            PageFooter(panel, pad, bottom - top - pad - footer + 4f, inner, footer, phone: true);
        }

        void MobileNav(RectTransform parent, int index, float y, float w, float h)
        {
            bool current = index == _section;
            var s = Sections[index];
            var face = Ui.Sliced(parent, s.Id, current ? Ui.MenuButtonHover : Ui.MenuButton, 0f, y, w, h, raycast: true);
            Ui.Text(face.transform, Ui.Roman(index + 1), Ui.TitleFont, 14f, current ? NumberOn : Ui.Rubric, 2f, 0f, 36f, h,
                TextAlignmentOptions.Center);
            bool isNew = IsNew(index);
            float nameW = w - 40f - (isNew ? 50f : 26f);
            var name = Ui.Text(face.transform, s.Name, Ui.TitleFont, 15f, current ? Ui.Cream : Ui.InkText, 40f, 0f, nameW, h,
                TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            if (isNew)
            {
                string text = Loc.Get("ui.manual.new");
                var seal = Ui.Sliced(face.transform, "New", Ui.Boxed(Ui.Rubric, Ui.RubricDark, 1, 0, 0), w - 52f,
                    (h - 18f) * 0.5f, 44f, 18f);
                Ui.Text(seal.transform, text, Ui.TitleFont, 11f, Ui.Cream, 0f, 0f, 44f, 18f, TextAlignmentOptions.Center)
                    .characterSpacing = 6f;
            }
            else if (current) Ui.Diamond(face.transform, w - 18f, h * 0.5f, 8f, CurrentMark);
            else if (AllRead(index))
                Ui.Image(face.transform, "Read", Ui.Art("Icon_Tick"), w - 28f, (h - 18f) * 0.5f, 18f, 18f).color =
                    Ui.InkSoft;
            if (!current) Ui.MakeButton(face, () => Show(index, 1));
        }
    }
}
