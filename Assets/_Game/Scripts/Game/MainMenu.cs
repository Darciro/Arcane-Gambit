using System.Collections.Generic;
using ArcaneGambit.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    public sealed partial class MainMenu : MonoBehaviour
    {
        public const string SceneName = "MainMenu";

        const float DividerHeight = 16f, HoverTime = 0.15f, ShadowAlpha = 0.8f;

        static readonly Color PlayHover = Ui.Hex(0x6F2418);
        static readonly Color AboutHover = Ui.Hex(0xE3D3B1);

        // The layout of the current screen profile, set by ApplyProfile before the menu is built.
        static UiSize s_size;
        static float StageWidth, StageHeight;
        static Vector2 Stage;
        static float BrandX, BrandY, BrandWidth, LogoSize, BrandGap, BrandFont, TaglineFont, OrnamentWidth;
        static float PanelX, PanelY, PanelWidth, PanelTop, PanelPadding, HeaderFont, HeaderMargin;
        static float ButtonHeight, ButtonGap, ButtonFont, VersionX, VersionBottom, VersionFont;
        static float ModeHeight, ModeGap, ModeIcon, ModePad, ModeTitle, ModeAbout, BackHeight, BackFont;
        static float HeaderHeight, s_side;
        static float CardX, CardY, CardScale;

        static bool s_openPlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_openPlay = false;

        /// <summary>Loads the menu with the game modes already open, for screens reached from them.</summary>
        public static void ReturnToPlay()
        {
            s_openPlay = true;
            SceneTransition.Load(SceneName);
        }

        static void ApplyProfile()
        {
            s_size = UiProfile.Size;
            Stage = UiProfile.Reference(s_size);
            StageWidth = Stage.x;
            StageHeight = Stage.y;
            HeaderHeight = 24f;
            if (UiProfile.Mobile)
            {
                ApplyMobileProfile();
                return;
            }
            bool small = s_size == UiSize.Small, large = s_size == UiSize.Large;

            BrandX = small ? 64f : large ? 160f : 120f;
            BrandY = small ? 118f : large ? 170f : 150f;
            BrandWidth = small ? 700f : 880f;
            LogoSize = small ? 200f : large ? 300f : 280f;
            BrandGap = small ? 12f : large ? 18f : 14f;
            CardX = small ? 30f : large ? 48f : 40f;
            CardY = small ? 26f : large ? 40f : 36f;
            CardScale = small ? 0.8f : large ? 1.06f : 1f;
            BrandFont = small ? 84f : 112f;
            TaglineFont = small ? 23f : 30f;
            OrnamentWidth = small ? 260f : 320f;

            PanelX = small ? 840f : large ? 1236f : 1140f;
            PanelY = small ? 120f : large ? 213f : 177f;
            PanelWidth = small ? 470f : large ? 580f : 560f;
            PanelTop = small ? 32f : 44f;
            PanelPadding = small ? 36f : 48f;
            HeaderFont = small ? 15f : 18f;
            HeaderMargin = small ? 6f : 8f;
            ButtonHeight = small ? 56f : 70f;
            ButtonGap = small ? 12f : 16f;
            ButtonFont = small ? 25f : 30f;
            ModeHeight = small ? 68f : 84f;
            ModeGap = small ? 10f : 12f;
            ModeIcon = small ? 40f : 48f;
            ModePad = small ? 13f : 16f;
            ModeTitle = small ? 23f : 28f;
            ModeAbout = small ? 15f : 18f;
            BackHeight = small ? 46f : 56f;
            BackFont = small ? 20f : 24f;
            VersionX = small ? 36f : large ? 56f : 48f;
            VersionBottom = small ? 24f : large ? 40f : 32f;
            VersionFont = small ? 15f : 17f;
        }

        // The landscape phone board: 844 x 390, the brand on the left half and the menu on the right.
        static void ApplyMobileProfile()
        {
            s_side = UiProfile.SideInset;
            BrandX = 47f;
            BrandY = 62f;
            CardX = s_side;
            CardY = 8f;
            CardScale = 1f;
            BrandWidth = 390f;
            LogoSize = 92f;
            BrandGap = 8f;
            BrandFont = 44f;
            TaglineFont = 15.5f;
            OrnamentWidth = 180f;

            PanelX = 472f;
            PanelY = 24f;
            PanelWidth = 325f;
            PanelTop = 14f;
            PanelPadding = 20f;
            HeaderFont = 12.5f;
            HeaderHeight = 16f;
            HeaderMargin = 2f;
            ButtonHeight = 42f;
            ButtonGap = 8f;
            ButtonFont = 21f;
            ModeHeight = 50f;
            ModeGap = 6f;
            ModeIcon = 32f;
            ModePad = 9f;
            ModeTitle = 19f;
            ModeAbout = 13f;
            BackHeight = 40f;
            BackFont = 18f;
            VersionX = s_side;
            VersionBottom = 20f;
            VersionFont = 12.5f;
        }

        static readonly Color ScrimColor = new Color(0.125f, 0.082f, 0.039f, 0.62f);

        sealed class MenuButton
        {
            public RectTransform Root;
            public UnityAction OnClick;
            public float Y, Lift;
            public readonly List<(Graphic graphic, Color from, Color to)> Tints = new List<(Graphic, Color, Color)>();

            public void Tint(Graphic graphic, Color from, Color to) => Tints.Add((graphic, from, to));

            public void Tint(Transform parent, Color from, Color to)
            {
                foreach (var g in parent.GetComponentsInChildren<Graphic>()) Tint(g, from, to);
            }
        }

        readonly List<MenuButton> _buttons = new List<MenuButton>();
        int _focus = -1;
        bool _playOpen, _keyboardClick;
        RectTransform _root, _stage, _menuLayer, _careerCard;
        OptionsModal _options;
        CareerModal _career;

        void Start()
        {
            Time.timeScale = 1f;
            Ui.SetCursor(CursorKind.Default);
            _playOpen = s_openPlay;
            s_openPlay = false;
            // Every scene change goes through the sheet, so a menu reached without it is the game opening.
            bool opening = !SceneTransition.Busy;
            if (opening) GameAudio.PlayMusic(Playlist.Menu, IntroMusicFade);
            else GameAudio.PlayMusic(Playlist.Menu);
            BuildUi();
            CareerStore.Changed += OnCareerChanged;
            if (opening)
            {
                // The menu surfaces from the brand intro's graphite.
                if (Camera.main != null) Camera.main.backgroundColor = BrandIntro.Graphite;
                BeginIntro();
            }
            else _intro.Clear();
        }

        void Update()
        {
            if (UiProfile.Size != s_size || (UiProfile.Mobile && !Mathf.Approximately(UiProfile.SideInset, s_side)))
                ChangeProfile();

            for (int i = 0; i < _buttons.Count; i++)
            {
                var b = _buttons[i];
                float target = i == _focus ? 1f : 0f;
                if (Mathf.Approximately(b.Lift, target)) continue;
                b.Lift = Mathf.MoveTowards(b.Lift, target, Time.unscaledDeltaTime / HoverTime);
                Pose(b);
            }

            bool intro = UpdateIntro();
            UpdateMultiplayer();

            // A clicked button keeps UI focus, and the UI module would click it again on Enter.
            // The code field is the exception: it needs the focus to be typed into.
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            if (selected != null && (_codeInput == null || selected != _codeInput.gameObject))
                events.SetSelectedGameObject(null);

            var keyboard = Keyboard.current;
            bool keys = keyboard != null && !SceneTransition.Busy && !intro;
            if (_options != null) _options.Update(keys ? keyboard : null);
            else if (_career != null) _career.Update(keys ? keyboard : null);
            else if (keys) OnKeys(keyboard);
        }

        void OnKeys(Keyboard keys)
        {
            bool enter = keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame;
            if (_mp != MpScreen.None)
            {
                OnMultiplayerKeys(keys, enter);
                return;
            }
            if (_credits != null)
            {
                if (enter || keys.escapeKey.wasPressedThisFrame) CloseCredits();
                return;
            }
            if (_playOpen && keys.escapeKey.wasPressedThisFrame)
            {
                SetPlayOpen(false);
                return;
            }

            int step = keys.downArrowKey.wasPressedThisFrame ? 1 : keys.upArrowKey.wasPressedThisFrame ? -1 : 0;
            int count = _buttons.Count;
            if (step != 0 && count > 0)
            {
                int from = _focus >= 0 ? _focus : step > 0 ? -1 : count;
                _focus = (from + step + count) % count;
            }
            else if (enter && _focus >= 0)
            {
                _keyboardClick = true;
                _buttons[_focus].OnClick();
                _keyboardClick = false;
            }
        }

        void BuildUi()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            if (Camera.main != null) Camera.main.backgroundColor = Ui.Table;

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ApplyProfile();
            UiProfile.Apply(canvasGo.GetComponent<CanvasScaler>(), s_size);
            _root = (RectTransform)canvasGo.transform;

            var background = Ui.Stretch(Ui.Image(_root, "Background", Ui.Art("Background"), 0, 0, 0, 0).rectTransform);
            AddIntro(background, 0f, 0.8f, EaseOut);
            var backdrop = Ui.Stretch(Ui.Image(_root, "Backdrop", Ui.Art("Menu_Backdrop"), 0, 0, 0, 0).rectTransform);
            AddIntro(backdrop, 0f, 0.8f, EaseOut);

            var stage = _stage = CenteredStage(_root);
            BuildBrand(stage);
            BuildMenu(stage, intro: true);
            BuildCareerCard(stage);

            var version = Ui.Label(_root, Loc.Format(Debug.isDebugBuild ? "ui.menu.versionDev" : "ui.menu.version",
                    Application.version), VersionX,
                StageHeight - VersionBottom - 24f, 400f, 24f);
            version.fontSize = VersionFont;
            version.characterSpacing = 14f;
            version.color = Ui.InkBody;
            Ui.Anchor(version.rectTransform, Vector2.zero, Vector2.zero, Stage);
            AddIntro(version.rectTransform, 1.6f, 0.4f, EaseOut);
        }

        static RectTransform CenteredStage(RectTransform parent)
        {
            var stage = Ui.Rect(parent, "Stage", 0, 0, StageWidth, StageHeight);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            return stage;
        }

        void BuildBrand(RectTransform stage)
        {
            float titleHeight = BrandFont * 1.09f, taglineHeight = TaglineFont * 2.8f, ornamentWidth = OrnamentWidth;
            float center = BrandX + BrandWidth * 0.5f;
            var logo = Ui.Image(stage, "Logo", Ui.Art("Logo"), center - LogoSize * 0.5f, BrandY, LogoSize, LogoSize);
            AddIntroRise(logo.rectTransform, 0f, 0.6f);

            float y = BrandY + LogoSize + BrandGap;
            var title = Ui.Text(stage, Ui.Brand(Loc.Get("ui.title"), 114), Ui.TitleFont, BrandFont, Ui.InkText, BrandX, y,
                BrandWidth, titleHeight, TextAlignmentOptions.Bottom);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            AddIntroTitle(stage, title, center, y, titleHeight);
            y += titleHeight + BrandGap;

            // Centred pivot: the filet opens from its diamond outwards.
            var ornament = Ui.Centered(Ui.Rect(stage, "Ornament", center - ornamentWidth * 0.5f, y, ornamentWidth,
                DividerHeight));
            Ornament(ornament, ornamentWidth, DividerHeight * 0.5f);
            AddIntro(ornament, 0.95f, 0.4f, EaseRise, t => ornament.localScale = new Vector3(t, 1f, 1f));
            y += DividerHeight + BrandGap;

            var tagline = Ui.Text(stage, Loc.Get("ui.menu.tagline"), Ui.ItalicFont, TaglineFont, Ui.Ink, BrandX, y, BrandWidth,
                taglineHeight, TextAlignmentOptions.Top);
            AddIntro(tagline.rectTransform, 1.05f, 0.4f, EaseOut);
        }

        static void Ornament(RectTransform parent, float width, float y)
        {
            float center = width * 0.5f;
            Ui.Line(parent, 0f, y - 0.6f, center - 20f, 1.2f);
            Ui.Line(parent, center + 20f, y - 0.6f, center - 20f, 1.2f);
            foreach (float dx in new[] { -14f, 14f })
                Ui.Image(parent, "Dot", Ui.Pill(Ui.Ink, Ui.Ink, 4, 0f), center + dx - 2f, y - 2f, 4f, 4f);
            Ui.Diamond(parent, center, y, 10f, Ui.Rubric);
        }

        // Play opens the game modes in the same panel; Back (or Esc) brings the menu back.
        void BuildMenu(RectTransform stage, bool intro)
        {
            // A phone leaves the app through the system, so its menu has no Exit and ends on the last button.
            bool phone = UiProfile.Mobile;
            int modes = HasPlayground ? 4 : 3;
            float top = PanelTop + HeaderHeight + HeaderMargin + ButtonGap;
            float height = _playOpen
                ? top + modes * (ModeHeight + ModeGap) - ModeGap + ButtonGap + (phone ? 0f : DividerHeight + ButtonGap)
                  + BackHeight + PanelPadding
                : top + 4 * (ButtonHeight + ButtonGap) + (phone ? -ButtonGap : DividerHeight + ButtonGap + ButtonHeight)
                  + PanelPadding;
            // The panel's shadow is a sibling, so both ride in one layer.
            var layer = _menuLayer = Ui.Rect(stage, "Menu", 0f, 0f, StageWidth, StageHeight);
            if (intro) AddIntroRise(layer, 1.2f, 0.6f);
            var panel = Ui.Modal(layer, PanelX, PanelY, PanelWidth, height);

            string header = Loc.Get("ui.menu.header");
            if (_playOpen)
                header += $"  ›  <color={Ui.ToHex(Ui.Rubric)}>{Loc.Get("ui.menu.play")}</color>";
            var label = Ui.Label(panel, header, 0f, PanelTop, PanelWidth, HeaderHeight, TextAlignmentOptions.Top);
            label.fontSize = HeaderFont;
            label.characterSpacing = 30f;

            float y = top;
            if (!_playOpen)
            {
                y = AddButton(panel, "ui.menu.play", y, () => SetPlayOpen(true), primary: true);
                y = AddButton(panel, "ui.menu.deck", y, () => SceneTransition.Load(DeckScene.SceneName));
                y = AddButton(panel, "ui.menu.options", y, OpenOptions);
                y = AddButton(panel, "ui.menu.credits", y, OpenCredits);
                if (phone) return;
                y = Divider(panel, y);
                AddButton(panel, "ui.menu.exit", y, Quit);
                return;
            }

            y = AddMode(panel, "singlePlayer", "Icon_ModeSingle", y, () => SceneTransition.Load(GameManager.SceneName));
            y = AddMode(panel, "multiplayer", "Icon_ModeMulti", y, OpenHall);
            if (HasPlayground)
                y = AddMode(panel, "playground", "Icon_ModePlayground", y,
                    () => SceneTransition.Load(Playground.SceneName), Loc.Get("ui.menu.devTag"));
            y = AddMode(panel, "howToPlay", "Icon_ModeManual", y, () => SceneTransition.Load(HowToPlay.SceneName));
            y += ButtonGap - ModeGap;
            if (!phone) y = Divider(panel, y);
            AddBack(panel, y);
        }

        float Divider(RectTransform panel, float y)
        {
            float center = PanelWidth * 0.5f, line = y + DividerHeight * 0.5f;
            float rule = center - PanelPadding - 60f;
            Ui.Line(panel, PanelPadding + 40f, line - 0.6f, rule, 1.2f);
            Ui.Line(panel, center + 20f, line - 0.6f, rule, 1.2f);
            Ui.Diamond(panel, center, line, 8.5f, Ui.Rubric);
            return y + DividerHeight + ButtonGap;
        }

        void SetPlayOpen(bool open)
        {
            _playOpen = open;
            int index = _menuLayer.GetSiblingIndex();
            Destroy(_menuLayer.gameObject);
            _buttons.Clear();
            _focus = -1;
            BuildMenu(_stage, intro: false);
            _menuLayer.SetSiblingIndex(index);
            if (_keyboardClick) _focus = 0;
        }

        static bool HasPlayground => Debug.isDebugBuild;

        MenuButton NewButton(RectTransform root, float y, float w, float h, UnityAction onClick, out Image face)
        {
            var b = new MenuButton { Root = root, Y = y, OnClick = onClick };
            var shadow = Ui.Sliced(root, "Shadow", Ui.Art("Card_Shadow"), -14f, 4f, w + 28f, h + 22f);
            shadow.pixelsPerUnitMultiplier = 60f / 18f;
            b.Tint(shadow, Color.clear, new Color(1f, 1f, 1f, ShadowAlpha));
            face = Ui.Sliced(root, "Face", Ui.MenuButton, 0f, 0f, w, h, raycast: true);
            return b;
        }

        void Register(MenuButton b, Image face)
        {
            int index = _buttons.Count;
            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(b.OnClick);
            Ui.OnHover(face.gameObject, () => _focus = index, () =>
            {
                if (_focus == index) _focus = -1;
            });
            _buttons.Add(b);
            Pose(b);
        }

        float AddButton(RectTransform panel, string key, float y, UnityAction onClick, bool primary = false)
        {
            float w = PanelWidth - PanelPadding * 2f, h = ButtonHeight;
            string text = Loc.Get(key);
            var root = Ui.Rect(panel, text, PanelPadding, y, w, h);
            var b = NewButton(root, y, w, h, onClick, out var face);

            var label = Ui.Text(root, text, Ui.TitleFont, ButtonFont, Ui.InkText, 0f, 0f, w, h,
                TextAlignmentOptions.Center);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float half = label.GetPreferredValues(text).x * 0.5f + 20f;

            if (primary)
            {
                face.sprite = Ui.Boxed(Ui.Rubric, Ui.RubricDark, 2, 3, 0);
                var hover = Ui.Sliced(root, "Hover", Ui.Boxed(PlayHover, Ui.RubricDark, 2, 3, 0), 0f, 0f, w, h);
                b.Tint(hover, Color.clear, Color.white);
                Ui.Sliced(root, "Line", Ui.Boxed(Color.clear, new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b, 0.6f), 0, 5, 1),
                    0f, 0f, w, h);
                label.transform.SetAsLastSibling();
                label.color = Ui.Cream;
                Ui.Diamond(root, w * 0.5f - half, h * 0.5f, 8f, Ui.Cream);
                Ui.Diamond(root, w * 0.5f + half, h * 0.5f, 8f, Ui.Cream);
                float chevron = h * 0.3f;
                Ui.Chevron(root, w - h * 0.32f - chevron * 0.25f, h * 0.5f, chevron * 0.5f, 1, Ui.Cream);
            }
            else
            {
                var hover = Ui.Sliced(root, "Hover", Ui.MenuButtonHover, 0f, 0f, w, h);
                b.Tint(hover, Color.clear, Color.white);
                label.transform.SetAsLastSibling();
                b.Tint(label, Ui.InkText, Ui.Cream);
                var clear = new Color(Ui.RubricLight.r, Ui.RubricLight.g, Ui.RubricLight.b, 0f);
                b.Tint(Ui.Diamond(root, w * 0.5f - half, h * 0.5f, 8f, Ui.RubricLight), clear, Ui.RubricLight);
                b.Tint(Ui.Diamond(root, w * 0.5f + half, h * 0.5f, 8f, Ui.RubricLight), clear, Ui.RubricLight);
            }
            Register(b, face);
            return y + h + ButtonGap;
        }

        // A game mode: round icon, name with an optional pill, a line about it and a chevron. Without an action it is
        // drawn disabled, dashed and faded.
        float AddMode(RectTransform panel, string id, string icon, float y, UnityAction onClick, string tag = null)
        {
            bool phone = UiProfile.Mobile, enabled = onClick != null;
            float w = PanelWidth - PanelPadding * 2f, h = ModeHeight;
            string title = Loc.Get("ui.menu." + id);
            string aboutKey = (phone ? "ui.m.menu.about." : "ui.menu.about.") + id;
            if (!Loc.HasKey(aboutKey)) aboutKey = "ui.menu.about." + id;
            string about = Loc.Format(aboutKey, HowToPlay.SectionCount);
            var root = Ui.Rect(panel, title, PanelPadding, y, w, h);

            MenuButton b = null;
            Image face = null;
            if (enabled)
            {
                b = NewButton(root, y, w, h, onClick, out face);
                b.Tint(Ui.Sliced(root, "Hover", Ui.MenuButtonHover, 0f, 0f, w, h), Color.clear, Color.white);
            }
            else
            {
                Ui.Image(root, "Face", Ui.Solid, 0f, 0f, w, h).color =
                    new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.45f);
                Ui.DashedBox(root, 0.75f, 0.75f, w - 1.5f, h - 1.5f, Ui.Ink, 1.2f, 4f, 3f);
            }
            var content = Ui.Rect(root, "Content", 0f, 0f, w, h);
            Color ink = enabled ? Ui.InkText : Ui.InkFaded;

            float ring = ModeIcon, glyph = ring * 0.54f;
            Ui.Sliced(content, "Ring", Ui.Pill(Color.clear, Color.white, Mathf.RoundToInt(ring * 0.5f), phone ? 1.2f : 1.5f),
                ModePad, (h - ring) * 0.5f, ring, ring);
            Ui.Image(content, "Icon", Ui.Art(icon), ModePad + (ring - glyph) * 0.5f, (h - glyph) * 0.5f, glyph, glyph);

            float textX = ModePad + ring + (phone ? 10f : 16f), chevron = phone ? 14f : 20f;
            float textW = w - textX - ModePad - chevron - 8f;
            float titleH = ModeTitle * 1.05f, gap = phone ? 2f : 5f, aboutH = ModeAbout * 1.25f;
            float textY = (h - titleH - gap - aboutH) * 0.5f;
            var name = Ui.Text(content, title, Ui.TitleFont, ModeTitle, Color.white, textX, textY, textW, titleH,
                TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 4f;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            if (tag != null)
            {
                float tagFont = ModeTitle * 0.57f, tagH = tagFont + (phone ? 4f : 6f);
                float tagX = textX + name.GetPreferredValues(title).x + (phone ? 7f : 10f);
                var pill = Ui.Sliced(content, "Tag", Ui.Pill(Color.clear, Color.white, Mathf.RoundToInt(tagH * 0.5f), 1f),
                    tagX, textY + (titleH - tagH) * 0.5f, 0f, tagH);
                var tagText = Ui.Text(pill.transform, tag, Ui.ItalicFont, tagFont, Color.white, 0f, 0f, 0f, tagH,
                    TextAlignmentOptions.Center);
                tagText.textWrappingMode = TextWrappingModes.NoWrap;
                float tagW = tagText.GetPreferredValues(tag).x + (phone ? 14f : 18f);
                pill.rectTransform.sizeDelta = new Vector2(tagW, tagH);
                tagText.rectTransform.sizeDelta = new Vector2(tagW, tagH);
            }
            if (enabled)
            {
                var arrow = Ui.Rect(content, "Chevron", w - ModePad - chevron, (h - chevron) * 0.5f, chevron, chevron);
                Ui.Chevron(arrow, chevron * 0.45f, chevron * 0.5f, chevron * 0.4f, 1, Color.white);
            }
            foreach (var g in content.GetComponentsInChildren<Graphic>()) g.color = ink;

            // TMP's ellipsis hides the whole line when the font's line height is taller than the box, so the box is
            // given room and stays centred on the same midline.
            float aboutBox = ModeAbout * 2f;
            var line = Ui.Text(root, about, Ui.ItalicFont, ModeAbout, enabled ? Ui.InkBody : Ui.InkFaded, textX,
                textY + titleH + gap + (aboutH - aboutBox) * 0.5f, textW, aboutBox, TextAlignmentOptions.MidlineLeft);
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.overflowMode = TextOverflowModes.Ellipsis;
            if (!enabled) return y + h + ModeGap;

            b.Tint(content, Ui.InkText, Ui.Cream);
            b.Tint(line, Ui.InkBody, AboutHover);
            Register(b, face);
            return y + h + ModeGap;
        }

        void AddBack(RectTransform panel, float y)
        {
            bool phone = UiProfile.Mobile;
            float w = PanelWidth - PanelPadding * 2f, h = BackHeight;
            string text = Loc.Get("ui.menu.back");
            var root = Ui.Rect(panel, text, PanelPadding, y, w, h);
            var b = NewButton(root, y, w, h, () => SetPlayOpen(false), out var face);
            b.Tint(Ui.Sliced(root, "Hover", Ui.MenuButtonHover, 0f, 0f, w, h), Color.clear, Color.white);

            var content = Ui.Rect(root, "Content", 0f, 0f, w, h);
            var label = Ui.Text(content, text, Ui.TitleFont, BackFont, Color.white, 0f, 0f, w, h,
                TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float chevron = BackFont * 0.75f, gap = phone ? 10f : 14f;
            float labelW = label.GetPreferredValues(text).x;
            float x = (w - chevron - gap - labelW) * 0.5f;
            var arrow = Ui.Rect(content, "Chevron", x, (h - chevron) * 0.5f, chevron, chevron);
            Ui.Chevron(arrow, chevron * 0.55f, chevron * 0.5f, chevron * 0.4f, -1, Color.white);
            label.rectTransform.anchoredPosition = new Vector2(x + chevron + gap, 0f);
            label.rectTransform.sizeDelta = new Vector2(labelW + 4f, h);
            b.Tint(content, Ui.InkText, Ui.Cream);

            if (!phone)
            {
                float keyH = 22f;
                var key = Ui.Rect(root, "Key", 0f, 0f, 0f, keyH);
                var box = Ui.Sliced(key, "Box", Ui.Pill(Color.clear, Color.white, 3, 1f), 0f, 0f, 0f, keyH);
                var keyText = Ui.Text(key, Loc.Get("ui.menu.esc"), Ui.TitleFont, 14f, Color.white, 0f, 0f, 0f, keyH,
                    TextAlignmentOptions.Center);
                keyText.characterSpacing = 10f;
                float keyW = keyText.GetPreferredValues(keyText.text).x + 16f;
                key.anchoredPosition = new Vector2(w - 20f - keyW, -(h - keyH) * 0.5f);
                key.sizeDelta = box.rectTransform.sizeDelta = keyText.rectTransform.sizeDelta = new Vector2(keyW, keyH);
                var soft = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.7f);
                b.Tint(key, soft, new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b, 0.7f));
            }
            Register(b, face);
        }

        static void Pose(MenuButton b)
        {
            float t = b.Lift;
            foreach (var (graphic, from, to) in b.Tints) graphic.color = Color.Lerp(from, to, t);
            b.Root.anchoredPosition = new Vector2(b.Root.anchoredPosition.x, -b.Y + t);
        }

        void OpenOptions()
        {
            if (_options == null) _options = new OptionsModal(() => _root, ReloadUi, () => _options = null);
        }

        // The menu is built once from Loc, so a new language means building it again.
        void ReloadUi()
        {
            Destroy(_root.gameObject);
            _buttons.Clear();
            _focus = -1;
            BuildUi();
            _intro.Clear();
            _career?.Relayout();
        }

        // Everything is laid out for one profile, so another one means building it all again, open screens included.
        void ChangeProfile()
        {
            bool credits = _credits != null;
            ReloadUi();
            _credits = null;
            if (credits) OpenCredits();
            if (_mp != MpScreen.None)
            {
                _mpLayer = null;
                Rebuild();
            }
            if (_options != null) _options.Relayout();
        }

        void OnCareerChanged()
        {
            if (_careerCard == null) return;
            var stage = (RectTransform)_careerCard.parent;
            int index = _careerCard.GetSiblingIndex();
            var old = _careerCard;
            _intro.RemoveAll(s => s.Group != null && s.Group.transform == old);
            Destroy(old.gameObject);
            BuildCareerCard(stage, intro: false);
            _careerCard.SetSiblingIndex(index);
            _career?.Relayout();
        }

        void OpenCareer()
        {
            _focus = -1;
            if (_career == null) _career = new CareerModal(() => _root, () => _career = null);
        }

        // The commander's insignia: rank, level and the bar to the next level. A click opens the career.
        void BuildCareerCard(RectTransform stage, bool intro = true)
        {
            bool phone = UiProfile.Mobile;
            float w = phone ? 236f : 480f, h = phone ? 48f : 100f;
            var card = _careerCard = Ui.Rect(stage, "Career", CardX, CardY, w, h);
            card.localScale = new Vector3(CardScale, CardScale, 1f);
            var lift = Ui.Rect(card, "Lift", 0f, 0f, w, h);
            var shadow = Ui.Sliced(lift, "Shadow", Ui.Art("Card_Shadow"), -14f, 4f, w + 28f, h + 22f);
            shadow.pixelsPerUnitMultiplier = 60f / 18f;
            shadow.color = new Color(1f, 1f, 1f, 0.5f);
            var face = Ui.Sliced(lift, "Face", Ui.MenuButton, 0f, 0f, w, h, raycast: true);
            var hover = Ui.Sliced(lift, "Hover", Ui.Boxed(Color.clear, Ui.Rubric, 0, 5, 1), 0f, 0f, w, h);
            hover.enabled = false;

            long xp = CareerStore.TotalXp;
            int level = Career.Level(xp);
            var (into, need) = Career.LevelProgress(xp);
            string progress = level >= Career.MaxLevel ? Loc.Get("ui.career.cardMax")
                : Loc.Format("ui.career.cardXp", Loc.Number(into), Loc.Number(need));
            string levelText = Loc.Format("ui.career.cardLevel", level) + $"<color={Ui.ToHex(Ui.InkBody)}>{progress}</color>";
            float icon = phone ? 36f : 64f, textX = phone ? 52f : 98f, textW = phone ? 158f : 328f;
            CareerUi.Insignia(lift, CareerStore.CurrentRank, phone ? 8f : 16f, (h - icon) * 0.5f, icon);
            var rank = Ui.Text(lift, CareerUi.RankName(CareerStore.CurrentRank), Ui.TitleFont, phone ? 16f : 29f, Ui.InkText,
                textX, phone ? 4f : 12f, textW, phone ? 20f : 34f);
            rank.characterSpacing = 2f;
            rank.textWrappingMode = TextWrappingModes.NoWrap;
            var lv = Ui.Text(lift, levelText, Ui.BodyFont, phone ? 12f : 19f, Ui.InkText, textX, phone ? 23f : 48f, textW,
                phone ? 16f : 24f);
            lv.textWrappingMode = TextWrappingModes.NoWrap;
            var bar = CareerUi.Bar(lift, textX, phone ? 39f : 77f, textW, phone ? 5f : 9f);
            CareerUi.Segment(bar, 0f, CareerUi.LevelFraction(xp), Ui.Rubric);
            float chevron = phone ? 12f : 18f;
            var arrow = Ui.Rect(lift, "Chevron", w - (phone ? 10f : 18f) - chevron, (h - chevron) * 0.5f, chevron, chevron);
            Ui.Chevron(arrow, chevron * 0.45f, chevron * 0.5f, chevron * 0.4f, 1, Ui.Rubric);
            float arrowX = arrow.anchoredPosition.x;

            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OpenCareer);
            Ui.OnHover(face.gameObject, () => Hover(true), () => Hover(false));

            void Hover(bool on)
            {
                hover.enabled = on;
                lift.anchoredPosition = new Vector2(0f, on ? 1f : 0f);
                shadow.color = new Color(1f, 1f, 1f, on ? ShadowAlpha : 0.5f);
                arrow.anchoredPosition = new Vector2(arrowX + (on ? 3f : 0f), arrow.anchoredPosition.y);
            }
            if (intro) AddIntroRise(card, 1.4f, 0.5f);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
