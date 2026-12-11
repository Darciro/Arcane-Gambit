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

        // The layout of the current screen profile, set by ApplyProfile before the menu is built.
        static UiSize s_size;
        static float StageWidth, StageHeight;
        static Vector2 Stage;
        static float BrandX, BrandY, BrandWidth, LogoSize, BrandGap, BrandFont, TaglineFont, OrnamentWidth;
        static float PanelX, PanelY, PanelWidth, PanelTop, PanelPadding, HeaderFont, HeaderMargin;
        static float ButtonHeight, ButtonGap, ButtonFont, SoonFont, VersionX, VersionBottom, VersionFont;
        static float HeaderHeight, s_side;
        static float CardX, CardY, CardScale;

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
            PanelY = small ? 136f : large ? 256f : 220f;
            PanelWidth = small ? 470f : large ? 580f : 560f;
            PanelTop = small ? 32f : 44f;
            PanelPadding = small ? 36f : 48f;
            HeaderFont = small ? 15f : 18f;
            HeaderMargin = small ? 6f : 8f;
            ButtonHeight = small ? 56f : 70f;
            ButtonGap = small ? 12f : 16f;
            ButtonFont = small ? 25f : 30f;
            SoonFont = small ? 15f : 17f;
            VersionX = small ? 36f : large ? 56f : 48f;
            VersionBottom = small ? 24f : large ? 40f : 32f;
            VersionFont = small ? 15f : 17f;
        }

        // The "mobile-horizontal" board: 844 x 390, the brand on the left half and the menu on the right.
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
            PanelY = 40f;
            PanelWidth = 325f;
            PanelTop = 18f;
            PanelPadding = 20f;
            HeaderFont = 12.5f;
            HeaderHeight = 16f;
            HeaderMargin = 2f;
            ButtonHeight = 50f;
            ButtonGap = 8f;
            // A fifth button only fits the 390 height with touch-minimum buttons.
            if (ButtonCount >= 5)
            {
                ButtonHeight = 44f;
                ButtonGap = 6f;
                PanelY = 24f;
                PanelTop = 14f;
            }
            ButtonFont = 21f;
            SoonFont = 13.5f;
            VersionX = s_side;
            VersionBottom = 20f;
            VersionFont = 12.5f;
        }

        static readonly Color ScrimColor = new Color(0.125f, 0.082f, 0.039f, 0.62f);

        sealed class MenuButton
        {
            public RectTransform Root;
            public Image Hover, Shadow;
            public TextMeshProUGUI Label;
            public Image[] Diamonds;
            public Graphic[] Accents;
            public UnityAction OnClick;
            public float Y, Lift;
        }

        readonly List<MenuButton> _buttons = new List<MenuButton>();
        int _focus = -1;
        RectTransform _root, _credits, _careerCard;
        OptionsModal _options;
        CareerModal _career;

        void Start()
        {
            Time.timeScale = 1f;
            Ui.SetCursor(CursorKind.Default);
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

            int step = keys.downArrowKey.wasPressedThisFrame ? 1 : keys.upArrowKey.wasPressedThisFrame ? -1 : 0;
            int count = _buttons.Count;
            if (step != 0 && count > 0)
            {
                int from = _focus >= 0 ? _focus : step > 0 ? -1 : count;
                _focus = (from + step + count) % count;
            }
            else if (enter && _focus >= 0) _buttons[_focus].OnClick();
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

            var stage = CenteredStage(_root);
            BuildBrand(stage);
            BuildMenu(stage);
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

        void BuildMenu(RectTransform stage)
        {
            // A phone leaves the app through the system, so its menu has no Exit and ends on the last button.
            bool exit = !UiProfile.Mobile;
            bool playground = HasPlayground;
            int buttons = ButtonCount;
            float headerHeight = HeaderHeight, headerMargin = HeaderMargin;
            float height = PanelTop + headerHeight + headerMargin + ButtonGap + buttons * (ButtonHeight + ButtonGap)
                + (exit ? DividerHeight + ButtonGap + ButtonHeight : -ButtonGap) + PanelPadding;
            // Buttons past the design's four grow the panel both ways, so it stays centred on the brand.
            float panelY = UiProfile.Mobile ? PanelY : PanelY - (buttons - 4) * (ButtonHeight + ButtonGap) * 0.5f;
            // The panel's shadow is a sibling, so both ride in one layer.
            var layer = Ui.Rect(stage, "Menu", 0f, 0f, StageWidth, StageHeight);
            AddIntroRise(layer, 1.2f, 0.6f);
            var panel = Ui.Modal(layer, PanelX, panelY, PanelWidth, height);

            var header = Ui.Label(panel, Loc.Get("ui.menu.header"), 0f, PanelTop, PanelWidth, headerHeight,
                TextAlignmentOptions.Top);
            header.fontSize = HeaderFont;
            header.characterSpacing = 30f;

            float y = PanelTop + headerHeight + headerMargin + ButtonGap;
            y = AddButton(panel, "ui.menu.singlePlayer", y, () => SceneTransition.Load(GameManager.SceneName));
            y = AddButton(panel, "ui.menu.multiplayer", y, OpenHall);
            y = AddButton(panel, "ui.menu.deck", y, () => SceneTransition.Load(DeckScene.SceneName));
            y = AddButton(panel, "ui.menu.options", y, OpenOptions);
            y = AddButton(panel, "ui.menu.credits", y, OpenCredits);
            if (playground)
                y = AddButton(panel, "ui.menu.playground", y, () => SceneTransition.Load(Playground.SceneName),
                    dev: UiProfile.Mobile);
            if (!exit) return;

            float center = PanelWidth * 0.5f, line = y + DividerHeight * 0.5f;
            float rule = center - PanelPadding - 60f;
            Ui.Line(panel, PanelPadding + 40f, line - 0.6f, rule, 1.2f);
            Ui.Line(panel, center + 20f, line - 0.6f, rule, 1.2f);
            Ui.Diamond(panel, center, line, 8.5f, Ui.Rubric);
            y += DividerHeight + ButtonGap;

            AddButton(panel, "ui.menu.exit", y, Quit);
        }

        static int ButtonCount => HasPlayground ? 6 : 5;

        // Development builds and the Editor only: release builds leave the Playground scene out.
        static bool HasPlayground => Debug.isDebugBuild;

        float AddButton(RectTransform panel, string key, float y, UnityAction onClick, bool dev = false)
        {
            float w = PanelWidth - PanelPadding * 2f, h = ButtonHeight;
            string text = Loc.Get(key);
            var root = Ui.Rect(panel, text, PanelPadding, y, w, h);

            if (onClick == null)
            {
                var fill = Ui.Image(root, "Face", Ui.Solid, 0f, 0f, w, h);
                fill.color = new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.45f);
                Ui.DashedBox(root, 0.75f, 0.75f, w - 1.5f, h - 1.5f, Ui.Ink, 1.5f, 4f, 3f);
                Ui.Text(root, text, Ui.TitleFont, ButtonFont, Ui.InkFaded, 0f, 0f, w, h, TextAlignmentOptions.Center)
                    .characterSpacing = 6f;
                Ui.Text(root, Loc.Get("ui.menu.soon"), Ui.ItalicFont, SoonFont, Ui.InkSoft, 0f, 0f, w - 20f, h,
                    TextAlignmentOptions.MidlineRight);
                return y + h + ButtonGap;
            }

            int index = _buttons.Count;
            var b = new MenuButton { Root = root, Y = y, OnClick = onClick };
            b.Shadow = Ui.Sliced(root, "Shadow", Ui.Art("Card_Shadow"), -14f, 4f, w + 28f, h + 22f);
            b.Shadow.pixelsPerUnitMultiplier = 60f / 18f;
            var face = Ui.Sliced(root, "Face", dev ? Ui.Boxed(Ui.Parchment, new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b,
                0.6f), 0, 3, 1) : Ui.MenuButton, 0f, 0f, w, h, raycast: true);
            if (dev) Ui.DashedBox(root, 0.75f, 0.75f, w - 1.5f, h - 1.5f, Ui.Rubric, 1.5f, 4f, 3f);
            b.Hover = Ui.Sliced(root, "Hover", Ui.MenuButtonHover, 0f, 0f, w, h);
            b.Label = Ui.Text(root, text, Ui.TitleFont, ButtonFont, Ui.InkText, 0f, 0f, w, h, TextAlignmentOptions.Center);
            b.Label.characterSpacing = 6f;
            b.Label.textWrappingMode = TextWrappingModes.NoWrap;
            float half = b.Label.GetPreferredValues(text).x * 0.5f + 20f;
            float right = w * 0.5f + half;
            if (dev)
            {
                // The tag sits at the right end; the label keeps the centre and the right diamond stays clear of it.
                var tag = Ui.Text(root, Loc.Get("ui.menu.devTag"), Ui.TitleFont, 12f, Ui.Rubric, 0f, 0f, 60f, 21f,
                    TextAlignmentOptions.Center);
                tag.characterSpacing = 14f;
                tag.textWrappingMode = TextWrappingModes.NoWrap;
                float tagW = tag.GetPreferredValues(tag.text).x + 14f, tagX = w - 18f - tagW;
                var box = Ui.Sliced(root, "Dev", Ui.Boxed(new Color(1f, 1f, 1f, 0f), Color.white, 1, 0, 0),
                    tagX, (h - 21f) * 0.5f, tagW, 21f);
                box.color = Ui.Rubric;
                tag.transform.SetParent(box.transform, false);
                tag.rectTransform.anchoredPosition = Vector2.zero;
                tag.rectTransform.sizeDelta = new Vector2(tagW, 21f);
                b.Accents = new Graphic[] { box, tag };
                right = Mathf.Min(right, tagX - 10f);
            }
            b.Diamonds = new[]
            {
                Ui.Diamond(root, w * 0.5f - half, h * 0.5f, 8f, Ui.RubricLight),
                Ui.Diamond(root, right, h * 0.5f, 8f, Ui.RubricLight),
            };

            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(onClick);
            Ui.OnHover(face.gameObject, () => _focus = index, () =>
            {
                if (_focus == index) _focus = -1;
            });
            _buttons.Add(b);
            Pose(b);
            return y + h + ButtonGap;
        }

        static void Pose(MenuButton b)
        {
            float t = b.Lift;
            b.Hover.color = new Color(1f, 1f, 1f, t);
            b.Shadow.color = new Color(1f, 1f, 1f, ShadowAlpha * t);
            b.Label.color = Color.Lerp(Ui.InkText, Ui.Cream, t);
            foreach (var d in b.Diamonds) d.color = new Color(Ui.RubricLight.r, Ui.RubricLight.g, Ui.RubricLight.b, t);
            if (b.Accents != null)
                foreach (var a in b.Accents) a.color = Color.Lerp(Ui.Rubric, Ui.Cream, t);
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

        void OpenCredits()
        {
            if (_credits != null) return;
            _credits = Ui.Stretch(Ui.Rect(_root, "Credits", 0, 0, 0, 0));
            var scrim = Ui.Stretch(Ui.Image(_credits, "Scrim", Ui.Solid, 0, 0, 0, 0, raycast: true).rectTransform);
            scrim.GetComponent<Image>().color = ScrimColor;
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(CloseCredits);

            const float w = 760f, h = 404f;
            var design = UiProfile.Design;
            var panel = Ui.Modal(UiProfile.ModalStage(_credits, w, h), (design.x - w) * 0.5f, (design.y - h) * 0.5f, w, h);
            var eyebrow = Ui.Label(panel, Loc.Get("ui.credits.eyebrow"), 0f, 44f, w, 26f, TextAlignmentOptions.Top);
            eyebrow.fontSize = 18f;
            eyebrow.characterSpacing = 20f;
            Ui.Text(panel, Ui.Initial(Loc.Get("ui.credits.title"), 122), Ui.TitleFont, 52f, Ui.InkText, 0f, 76f, w, 72f,
                TextAlignmentOptions.Top);
            Ui.Text(panel, Loc.Get("ui.credits.type") + "\n\n" + Loc.Get("ui.credits.engine"), Ui.BodyFont, 21f,
                Ui.InkText, 72f, 164f, w - 144f, 120f, TextAlignmentOptions.Top);
            const float buttonWidth = 220f;
            Ui.Button(panel, Loc.Get("ui.credits.back"), false, (w - buttonWidth) * 0.5f, h - 56f - 40f, buttonWidth, 56f,
                CloseCredits, 22f);
        }

        void CloseCredits()
        {
            if (_credits == null) return;
            Destroy(_credits.gameObject);
            _credits = null;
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
