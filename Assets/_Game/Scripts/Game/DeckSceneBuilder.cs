using System;
using System.Collections.Generic;
using ArcaneGambit.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    public sealed partial class DeckScene
    {
        const int PerFolio = 8;
        const float BookX = 40f, BookY = 160f, BookW = 1360f, BookH = 830f, PanelX = 1448f, PanelW = 432f, PanelPad = 20f;
        const float FooterY = 967f, ZoomScale = 2.25f;

        static readonly Vector2[] SlotPositions =
        {
            new Vector2(128f, 214f), new Vector2(404f, 214f), new Vector2(128f, 602f), new Vector2(404f, 602f),
            new Vector2(788f, 214f), new Vector2(1064f, 214f), new Vector2(788f, 602f), new Vector2(1064f, 602f),
        };
        static readonly Color BookmarkColor = new Color32(0xCD, 0xB8, 0x8F, 0xFF);
        static readonly Color FieldColor = new Color(1f, 0.98f, 0.93f, 0.6f);
        static Sprite s_pennant, s_pennantLine;

        PlayerDeck _editing;
        Dictionary<CardId, int> _counts;
        string _name;
        CardKind? _kind;
        int _morale, _folio;
        string _query = "";
        CardId? _zoom;

        RectTransform _book, _pages, _marks, _segment, _panelBody, _zoomLayer;
        TextMeshProUGUI _folioText;
        TMP_InputField _nameInput, _search;
        ScrollRect _strips;

        void ClearBuilder()
        {
            if (_zoomLayer != null) Destroy(_zoomLayer.gameObject);
            _zoomLayer = null;
            _zoom = null;
            _book = _pages = _marks = _segment = _panelBody = null;
            _nameInput = _search = null;
            _strips = null;
        }

        void OpenNewDeck() => OpenBuilder(null);

        void OpenBuilder(PlayerDeck deck)
        {
            _editing = deck;
            _counts = deck != null ? new Dictionary<CardId, int>(deck.Counts) : new Dictionary<CardId, int>();
            _name = deck != null ? deck.Name : Loc.Get("ui.deck.defaultName");
            _kind = null;
            _morale = 0;
            _folio = 0;
            _query = "";
            BuildBuilder();
        }

        void CloseBuilder()
        {
            string name = DeckStore.CleanName(_nameInput != null ? _nameInput.text : _name,
                _editing != null ? _editing.Name : Loc.Get("ui.deck.defaultName"));
            if (_editing != null)
            {
                _editing.Name = name;
                _editing.Counts.Clear();
                foreach (var pair in _counts) _editing.Counts[pair.Key] = pair.Value;
                DeckStore.Save();
                _selected = _editing.Id;
            }
            else if (_counts.Count > 0)
            {
                var created = DeckStore.Create(name, _counts);
                if (created != null) _selected = created.Id;
            }
            ShowList();
        }

        void OnBuilderKeys(Keyboard keys, bool typing)
        {
            bool left = keys.leftArrowKey.wasPressedThisFrame, right = keys.rightArrowKey.wasPressedThisFrame;
            if (_zoom != null)
            {
                if (keys.escapeKey.wasPressedThisFrame) CloseZoom();
                else if (left || right) StepZoom(left ? -1 : 1);
                return;
            }
            if (typing)
            {
                if (keys.escapeKey.wasPressedThisFrame) EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame) CloseBuilder();
            else if (left || right) Turn(left ? -1 : 1);
        }

        void BuildBuilder()
        {
            Clear();
            Header(_screen, Loc.Get("ui.deck.backDecks"), CloseBuilder, Loc.Get("ui.deck.build.title"),
                Loc.Get("ui.deck.build.hint"), 24f);
            BookFrame();
            _pages = Ui.Rect(_screen, "Folio", 0f, 0f, W, H);
            _marks = Ui.Rect(_screen, "Bookmarks", 0f, 0f, W, H);
            BuildBar();
            BuildPanel();
            Refresh();
        }

        void Refresh()
        {
            RefreshBook();
            RefreshPanel();
            if (_zoom != null) RefreshZoom();
        }

        static void ClearChildren(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
        }

        List<CardId> Visible()
        {
            string query = Fold(_query.Trim());
            var shown = new List<CardId>();
            foreach (var id in DeckRules.Collection)
            {
                var info = CardCatalog.Get(id);
                if (_kind != null && info.Kind != _kind) continue;
                if (_morale != 0 && info.Cost != _morale) continue;
                if (query.Length > 0 && !Fold(Loc.CardName(id) + " " + Loc.CardText(id) + " " + Loc.CardType(info))
                        .Contains(query)) continue;
                shown.Add(id);
            }
            return shown;
        }

        void BookFrame()
        {
            _book = Ui.Rect(_screen, "Book", BookX, BookY, BookW, BookH);
            Shadow(_book, 22f, 48f, BookW - 44f, BookH - 44f, 20f, 0.85f);
            Ui.Image(_book, "Cover", Cover("Book", (int)BookW, (int)BookH, 1, 12f, 12f,
                new Color32(0x5A, 0x3D, 0x25, 0xFF), new Color32(0x3F, 0x2A, 0x19, 0xFF), new Color32(0x2E, 0x1F, 0x12, 0xFF),
                0.75f, new Vector2(0.5f, 0.4f), new Vector2(1.2f, 0.9f),
                new Band(6f, 7.5f, Gold), new Band(13f, 14f, new Color(Gold.r, Gold.g, Gold.b, 0.55f))),
                0f, 0f, BookW, BookH);

            const float pw = 652f, ph = 798f, top = 16f;
            foreach (float px in new[] { 24f, 684f })
            {
                float side = px < 100f ? -1f : 1f;
                Ui.Image(_book, "Leaves", Ui.Solid, px + 6f * side, top + 6f, pw, ph).color = new Color32(0xC9, 0xB4, 0x8B, 0xFF);
                Ui.Image(_book, "Leaves", Ui.Solid, px + 3f * side, top + 3f, pw, ph).color = Ui.Table;
                Ui.Image(_book, "Page", Ui.Solid, px, top, pw, ph).color = Ui.Parchment;
                var gutter = Ui.Image(_book, "Gutter", Ramp, side < 0f ? px + pw - 44f : px, top, 44f, ph);
                gutter.color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.3f);
                if (side < 0f) Ui.Centered(gutter.rectTransform).localScale = new Vector3(-1f, 1f, 1f);
                Ui.Line(_book, px + 40f, top + 22f, pw - 80f, 1f, 0.55f);
                Ui.Line(_book, px + 40f, top + 25f, pw - 80f, 0.6f, 0.35f);
            }
        }

        void RefreshBook()
        {
            var shown = Visible();
            int folios = Mathf.Max(1, (shown.Count + PerFolio - 1) / PerFolio);
            _folio = Mathf.Clamp(_folio, 0, folios - 1);

            ClearChildren(_pages);
            for (int page = 0; page < 2; page++)
            {
                var number = Ui.Text(_pages, Ui.Roman(_folio * 2 + page + 1), Ui.TitleFont, 16f, Ui.InkSoft,
                    BookX + (page == 0 ? 350f : 1010f) - 60f, BookY + 796f, 120f, 22f, TextAlignmentOptions.Center);
                number.characterSpacing = 10f;
            }
            for (int i = 0; i < PerFolio; i++)
            {
                int index = _folio * PerFolio + i;
                if (index >= shown.Count) break;
                Slot(shown[index], SlotPositions[i]);
            }
            if (shown.Count == 0) NoCards();
            TurnButton(-1, _folio > 0);
            TurnButton(1, _folio < folios - 1);

            ClearChildren(_marks);
            Bookmark(0, null);
            for (int i = 0; i < Kinds.Length; i++) Bookmark(i + 1, Kinds[i]);

            RefreshSegment();
            string tail = shown.Count == DeckRules.Collection.Count
                ? Loc.Format("ui.deck.shownAll", shown.Count)
                : Loc.Format(shown.Count == 1 ? "ui.deck.shown1" : "ui.deck.shownN", shown.Count);
            _folioText.text = Loc.Format("ui.deck.folio", Ui.Roman(_folio + 1), Ui.Roman(folios), Ui.ItalicFont.name)
                + $" <font=\"{Ui.ItalicFont.name}\"><color={Ui.ToHex(Ui.InkBody)}>· {tail}</color></font>";
        }

        void Slot(CardId id, Vector2 at)
        {
            var info = CardCatalog.Get(id);
            int copies = DeckRules.Copies(_counts, id);
            var root = Ui.Rect(_pages, "Slot " + id, at.x, at.y, Ui.CardWidth, Ui.CardHeight);
            var lift = Ui.Rect(root, "Lift", 0f, 0f, Ui.CardWidth, Ui.CardHeight);
            Shadow(lift, 14f, 30f, Ui.CardWidth - 28f, Ui.CardHeight - 28f, 14f, 0.55f);
            Ui.Card(lift, info, 1f);
            if (copies >= DeckRules.MaxCopies)
            {
                Ui.Image(lift, "Spent", Ui.Solid, 0f, 0f, Ui.CardWidth, Ui.CardHeight).color =
                    new Color(0.42f, 0.42f, 0.44f, 0.24f);
                Stamp(lift, Loc.Format("ui.deck.stamp", copies, DeckRules.MaxCopies));
            }

            var hit = Ui.Image(root, "Hit", Ui.Solid, 0f, 0f, Ui.CardWidth, Ui.CardHeight, raycast: true);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Ui.MakeButton(hit, () => Add(id)).transition = Selectable.Transition.None;
            Ui.OnHover(hit.gameObject, () => lift.anchoredPosition = new Vector2(0f, 6f),
                () => lift.anchoredPosition = Vector2.zero);

            RoundButton(root, Ui.CardWidth + 14f - 40f, -14f, 40f, Ui.Ink, () => OpenZoom(id), true, Magnifier);
            Pips(root, Ui.CardWidth * 0.5f, Ui.CardHeight + 23f, copies, 11f);
        }

        static void Stamp(RectTransform parent, string text)
        {
            var label = Ui.Text(parent, text, Ui.TitleFont, 21f, Ui.Rubric, 0f, 0f, 300f, 36f, TextAlignmentOptions.Center);
            label.characterSpacing = 12f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float w = label.GetPreferredValues(text).x + 30f;
            var box = Ui.Sliced(parent, "Stamp", Ui.Boxed(new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.92f),
                Ui.Rubric, 2, 0, 0), (Ui.CardWidth - w) * 0.5f, Ui.CardHeight * 0.44f - 18f, w, 36f);
            Ui.Centered(box.rectTransform).localRotation = Quaternion.Euler(0f, 0f, 8f);
            label.transform.SetParent(box.transform, false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(w, 36f);
        }

        static void Pips(RectTransform parent, float cx, float cy, int filled, float size)
        {
            float step = size + 7f;
            for (int i = 0; i < DeckRules.MaxCopies; i++)
            {
                float x = cx + (i - (DeckRules.MaxCopies - 1) * 0.5f) * step;
                Ui.Diamond(parent, x, cy, size, Ui.Rubric);
                if (i >= filled) Ui.Diamond(parent, x, cy, size - 3f, Ui.Parchment);
            }
        }

        void NoCards()
        {
            float cx = BookX + BookW * 0.5f, cy = BookY + BookH * 0.5f;
            Ui.Sliced(_pages, "Veil", Ui.Pill(Ui.Parchment, Ui.Parchment, 8, 0f), cx - 260f, cy - 70f, 520f, 140f);
            Ui.Text(_pages, Loc.Get("ui.deck.none"), Ui.ItalicFont, 22f, Ui.Ink, cx - 260f, cy - 52f, 520f, 30f,
                TextAlignmentOptions.Center);
            var button = Btn(_pages, Loc.Get("ui.deck.clearFilters"), Look.Secondary, 0f, cy - 4f, 0f, 46f, ClearFilters);
            button.anchoredPosition = new Vector2(cx - button.sizeDelta.x * 0.5f, -(cy - 4f));
        }

        void ClearFilters()
        {
            _kind = null;
            _morale = 0;
            _query = "";
            _folio = 0;
            if (_search != null) _search.SetTextWithoutNotify("");
            RefreshBook();
        }

        void TurnButton(int direction, bool on)
        {
            float x = direction < 0 ? BookX - 26f : BookX + BookW + 26f - 56f;
            RoundButton(_pages, x, BookY + BookH * 0.5f - 28f, 56f, Gold, () => Turn(direction), on,
                (rt, size, color) => Ui.Chevron(rt, size * 0.5f + direction * 2f, size * 0.5f, 12f, direction, color));
        }

        void Turn(int direction)
        {
            int folios = Mathf.Max(1, (Visible().Count + PerFolio - 1) / PerFolio);
            int next = Mathf.Clamp(_folio + direction, 0, folios - 1);
            if (next == _folio) return;
            _folio = next;
            GameAudio.Play(Sfx.PageTurn);
            RefreshBook();
        }

        void Bookmark(int index, CardKind? kind)
        {
            const float w = 146f, h = 72f;
            bool on = _kind == kind;
            float x = 110f + index * (w + 8f), y = 114f + (on ? 14f : 0f);
            int count = 0;
            foreach (var id in DeckRules.Collection)
                if (kind == null || CardCatalog.Get(id).Kind == kind) count++;

            var root = Ui.Rect(_marks, "Bookmark " + (kind?.ToString() ?? "All"), x, y, w, h);
            var face = Ui.Image(root, "Face", Pennant, 0f, 0f, w, h, raycast: true);
            face.color = on ? Ui.Rubric : BookmarkColor;
            Ui.Image(root, "Line", PennantLine, 0f, 0f, w, h).color = on
                ? new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b, 0.6f) : new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.55f);
            var ink = on ? Ui.Cream : Ui.InkText;
            if (kind != null) Ui.Image(root, "Icon", Ui.KindIcon(kind.Value), w * 0.5f - 10f, 9f, 20f, 20f).color = ink;
            else
                for (int i = 0; i < 4; i++)
                    Ui.Sliced(root, "Square", Ui.Boxed(new Color(1f, 1f, 1f, 0f), ink, 1, 0, 0),
                        w * 0.5f - 8f + i % 2 * 9f, 11f + i / 2 * 9f, 7f, 7f);
            string label = kind == null ? Loc.Get("ui.deck.all") : Loc.Get("ui.deck.kind." + kind.Value);
            var text = Ui.Text(root, label, Ui.TitleFont, 15f, ink, 4f, 31f, w - 8f, 18f, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 11f;
            text.fontSizeMax = 15f;
            var number = Ui.Text(root, count.ToString(), Ui.BodyFont, 13f, ink, 0f, 48f, w, 16f, TextAlignmentOptions.Center);
            number.alpha = 0.8f;

            Ui.MakeButton(face, () =>
            {
                _kind = kind;
                _folio = 0;
                RefreshBook();
            }).transition = Selectable.Transition.None;
            if (!on)
                Ui.OnHover(face.gameObject, () => root.anchoredPosition = new Vector2(x, -(y + 6f)),
                    () => root.anchoredPosition = new Vector2(x, -y));
        }

        void BuildBar()
        {
            const float y = 1002f, h = 48f;
            var caption = Caption(_screen, Loc.Get("ui.deck.morale"), BookX, y + 15f, 120f);
            float segX = BookX + caption.GetPreferredValues(caption.text).x + 14f;
            _segment = Ui.Rect(_screen, "Morale", segX, y + 2f, 300f, 44f);

            const float searchX = 1040f, searchW = 360f;
            _folioText = Ui.Text(_screen, "", Ui.TitleFont, 18f, Ui.Ink, segX + 250f, y, searchX - 14f - segX - 250f, h,
                TextAlignmentOptions.Center);
            _folioText.characterSpacing = 6f;
            _folioText.textWrappingMode = TextWrappingModes.NoWrap;
            _folioText.enableAutoSizing = true;
            _folioText.fontSizeMin = 13f;
            _folioText.fontSizeMax = 18f;

            var face = Ui.Sliced(_screen, "Search", Ui.Boxed(FieldColor, Ui.Ink, 2, 0, 0), searchX, y + 1f, searchW, 46f,
                raycast: true);
            var glass = Ui.Rect(face.transform, "Glass", 0f, 0f, 40f, 46f);
            Magnifier(glass, 40f, Ui.InkSoft);
            glass.anchoredPosition = new Vector2(2f, 0f);
            _search = Field(face, 40f, 18f, Ui.BodyFont, Loc.Get("ui.deck.search"), 60);
            _search.SetTextWithoutNotify(_query);
            _search.onValueChanged.AddListener(value =>
            {
                _query = value ?? "";
                _folio = 0;
                RefreshBook();
            });
        }

        void RefreshSegment()
        {
            ClearChildren(_segment);
            const float h = 44f;
            var labels = new[] { Loc.Get("ui.deck.allMorale"), "I", "II", "III" };
            float x = 0f;
            var widths = new float[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                var probe = Ui.Text(_segment, labels[i], Ui.TitleFont, 17f, Ui.InkText, 0f, 0f, 10f, h);
                widths[i] = Mathf.Max(56f, probe.GetPreferredValues(labels[i]).x + 26f);
                Destroy(probe.gameObject);
                x += widths[i];
            }
            _segment.sizeDelta = new Vector2(x + 4f, h + 4f);
            Ui.Sliced(_segment, "Border", Ui.Boxed(new Color(1f, 1f, 1f, 0f), Ui.Ink, 2, 0, 0), 0f, 0f, x + 4f, h + 4f);
            x = 2f;
            for (int i = 0; i < labels.Length; i++)
            {
                int morale = i;
                bool on = _morale == morale;
                var face = Ui.Image(_segment, "Morale " + labels[i], Ui.Solid, x, 2f, widths[i], h, raycast: true);
                var idle = new Color(1f, 0.98f, 0.93f, 0.45f);
                face.color = on ? Ui.Ink : idle;
                Ui.Text(face.transform, labels[i], Ui.TitleFont, 17f, on ? Ui.Parchment : Ui.InkText, 0f, 0f, widths[i], h,
                    TextAlignmentOptions.Center);
                if (i > 0) Ui.Line(_segment, x, 2f, 1f, h);
                Ui.MakeButton(face, () =>
                {
                    _morale = morale;
                    _folio = 0;
                    RefreshBook();
                }).transition = Selectable.Transition.None;
                if (!on)
                    Ui.OnHover(face.gameObject, () => face.color = Color.Lerp(idle, Ui.Ink, 0.12f), () => face.color = idle);
                x += widths[i];
            }
        }

        TMP_InputField Field(Image face, float left, float size, TMP_FontAsset font, string placeholder, int limit)
        {
            var area = Ui.Stretch(Ui.Rect(face.transform, "Text Area", 0, 0, 0, 0));
            area.offsetMin = new Vector2(left, 0f);
            area.offsetMax = new Vector2(-12f, 0f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Ui.Text(area, "", font, size, Ui.InkText, 0, 0, 0, 0, TextAlignmentOptions.MidlineLeft);
            Ui.Stretch(text.rectTransform);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI hint = null;
            if (placeholder != null)
            {
                hint = Ui.Text(area, placeholder, Ui.ItalicFont, size, Ui.InkFaded, 0, 0, 0, 0,
                    TextAlignmentOptions.MidlineLeft);
                Ui.Stretch(hint.rectTransform);
                hint.textWrappingMode = TextWrappingModes.NoWrap;
            }
            face.gameObject.SetActive(false);
            var input = face.gameObject.AddComponent<TMP_InputField>();
            input.transition = Selectable.Transition.None;
            input.targetGraphic = face;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.fontAsset = font;
            input.pointSize = size;
            input.richText = false;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = limit;
            input.onFocusSelectAll = false;
            input.customCaretColor = true;
            input.caretColor = Ui.Rubric;
            input.caretWidth = 2;
            input.selectionColor = new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b, 0.25f);
            face.gameObject.SetActive(true);
            return input;
        }

        void BuildPanel()
        {
            var panel = Ui.Modal(_screen, PanelX, 24f, PanelW, H - 48f);
            Eyebrow(panel, Loc.Get("ui.deck.yours"), PanelPad, 24f, PanelW - PanelPad * 2f);
            var face = Ui.Image(panel, "Name", Ui.Solid, PanelPad, 44f, PanelW - PanelPad * 2f, 42f, raycast: true);
            face.color = new Color(1f, 1f, 1f, 0f);
            Ui.Image(panel, "Underline", Ui.Solid, PanelPad, 86f, PanelW - PanelPad * 2f, 1.5f).color = Ui.Ink;
            _nameInput = Field(face, 2f, 28f, Ui.TitleFont, null, DeckRules.MaxNameLength);
            _nameInput.SetTextWithoutNotify(_name);
            _nameInput.onEndEdit.AddListener(value => _name = value);
            _panelBody = Ui.Rect(panel, "Body", 0f, 0f, PanelW, H - 48f);
        }

        void RefreshPanel()
        {
            float scroll = _strips != null ? _strips.content.anchoredPosition.y : 0f;
            ClearChildren(_panelBody);
            float w = PanelW - PanelPad * 2f;
            int total = DeckRules.Total(_counts);
            float listTop = Summary(_panelBody, PanelPad, w, 155f, _counts, total, true);
            _strips = Ui.Scroll(_panelBody, PanelPad, listTop, w + 6f, FooterY - 12f - listTop);
            Strips(_strips, _counts, w - 12f, Remove);
            _strips.content.anchoredPosition = new Vector2(0f, scroll);
            if (total == 0)
                Ui.Text(_panelBody, Loc.Get("ui.deck.empty"), Ui.ItalicFont, 17f, Ui.InkBody, PanelPad + 2f, listTop + 6f,
                    w - 4f, 60f);

            var fill = Btn(_panelBody, Loc.Get("ui.deck.fill"), Look.Secondary, PanelPad, FooterY, 0f, 46f, Fill, 17f,
                total < DeckRules.MinCards, 14f);
            Btn(_panelBody, Loc.Get("ui.deck.clear"), Look.Secondary, PanelPad + fill.sizeDelta.x + 8f, FooterY, 0f, 46f,
                ClearDeck, 17f, total > 0, 14f);
            bool ready = DeckRules.IsReady(total);
            var done = Btn(_panelBody, Loc.Get(ready ? "ui.deck.done" : "ui.deck.saveDraft"),
                ready ? Look.Primary : Look.Secondary, 0f, FooterY, 0f, 46f, CloseBuilder, 17f, true, 14f);
            done.anchoredPosition = new Vector2(PanelW - PanelPad - done.sizeDelta.x, -FooterY);
        }

        void Add(CardId id)
        {
            switch (DeckRules.Add(_counts, id))
            {
                case DeckAdd.CopyLimit:
                    Notify(Loc.Format("ui.deck.msg.copyLimit", DeckRules.MaxCopies, Loc.CardName(id)));
                    return;
                case DeckAdd.Full:
                    Notify(Loc.Format("ui.deck.msg.full", DeckRules.MaxCards));
                    return;
            }
            HideToast();
            Refresh();
        }

        void Remove(CardId id)
        {
            if (!DeckRules.Remove(_counts, id)) return;
            HideToast();
            Refresh();
        }

        void Fill()
        {
            int added = DeckRules.Fill(_counts);
            Refresh();
            Notify(Loc.Format("ui.deck.msg.filled", added));
        }

        void ClearDeck()
        {
            _counts.Clear();
            Refresh();
            Notify(Loc.Get("ui.deck.msg.cleared"));
        }

        void Notify(string message)
        {
            if (_zoomLayer != null) Toast(message, ZoomPanel, ZoomInfoX, ZoomBottom - 12f, ZoomInfoW);
            else Toast(message);
        }

        const float ZoomX = 300f, ZoomY = 70f, ZoomW = 1320f, ZoomH = 940f, ZoomInfoX = 646f, ZoomInfoW = 630f;
        const float ZoomBottom = 783f;

        RectTransform ZoomPanel => _zoomLayer != null ? (RectTransform)_zoomLayer.Find("Stage/Modal") : null;

        void OpenZoom(CardId id)
        {
            _zoom = id;
            HideToast();
            RefreshZoom();
        }

        void CloseZoom()
        {
            HideToast();
            if (_zoomLayer != null) Destroy(_zoomLayer.gameObject);
            _zoomLayer = null;
            _zoom = null;
        }

        List<CardId> ZoomList()
        {
            var shown = Visible();
            return _zoom != null && shown.Contains(_zoom.Value) ? shown : new List<CardId>(DeckRules.Collection);
        }

        void StepZoom(int direction)
        {
            if (_zoom == null) return;
            var list = ZoomList();
            int i = list.IndexOf(_zoom.Value);
            _zoom = list[(i + direction + list.Count) % list.Count];
            HideToast();
            RefreshZoom();
        }

        void RefreshZoom()
        {
            HideToast();
            if (_zoomLayer != null) Destroy(_zoomLayer.gameObject);
            var id = _zoom.Value;
            var info = CardCatalog.Get(id);
            int copies = DeckRules.Copies(_counts, id), total = DeckRules.Total(_counts);

            _zoomLayer = Ui.Stretch(Ui.Rect(_canvas, "Zoom", 0, 0, 0, 0));
            var scrim = Ui.Stretch(Ui.Image(_zoomLayer, "Scrim", Ui.Solid, 0, 0, 0, 0, raycast: true).rectTransform);
            scrim.GetComponent<Image>().color = Scrim;
            Ui.MakeButton(scrim.GetComponent<Image>(), CloseZoom).transition = Selectable.Transition.None;
            var stage = Ui.Rect(_zoomLayer, "Stage", 0, 0, W, H);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            var panel = Ui.Modal(stage, ZoomX, ZoomY, ZoomW, ZoomH);

            float cw = Ui.CardWidth * ZoomScale, ch = Ui.CardHeight * ZoomScale, cy = (ZoomH - ch) * 0.5f;
            var shadow = Ui.Sliced(panel, "Shadow", Ui.Art("Card_Shadow"), 44f - 24f, cy + 6f, cw + 48f, ch + 44f);
            shadow.color = new Color(1f, 1f, 1f, 0.75f);
            Ui.Card(Ui.Rect(panel, "Card", 44f, cy, cw, ch), info, ZoomScale);

            float x = ZoomInfoX, w = ZoomInfoW, top = 46f;
            var list = ZoomList();
            int position = list.IndexOf(id) + 1;
            bool inside = Visible().Contains(id);
            Eyebrow(panel, Loc.Format(inside ? "ui.deck.zoom.position" : "ui.deck.zoom.outside", position, list.Count), x,
                top + 13f, w - 170f);
            RoundButton(panel, x + w - 46f * 3f - 16f, top, 46f, Ui.Ink, () => StepZoom(-1), true,
                (rt, size, color) => Ui.Chevron(rt, size * 0.5f - 2f, size * 0.5f, 10f, -1, color));
            RoundButton(panel, x + w - 46f * 2f - 8f, top, 46f, Ui.Ink, () => StepZoom(1), true,
                (rt, size, color) => Ui.Chevron(rt, size * 0.5f + 2f, size * 0.5f, 10f, 1, color));
            RoundButton(panel, x + w - 46f, top, 46f, Ui.Ink, CloseZoom, true,
                (rt, size, color) => Cross(rt, size * 0.5f, size * 0.5f, 16f, color));

            var name = Ui.Text(panel, Loc.CardName(id), Ui.TitleFont, 42f, Ui.InkText, x, 114f, w, 52f,
                TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 28f;
            name.fontSizeMax = 42f;
            Ui.Text(panel, Loc.Format("ui.deck.zoom.type", Loc.CardType(info), CostLabel(info)), Ui.BodyFont, 20f,
                Ui.InkBody, x, 168f, w, 28f);
            var dots = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.5f);
            Ui.Dashed(panel, new Vector2(x, -214f), new Vector2(x + w, -214f), dots, 1f, 1.5f, 2.5f);
            var text = Ui.Text(panel, Loc.CardText(id), Ui.BodyFont, 22f, Ui.InkText, x, 232f, w, ZoomBottom - 250f);
            text.lineSpacing = 4f;

            Ui.Dashed(panel, new Vector2(x, -ZoomBottom), new Vector2(x + w, -ZoomBottom), dots, 1f, 1.5f, 2.5f);
            var caption = Caption(panel, Loc.Get("ui.deck.zoom.inDeck"), x, ZoomBottom + 22f, 200f);
            float px = x + caption.GetPreferredValues(caption.text).x + 14f;
            Pips(panel, px + 16f, ZoomBottom + 31f, copies, 15f);
            Ui.Text(panel, Loc.Format(copies >= DeckRules.MaxCopies ? "ui.deck.zoom.atLimit" : "ui.deck.zoom.count", copies,
                    DeckRules.MaxCopies), Ui.BodyFont, 19f, Ui.InkText, px + 46f, ZoomBottom + 17f, 300f, 28f,
                TextAlignmentOptions.MidlineLeft);

            const float by = ZoomBottom + 58f;
            var take = Btn(panel, Loc.Get("ui.deck.zoom.remove"), Look.Secondary, x, by, 0f, 52f, () => Remove(id), 19f,
                copies > 0, 18f, glyph: "–");
            Btn(panel, Loc.Get("ui.deck.zoom.add"), Look.Primary, x + take.sizeDelta.x + 10f, by, 0f, 52f, () => Add(id), 19f,
                copies < DeckRules.MaxCopies && total < DeckRules.MaxCards, 18f, glyph: "+");
        }

        static string CostLabel(CardInfo info) =>
            info.MinCost < info.Cost ? Ui.Roman(info.MinCost) + "–" + Ui.Roman(info.Cost) : Ui.Roman(info.Cost);

        static void RoundButton(RectTransform parent, float x, float y, float size, Color line, UnityAction onClick,
            bool on, Action<RectTransform, float, Color> glyph)
        {
            int radius = Mathf.RoundToInt(size * 0.5f);
            var normal = Ui.Pill(Ui.Parchment, line, radius, 1.5f);
            var hot = Ui.Pill(Ui.Ink, Ui.Ink, radius, 1.5f);
            var shadow = Ui.Sliced(parent, "Shadow", Ui.Art("Card_Shadow"), x - 6f, y + 3f, size + 12f, size + 10f);
            shadow.color = new Color(1f, 1f, 1f, on ? 0.35f : 0.15f);
            var face = Ui.Sliced(parent, "Round Button", normal, x, y, size, size, raycast: true);
            var mark = Ui.Rect(face.transform, "Glyph", 0f, 0f, size, size);
            glyph(mark, size, Ui.Ink);
            var graphics = mark.GetComponentsInChildren<Graphic>();
            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.interactable = on;
            if (!on)
            {
                face.gameObject.AddComponent<CanvasGroup>().alpha = 0.35f;
                return;
            }
            button.onClick.AddListener(onClick);
            Ui.OnHover(face.gameObject, () =>
            {
                face.sprite = hot;
                foreach (var g in graphics) g.color = Ui.Parchment;
            }, () =>
            {
                face.sprite = normal;
                foreach (var g in graphics) g.color = Ui.Ink;
            });
        }

        static void Magnifier(RectTransform parent, float size, Color color)
        {
            float c = size * 0.5f;
            Ui.Sliced(parent, "Lens", Ui.Pill(new Color(1f, 1f, 1f, 0f), Color.white, 7, 1.8f), c - 8f, c - 8f, 13f, 13f)
                .color = color;
            Ui.Stroke(parent, c + 6f, c + 6f, 7f, -45f, color, 2f);
        }

        static Sprite Pennant
        {
            get
            {
                if (s_pennant == null) BuildPennant();
                return s_pennant;
            }
        }

        static Sprite PennantLine
        {
            get
            {
                if (s_pennantLine == null) BuildPennant();
                return s_pennantLine;
            }
        }

        // The bookmark's notched ribbon, drawn at twice its size; the line runs 3 to 4 units inside the edge.
        static void BuildPennant()
        {
            const int scale = 2, w = 146 * scale, h = 72 * scale;
            var corners = new[]
            {
                new Vector2(0f, 0f), new Vector2(w, 0f), new Vector2(w, h * 0.78f), new Vector2(w * 0.5f, h),
                new Vector2(0f, h * 0.78f),
            };
            var fill = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var line = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            var fillPixels = new Color[w * h];
            var linePixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = float.MaxValue;
                    for (int i = 0; i < corners.Length; i++)
                    {
                        var a = corners[i];
                        var b = corners[(i + 1) % corners.Length];
                        var edge = (b - a).normalized;
                        var inward = new Vector2(-edge.y, edge.x);
                        d = Mathf.Min(d, Vector2.Dot(p - a, inward));
                    }
                    // Texture rows run bottom-up, the corners top-down.
                    int index = (h - 1 - y) * w + x;
                    fillPixels[index] = new Color(1f, 1f, 1f, Mathf.Clamp01(d + 0.5f));
                    float band = Mathf.Clamp01(d - 3f * scale + 0.5f) * Mathf.Clamp01(4f * scale - d + 0.5f);
                    linePixels[index] = new Color(1f, 1f, 1f, band);
                }
            fill.SetPixels(fillPixels);
            fill.Apply();
            line.SetPixels(linePixels);
            line.Apply();
            s_pennant = Sprite.Create(fill, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            s_pennantLine = Sprite.Create(line, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
