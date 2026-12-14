using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The Credits screen of the PC doc (one sheet in three columns over the faded menu) and of the phone doc (the
    /// author on the left, the rest in three tabs). Proper names and links are not translated.
    /// </summary>
    public sealed partial class MainMenu
    {
        const string SiteUrl = "https://rickmanu.dev", GitHubUrl = "https://github.com/darciro",
            LinkedInUrl = "https://linkedin.com/in/darciro";
        const string AuthorName = "Ricardo Carvalho", AuthorAka = "aka Rick Manu";

        static readonly Color Lime = new Color32(0xC8, 0xF0, 0x5A, 0xFF);
        static readonly Color Dotted = new Color(0.231f, 0.165f, 0.102f, 0.5f);
        static readonly Color Vellum45 = new Color(1f, 0.98f, 0.933f, 0.45f);

        RectTransform _credits;
        int _creditsTab;

        void OpenCredits()
        {
            if (_credits != null) return;
            _focus = -1;
            _credits = Ui.Stretch(Ui.Rect(_root, "Credits", 0, 0, 0, 0));
            if (UiProfile.Mobile) BuildCreditsMobile();
            else BuildCreditsDesktop();
        }

        void CloseCredits()
        {
            if (_credits == null) return;
            Destroy(_credits.gameObject);
            _credits = null;
        }

        void ShowCreditsTab(int tab)
        {
            _creditsTab = tab;
            CloseCredits();
            OpenCredits();
        }

        static string Version => Application.version;

        void BuildCreditsDesktop()
        {
            var scrim = Ui.Stretch(Ui.Image(_credits, "Scrim", Ui.Solid, 0, 0, 0, 0, raycast: true).rectTransform);
            scrim.GetComponent<Image>().color = ScrimColor;

            const float w = 1680f, h = 934f, side = 52f;
            var design = UiProfile.Design;
            var panel = Ui.Modal(UiProfile.ModalStage(_credits, w, h), (design.x - w) * 0.5f, (design.y - h) * 0.5f, w, h);

            BackLink(panel, 40f, 30f);
            var eyebrow = Ui.Text(panel, Loc.Get("ui.credits.eyebrow"), Ui.TitleFont, 18f, Ui.Rubric, 0f, 36f, w, 24f,
                TextAlignmentOptions.Top);
            eyebrow.characterSpacing = 20f;
            Ui.Text(panel, Ui.RomanInitial(Loc.Get("ui.credits.title"), 120), Ui.TitleFont, 44f, Ui.InkText, 0f, 62f, w,
                50f, TextAlignmentOptions.Top);
            Ui.Text(panel, Loc.Get("ui.credits.subtitle"), Ui.ItalicFont, 20f, Ui.Ink, 0f, 120f, w, 28f,
                TextAlignmentOptions.Top);
            Ui.Line(panel, side, 167f, w - side * 2f, 1f, 0.45f);

            const float top = 188f;
            AuthorColumn(panel, side, top, 440f);
            SheetColumn(panel, 532f, top, 560f);
            OthersColumn(panel, 1132f, top, w - side - 1132f);

            Ui.Line(panel, side, 855f, w - side * 2f, 1f, 0.45f);
            Ui.Text(panel, Loc.Get("ui.credits.rights"), Ui.BodyFont, 15.5f, Ui.InkBody, side, 871f, 520f, 32f,
                TextAlignmentOptions.MidlineLeft);
            Ui.Text(panel, Farewell(), Ui.ItalicFont, 30f, Ui.InkText, 0f, 869f, w, 36f, TextAlignmentOptions.Center);
            var version = Ui.Text(panel, Loc.Format("ui.credits.version", Version), Ui.TitleFont, 15f, Ui.InkBody,
                w - side - 520f, 871f, 520f, 32f, TextAlignmentOptions.MidlineRight);
            version.characterSpacing = 12f;
        }

        static string Farewell()
        {
            string text = Loc.Get("ui.credits.farewell");
            return $"<color={Ui.ToHex(Ui.Rubric)}>{text[0]}</color>{text.Substring(1)}";
        }

        void BackLink(RectTransform parent, float x, float y)
        {
            const float h = 44f, chevron = 16f;
            var root = Ui.Rect(parent, "Back", x, y, 0f, h);
            var label = Ui.Text(root, Loc.Get("ui.credits.back"), Ui.TitleFont, 20f, Ui.Ink, 30f, 0f, 0f, h,
                TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 4f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float labelW = label.GetPreferredValues(label.text).x + 4f;
            label.rectTransform.sizeDelta = new Vector2(labelW, h);
            var arrow = Ui.Rect(root, "Chevron", 4f, (h - chevron) * 0.5f, chevron, chevron);
            Ui.Chevron(arrow, chevron * 0.55f, chevron * 0.5f, chevron * 0.42f, -1, Ui.Ink);
            float width = 30f + labelW + 10f;
            root.sizeDelta = new Vector2(width, h);

            var hit = Ui.Image(root, "Hit", Ui.Solid, 0f, 0f, width, h, raycast: true);
            hit.color = Color.clear;
            hit.transform.SetAsFirstSibling();
            Ui.MakeButton(hit, CloseCredits).transition = Selectable.Transition.None;
            var tint = root.GetComponentsInChildren<Graphic>();
            Ui.OnHover(hit.gameObject, () => Paint(Ui.Rubric), () => Paint(Ui.Ink));

            var key = Ui.Rect(parent, "Esc", x + width + 12f, y + (h - 22f) * 0.5f, 0f, 22f);
            var box = Ui.Sliced(key, "Box", Ui.Pill(Color.clear, new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.5f), 3, 1f),
                0f, 0f, 0f, 22f);
            var keyText = Ui.Text(key, Loc.Get("ui.menu.esc"), Ui.TitleFont, 14f, Ui.InkSoft, 0f, 0f, 0f, 22f,
                TextAlignmentOptions.Center);
            keyText.characterSpacing = 10f;
            float keyW = keyText.GetPreferredValues(keyText.text).x + 16f;
            key.sizeDelta = box.rectTransform.sizeDelta = keyText.rectTransform.sizeDelta = new Vector2(keyW, 22f);

            void Paint(Color color)
            {
                foreach (var g in tint)
                    if (g != hit) g.color = color;
            }
        }

        static float ColumnHead(RectTransform parent, string title, float x, float y, float w, float size = 24f)
        {
            var head = Ui.Text(parent, title, Ui.TitleFont, size, Ui.InkText, x, y, w, size * 1.15f,
                TextAlignmentOptions.MidlineLeft);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            float tw = head.GetPreferredValues(title).x + 12f;
            float mid = y + size * 0.6f;
            Ui.Line(parent, x + tw, mid - 1.5f, w - tw, 1f, 0.7f);
            Ui.Line(parent, x + tw, mid + 1.5f, w - tw, 0.6f, 0.45f);
            return y + size * 1.15f + 14f;
        }

        static void DottedLine(RectTransform parent, float x, float y, float w) =>
            Ui.Dashed(parent, new Vector2(x, -y), new Vector2(x + w, -y), Dotted, 1f, 1.2f, 2.4f);

        static float Measure(TextMeshProUGUI text, float w) => text.GetPreferredValues(text.text, w, 0f).y;

        // A label and its value on one row, the label in small capitals, with a dotted rule under both.
        static float Row(RectTransform parent, string label, string value, float x, float y, float w, float labelW,
            float labelSize, float valueSize, float pad, bool placeholder = false)
        {
            float valueX = x + labelW + (labelW > 160f ? 16f : 10f), valueW = x + w - valueX;
            var dt = Ui.Text(parent, label, Ui.TitleFont, labelSize, Ui.InkSoft, x, y + pad, labelW, 0f);
            dt.characterSpacing = 8f;
            var dd = Ui.Text(parent, value, placeholder ? Ui.ItalicFont : Ui.BodyFont, valueSize,
                placeholder ? Ui.InkFaded : Ui.InkText, valueX, y + pad - (valueSize - labelSize) * 0.45f, valueW, 0f);
            float labelH = Measure(dt, labelW), valueH = Measure(dd, valueW);
            dt.rectTransform.sizeDelta = new Vector2(labelW, labelH);
            dd.rectTransform.sizeDelta = new Vector2(valueW, valueH);
            float h = Mathf.Max(labelH, valueH) + pad * 2f;
            DottedLine(parent, x, y + h, w);
            return y + h;
        }

        static TextMeshProUGUI Link(RectTransform parent, string text, string url, TMP_FontAsset font, float size,
            Color color, float x, float y, float h, bool underline)
        {
            var link = Ui.Text(parent, underline ? $"<u>{text}</u>" : text, font, size, color, x, y, 0f, h,
                TextAlignmentOptions.MidlineLeft);
            link.textWrappingMode = TextWrappingModes.NoWrap;
            link.rectTransform.sizeDelta = new Vector2(link.GetPreferredValues(link.text).x + 4f, h);
            link.raycastTarget = true;
            var button = link.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Application.OpenURL(url));
            var hover = color == Ui.Rubric ? Ui.RubricDark : Ui.Rubric;
            Ui.OnHover(link.gameObject, () => link.color = hover, () => link.color = color);
            return link;
        }

        static void BrandCard(RectTransform parent, float x, float y, float w, float h, bool phone)
        {
            var card = Ui.Sliced(parent, "Brand", Ui.Pill(Lime, Lime, phone ? 12 : 16, 0f), x, y, w, h);
            float bracket = phone ? 25f : 46f, rm = phone ? 34f : 62f, url = phone ? 11f : 16f, gap = phone ? 6f : 12f;
            float block = rm + gap + url, baseline = (h - block) * 0.5f + rm * 0.8f;
            var open = Word(card.transform, "<", BrandIntro.MonoFont, bracket, -10f, baseline);
            var mark = Word(card.transform, "rm", BrandIntro.DisplayFont, rm, -3.5f, baseline);
            var close = Word(card.transform, "/>", BrandIntro.MonoFont, bracket, -10f, baseline);
            float wOpen = Width(open), wMark = Width(mark), wClose = Width(close);
            float before = phone ? 2f : 3f, after = phone ? 4f : 6f;
            float left = (w - wOpen - before - wMark - after - wClose) * 0.5f;
            Place(open, left);
            Place(mark, left + wOpen + before);
            Place(close, left + wOpen + before + wMark + after);
            var site = Word(card.transform, "rickmanu.dev", BrandIntro.MonoFont, url, 4f, baseline + gap + url * 0.95f);
            site.color = new Color(BrandIntro.Graphite.r, BrandIntro.Graphite.g, BrandIntro.Graphite.b, 0.75f);
            Place(site, (w - Width(site)) * 0.5f);

            static TextMeshProUGUI Word(Transform parent, string text, TMP_FontAsset font, float size, float spacing,
                float baseline)
            {
                var tmp = Ui.Text(parent, $"<noparse>{text}</noparse>", font, size, BrandIntro.Graphite, 0f, baseline, 400f,
                    0f, TextAlignmentOptions.BaselineLeft);
                tmp.characterSpacing = spacing;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                return tmp;
            }

            static float Width(TMP_Text text) => text.GetPreferredValues(text.text).x;

            static void Place(TMP_Text text, float left) =>
                text.rectTransform.anchoredPosition = new Vector2(left, text.rectTransform.anchoredPosition.y);
        }

        static void AuthorColumn(RectTransform panel, float x, float y, float w)
        {
            y = ColumnHead(panel, Loc.Get("ui.credits.gameBy"), x, y, w);
            BrandCard(panel, x, y, w, 150f, phone: false);
            y += 166f;
            Ui.Text(panel, AuthorName, Ui.TitleFont, 40f, Ui.InkText, x, y, w, 42f).textWrappingMode =
                TextWrappingModes.NoWrap;
            y += 48f;
            Ui.Text(panel, AuthorAka, Ui.ItalicFont, 22f, Ui.Rubric, x, y, w, 27f);
            y += 35f;
            Ui.Text(panel, Loc.Get("ui.credits.role"), Ui.BodyFont, 19f, Ui.InkText, x, y, w, 25f);
            y += 27f;
            Ui.Text(panel, Loc.Get("ui.credits.place"), Ui.BodyFont, 17f, Ui.InkBody, x, y, w, 22f);
            y += 38f;

            Ui.Line(panel, x, y, w, 1f, 0.45f);
            const float row = 44f;
            var links = new (string name, string text, string url)[]
            {
                (Loc.Get("ui.credits.site"), "rickmanu.dev", SiteUrl),
                ("GitHub", "github.com/darciro", GitHubUrl),
                ("LinkedIn", "linkedin.com/in/darciro", LinkedInUrl),
            };
            foreach (var (name, text, url) in links)
            {
                var key = Ui.Text(panel, name, Ui.TitleFont, 15f, Ui.InkSoft, x, y, 96f, row,
                    TextAlignmentOptions.MidlineLeft);
                key.characterSpacing = 14f;
                Link(panel, text, url, Ui.BodyFont, 19f, Ui.InkText, x + 96f, y, row, underline: true);
                DottedLine(panel, x, y + row, w);
                y += row;
            }
            var contact = Ui.Text(panel, Loc.Get("ui.credits.contact"), Ui.TitleFont, 15f, Ui.InkSoft, x, y, 96f, row,
                TextAlignmentOptions.MidlineLeft);
            contact.characterSpacing = 14f;
            Ui.Text(panel, Loc.Get("ui.credits.contactValue"), Ui.ItalicFont, 19f, Ui.InkFaded, x + 96f, y, w - 96f, row,
                TextAlignmentOptions.MidlineLeft);
            DottedLine(panel, x, y + row, w);
        }

        static (string label, string value, bool placeholder)[] SheetRows() => new[]
        {
            (Loc.Get("ui.credits.role"), AuthorName, false),
            (Loc.Get("ui.credits.art"), Loc.Get("ui.credits.tbd"), true),
            (Loc.Get("ui.credits.music"), Loc.Get("ui.credits.tbd"), true),
            (Loc.Get("ui.credits.sfx"), Loc.Get("ui.credits.tbd"), true),
            (Loc.Get("ui.credits.testers"), Loc.Get("ui.credits.testersValue"), true),
            (Loc.Get("ui.credits.thanks"), Loc.Get("ui.credits.thanksValue"), true),
            (Loc.Get("ui.credits.dedication"), Loc.Get("ui.credits.dedicationValue"), true),
        };

        static (string label, string value)[] ToolRows(bool phone) => new[]
        {
            (Loc.Get("ui.credits.engine"), "Unity"),
            (Loc.Get("ui.credits.feel"), Loc.Get("ui.credits.feelValue")),
            (Loc.Get("ui.credits.vfx"), Loc.Get("ui.credits.vfxValue")),
            (Loc.Get("ui.credits.fonts"), phone ? Loc.Get("ui.credits.fontsValue").Replace("\n", " · ")
                : Loc.Get("ui.credits.fontsValue")),
            (Loc.Get("ui.credits.brand"), Loc.Get("ui.credits.brandValue")),
        };

        static void SheetColumn(RectTransform panel, float x, float y, float w)
        {
            y = ColumnHead(panel, Loc.Get("ui.credits.sheet"), x, y, w);
            Ui.Image(panel, "Logo", Ui.Art("Logo"), x, y, 72f, 72f);
            float tx = x + 88f, tw = w - 88f;
            Ui.Text(panel, Ui.Brand(Loc.Get("ui.title"), 112), Ui.TitleFont, 30f, Ui.InkText, tx, y + 2f, tw, 32f)
                .textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(panel, Loc.Get("ui.credits.tagline"), Ui.BodyFont, 18f, Ui.InkText, tx, y + 36f, tw, 23f);
            var meta = Ui.Text(panel, Loc.Format("ui.credits.meta", Version), Ui.TitleFont, 15f, Ui.InkSoft, tx, y + 60f,
                tw, 20f);
            meta.characterSpacing = 10f;
            y += 86f;
            Ui.Line(panel, x, y, w, 1f, 0.45f);
            foreach (var (label, value, placeholder) in SheetRows())
                y = Row(panel, label, value, x, y, w, 230f, 16f, 20f, 9f, placeholder);
            Ui.Text(panel, Loc.Get("ui.credits.fillNote"), Ui.ItalicFont, 16f, Ui.InkBody, x, y + 10f, w, 22f);
        }

        static float OtherGame(RectTransform panel, float x, float y, float w, float cover, float nameSize, float metaSize,
            string line)
        {
            float coverH = cover * 9f / 16f, pad = cover > 130f ? 10f : 6f;
            Ui.Image(panel, "Cover", Ui.Solid, x, y + pad, cover, coverH).color =
                new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.08f);
            Ui.DashedBox(panel, x, y + pad, cover, coverH, new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.6f), 1f, 3f, 2f);
            Ui.Text(panel, Loc.Get("ui.credits.cover"), Ui.BodyFont, metaSize - 2f, Ui.InkSoft, x, y + pad, cover, coverH,
                TextAlignmentOptions.Center);
            float tx = x + cover + (cover > 130f ? 16f : 12f), tw = w - (tx - x);
            float block = nameSize * 1.2f + (metaSize * 1.3f) * 2f;
            float ty = y + pad + (coverH - block) * 0.5f;
            Ui.Text(panel, Loc.Get("ui.credits.otherName"), Ui.ItalicFont, nameSize, Ui.InkFaded, tx, ty, tw, nameSize * 1.2f);
            Ui.Text(panel, Loc.Get("ui.credits.otherMeta"), Ui.ItalicFont, metaSize, Ui.InkFaded, tx,
                ty + nameSize * 1.2f, tw, metaSize * 1.3f);
            Ui.Text(panel, line, Ui.ItalicFont, metaSize, Ui.InkFaded, tx, ty + nameSize * 1.2f + metaSize * 1.3f, tw,
                metaSize * 1.3f);
            float h = coverH + pad * 2f;
            DottedLine(panel, x, y + h, w);
            return y + h;
        }

        static void OthersColumn(RectTransform panel, float x, float y, float w)
        {
            y = ColumnHead(panel, Loc.Get("ui.credits.others"), x, y, w);
            for (int i = 0; i < 2; i++) y = OtherGame(panel, x, y, w, 150f, 21f, 16f, Loc.Get("ui.credits.otherLine"));
            Link(panel, Loc.Get("ui.credits.allGames"), SiteUrl, Ui.TitleFont, 18f, Ui.Rubric, x, y + 4f, 44f, false);
            y += 68f;
            y = ColumnHead(panel, Loc.Get("ui.credits.tools"), x, y, w);
            foreach (var (label, value) in ToolRows(phone: false))
                y = Row(panel, label, value, x, y, w, 150f, 15f, 17.5f, 8f);
        }

        void BuildCreditsMobile()
        {
            var background = Ui.Stretch(Ui.Image(_credits, "Sheet", Ui.Solid, 0, 0, 0, 0, raycast: true).rectTransform);
            background.GetComponent<Image>().color = Ui.Parchment;
            var vignette = Ui.Stretch(Ui.Image(_credits, "Vignette", Ui.Art("Background"), 0, 0, 0, 0).rectTransform);
            vignette.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f);

            FullWidthRule(_credits, 52.5f, 1.5f);
            FullWidthRule(_credits, 56f, 1f);

            var stage = CenteredStage(_credits);
            const float left = 47f;
            var back = Ui.IconButton(stage, left, 5f, CloseCredits);
            Ui.Chevron(back.transform, 20f, 22f, 8f, -1, Ui.Ink);
            Ui.Text(stage, Ui.RomanInitial(Loc.Get("ui.credits.title"), 118), Ui.TitleFont, 27f, Ui.InkText, 0f, 8f,
                StageWidth, 38f, TextAlignmentOptions.Center);

            const float whoW = 262f;
            float y = 66f;
            BrandCard(stage, left, y, whoW, 80f, phone: true);
            y += 90f;
            Ui.Text(stage, AuthorName, Ui.TitleFont, 22f, Ui.InkText, left, y, whoW, 24f).textWrappingMode =
                TextWrappingModes.NoWrap;
            y += 25f;
            Ui.Text(stage, AuthorAka, Ui.ItalicFont, 15f, Ui.Rubric, left, y, whoW, 19f);
            y += 22f;
            Ui.Text(stage, Loc.Get("ui.credits.role") + " · " + Loc.Get("ui.credits.place"), Ui.BodyFont, 13.5f, Ui.Ink,
                left, y, whoW, 18f).textWrappingMode = TextWrappingModes.NoWrap;
            y += 26f;
            var pills = new (string label, string url)[]
                { (Loc.Get("ui.credits.site"), SiteUrl), ("GitHub", GitHubUrl), ("LinkedIn", LinkedInUrl) };
            float pillW = (whoW - 12f) / 3f;
            for (int i = 0; i < pills.Length; i++)
            {
                string url = pills[i].url;
                var face = Ui.Sliced(stage, pills[i].label, Ui.Pill(Vellum45, Ui.Ink, 22, 1.5f), left + i * (pillW + 6f), y,
                    pillW, 44f, raycast: true);
                Ui.MakeButton(face, () => Application.OpenURL(url));
                Ui.Text(face.transform, pills[i].label, Ui.TitleFont, 15f, Ui.InkText, 0f, 0f, pillW, 44f,
                    TextAlignmentOptions.Center).textWrappingMode = TextWrappingModes.NoWrap;
            }
            y += 54f;
            Ui.Text(stage, Farewell(), Ui.ItalicFont, 15.5f, Ui.InkText, left, y, whoW, 20f);
            y += 23f;
            Ui.Text(stage, Loc.Format("ui.m.credits.rights", Version), Ui.BodyFont, 11.5f, Ui.InkBody, left, y, whoW, 16f);

            const float paneX = 333f, paneW = 464f, tabH = 40f;
            string[] tabs = { "ui.m.credits.tabSheet", "ui.m.credits.tabOthers", "ui.m.credits.tabTools" };
            float tabW = paneW / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                bool on = i == _creditsTab;
                var face = Ui.Image(stage, "Tab", Ui.Solid, paneX + i * tabW, 66f, tabW, tabH, raycast: true);
                face.color = on ? Ui.Ink : Vellum45;
                if (!on) Ui.MakeButton(face, () => ShowCreditsTab(tab)).transition = Selectable.Transition.None;
                Ui.Text(face.transform, Loc.Get(tabs[i]), Ui.TitleFont, 16f, on ? Ui.Parchment : Ui.InkText, 0f, 0f, tabW,
                    tabH, TextAlignmentOptions.Center).textWrappingMode = TextWrappingModes.NoWrap;
                if (i > 0) Ui.Line(stage, paneX + i * tabW - 0.5f, 66f, 1f, tabH);
            }
            Ui.Sliced(stage, "Tabs", Ui.Pill(Color.clear, Ui.Ink, 3, 1.5f), paneX, 66f, paneW, tabH);

            var scroll = Ui.Scroll(stage, paneX, 114f, paneW + 18f, StageHeight - 114f - 18f);
            var content = scroll.content;
            float cy = _creditsTab switch
            {
                1 => OthersTab(content, paneW),
                2 => ToolsTab(content, paneW),
                _ => SheetTab(content, paneW),
            };
            content.sizeDelta = new Vector2(0f, cy + 8f);
        }

        // A rule across the whole screen at a height of the centred phone stage.
        static void FullWidthRule(RectTransform parent, float y, float thickness)
        {
            var rt = Ui.Line(parent, 0f, 0f, 0f, thickness).rectTransform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, StageHeight * 0.5f - y);
            rt.sizeDelta = new Vector2(0f, thickness);
        }

        static float SheetTab(RectTransform content, float w)
        {
            Ui.Text(content, Ui.Brand(Loc.Get("ui.title"), 112), Ui.TitleFont, 19f, Ui.InkText, 0f, 2f, w, 22f)
                .textWrappingMode = TextWrappingModes.NoWrap;
            var meta = Ui.Text(content, Loc.Format("ui.m.credits.meta", Version), Ui.TitleFont, 11.5f, Ui.InkSoft, 0f, 2f, w,
                22f, TextAlignmentOptions.MidlineRight);
            meta.characterSpacing = 8f;
            float y = 30f;
            Ui.Line(content, 0f, y, w, 1f, 0.45f);
            foreach (var (label, value, placeholder) in SheetRows())
                y = Row(content, label, value, 0f, y, w, 176f, 12.5f, 15f, 6f, placeholder);
            Ui.Text(content, Loc.Get("ui.credits.fillNote"), Ui.ItalicFont, 12.5f, Ui.InkBody, 0f, y + 6f, w, 17f);
            return y + 24f;
        }

        static float OthersTab(RectTransform content, float w)
        {
            float y = 0f;
            for (int i = 0; i < 2; i++) y = OtherGame(content, 0f, y, w, 120f, 16f, 13f, Loc.Get("ui.credits.otherLink"));
            Link(content, Loc.Get("ui.credits.allGames"), SiteUrl, Ui.TitleFont, 15f, Ui.Rubric, 0f, y + 4f, 44f, false);
            return y + 50f;
        }

        static float ToolsTab(RectTransform content, float w)
        {
            float y = 0f;
            foreach (var (label, value) in ToolRows(phone: true))
                y = Row(content, label, value, 0f, y, w, 176f, 12.5f, 15f, 6f);
            var version = Ui.Text(content, Loc.Format("ui.credits.version", Version), Ui.TitleFont, 11.5f, Ui.InkBody, 0f,
                y + 8f, w, 16f);
            version.characterSpacing = 10f;
            Ui.Text(content, Loc.Get("ui.credits.rights"), Ui.ItalicFont, 12.5f, Ui.InkBody, 0f, y + 28f, w, 17f);
            return y + 46f;
        }
    }
}
