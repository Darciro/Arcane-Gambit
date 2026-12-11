using System.Collections.Generic;
using ArcaneGambit.FX;
using ArcaneGambit.Rules;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The Playground on a landscape phone: the "Playground · cartas / sons / efeitos" boards of
    /// "05 · Interface — celular paisagem" (844 x 390). A header with the tabs, a row of filter chips that scrolls
    /// sideways, the list on the left and the selection on the right. Only used when <see cref="UiProfile.Mobile"/>
    /// is set; the desktop layout in Playground.cs and PlaygroundFx.cs is untouched by it.
    /// </summary>
    public sealed partial class Playground
    {
        const float MSide = 47f, MHeader = 56f, MChipsY = 62f, MChipH = 38f, MListY = 108f, MPanelY = 64f, MBottom = 21f;
        const float MCardScale = 0.379f, MCardPitchX = 103f, MCardPitchY = 178f, MInspectScale = 0.8f;
        const float MRowH = 56f, MLinkH = 50f, MGroupH = 36f;
        const float MStageX = 359f, MStageY = 62f, MStageW = 438f, MStageH = 200f, MSheetW = 430f;
        static readonly Color Wash = new Color(1f, 0.98f, 0.93f, 0.3f);
        static readonly Color ChipLine = new Color(0.231f, 0.165f, 0.102f, 0.45f);
        static readonly Color StageFill = new Color(0.89f, 0.827f, 0.694f);

        static bool Phone => UiProfile.Mobile;

        Sprite _toggleOff;
        RectTransform _fxSheet;
        bool _fxSheetOpen;

        float PageWidth => _page.sizeDelta.x;
        float PageHeight => _page.sizeDelta.y;

        // ---- shared pieces -------------------------------------------------------------------------------------

        void BuildHeaderMobile(RectTransform stage)
        {
            float width = stage.sizeDelta.x;
            var back = Ui.IconButton(stage, MSide, (MHeader - 44f) * 0.5f, Back);
            Ui.Chevron(back.transform, 22f, 22f, 10f, -1, Ui.Ink);
            Text(stage, Ui.RomanInitial(Loc.Get("pg.title"), 118), Ui.TitleFont, 25f, Ui.InkText, MSide + 54f, 0f, 200f,
                MHeader, TextAlignmentOptions.MidlineLeft).textWrappingMode = TextWrappingModes.NoWrap;

            const float devH = 28f;
            var dev = Text(stage, Loc.Get("ui.menu.devTag"), Ui.TitleFont, 12f, Ui.Rubric, 0f, 0f, 80f, devH,
                TextAlignmentOptions.Center);
            dev.characterSpacing = 14f;
            dev.textWrappingMode = TextWrappingModes.NoWrap;
            float devW = dev.GetPreferredValues(dev.text).x + 19f, devX = width - MSide - devW, devY = (MHeader - devH) * 0.5f;
            dev.rectTransform.anchoredPosition = new Vector2(devX, -devY);
            dev.rectTransform.sizeDelta = new Vector2(devW, devH);
            Ui.DashedBox(stage, devX, devY, devW, devH, Ui.Rubric, 1.5f, 3f, 2f);

            const float tabH = 42f;
            int[] counts = { _cards.Count, _sounds.Count, _effects.Count };
            var labels = new TextMeshProUGUI[3];
            var widths = new float[3];
            float total = 0f;
            for (int i = 0; i < 3; i++)
            {
                string text = $"{Loc.Get("pg.tab." + (Tab)i)} <alpha=#B0><size=88%><font=\"{Ui.BodyFont.name}\">{counts[i]}</font></size>";
                labels[i] = Text(stage, text, Ui.TitleFont, 16f, Ui.InkText, 0f, 0f, 200f, tabH, TextAlignmentOptions.Center);
                labels[i].textWrappingMode = TextWrappingModes.NoWrap;
                widths[i] = labels[i].GetPreferredValues(text).x + 28f;
                total += widths[i];
            }
            float x = devX - 10f - total, y = (MHeader - tabH) * 0.5f;
            for (int i = 0; i < 3; i++)
            {
                var tab = (Tab)i;
                var face = Ui.Image(stage, "Tab " + tab, Ui.Solid, x, y, widths[i], tabH, raycast: true);
                var button = face.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => ShowTab(tab));
                labels[i].transform.SetParent(face.transform, false);
                labels[i].rectTransform.anchoredPosition = Vector2.zero;
                labels[i].rectTransform.sizeDelta = new Vector2(widths[i], tabH);
                _tabs.Add((face, labels[i], tab));
                if (i > 0) Ui.Line(stage, x, y, 1f, tabH);
                x += widths[i];
            }
            Frame(stage, "Tabs", new Color(1f, 1f, 1f, 0f), Ui.Ink, x - total, y, total, tabH);

            Ui.Line(stage, -W, MHeader - 1.5f, W * 3f, 1.5f);
            Ui.Line(stage, -W, MHeader + 2f, W * 3f, 1f, 0.8f);
        }

        /// <summary>A sliced box with one outer line of <paramref name="line"/> width, as the phone boards draw them.</summary>
        static Image Frame(Transform parent, string name, Color fill, Color color, float x, float y, float w, float h,
            float line = 1.5f, bool raycast = false)
        {
            var frame = Ui.Sliced(parent, name, Ui.Boxed(fill, color, 2, 0, 0), x, y, w, h, raycast);
            frame.pixelsPerUnitMultiplier = 2f / line;
            return frame;
        }

        static void PanelMobile(RectTransform rt, float w, float h)
        {
            var shadow = Ui.Sliced(rt, "Shadow", Ui.Art("Card_Shadow"), -12f, 6f, w + 24f, h + 18f);
            shadow.pixelsPerUnitMultiplier = 3f;
            shadow.color = new Color(1f, 1f, 1f, 0.5f);
            var face = Ui.Sliced(rt, "Panel", Ui.Boxed(Ui.Parchment, Ui.Ink), 0f, 0f, w, h, raycast: true);
            face.pixelsPerUnitMultiplier = 1.3f;
        }

        // Drags anywhere in the area, with no scrollbar: the boards hide them on the phone.
        static RectTransform PhoneScroll(Transform parent, float x, float y, float w, float h, bool horizontal)
        {
            var root = Ui.Rect(parent, "Scroll", x, y, w, h);
            root.gameObject.AddComponent<RectMask2D>();
            root.gameObject.AddComponent<Image>().color = Color.clear;
            var content = Ui.Rect(root, "Content", 0f, 0f, horizontal ? 0f : w, horizontal ? h : 0f);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = root;
            scroll.horizontal = horizontal;
            scroll.vertical = !horizontal;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 24f;
            return content;
        }

        static TextMeshProUGUI Eyebrow(Transform parent, string text, float x, float y, float w, float h = 16f,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var label = Ui.Label(parent, text, x, y, w, h, align);
            label.fontSize = 12.5f;
            label.characterSpacing = 12f;
            return label;
        }

        /// <summary>A standard button as wide as its label plus <paramref name="pad"/> on each side and a glyph's lead.</summary>
        static Button FitButton(Transform parent, string label, bool primary, float x, float y, float h, float pad,
            float font, UnityAction onClick, float lead = 0f)
        {
            var button = Ui.Button(parent, label, primary, x, y, 100f, h, onClick, font);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            float w = text.GetPreferredValues(label).x + pad * 2f + lead;
            ((RectTransform)button.transform).sizeDelta = new Vector2(w, h);
            text.rectTransform.anchoredPosition = new Vector2(lead, 0f);
            text.rectTransform.sizeDelta = new Vector2(w - lead, h);
            return button;
        }

        RectTransform ChipRow(float width) => PhoneScroll(_page, MSide, MChipsY, width, 44f, horizontal: true);

        float ChipMobile(RectTransform row, float x, string label, int count, bool active, UnityAction onClick,
            Sprite icon = null, bool all = false)
        {
            var ink = active ? Ui.Cream : Ui.InkText;
            string text = $"{label} <alpha=#B0><size=90%><font=\"{Ui.BodyFont.name}\">{count}</font></size>";
            var tmp = Text(row, text, Ui.TitleFont, 15f, ink, 0f, 0f, 300f, MChipH, TextAlignmentOptions.MidlineLeft);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            bool badge = icon != null || all;
            float lead = badge ? 10f + 22f + 6f : 12f;
            float w = lead + tmp.GetPreferredValues(text).x + 12f;
            var face = Ui.Sliced(row, "Chip", active ? Ui.Pill(Ui.Ink, Ui.Ink, 19, 1f) : Ui.Pill(Wash, ChipLine, 19, 1f),
                x, 3f, w, MChipH, raycast: true);
            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            tmp.transform.SetParent(face.transform, false);
            tmp.rectTransform.anchoredPosition = new Vector2(lead, 0f);
            tmp.rectTransform.sizeDelta = new Vector2(w - lead, MChipH);
            if (badge)
            {
                var ring = Ui.Image(face.transform, "Badge", Ui.Pill(new Color(1f, 1f, 1f, 0f), Color.white, 11, 1.2f),
                    10f, 8f, 22f, 22f);
                ring.type = Image.Type.Sliced;
                ring.color = ink;
                if (icon != null) Ui.Image(ring.transform, "Icon", icon, 4f, 4f, 14f, 14f).color = ink;
                else
                    for (int i = 0; i < 4; i++)
                        Ui.Image(ring.transform, "Square", Ui.Solid, 6f + i % 2 * 6f, 6f + i / 2 * 6f, 4f, 4f).color = ink;
            }
            return x + w + 6f;
        }

        static void EndChips(RectTransform row, float x) => row.sizeDelta = new Vector2(x - 6f, row.sizeDelta.y);

        float GroupMobile(RectTransform content, float y, float w, string title, int? count)
        {
            string text = count is int n ? $"{title}  <alpha=#B0><size=78%><font=\"{Ui.BodyFont.name}\">{n}</font></size>" : title;
            var tmp = Text(content, text, Ui.TitleFont, 18f, Ui.InkText, 0f, y + 14f, w, 22f, TextAlignmentOptions.MidlineLeft);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            float x = Mathf.Min(tmp.GetPreferredValues(text).x + 10f, w - 20f);
            Ui.Line(content, x, y + 24f, w - x, 1f, 0.7f);
            Ui.Line(content, x, y + 26.4f, w - x, 0.6f, 0.45f);
            return y + MGroupH;
        }

        (Image fill, Image bar) ListRow(RectTransform row, float w, float h, UnityAction select)
        {
            var fill = Ui.Image(row, "Fill", Ui.Solid, 0f, 0f, w, h, raycast: true);
            var button = fill.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(select);
            var bar = Ui.Image(row, "Selected", Ui.Solid, 0f, 0f, 3f, h);
            bar.color = Ui.Rubric;
            Ui.Dashed(row, new Vector2(0f, -h + 0.5f), new Vector2(w, -h + 0.5f), ChipLine, 1f, 1f, 2f);
            return (fill, bar);
        }

        // ---- cards ---------------------------------------------------------------------------------------------

        void BuildCardsMobile()
        {
            var chips = ChipRow(308f);
            float cx = ChipMobile(chips, 0f, Loc.Get("pg.cards.all"), _cards.Count, _kind == null, () => FilterCards(null),
                all: true);
            foreach (CardKind kind in System.Enum.GetValues(typeof(CardKind)))
            {
                var k = kind;
                int count = _cards.FindAll(id => CardCatalog.Get(id).Kind == kind).Count;
                cx = ChipMobile(chips, cx, Loc.KindName(kind), count, _kind == kind, () => FilterCards(k), Ui.KindIcon(kind));
            }
            EndChips(chips, cx);

            var shown = ShownCards();
            const float pad = 6f, left = 2f;
            float cw = Ui.CardWidth * MCardScale, ch = Ui.CardHeight * MCardScale;
            var content = PhoneScroll(_page, MSide, MListY, 310f, PageHeight - MListY, horizontal: false);
            for (int i = 0; i < shown.Count; i++)
            {
                var id = shown[i];
                var cell = Ui.Rect(content, "Cell " + id, left + i % 3 * MCardPitchX, pad + i / 3 * MCardPitchY, cw, ch);
                var shadow = Ui.Sliced(cell, "Shadow", Ui.Art("Card_Shadow"), -6f, 2f, cw + 12f, ch + 10f);
                shadow.pixelsPerUnitMultiplier = 4f;
                shadow.color = new Color(1f, 1f, 1f, 0.4f);
                Ui.Card(cell, CardCatalog.Get(id), MCardScale);
                var outline = Ui.Sliced(cell, "Selected", Ui.Pill(new Color(1f, 1f, 1f, 0f), Ui.Rubric, 6, 3f),
                    -6f, -6f, cw + 12f, ch + 12f);
                outline.enabled = id == _card;
                _cardOutlines[id] = outline;
                var caption = Text(cell, Loc.CardName(id), Ui.TitleFont, 12f, Ui.InkText, -4f, ch + 5f, cw + 8f, 30f,
                    TextAlignmentOptions.Top);
                caption.lineSpacing = -8f;
                var hit = Ui.Image(cell, "Hit", Ui.Solid, 0f, 0f, cw, ch + 34f, raycast: true);
                hit.color = Color.clear;
                var button = hit.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => SelectCard(id));
            }
            int rows = (shown.Count + 2) / 3;
            float y = pad + rows * MCardPitchY + 2f;
            Text(content, Loc.Format("pg.cards.shown", shown.Count), Ui.ItalicFont, 14f, Ui.InkBody, 0f, y, 310f, 22f,
                TextAlignmentOptions.Top);
            content.sizeDelta = new Vector2(310f, y + 22f + 24f);
            BuildCardDetail();
        }

        void BuildCardDetailMobile()
        {
            const float x = 367f, w = 430f, pad = 12f, column = pad + 198f + 14f, colW = w - column - pad;
            float h = PageHeight - MPanelY - MBottom;
            _cardDetail = Ui.Rect(_page, "Detail", x, MPanelY, w, h);
            PanelMobile(_cardDetail, w, h);
            var info = CardCatalog.Get(_card);

            float cw = Ui.CardWidth * MInspectScale, ch = Ui.CardHeight * MInspectScale;
            var shadow = Ui.Sliced(_cardDetail, "Shadow", Ui.Art("Card_Shadow"), pad - 12f, pad + 4f, cw + 24f, ch + 20f);
            shadow.pixelsPerUnitMultiplier = 3f;
            shadow.color = new Color(1f, 1f, 1f, 0.6f);
            Ui.Card(Ui.Rect(_cardDetail, "Card", pad, pad, cw, ch), info, MInspectScale);

            Eyebrow(_cardDetail, CardPosition(), column, pad, colW - 100f, 44f, TextAlignmentOptions.MidlineLeft);
            foreach (int direction in new[] { -1, 1 })
            {
                int dir = direction;
                var button = Ui.IconButton(_cardDetail, w - pad - (dir < 0 ? 94f : 44f), pad, () => StepCard(dir));
                Ui.Chevron(button.transform, 22f, 22f, 10f, dir, Ui.Ink);
            }

            float y = pad + 48f;
            y = Para(_cardDetail, Loc.CardName(_card), Ui.TitleFont, 19f, Ui.InkText, column, y, colW) + 3f;
            string cost = info.CostUndefined ? Loc.Format("pg.cards.costUndefined", Loc.CardType(info))
                : Loc.Format("pg.cards.cost", Loc.CardType(info),
                    info.MinCost < info.Cost ? Ui.Roman(info.MinCost) + "–" + Ui.Roman(info.Cost) : Ui.Roman(info.Cost));
            y = Para(_cardDetail, cost, Ui.BodyFont, 14f, Ui.InkBody, column, y, colW) + 3f;
            var art = Ui.Art("Card_" + _card);
            var (name, ext, _) = FileOf(art != null ? art.texture : null, "Card_" + _card, ".png", "Resources/Art");
            var file = Text(_cardDetail, FileLabel(name, ext), Ui.BodyFont, 14f, Ui.InkText, column, y, colW, 20f);
            file.textWrappingMode = TextWrappingModes.NoWrap;
            file.overflowMode = TextOverflowModes.Ellipsis;
            y += 26f;
            Eyebrow(_cardDetail, Loc.Get("pg.cards.onPlay"), column, y, colW);
            y += 20f;
            Ui.Line(_cardDetail, column, y, colW, 1f, 0.35f);

            var content = PhoneScroll(_cardDetail, column, y + 1f, colW, h - pad - y - 1f, horizontal: false);
            float rowY = 0f;
            foreach (var cue in CardCues(_card))
            {
                var entry = _effects.Find(e => !e.Transition && e.Cue == cue);
                if (entry == null) continue;
                var c = cue;
                LinkRowMobile(content, rowY, colW, PlayerName(entry), ".prefab", Loc.Format("pg.cards.effect", CueEvent(cue)),
                    entry.Asset != null ? entry.Asset.Tier : (FxTier?)null, entry.Playable, () => OpenEffect(c, _card));
                rowY += MLinkH;
            }
            foreach (var sound in CardSounds(_card))
            {
                var s = sound;
                LinkRowMobile(content, rowY, colW, s.Name, s.Ext, Loc.Format("pg.cards.sound", s.Event), SoundTier(s),
                    s.Clip != null, () => PlaySound(s));
                rowY += MLinkH;
            }
            content.sizeDelta = new Vector2(colW, rowY);
        }

        void LinkRowMobile(RectTransform parent, float y, float w, string name, string ext, string sub, FxTier? tier,
            bool playable, UnityAction play)
        {
            var row = Ui.Rect(parent, name, 0f, y, w, MLinkH);
            PlayButton(row, 0f, 5f, 40f, playable ? play : null);
            float right = w;
            if (tier is FxTier t) right = TierPill(row, t, w, 13f).anchoredPosition.x - 6f;
            var file = Text(row, FileLabel(name, ext), Ui.BodyFont, 14f, Ui.InkText, 48f, 7f, right - 48f, 19f);
            file.textWrappingMode = TextWrappingModes.NoWrap;
            file.overflowMode = TextOverflowModes.Ellipsis;
            var desc = Text(row, sub, Ui.BodyFont, 12.5f, Ui.InkBody, 48f, 26f, right - 48f, 18f);
            desc.textWrappingMode = TextWrappingModes.NoWrap;
            desc.overflowMode = TextOverflowModes.Ellipsis;
            Ui.Dashed(row, new Vector2(0f, -MLinkH + 0.5f), new Vector2(w, -MLinkH + 0.5f), ChipLine, 1f, 1f, 2f);
        }

        // ---- sounds --------------------------------------------------------------------------------------------

        void BuildSoundsMobile()
        {
            const float listW = 420f;
            var chips = ChipRow(listW);
            float cx = ChipMobile(chips, 0f, Loc.Get("pg.sounds.all"), _sounds.Count, _soundGroup == null,
                () => FilterSounds(null));
            foreach (SoundGroup group in System.Enum.GetValues(typeof(SoundGroup)))
            {
                int count = _sounds.FindAll(s => s.Group == group).Count;
                if (count == 0) continue;
                var g = group;
                cx = ChipMobile(chips, cx, Loc.Get("pg.sounds." + group), count, _soundGroup == group, () => FilterSounds(g));
            }
            EndChips(chips, cx);

            float rowW = listW - 8f;
            var content = PhoneScroll(_page, MSide, MListY, listW, PageHeight - MListY, horizontal: false);
            float y = 0f;
            foreach (SoundGroup group in System.Enum.GetValues(typeof(SoundGroup)))
            {
                if (_soundGroup != null && _soundGroup != group) continue;
                var entries = _sounds.FindAll(s => s.Group == group);
                if (entries.Count == 0) continue;
                y = GroupMobile(content, y, rowW, Loc.Get("pg.sounds." + group), entries.Count);
                foreach (var entry in entries)
                {
                    SoundRowMobile(content, y, rowW, entry);
                    y += MRowH;
                }
            }
            content.sizeDelta = new Vector2(listW, y + MBottom);
            BuildSoundDetail();
        }

        void SoundRowMobile(RectTransform parent, float y, float w, SoundEntry entry)
        {
            var row = Ui.Rect(parent, entry.Name, 0f, y, w, MRowH);
            var (fill, bar) = ListRow(row, w, MRowH, () => SelectSound(entry));
            _soundRows.Add((entry, fill, bar));
            PoseRow(entry, fill, bar);

            PlayButton(row, 4f, 8f, 40f, entry.Clip != null ? () => PlaySound(entry) : null);
            float right = w - 4f;
            if (SoundTier(entry) is FxTier tier) right = TierPill(row, tier, right, 16f).anchoredPosition.x - 8f;
            else if (entry.Clip != null)
            {
                var length = Text(row, Length(entry.Clip.length), Ui.BodyFont, 14f, Ui.InkBody, right - 60f, 0f, 60f,
                    MRowH, TextAlignmentOptions.MidlineRight);
                length.textWrappingMode = TextWrappingModes.NoWrap;
                right -= 68f;
            }
            float textW = right - 54f;
            var name = Text(row, FileLabel(entry.Name, entry.Ext), Ui.BodyFont, 15.5f,
                entry.Clip != null ? Ui.InkText : Faded, 54f, 8f, textW, 20f);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var evt = Text(row, entry.Event, Ui.BodyFont, 14f, Ui.InkBody, 54f, 29f, textW, 19f);
            evt.textWrappingMode = TextWrappingModes.NoWrap;
            evt.overflowMode = TextOverflowModes.Ellipsis;
            if (entry.Detail != null)
            {
                float used = Mathf.Min(evt.GetPreferredValues(entry.Event).x, textW * 0.5f);
                evt.rectTransform.sizeDelta = new Vector2(used, 19f);
                Tag(row, entry.Detail, 54f + used + 6f, 38.5f, entry.Clip == null);
            }
        }

        void BuildSoundDetailMobile()
        {
            const float x = 479f, w = 318f, padX = 14f, padY = 12f, inner = w - padX * 2f, gap = 8f;
            float h = PageHeight - MPanelY - MBottom;
            _soundDetail = Ui.Rect(_page, "Detail", x, MPanelY, w, h);
            PanelMobile(_soundDetail, w, h);
            var content = PhoneScroll(_soundDetail, padX, 4f, inner, h - 8f, horizontal: false);
            float y = padY - 4f;
            Eyebrow(content, Loc.Get("pg.sounds.selected"), 0f, y, inner);
            y += 16f + gap;
            if (_sound == null)
            {
                y = Para(content, Loc.Get("pg.sounds.none"), Ui.ItalicFont, 14.5f, Ui.InkBody, 0f, y, inner);
                content.sizeDelta = new Vector2(inner, y + padY);
                return;
            }
            var entry = _sound;
            var file = Text(content, FileLabel(entry.Name, entry.Ext), Ui.BodyFont, 17f, Ui.InkText, 0f, y, inner, 22f);
            file.textWrappingMode = TextWrappingModes.NoWrap;
            file.overflowMode = TextOverflowModes.Ellipsis;
            y = Para(content, entry.Event, Ui.BodyFont, 14.5f, Ui.InkBody, 0f, y + 23f, inner) + gap;

            float mx = 0f;
            if (SoundTier(entry) is FxTier tier)
            {
                var pill = TierPill(content, tier, 0f, y);
                pill.anchoredPosition = new Vector2(0f, pill.anchoredPosition.y);
                mx = pill.sizeDelta.x + 8f;
            }
            var group = Text(content, Loc.Get("pg.sounds." + entry.Group), Ui.BodyFont, 14f, Ui.InkBody, mx, y, inner - mx,
                24f, TextAlignmentOptions.MidlineLeft);
            group.textWrappingMode = TextWrappingModes.NoWrap;
            mx += group.GetPreferredValues(group.text).x + 8f;
            if (entry.Detail != null) Tag(content, entry.Detail, mx, y + 12f, entry.Clip == null);
            y += 24f + gap;

            const float waveH = 40f;
            Frame(content, "Wave", new Color(1f, 0.98f, 0.93f, 0.35f), ChipLine, 0f, y, inner, waveH, 1f);
            var peaks = Peaks(entry.Clip, WaveBars);
            if (peaks == null)
                Text(content, Loc.Get("pg.sounds.noWave"), Ui.ItalicFont, 13f, Faded, 8f, y, inner - 16f, waveH,
                    TextAlignmentOptions.Center);
            else
            {
                _wave = new Image[WaveBars];
                float pitch = (inner - 16f) / WaveBars, mid = y + waveH * 0.5f;
                for (int i = 0; i < WaveBars; i++)
                {
                    float bh = Mathf.Max(2f, peaks[i] * (waveH - 12f));
                    _wave[i] = Ui.Image(content, "Bar", Ui.Solid, 8f + i * pitch, mid - bh * 0.5f, pitch * 0.62f, bh);
                    _wave[i].color = Ui.InkSoft;
                }
            }
            y += waveH + gap;

            var play = PlayButton(content, 0f, y, 48f, entry.Clip != null ? () => PlaySound(entry) : null);
            _detailPlay = play.Find("Glyph").gameObject;
            var stop = Ui.Image(play, "Stop", Ui.Solid, 17f, 17f, 14f, 14f);
            stop.color = Ui.InkText;
            _detailStop = stop.gameObject;
            var repeat = FitButton(content, Loc.Get("pg.sounds.repeat"), false, 56f, y + 2f, 44f, 14f, 17f, ToggleSoundLoop);
            _repeatFace = (Image)repeat.targetGraphic;
            _repeatLabel = repeat.GetComponentInChildren<TextMeshProUGUI>();
            _toggleOff = _repeatFace.sprite;
            PoseRepeat();
            y += 48f + gap;

            var volume = Text(content, Loc.Get("pg.sounds.volume"), Ui.BodyFont, 14.5f, Ui.InkText, 0f, y, 150f, 32f,
                TextAlignmentOptions.MidlineLeft);
            volume.textWrappingMode = TextWrappingModes.NoWrap;
            float sx = Mathf.Min(volume.GetPreferredValues(volume.text).x + 10f, 150f);
            Slider(content, sx, y + 6f, inner - sx - 38f, _volume, v =>
            {
                _volume = v;
                _voice.volume = v / 100f;
                if (_volumeValue != null) _volumeValue.text = v.ToString("0");
            });
            _volumeValue = Text(content, _volume.ToString("0"), Ui.TitleFont, 16f, Ui.InkText, inner - 28f, y, 28f, 32f,
                TextAlignmentOptions.MidlineRight);
            y += 32f + gap;

            var clip = entry.Clip;
            y = InfoRowMobile(content, y, inner, "pg.sounds.folder", entry.Folder);
            y = InfoRowMobile(content, y, inner, "pg.sounds.file", entry.Name + entry.Ext);
            if (clip != null)
            {
                y = InfoRowMobile(content, y, inner, "pg.sounds.length", Length(clip.length));
                y = InfoRowMobile(content, y, inner, "pg.sounds.format",
                    Loc.Format("pg.sounds.formatValue", clip.frequency, clip.channels));
                y = InfoRowMobile(content, y, inner, "pg.sounds.load", clip.loadType.ToString());
            }
            y = Para(content, Loc.Get("pg.sounds.note"), Ui.ItalicFont, 14.5f, Ui.InkBody, 0f, y + 4f, inner);
            content.sizeDelta = new Vector2(inner, y + padY);
        }

        static float InfoRowMobile(RectTransform parent, float y, float w, string key, string value)
        {
            const float labelW = 74f, gap = 10f;
            Eyebrow(parent, Loc.Get(key), 0f, y + 2f, labelW);
            return Para(parent, value, Ui.BodyFont, 15f, Ui.InkText, labelW + gap, y, w - labelW - gap) + 6f;
        }

        // ---- effects -------------------------------------------------------------------------------------------

        void BuildEffectsMobile()
        {
            const float listW = 300f;
            _fxSheetOpen = false;
            var chips = ChipRow(listW);
            float cx = ChipMobile(chips, 0f, Loc.Get("pg.fx.all"), _effects.Count, _fxGroup == null, () => FilterEffects(null));
            for (int g = 0; g < Groups.Length; g++)
            {
                int count = _effects.FindAll(e => e.Group == g).Count;
                if (count == 0) continue;
                int group = g;
                cx = ChipMobile(chips, cx, Loc.Get("pg.fx." + Groups[g]), count, _fxGroup == g, () => FilterEffects(group));
            }
            EndChips(chips, cx);

            float rowW = listW - 8f;
            var content = PhoneScroll(_page, MSide, MListY, listW, PageHeight - MListY, horizontal: false);
            float y = 0f;
            for (int g = 0; g < Groups.Length; g++)
            {
                if (_fxGroup != null && _fxGroup != g) continue;
                bool header = false;
                for (int i = 0; i < _effects.Count; i++)
                {
                    var entry = _effects[i];
                    if (entry.Group != g) continue;
                    if (!header)
                    {
                        y = GroupMobile(content, y, rowW, Loc.Get("pg.fx." + Groups[g]), null);
                        header = true;
                    }
                    EffectRowMobile(content, y, rowW, entry, i);
                    y += MRowH;
                }
            }
            content.sizeDelta = new Vector2(listW, y + MBottom);

            // The stage keeps the desktop layout and is shrunk into the board's frame, as the doc's own sandbox is.
            var frame = Ui.Rect(_worldPage, "Stage Frame", MStageX, MStageY, MStageW, MStageH);
            Frame(frame, "Face", StageFill, Ui.Ink, 0f, 0f, MStageW, MStageH);
            frame.gameObject.AddComponent<RectMask2D>();
            _stage = Ui.Rect(frame, "Stage", 0f, 0f, StageW, StageH);
            float scale = MStageW / StageW;
            _stage.localScale = new Vector3(scale, scale, 1f);
            var label = Ui.Label(_page, Loc.Get("pg.fx.stage"), MStageX + 8f, MStageY + 6f, 300f, 14f);
            label.fontSize = 11f;
            label.characterSpacing = 12f;

            BuildControlsMobile();
            SelectEffect(s_effect, rebuildRows: false);
        }

        void EffectRowMobile(RectTransform parent, float y, float w, FxEntry entry, int index)
        {
            var row = Ui.Rect(parent, PlayerName(entry), 0f, y, w, MRowH);
            var (fill, bar) = ListRow(row, w, MRowH, () => SelectEffect(index));
            _fxRows.Add((entry, fill, bar));
            PoseFxRow(entry, fill, bar);

            PlayButton(row, 4f, 8f, 40f, entry.Playable ? () =>
            {
                SelectEffect(index);
                PlayEffect();
            } : null);
            float right = w - 4f;
            if (entry.Asset != null && entry.Playable) right = TierPill(row, entry.Asset.Tier, right, 16f).anchoredPosition.x - 8f;
            else if (!entry.Playable)
            {
                Tag(row, Loc.Get("pg.fx.noPlayer"), right - 84f, MRowH * 0.5f, true);
                right -= 92f;
            }
            var name = Text(row, FileLabel(PlayerName(entry), PlayerExt(entry)), Ui.BodyFont, 15.5f,
                entry.Playable ? Ui.InkText : Faded, 54f, 8f, right - 54f, 20f);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var evt = Text(row, EntryEvent(entry), Ui.BodyFont, 14f, Ui.InkBody, 54f, 29f, right - 54f, 19f);
            evt.textWrappingMode = TextWrappingModes.NoWrap;
            evt.overflowMode = TextOverflowModes.Ellipsis;
        }

        void BuildControlsMobile()
        {
            const float y = 268f, h = 44f, gap = 6f, seg = 41f;
            float x = MStageX;
            var play = FitButton(_page, Loc.Get("pg.fx.play"), true, x, y, h, 11f, 15.5f, PlayEffect, 20f);
            Ui.Image(play.transform, "Glyph", _playGlyph, 11f, 15f, 14f, 14f).color = Ui.Cream;
            x += ((RectTransform)play.transform).sizeDelta.x + gap;

            var loop = FitButton(_page, Loc.Get("pg.fx.repeat"), false, x, y, h, 11f, 15.5f, () =>
            {
                _fxLoop = !_fxLoop;
                PoseControls();
            });
            _loopFace = (Image)loop.targetGraphic;
            _loopLabel = loop.GetComponentInChildren<TextMeshProUGUI>();
            _toggleOff = _loopFace.sprite;
            x += ((RectTransform)loop.transform).sizeDelta.x + gap;

            float segY = y + (h - seg) * 0.5f;
            for (int i = 0; i < Speeds.Length; i++)
            {
                float speed = Speeds[i];
                var face = Ui.Image(_page, "Speed", Ui.Solid, x, segY, seg, seg, raycast: true);
                var button = face.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                float s = speed;
                button.onClick.AddListener(() =>
                {
                    _speed = s;
                    FxRoot.SetTimeScale(s);
                    PoseControls();
                });
                string value = speed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
                if (Loc.Language == Loc.DefaultLanguage) value = value.Replace('.', ',');
                var label = Text(face.transform, value + "×", Ui.TitleFont, 14f, Ui.InkText, 0f, 0f, seg, seg,
                    TextAlignmentOptions.Center);
                label.textWrappingMode = TextWrappingModes.NoWrap;
                _speedButtons.Add((face, label, speed));
                if (i > 0) Ui.Line(_page, x, segY, 1f, seg);
                x += seg;
            }
            Frame(_page, "Speeds", new Color(1f, 1f, 1f, 0f), Ui.Ink, x - seg * Speeds.Length, segY, seg * Speeds.Length, seg);
            x += gap;

            var reduce = FitButton(_page, Loc.Get("pg.m.noFlashes"), false, x, y, h, 11f, 15.5f, () =>
            {
                FxSettings.ReduceFlashesAndShakes = !FxSettings.ReduceFlashesAndShakes;
                PoseControls();
            });
            _reduceFace = (Image)reduce.targetGraphic;
            _reduceLabel = reduce.GetComponentInChildren<TextMeshProUGUI>();
            PoseControls();
        }

        // The row under the controls names the selected effect; its details open in a sheet from the right edge.
        void BuildFxDetailMobile()
        {
            const float y = 318f, h = 44f;
            _fxDetail = Ui.Rect(_page, "Detail", MStageX, y, MStageW, h);
            var entry = Selected;
            if (entry == null) return;

            var details = FitButton(_fxDetail, Loc.Get("pg.m.details"), false, 0f, 2f, 40f, 12f, 15.5f, OpenFxSheet);
            var rt = (RectTransform)details.transform;
            float right = MStageW - rt.sizeDelta.x;
            rt.anchoredPosition = new Vector2(right, rt.anchoredPosition.y);
            right -= 8f;
            if (entry.Measured is float seconds)
            {
                string text = Loc.Format("pg.fx.duration", seconds);
                var duration = Text(_fxDetail, text, Ui.BodyFont, 14f, Ui.InkBody, 0f, 0f, 80f, h,
                    TextAlignmentOptions.MidlineRight);
                duration.textWrappingMode = TextWrappingModes.NoWrap;
                float dw = duration.GetPreferredValues(text).x;
                duration.rectTransform.anchoredPosition = new Vector2(right - 80f, 0f);
                right -= dw + 8f;
            }
            if (entry.Asset != null && entry.Playable) right = TierPill(_fxDetail, entry.Asset.Tier, right, 10f).anchoredPosition.x - 8f;
            var name = Text(_fxDetail, FileLabel(PlayerName(entry), PlayerExt(entry)), Ui.BodyFont, 15.5f, Ui.InkText, 0f, 0f,
                right, h, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            if (_fxSheetOpen) BuildFxSheet();
        }

        void OpenFxSheet()
        {
            _fxSheetOpen = true;
            BuildFxSheet();
        }

        void CloseFxSheet()
        {
            _fxSheetOpen = false;
            if (_fxSheet != null) Destroy(_fxSheet.gameObject);
            _fxSheet = null;
        }

        void BuildFxSheet()
        {
            if (_fxSheet != null) Destroy(_fxSheet.gameObject);
            var entry = Selected;
            if (entry == null) return;

            // Over the whole screen: the stage sits on another canvas, so the scrim has to cover it from up here.
            _fxSheet = Ui.Stretch(Ui.Rect(_hudCanvas, "Details", 0f, 0f, 0f, 0f));
            var scrim = Ui.Stretch(Ui.Image(_fxSheet, "Scrim", Ui.Solid, 0f, 0f, 0f, 0f, raycast: true).rectTransform);
            scrim.GetComponent<Image>().color = new Color(PauseScrim.r, PauseScrim.g, PauseScrim.b, 0.55f);
            Ui.MakeButton(scrim.GetComponent<Image>(), CloseFxSheet).transition = Selectable.Transition.None;

            float extra = Mathf.Max(0f, (_hudCanvas.rect.width - PageWidth) * 0.5f);
            var sheet = Ui.Image(_fxSheet, "Sheet", Ui.Solid, 0f, 0f, 0f, 0f, raycast: true).rectTransform;
            sheet.GetComponent<Image>().color = Ui.Parchment;
            sheet.anchorMin = Vector2.right;
            sheet.anchorMax = Vector2.one;
            sheet.pivot = new Vector2(1f, 0.5f);
            sheet.offsetMin = new Vector2(-(MSheetW + extra), 0f);
            sheet.offsetMax = Vector2.zero;
            var edge = Ui.Line(sheet, 0f, 0f, 2f, 0f);
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = Vector2.up;
            edge.rectTransform.offsetMin = Vector2.zero;
            edge.rectTransform.offsetMax = new Vector2(2f, 0f);

            const float padL = 18f, padR = 47f, inner = MSheetW - padL - padR;
            float height = _hudCanvas.rect.height;
            var page = Ui.Rect(sheet, "Page", 0f, (height - PageHeight) * 0.5f, MSheetW, PageHeight);
            Eyebrow(page, Loc.Get("pg.m.detailsTitle"), padL, 6f, inner - 52f, 48f, TextAlignmentOptions.MidlineLeft);
            var close = Ui.IconButton(page, padL + inner - 44f, 8f, CloseFxSheet);
            Ui.Stroke(close.transform, 22f, 22f, 16f, 45f, Ui.Ink);
            Ui.Stroke(close.transform, 22f, 22f, 16f, -45f, Ui.Ink);

            const float top = 56f;
            var body = PhoneScroll(page, padL, top, inner, PageHeight - top - MBottom, horizontal: false);
            float y = Para(body, FileLabel(PlayerName(entry), PlayerExt(entry)), Ui.BodyFont, 17f, Ui.InkText, 0f, 0f, inner);
            y = Para(body, EntryEvent(entry), Ui.BodyFont, 15.5f, Ui.InkBody, 0f, y, inner);
            string path = entry.Transition ? Loc.Get("pg.fx.transitionNote") : PlayerFolder(entry) + PlayerName(entry) + ".prefab";
            y = Para(body, path, Ui.BodyFont, 14f, Ui.InkBody, 0f, y + 6f, inner);

            var player = entry.Player;
            var feedbacks = new List<string>();
            var particles = new List<string>();
            var sounds = new List<string>();
            if (player != null)
            {
                foreach (var feedback in player.FeedbacksList)
                {
                    if (feedback == null || feedback is MMF_ReferenceHolder) continue;
                    feedbacks.Add(feedback.Active ? feedback.Label : $"<color={FadedHex}>{feedback.Label}</color>");
                    if (feedback is MMF_ParticlesInstantiation spawn)
                    {
                        var names = new List<string>();
                        if (spawn.ParticlesPrefab != null) names.Add(spawn.ParticlesPrefab.name);
                        if (spawn.RandomParticlePrefabs != null)
                            foreach (var p in spawn.RandomParticlePrefabs)
                                if (p != null) names.Add(p.name);
                        particles.Add(names.Count > 0 ? string.Join(", ", names)
                            : $"{spawn.Label} <color={FadedHex}>· {Loc.Get("pg.fx.unassigned")}</color>");
                    }
                }
                foreach (var slot in player.GetFeedbacksOfType<MMF_MMSoundManagerSound>())
                {
                    var clips = new List<string>();
                    if (slot.Sfx != null) clips.Add(slot.Sfx.name);
                    if (slot.RandomSfx != null)
                        foreach (var c in slot.RandomSfx)
                            if (c != null) clips.Add(c.name);
                    sounds.Add(clips.Count > 0 ? string.Join(", ", clips)
                        : $"{slot.Label} <color={FadedHex}>· {Loc.Get("pg.sounds.unassigned")}</color>");
                }
            }
            string none = Loc.Get(player == null && !entry.Transition ? "pg.fx.noPlayer" : "pg.fx.none");

            y = SheetHeading(body, "pg.fx.feedbacks", y, inner);
            y = Para(body, feedbacks.Count > 0 ? string.Join(" · ", feedbacks) : none, Ui.BodyFont, 15.5f, Ui.InkText, 0f, y,
                inner);
            y = SheetHeading(body, "pg.fx.particles", y, inner);
            y = Para(body, particles.Count > 0 ? string.Join("\n", particles) : none, Ui.BodyFont, 15.5f, Ui.InkText, 0f, y,
                inner);
            y = SheetHeading(body, "pg.fx.sounds", y, inner);
            if (sounds.Count == 0) y = Para(body, none, Ui.BodyFont, 15.5f, Ui.InkText, 0f, y, inner);
            foreach (var sound in sounds)
            {
                Tag(body, "sfx", 0f, y + 13f, false);
                y = Mathf.Max(y + 26f, Para(body, sound, Ui.BodyFont, 15f, Ui.InkText, 40f, y + 3f, inner - 40f)) + 4f;
            }
            body.sizeDelta = new Vector2(inner, y + 12f);
        }

        static float SheetHeading(RectTransform parent, string key, float y, float w)
        {
            var heading = Ui.Label(parent, Loc.Get(key), 0f, y + 12f, w, 18f);
            heading.fontSize = 13f;
            heading.characterSpacing = 14f;
            return y + 12f + 18f + 4f;
        }
    }
}
