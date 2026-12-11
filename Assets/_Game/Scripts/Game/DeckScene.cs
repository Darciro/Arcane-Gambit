using System;
using System.Collections.Generic;
using System.Text;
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
    public sealed class PlayerDeck
    {
        public readonly string Id;
        public readonly bool Preset;
        public string Name;
        public readonly Dictionary<CardId, int> Counts;

        public PlayerDeck(string id, string name, bool preset, Dictionary<CardId, int> counts)
        {
            Id = id; Name = name; Preset = preset; Counts = counts;
        }

        public string Title => Preset ? Loc.Get("ui.deck." + Id) : Name;
        public int Total => DeckRules.Total(Counts);
        public bool Ready => DeckRules.IsReady(Total);
    }

    /// <summary>
    /// The player's decks, saved in PlayerPrefs "decks.v1" by CardId name, so reordering the enum keeps them. The two
    /// presets are not saved; the deck in battle falls back to Vanguard whenever it is missing or a draft.
    /// </summary>
    public static class DeckStore
    {
        const string Key = "decks.v1";
        public const string VanguardId = "vanguard", BastionId = "bastion";

        [Serializable]
        sealed class SavedDeck
        {
            public string id, name;
            public List<string> cards = new List<string>();
        }

        [Serializable]
        sealed class SavedDecks
        {
            public string combat;
            public List<SavedDeck> own = new List<SavedDeck>();
        }

        static List<PlayerDeck> s_own;
        static PlayerDeck[] s_presets;
        static string s_combat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_own = null;
            s_presets = null;
            s_combat = null;
        }

        public static IReadOnlyList<PlayerDeck> Presets => s_presets ??= new[]
        {
            new PlayerDeck(VanguardId, null, true, DeckRules.Count(CardCatalog.Vanguard())),
            new PlayerDeck(BastionId, null, true, DeckRules.Count(CardCatalog.Bastion())),
        };

        public static List<PlayerDeck> Own
        {
            get
            {
                Load();
                return s_own;
            }
        }

        public static string CombatId
        {
            get
            {
                Load();
                return s_combat;
            }
            set
            {
                Load();
                s_combat = value;
                Save();
            }
        }

        public static PlayerDeck Find(string id)
        {
            foreach (var d in Presets) if (d.Id == id) return d;
            foreach (var d in Own) if (d.Id == id) return d;
            return null;
        }

        public static List<CardId> CombatCards()
        {
            var deck = Find(CombatId);
            return deck != null && deck.Ready ? DeckRules.Expand(deck.Counts) : CardCatalog.Vanguard();
        }

        public static string CleanName(string name, string fallback)
        {
            name = (name ?? "").Trim();
            if (name.Length > DeckRules.MaxNameLength) name = name.Substring(0, DeckRules.MaxNameLength).TrimEnd();
            return name.Length == 0 ? fallback : name;
        }

        public static PlayerDeck Create(string name, Dictionary<CardId, int> counts)
        {
            if (Own.Count >= DeckRules.MaxOwnDecks) return null;
            var deck = new PlayerDeck("d" + DateTime.UtcNow.Ticks.ToString("x"), name, false, counts);
            s_own.Add(deck);
            Save();
            return deck;
        }

        public static void Delete(PlayerDeck deck)
        {
            if (deck.Preset) return;
            Own.Remove(deck);
            if (s_combat == deck.Id) s_combat = VanguardId;
            Save();
        }

        static void Load()
        {
            if (s_own != null) return;
            s_own = new List<PlayerDeck>();
            s_combat = VanguardId;
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return;
            SavedDecks saved;
            try { saved = JsonUtility.FromJson<SavedDecks>(json); }
            catch (ArgumentException) { return; }
            if (saved?.own == null) return;

            foreach (var d in saved.own)
            {
                if (d == null || string.IsNullOrEmpty(d.id) || s_own.Count >= DeckRules.MaxOwnDecks) continue;
                var counts = new Dictionary<CardId, int>();
                if (d.cards != null)
                    foreach (string card in d.cards)
                        if (Enum.TryParse(card, out CardId id) && Enum.IsDefined(typeof(CardId), id))
                            DeckRules.Add(counts, id);
                s_own.Add(new PlayerDeck(d.id, CleanName(d.name, Loc.Get("ui.deck.defaultName")), false, counts));
            }
            var combat = Find(saved.combat);
            if (combat != null && combat.Ready) s_combat = combat.Id;
        }

        public static void Save()
        {
            Load();
            var combat = Find(s_combat);
            if (combat == null || !combat.Ready) s_combat = VanguardId;
            var saved = new SavedDecks { combat = s_combat };
            foreach (var d in s_own)
            {
                var entry = new SavedDeck { id = d.Id, name = d.Name };
                foreach (var id in DeckRules.Expand(d.Counts)) entry.cards.Add(id.ToString());
                saved.own.Add(entry);
            }
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(saved));
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// The "Baralhos · proposta B" boards of the PC interface doc: a shelf of decks with the selected one beside it,
    /// and the book the cards are picked from. Laid out once on the 1920 x 1080 board and scaled to any screen.
    /// </summary>
    public sealed partial class DeckScene : MonoBehaviour
    {
        public const string SceneName = "Deck";

        const float W = 1920f, H = 1080f, ToastTime = 2.8f;
        const float CodexW = 228f, CodexH = 300f, StripH = 42f, StripPitch = 47f;

        static readonly Color Gold = new Color32(0xA8, 0x87, 0x5A, 0xFF);
        static readonly Color StripFill = new Color32(0xE9, 0xDB, 0xBD, 0xFF);
        static readonly Color Faded = new Color32(0x8A, 0x73, 0x50, 0xFF);
        static readonly Color PrimaryHot = new Color32(0x7A, 0x26, 0x19, 0xFF);
        static readonly Color Scrim = new Color(0.125f, 0.082f, 0.039f, 0.62f);
        static readonly (Color center, Color edge)[] Skins =
        {
            (new Color32(0x7A, 0x33, 0x26, 0xFF), new Color32(0x5E, 0x24, 0x19, 0xFF)),
            (new Color32(0x5D, 0x53, 0x40, 0xFF), new Color32(0x40, 0x38, 0x29, 0xFF)),
            (new Color32(0x6A, 0x4A, 0x2C, 0xFF), new Color32(0x4A, 0x33, 0x20, 0xFF)),
            (new Color32(0x4B, 0x3B, 0x2B, 0xFF), new Color32(0x2F, 0x24, 0x18, 0xFF)),
        };
        static readonly CardKind[] Kinds =
        {
            CardKind.Reaction, CardKind.Equipment, CardKind.Tactic, CardKind.Supply,
            CardKind.Fortification, CardKind.Arcane, CardKind.Condition,
        };

        enum Look { Primary, Secondary, Danger }

        RectTransform _canvas, _stage, _screen, _toast;
        float _toastUntil;
        string _selected;
        static Sprite s_ramp, s_stripes;
        static readonly Dictionary<string, Sprite> s_covers = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_ramp = s_stripes = s_pennant = s_pennantLine = null;
            s_covers.Clear();
        }

        void Start()
        {
            Time.timeScale = 1f;
            Ui.SetCursor(CursorKind.Default);
            GameAudio.PlayMusic(Playlist.Menu);
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            if (Camera.main != null) Camera.main.backgroundColor = Ui.Table;

            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            UiProfile.Apply(go.GetComponent<CanvasScaler>(), UiSize.Medium);
            _canvas = (RectTransform)go.transform;
            Ui.Stretch(Ui.Image(_canvas, "Background", Ui.Art("Background"), 0, 0, 0, 0).rectTransform);
            _stage = Ui.Rect(_canvas, "Stage", 0, 0, W, H);
            _stage.anchorMin = _stage.anchorMax = _stage.pivot = new Vector2(0.5f, 0.5f);
            _stage.anchoredPosition = Vector2.zero;

            _selected = DeckStore.CombatId;
            ShowList();
        }

        void Update()
        {
            if (_toast != null && Time.unscaledTime >= _toastUntil) HideToast();

            // A clicked button keeps UI focus, and the UI module would click it again on Enter; text fields need it.
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            bool typing = selected != null && selected.GetComponent<TMP_InputField>() != null;
            if (selected != null && !typing) events.SetSelectedGameObject(null);

            var keys = Keyboard.current;
            if (keys == null || SceneTransition.Busy) return;
            if (_book == null)
            {
                if (keys.escapeKey.wasPressedThisFrame) SceneTransition.Load(MainMenu.SceneName);
                return;
            }
            OnBuilderKeys(keys, typing);
        }

        void Clear()
        {
            if (_screen != null) Destroy(_screen.gameObject);
            _screen = Ui.Rect(_stage, "Screen", 0, 0, W, H);
            _toast = null;
            ClearBuilder();
        }

        void ShowList()
        {
            Clear();
            Header(_screen, Loc.Get("ui.deck.backMenu"), () => SceneTransition.Load(MainMenu.SceneName),
                Loc.Get("ui.deck.title"), Loc.Get("ui.deck.hint"), 26f);

            var own = DeckStore.Own;
            if (DeckStore.Find(_selected) == null) _selected = DeckStore.VanguardId;

            ShelfTitle(_screen, 160f, Loc.Get("ui.deck.presets"), Loc.Get("ui.deck.presetsNote"));
            var presets = DeckStore.Presets;
            for (int i = 0; i < presets.Count; i++) Codex(_screen, presets[i], i, 48f + i * (CodexW + 40f), 228f);
            Plank(_screen, 528f);

            ShelfTitle(_screen, 580f, Loc.Get("ui.deck.own"), Loc.Format("ui.deck.ownCount", own.Count,
                DeckRules.MaxOwnDecks));
            float x = 48f;
            for (int i = 0; i < own.Count; i++, x += CodexW + 40f) Codex(_screen, own[i], 2 + i % 2, x, 648f);
            NewDeckSlot(_screen, x, 648f, own.Count < DeckRules.MaxOwnDecks);
            Plank(_screen, 948f);

            Ui.Text(_screen, Loc.Format("ui.deck.foot", DeckRules.MinCards, DeckRules.MaxCopies), Ui.ItalicFont, 17f,
                Ui.InkBody, 48f, 1000f, 1190f, 26f);
            BuildPreview();
        }

        void Select(string id)
        {
            _selected = id;
            ShowList();
        }

        void Header(RectTransform parent, string back, UnityAction onBack, string title, string hint, float top)
        {
            var button = Btn(parent, back, Look.Secondary, 40f, top + 14f, 0f, 46f, onBack, 18f, chevron: true);
            float x = 40f + button.sizeDelta.x + 22f;
            Ui.Text(parent, Ui.RomanInitial(title, 125), Ui.TitleFont, 44f, Ui.InkText, x, top - 4f, 900f, 54f,
                TextAlignmentOptions.BottomLeft).textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(parent, hint, Ui.ItalicFont, 18f, Ui.InkBody, x, top + 50f, 1100f, 26f)
                .textWrappingMode = TextWrappingModes.NoWrap;
        }

        static void ShelfTitle(RectTransform parent, float y, string title, string note)
        {
            var head = Ui.Text(parent, title, Ui.TitleFont, 24f, Ui.InkText, 40f, y, 600f, 30f,
                TextAlignmentOptions.MidlineLeft);
            head.textWrappingMode = TextWrappingModes.NoWrap;
            float x = 40f + head.GetPreferredValues(title).x + 12f;
            var small = Ui.Text(parent, note, Ui.ItalicFont, 17f, Ui.InkBody, x, y + 2f, 600f, 30f,
                TextAlignmentOptions.MidlineLeft);
            small.textWrappingMode = TextWrappingModes.NoWrap;
            x += small.GetPreferredValues(note).x + 12f;
            DoubleRule(parent, x, y + 14f, 1240f - x);
        }

        static void DoubleRule(RectTransform parent, float x, float y, float w)
        {
            Ui.Line(parent, x, y, w, 1f, 0.7f);
            Ui.Line(parent, x, y + 3f, w, 0.6f, 0.45f);
        }

        static void Plank(RectTransform parent, float y)
        {
            Shadow(parent, 40f, y + 10f, 1200f, 16f, 8f, 0.7f);
            Ui.Image(parent, "Plank", Ui.Solid, 40f, y, 1200f, 8f).color = new Color32(0x7A, 0x57, 0x33, 0xFF);
            Ui.Image(parent, "Plank", Ui.Solid, 40f, y + 8f, 1200f, 8f).color = new Color32(0x4A, 0x33, 0x20, 0xFF);
            Ui.Image(parent, "Edge", Ui.Solid, 40f, y, 1200f, 1f).color = new Color(Ui.Parchment.r, Ui.Parchment.g,
                Ui.Parchment.b, 0.35f);
        }

        void Codex(RectTransform parent, PlayerDeck deck, int skin, float x, float y)
        {
            bool selected = deck.Id == _selected, combat = deck.Id == DeckStore.CombatId;
            int total = deck.Total;
            var root = Ui.Rect(parent, "Deck " + deck.Title, x, y - (selected ? 10f : 0f), CodexW, CodexH);
            if (selected) Ui.Sliced(root, "Selected", Ui.Boxed(new Color(1f, 1f, 1f, 0f), Ui.Rubric, 3, 0, 0),
                -8f, -8f, CodexW + 16f, CodexH + 16f);
            Shadow(root, 12f, 26f, CodexW - 24f, CodexH - 24f, 11f, 0.85f);
            var body = Ui.Image(root, "Cover", CodexCover(skin % Skins.Length), 0f, 0f, CodexW, CodexH, raycast: true);

            const float plateH = 62f, top = (CodexH - 86f - 18f - plateH) * 0.5f;
            Medallion(root, CodexW * 0.5f, top + 43f, DominantKind(deck.Counts));
            var plate = Ui.Sliced(root, "Plate", Ui.Boxed(Ui.Parchment, Ui.Ink, 0, 2, 1), 26f, top + 104f, 176f, plateH);
            var name = Ui.Text(plate.transform, deck.Title, Ui.TitleFont, 20f, Ui.InkText, 8f, 9f, 160f, 24f,
                TextAlignmentOptions.Center);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 14f;
            name.fontSizeMax = 20f;
            Ui.Text(plate.transform, CardCount(total), Ui.ItalicFont, 15f, Ui.InkBody, 0f, 34f, 176f, 20f,
                TextAlignmentOptions.Center);

            if (combat) Flag(root);
            if (deck.Preset) Tag(root, Loc.Get("ui.deck.preset"), false);
            else if (!deck.Ready) Tag(root, Loc.Get("ui.deck.draft"), true);

            var button = body.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Select(deck.Id));
            if (!selected)
                Ui.OnHover(body.gameObject, () => root.anchoredPosition = new Vector2(x, -(y - 5f)),
                    () => root.anchoredPosition = new Vector2(x, -y));
        }

        static void Medallion(RectTransform parent, float cx, float cy, CardKind kind)
        {
            Ui.Sliced(parent, "Medallion Rim", Ui.Pill(Gold, Gold, 46, 0f), cx - 46f, cy - 46f, 92f, 92f);
            Ui.Sliced(parent, "Medallion", Ui.Pill(Ui.Parchment, Ui.Parchment, 43, 0f), cx - 43f, cy - 43f, 86f, 86f);
            Ui.Sliced(parent, "Medallion Line", Ui.Pill(new Color(1f, 1f, 1f, 0f), Ui.Ink, 40, 1.5f), cx - 40f, cy - 40f,
                80f, 80f);
            Ui.Image(parent, "Kind", Ui.KindIcon(kind), cx - 20f, cy - 20f, 40f, 40f).color = Ui.Ink;
        }

        static void Flag(RectTransform root)
        {
            string text = Loc.Get("ui.deck.combat");
            var label = Ui.Text(root, text, Ui.TitleFont, 13.5f, Ui.Cream, 0f, 0f, 200f, 24f, TextAlignmentOptions.Center);
            label.characterSpacing = 8f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float w = label.GetPreferredValues(text).x + 22f, x = CodexW + 8f - w;
            Ui.Image(root, "Fold", Ui.Solid, CodexW, 38f, 8f, 6f).color = Ui.RubricDark;
            var flag = Ui.Image(root, "Flag", Ui.Solid, x, 14f, w, 24f);
            flag.color = Ui.Rubric;
            label.transform.SetParent(flag.transform, false);
            label.rectTransform.anchoredPosition = new Vector2(1f, 0f);
            label.rectTransform.sizeDelta = new Vector2(w, 24f);
        }

        static void Tag(RectTransform root, string text, bool dashed)
        {
            const float h = 22f;
            float x = 24f, y = CodexH - 14f - h;
            var label = Ui.Text(root, text, Ui.TitleFont, 13f, Ui.Cream, 0f, 0f, 200f, h, TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float icon = dashed ? 0f : 17f, w = label.GetPreferredValues(text).x + 16f + icon;
            var box = Ui.Rect(root, "Tag", x, y, w, h);
            if (dashed) Ui.DashedBox(box, 0.75f, 0.75f, w - 1.5f, h - 1.5f, new Color32(0xE3, 0xC9, 0xA0, 0xFF), 1.5f, 4f, 3f);
            else
            {
                Ui.Sliced(box, "Line", Ui.Boxed(new Color(1f, 1f, 1f, 0f), new Color(Ui.Cream.r, Ui.Cream.g, Ui.Cream.b,
                    0.7f), 1, 0, 0), 0f, 0f, w, h);
                Ui.Image(box, "Lock", Ui.Art("Icon_Lock"), 8f, 4.5f, 13f, 13f).color = Ui.Cream;
            }
            label.transform.SetParent(box, false);
            label.rectTransform.anchoredPosition = new Vector2(8f + icon, 0f);
        }

        void NewDeckSlot(RectTransform parent, float x, float y, bool open)
        {
            var root = Ui.Rect(parent, "New Deck", x, y, CodexW, CodexH);
            var face = Ui.Image(root, "Face", Ui.Solid, 0f, 0f, CodexW, CodexH, raycast: open);
            var fill = new Color(1f, 0.98f, 0.93f, 0.3f);
            face.color = fill;
            var lines = Ui.Rect(root, "Dashes", 0f, 0f, CodexW, CodexH);
            Ui.DashedBox(lines, 1f, 1f, CodexW - 2f, CodexH - 2f, open ? Ui.InkSoft : new Color(Ui.InkSoft.r,
                Ui.InkSoft.g, Ui.InkSoft.b, 0.5f), 2f, 6f, 4f);

            var color = open ? Ui.InkText : Ui.InkFaded;
            string title = Loc.Get(open ? "ui.deck.new" : "ui.deck.shelfFull");
            string text = open ? Loc.Format("ui.deck.newText", DeckRules.MinCards, DeckRules.MaxCards)
                : Loc.Format("ui.deck.shelfFullText", DeckRules.MaxOwnDecks);
            var graphics = new List<Graphic>();
            float top = open ? 68f : 104f;
            if (open)
            {
                var ring = Ui.Sliced(root, "Ring", Ui.Pill(new Color(1f, 1f, 1f, 0f), Color.white, 32, 1.5f),
                    CodexW * 0.5f - 32f, top, 64f, 64f);
                graphics.Add(ring);
                var plus = Ui.Rect(root, "Plus", 0f, 0f, CodexW, CodexH);
                Ui.Stroke(plus, CodexW * 0.5f, top + 32f, 22f, 0f, color);
                Ui.Stroke(plus, CodexW * 0.5f, top + 32f, 22f, 90f, color);
                graphics.AddRange(plus.GetComponentsInChildren<Graphic>());
                top += 78f;
            }
            var head = Ui.Text(root, title, Ui.TitleFont, 22f, color, 10f, top, CodexW - 20f, 30f,
                TextAlignmentOptions.Center);
            graphics.Add(head);
            Ui.Text(root, text, Ui.ItalicFont, 16f, open ? Ui.InkBody : Ui.InkFaded, 20f, top + 42f, CodexW - 40f, 60f,
                TextAlignmentOptions.Top);
            foreach (var g in graphics) g.color = color;
            if (!open) return;

            Ui.MakeButton(face, OpenNewDeck).transition = Selectable.Transition.None;
            Ui.OnHover(face.gameObject, () =>
            {
                face.color = new Color(1f, 0.98f, 0.93f, 0.6f);
                foreach (var g in graphics) g.color = Ui.Rubric;
            }, () =>
            {
                face.color = fill;
                foreach (var g in graphics) g.color = color;
            });
        }

        void BuildPreview()
        {
            const float x = 1280f, y = 24f, w = 600f, h = H - 48f, pad = 24f, inner = w - pad * 2f;
            var deck = DeckStore.Find(_selected);
            bool combat = deck.Id == DeckStore.CombatId;
            var panel = Ui.Modal(_screen, x, y, w, h);

            Eyebrow(panel, Loc.Get("ui.deck.selected"), pad, 26f, inner);
            var name = Ui.Text(panel, deck.Title, Ui.TitleFont, 38f, Ui.InkText, pad, 46f, inner, 46f,
                TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMin = 26f;
            name.fontSizeMax = 38f;

            string kind = Loc.Get(deck.Preset ? "ui.deck.kindPreset" : "ui.deck.kindOwn");
            var sub = Ui.Text(panel, kind, Ui.BodyFont, 17f, Ui.InkBody, pad, 94f, inner, 26f,
                TextAlignmentOptions.MidlineLeft);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            float bx = pad + sub.GetPreferredValues(kind).x + 10f;
            if (combat) bx = Badge(panel, Loc.Get("ui.deck.combat"), bx, 95f, BadgeLook.Solid) + 8f;
            if (!deck.Ready) Badge(panel, Loc.Get("ui.deck.draft"), bx, 95f, BadgeLook.Dashed);

            var listTop = Summary(panel, pad, inner, 183f, deck.Counts, deck.Total, false);
            var scroll = Ui.Scroll(panel, pad, listTop, inner + 6f, 965f - 14f - listTop);
            Strips(scroll, deck.Counts, inner - 12f, null);

            float gap = 8f, by = 965f;
            var right = new List<(string label, Look look, UnityAction click, bool on)>();
            if (!deck.Preset) right.Add((Loc.Get("ui.deck.edit"), Look.Secondary, () => OpenBuilder(deck), true));
            right.Add((Loc.Get("ui.deck.duplicate"), Look.Secondary, () => Duplicate(deck),
                DeckStore.Own.Count < DeckRules.MaxOwnDecks));
            if (!deck.Preset) right.Add((Loc.Get("ui.deck.delete"), Look.Danger, () => Delete(deck), true));
            float rx = pad + inner;
            for (int i = right.Count - 1; i >= 0; i--)
            {
                var b = Btn(panel, right[i].label, right[i].look, 0f, by, 0f, 46f, right[i].click, 17f, right[i].on, 16f);
                rx -= b.sizeDelta.x;
                b.anchoredPosition = new Vector2(rx, -by);
                rx -= gap;
            }
            Btn(panel, Loc.Get(combat ? "ui.deck.combat" : "ui.deck.use"), Look.Primary, pad, by, rx - pad, 46f,
                () => UseInCombat(deck), 17f, !combat && deck.Ready, 16f);
        }

        void UseInCombat(PlayerDeck deck)
        {
            DeckStore.CombatId = deck.Id;
            ShowList();
            Toast(Loc.Format("ui.deck.msg.use", deck.Title));
        }

        void Duplicate(PlayerDeck deck)
        {
            var names = new HashSet<string>();
            foreach (var d in DeckStore.Presets) names.Add(d.Title);
            foreach (var d in DeckStore.Own) names.Add(d.Title);
            string name = deck.Title;
            for (int k = 2; k <= 5 && names.Contains(name); k++)
                name = DeckStore.CleanName(deck.Title + " " + Ui.Roman(k), deck.Title);
            var copy = DeckStore.Create(name, new Dictionary<CardId, int>(deck.Counts));
            if (copy == null) return;
            _selected = copy.Id;
            ShowList();
            Toast(Loc.Format("ui.deck.msg.copy", copy.Title));
        }

        void Delete(PlayerDeck deck)
        {
            bool combat = deck.Id == DeckStore.CombatId;
            DeckStore.Delete(deck);
            _selected = DeckStore.VanguardId;
            ShowList();
            Toast(combat ? Loc.Format("ui.deck.msg.deletedCombat", deck.Title, DeckStore.Presets[0].Title)
                : Loc.Format("ui.deck.msg.deleted", deck.Title));
        }

        enum BadgeLook { Solid, Dashed }

        static float Badge(RectTransform parent, string text, float x, float y, BadgeLook look)
        {
            const float h = 24f;
            var label = Ui.Text(parent, text, Ui.TitleFont, 14f, look == BadgeLook.Solid ? Ui.Cream : Ui.Rubric, 0f, 0f,
                300f, h, TextAlignmentOptions.Center);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float w = label.GetPreferredValues(text).x + 20f;
            var box = Ui.Rect(parent, "Badge", x, y, w, h);
            if (look == BadgeLook.Solid) Ui.Image(box, "Fill", Ui.Solid, 0f, 0f, w, h).color = Ui.Rubric;
            else Ui.DashedBox(box, 0.75f, 0.75f, w - 1.5f, h - 1.5f, Ui.Rubric, 1.5f, 4f, 3f);
            label.transform.SetParent(box, false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(w, h);
            return x + w;
        }

        static void Eyebrow(RectTransform parent, string text, float x, float y, float w)
        {
            var eyebrow = Ui.Text(parent, text, Ui.TitleFont, 15f, Ui.Rubric, x, y, w, 20f);
            eyebrow.characterSpacing = 20f;
            eyebrow.textWrappingMode = TextWrappingModes.NoWrap;
        }

        static TextMeshProUGUI Caption(RectTransform parent, string text, float x, float y, float w,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var caption = Ui.Text(parent, text, Ui.TitleFont, 14f, Ui.InkSoft, x, y, w, 18f, align);
            caption.characterSpacing = 14f;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            return caption;
        }

        static string CardCount(int n) => Loc.Format(n == 1 ? "ui.deck.cards1" : "ui.deck.cardsN", n);

        /// <summary>Count, meter, status, Morale curve and kinds of a deck from the meter's top; returns where its card list starts.</summary>
        static float Summary(RectTransform parent, float x, float w, float meter, Dictionary<CardId, int> counts,
            int total, bool building)
        {
            string word = Loc.Get(total == 1 ? "ui.deck.cardWord" : "ui.deck.cardsWord");
            var count = Ui.Text(parent, $"{total}  <font=\"{Ui.ItalicFont.name}\"><size=18>{word}</size></font>",
                Ui.TitleFont, 20f, Ui.InkText, x, meter - 38f, w, 26f, TextAlignmentOptions.BottomLeft);
            count.textWrappingMode = TextWrappingModes.NoWrap;

            bool low = total < DeckRules.MinCards;
            Ui.Sliced(parent, "Meter", Ui.Boxed(new Color(1f, 0.98f, 0.93f, 0.6f), Ui.Ink, 2, 0, 0), x, meter, w, 14f);
            float fill = Mathf.Min(1f, total / (float)DeckRules.MaxCards) * (w - 4f);
            if (fill > 0f)
            {
                var bar = Ui.Image(parent, "Fill", low ? Stripes : Ui.Solid, x + 2f, meter + 2f, fill, 10f);
                if (low) bar.type = Image.Type.Tiled;
                else bar.color = Ui.Ink;
            }
            float tick = x + w * DeckRules.MinCards / DeckRules.MaxCards;
            Ui.Image(parent, "Min", Ui.Solid, tick - 1f, meter - 6f, 2f, 26f).color = Ui.Rubric;
            Ui.Image(parent, "Max", Ui.Solid, x + w - 2f, meter - 6f, 2f, 26f).color = Ui.Rubric;

            float ly = meter + 22f;
            MeterLabel(parent, "0", x, ly, 40f, TextAlignmentOptions.TopLeft);
            var max = MeterLabel(parent, Loc.Format("ui.deck.meterMax", DeckRules.MaxCards), x + w - 160f, ly, 160f,
                TextAlignmentOptions.TopRight);
            var min = MeterLabel(parent, Loc.Format("ui.deck.meterMin", DeckRules.MinCards), tick - 80f, ly, 160f,
                TextAlignmentOptions.Top);
            float half = min.GetPreferredValues(min.text).x * 0.5f, maxStart = x + w - max.GetPreferredValues(max.text).x;
            if (tick + half > maxStart - 10f)
            {
                min.alignment = TextAlignmentOptions.TopRight;
                min.rectTransform.anchoredPosition = new Vector2(tick - 8f - 160f, -ly);
            }

            var status = Ui.Text(parent, Status(total, building), Ui.BodyFont, 17f, low ? Ui.Rubric : Ui.InkText, x,
                meter + 48f, w, 24f);
            status.textWrappingMode = TextWrappingModes.NoWrap;
            status.enableAutoSizing = true;
            status.fontSizeMin = 14f;
            status.fontSizeMax = 17f;

            float top = meter + 82f;
            Caption(parent, Loc.Get("ui.deck.morale"), x, top, 132f);
            var perCost = new int[4];
            var perKind = new Dictionary<CardKind, int>();
            foreach (var pair in counts)
            {
                var info = CardCatalog.Get(pair.Key);
                perCost[Mathf.Clamp(info.Cost, 1, 3)] += pair.Value;
                perKind[info.Kind] = (perKind.TryGetValue(info.Kind, out int n) ? n : 0) + pair.Value;
            }
            int peak = Mathf.Max(8, Mathf.Max(perCost[1], Mathf.Max(perCost[2], perCost[3])));
            float colW = (132f - 20f) / 3f, baseY = meter + 170f;
            for (int c = 1; c <= 3; c++)
            {
                float cx = x + (c - 1) * (colW + 10f);
                float bh = Mathf.Max(2f, Mathf.Round(62f * perCost[c] / peak));
                Ui.Image(parent, "Bar", Ui.Solid, cx, baseY - bh, colW, bh).color = Ui.Ink;
                Ui.Text(parent, perCost[c].ToString(), Ui.BodyFont, 14f, Ui.Ink, cx, baseY - bh - 22f, colW, 18f,
                    TextAlignmentOptions.Bottom);
                Ui.Line(parent, cx, baseY, colW, 1f);
                Ui.Text(parent, Ui.Roman(c), Ui.TitleFont, 14f, Ui.Rubric, cx, baseY + 3f, colW, 20f,
                    TextAlignmentOptions.Top);
            }

            float kx = x + 150f, kw = (w - 150f) / 4f;
            Caption(parent, Loc.Get("ui.deck.kinds"), kx, meter + 112f, w - 150f);
            for (int i = 0; i < Kinds.Length; i++)
            {
                int n = perKind.TryGetValue(Kinds[i], out int had) ? had : 0;
                float ix = kx + i % 4 * kw, iy = meter + 141f + i / 4 * 32f;
                var badge = Ui.Image(parent, "Kind", Ui.Art("Kind_Badge"), ix, iy, 24f, 24f);
                Ui.Image(badge.transform, "Icon", Ui.KindIcon(Kinds[i]), 4.5f, 4.5f, 15f, 15f).color = Ui.Ink;
                if (n == 0) badge.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                Ui.Text(parent, n.ToString(), Ui.BodyFont, 15f, n == 0 ? Faded : Ui.InkText, ix + 29f, iy, 40f, 24f,
                    TextAlignmentOptions.MidlineLeft);
            }

            float rule = meter + 208f;
            Ui.Dashed(parent, new Vector2(x, -rule), new Vector2(x + w, -rule), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b,
                0.5f), 1f, 1.5f, 2.5f);
            int distinct = 0;
            foreach (var pair in counts) if (pair.Value > 0) distinct++;
            Caption(parent, Loc.Format("ui.deck.cardsHeader", Loc.Format(distinct == 1 ? "ui.deck.distinct1"
                : "ui.deck.distinctN", distinct)), x, rule + 12f, w);
            if (building)
            {
                var hint = Caption(parent, Loc.Get("ui.deck.clickToRemove"), x, rule + 13f, w, TextAlignmentOptions.TopRight);
                hint.fontSize = 12.5f;
                hint.characterSpacing = 8f;
                hint.color = Ui.InkFaded;
            }
            return rule + 40f;
        }

        static TextMeshProUGUI MeterLabel(RectTransform parent, string text, float x, float y, float w,
            TextAlignmentOptions align)
        {
            var label = Ui.Text(parent, text, Ui.TitleFont, 13f, Ui.InkSoft, x, y, w, 18f, align);
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        static string Status(int total, bool building)
        {
            int missing = DeckRules.MinCards - total;
            if (!building)
                return missing > 0 ? missing == 1 ? Loc.Get("ui.deck.status.draft1") : Loc.Format("ui.deck.status.draft", missing)
                    : Loc.Get("ui.deck.status.ready");
            if (total == 0) return Loc.Format("ui.deck.status.empty", DeckRules.MinCards);
            if (missing > 0)
                return missing == 1 ? Loc.Get("ui.deck.status.missing1") : Loc.Format("ui.deck.status.missingN", missing);
            return total < DeckRules.MaxCards ? Loc.Format("ui.deck.status.room", DeckRules.MaxCards - total)
                : Loc.Get("ui.deck.status.full");
        }

        static void Strips(ScrollRect scroll, Dictionary<CardId, int> counts, float w, Action<CardId> remove)
        {
            var ids = new List<CardId>();
            foreach (var pair in counts) if (pair.Value > 0) ids.Add(pair.Key);
            ids.Sort((a, b) =>
            {
                var ia = CardCatalog.Get(a);
                var ib = CardCatalog.Get(b);
                int cost = (ia.MinCost + ia.Cost).CompareTo(ib.MinCost + ib.Cost);
                return cost != 0 ? cost : string.CompareOrdinal(Fold(Loc.CardName(a)), Fold(Loc.CardName(b)));
            });
            scroll.content.sizeDelta = new Vector2(0f, ids.Count * StripPitch);
            for (int i = 0; i < ids.Count; i++) Strip(scroll.content, ids[i], counts[ids[i]], i * StripPitch, w, remove);
        }

        static void Strip(RectTransform parent, CardId id, int copies, float y, float w, Action<CardId> remove)
        {
            var info = CardCatalog.Get(id);
            var root = Ui.Rect(parent, "Strip " + id, 0f, y, w, StripH);
            root.gameObject.AddComponent<RectMask2D>();
            var face = Ui.Image(root, "Face", Ui.Solid, 0f, 0f, w, StripH, raycast: remove != null);
            face.color = StripFill;

            const float artW = 170f;
            var art = Ui.Art("Card_" + id);
            if (art != null)
            {
                float ah = artW * art.rect.height / art.rect.width;
                var image = Ui.Image(root, "Art", art, w - artW, (StripH - ah) * 0.5f, artW, ah);
                image.color = new Color(1f, 1f, 1f, 0.5f);
                Ui.Image(root, "Fade", Ramp, w - artW, 0f, artW * 0.65f, StripH).color = StripFill;
            }
            var line = Ui.Sliced(root, "Line", Ui.Boxed(new Color(1f, 1f, 1f, 0f), Ui.Ink, 1, 0, 0), 0f, 0f, w, StripH);

            var seal = Ui.Image(root, "Seal", Ui.Art("Seal"), 4f, 5f, 32f, 32f);
            bool range = info.MinCost < info.Cost;
            var cost = Ui.Text(seal.transform, range ? Ui.Roman(info.MinCost) + "–" + Ui.Roman(info.Cost) : Ui.Roman(info.Cost),
                Ui.TitleFont, range ? 11f : 14f, Ui.Cream, 0f, 0f, 32f, 32f, TextAlignmentOptions.Center);
            cost.characterSpacing = range ? -2f : 0f;

            float right = remove != null ? 12f + 18f + 10f : 12f;
            var qty = Ui.Text(root, copies > 1 ? "×" + copies : "", Ui.TitleFont, 17f, Ui.Rubric, w - right - 40f, 0f, 40f,
                StripH, TextAlignmentOptions.MidlineRight);
            qty.textWrappingMode = TextWrappingModes.NoWrap;
            var name = Ui.Text(root, Loc.CardName(id), Ui.TitleFont, 17f, Ui.InkText, 46f, 0f, w - 46f - right - 44f, StripH,
                TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            if (remove == null) return;

            var cross = Ui.Rect(root, "Remove", w - 12f - 18f, (StripH - 18f) * 0.5f, 18f, 18f);
            Cross(cross, 9f, 9f, 13f, Ui.Rubric);
            cross.gameObject.SetActive(false);
            Ui.MakeButton(face, () => remove(id)).transition = Selectable.Transition.None;
            var plain = line.sprite;
            var hot = Ui.Boxed(new Color(1f, 1f, 1f, 0f), Ui.Rubric, 2, 0, 0);
            Ui.OnHover(face.gameObject, () =>
            {
                line.sprite = hot;
                cross.gameObject.SetActive(true);
            }, () =>
            {
                line.sprite = plain;
                cross.gameObject.SetActive(false);
            });
        }

        static void Cross(RectTransform parent, float cx, float cy, float size, Color color)
        {
            Ui.Stroke(parent, cx, cy, size, 45f, color);
            Ui.Stroke(parent, cx, cy, size, -45f, color);
        }

        RectTransform Btn(RectTransform parent, string label, Look look, float x, float y, float w, float h,
            UnityAction onClick, float font = 18f, bool on = true, float padding = 18f, bool chevron = false,
            string glyph = null)
        {
            var clear = new Color(1f, 1f, 1f, 0f);
            Sprite normal, hot;
            Color text, hotText = Ui.Cream;
            switch (look)
            {
                case Look.Primary:
                    normal = Ui.Boxed(Ui.Rubric, Ui.RubricDark, 2, 0, 0);
                    hot = Ui.Boxed(PrimaryHot, Ui.RubricDark, 2, 0, 0);
                    text = Ui.Cream;
                    break;
                case Look.Danger:
                    normal = Ui.Boxed(clear, Ui.Rubric, 2, 0, 0);
                    hot = Ui.Boxed(Ui.Rubric, Ui.Rubric, 2, 0, 0);
                    text = Ui.Rubric;
                    break;
                default:
                    normal = Ui.Boxed(new Color(1f, 0.98f, 0.93f, 0.35f), Ui.Ink, 2, 0, 0);
                    hot = Ui.Boxed(Ui.Ink, Ui.Ink, 2, 0, 0);
                    text = Ui.InkText;
                    break;
            }
            var face = Ui.Sliced(parent, "Button " + label, normal, x, y, Mathf.Max(w, 1f), h, raycast: true);
            var tmp = Ui.Text(face.transform, label, Ui.TitleFont, font, text, 0f, 0f, 10f, h, TextAlignmentOptions.Center);
            tmp.characterSpacing = 3f;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            float lead = chevron ? 22f : glyph != null ? 20f : 0f, textW = tmp.GetPreferredValues(label).x;
            if (w <= 0f) w = textW + lead + (chevron ? 18f + 10f : padding * 2f);
            face.rectTransform.sizeDelta = new Vector2(w, h);
            float start = chevron ? 10f + lead : (w - textW - lead) * 0.5f + lead;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.rectTransform.anchoredPosition = new Vector2(start, 0f);
            tmp.rectTransform.sizeDelta = new Vector2(textW + 4f, h);

            var accents = new List<Graphic> { tmp };
            if (chevron)
            {
                var mark = Ui.Rect(face.transform, "Chevron", 0f, 0f, w, h);
                Ui.Chevron(mark, 19f, h * 0.5f, 9f, -1, text);
                accents.AddRange(mark.GetComponentsInChildren<Graphic>());
            }
            else if (glyph != null)
            {
                var g = Ui.Text(face.transform, glyph, Ui.BodyFont, font + 4f, text, start - lead, 0f, lead, h,
                    TextAlignmentOptions.MidlineLeft);
                accents.Add(g);
            }

            var button = face.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.interactable = on;
            if (!on)
            {
                face.gameObject.AddComponent<CanvasGroup>().alpha = 0.45f;
                return face.rectTransform;
            }
            button.onClick.AddListener(onClick);
            Ui.OnHover(face.gameObject, () =>
            {
                face.sprite = hot;
                foreach (var a in accents) a.color = hotText;
            }, () =>
            {
                face.sprite = normal;
                foreach (var a in accents) a.color = text;
            });
            return face.rectTransform;
        }

        void Toast(string message, RectTransform parent = null, float x = 0f, float bottom = 0f, float w = 0f)
        {
            HideToast();
            if (parent == null)
            {
                parent = _screen;
                x = _book != null ? 1468f : 1304f;
                w = _book != null ? 392f : 552f;
                bottom = 24f + 965f - 12f;
            }
            var text = Ui.Text(parent, message, Ui.BodyFont, 16f, Ui.RubricDark, 0f, 0f, w - 24f, 10f);
            float h = text.GetPreferredValues(message, w - 24f, 0f).y + 18f;
            var box = Ui.Sliced(parent, "Toast", Ui.Boxed(Color.Lerp(Ui.Parchment, Ui.Rubric, 0.08f), Ui.Rubric, 2, 0, 0),
                x, bottom - h, w, h);
            text.transform.SetParent(box.transform, false);
            text.rectTransform.anchoredPosition = new Vector2(12f, -9f);
            text.rectTransform.sizeDelta = new Vector2(w - 24f, h - 18f);
            _toast = box.rectTransform;
            _toastUntil = Time.unscaledTime + ToastTime;
        }

        void HideToast()
        {
            if (_toast != null) Destroy(_toast.gameObject);
            _toast = null;
        }

        static CardKind DominantKind(Dictionary<CardId, int> counts)
        {
            var perKind = new Dictionary<CardKind, int>();
            foreach (var pair in counts)
            {
                var kind = CardCatalog.Get(pair.Key).Kind;
                perKind[kind] = (perKind.TryGetValue(kind, out int n) ? n : 0) + pair.Value;
            }
            var best = CardKind.Tactic;
            int most = 0;
            foreach (var kind in Kinds)
                if (perKind.TryGetValue(kind, out int n) && n > most)
                {
                    most = n;
                    best = kind;
                }
            return best;
        }

        /// <summary>Lowercase without accents, so "lanca" finds "Lança".</summary>
        static string Fold(string text)
        {
            var sb = new StringBuilder(text.Length);
            bool tag = false;
            foreach (char raw in text)
            {
                if (raw == '<') tag = true;
                if (tag)
                {
                    if (raw == '>') tag = false;
                    continue;
                }
                char c = char.ToLowerInvariant(raw);
                sb.Append(c switch
                {
                    'á' or 'à' or 'â' or 'ã' or 'ä' => 'a',
                    'é' or 'è' or 'ê' or 'ë' => 'e',
                    'í' or 'ì' or 'î' or 'ï' => 'i',
                    'ó' or 'ò' or 'ô' or 'õ' or 'ö' => 'o',
                    'ú' or 'ù' or 'û' or 'ü' => 'u',
                    'ç' => 'c',
                    'ñ' => 'n',
                    _ => c,
                });
            }
            return sb.ToString();
        }

        /// <summary>
        /// A CSS box-shadow with a negative spread: <paramref name="blur"/> is the falloff of the shadow sprite, laid on
        /// the already shrunk and offset box.
        /// </summary>
        static void Shadow(Transform parent, float x, float y, float w, float h, float blur, float alpha)
        {
            var shadow = Ui.Sliced(parent, "Shadow", Ui.Art("Card_Shadow"), x - blur, y - blur, w + blur * 2f, h + blur * 2f);
            shadow.pixelsPerUnitMultiplier = 60f / blur;
            shadow.color = new Color(1f, 1f, 1f, alpha);
        }

        readonly struct Band
        {
            public readonly float From, To;
            public readonly Color Color;
            public readonly bool Spine;

            public Band(float from, float to, Color color, bool spine = false)
            {
                From = from; To = to; Color = color; Spine = spine;
            }
        }

        static Sprite CodexCover(int skin)
        {
            var (center, edge) = Skins[skin];
            var gilt = new Color(Gold.r, Gold.g, Gold.b, 0.5f);
            return Cover("Codex" + skin, (int)CodexW, (int)CodexH, 2, 4f, 8f, center, edge, edge, 0.8f,
                new Vector2(0.55f, 0.35f), new Vector2(1.1f, 0.9f),
                new Band(0f, 14f, gilt), new Band(0f, 8f, Gold),
                new Band(0f, 13f, new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.18f), true),
                new Band(0f, 12f, new Color(0f, 0f, 0f, 0.22f), true));
        }

        /// <summary>
        /// A leather cover drawn as the CSS does it: a radial gradient (centre, then <paramref name="mid"/> at
        /// <paramref name="stop"/>, then the edge colour), inset bands measured from the rounded edge (or from the
        /// left for the spine), and corners rounded <paramref name="left"/> and <paramref name="right"/> units.
        /// </summary>
        static Sprite Cover(string key, int w, int h, int scale, float left, float right, Color center, Color mid,
            Color edge, float stop, Vector2 focus, Vector2 radii, params Band[] bands)
        {
            if (s_covers.TryGetValue(key, out var cached) && cached != null) return cached;
            int tw = w * scale, th = h * scale;
            var pixels = new Color[tw * th];
            for (int py = 0; py < th; py++)
                for (int px = 0; px < tw; px++)
                {
                    float x = (px + 0.5f) / scale, y = (py + 0.5f) / scale;
                    float r = x < w * 0.5f ? left : right;
                    float d = Mathf.Min(Mathf.Min(x, w - x), Mathf.Min(y, h - y));
                    if ((x < r || x > w - r) && (y < r || y > h - r))
                    {
                        float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
                        d = r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    }
                    float gx = (x / w - focus.x) / radii.x, gy = (y / h - focus.y) / radii.y;
                    float t = Mathf.Sqrt(gx * gx + gy * gy);
                    var color = t < stop ? Color.Lerp(center, mid, t / stop) : Color.Lerp(mid, edge, (t - stop) / (1f - stop));
                    foreach (var band in bands)
                    {
                        float v = band.Spine ? x : d;
                        float a = Mathf.Clamp01((v - band.From) * scale + 0.5f) * Mathf.Clamp01((band.To - v) * scale + 0.5f);
                        color = Color.Lerp(color, band.Color, band.Color.a * a);
                    }
                    color.a = Mathf.Clamp01(d * scale + 0.5f);
                    // Texture rows run bottom-up.
                    pixels[(th - 1 - py) * tw + px] = color;
                }
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            tex.SetPixels(pixels);
            tex.Apply();
            return s_covers[key] = Sprite.Create(tex, new Rect(0, 0, tw, th), new Vector2(0.5f, 0.5f), 100f * scale);
        }

        /// <summary>White fading out to the right, tinted by the Image colour.</summary>
        static Sprite Ramp
        {
            get
            {
                if (s_ramp != null) return s_ramp;
                const int size = 64;
                var tex = new Texture2D(size, 1, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
                };
                for (int i = 0; i < size; i++) tex.SetPixel(i, 0, new Color(1f, 1f, 1f, 1f - i / (size - 1f)));
                tex.Apply();
                return s_ramp = Sprite.Create(tex, new Rect(0, 0, size, 1), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        static Sprite Stripes
        {
            get
            {
                if (s_stripes != null) return s_stripes;
                const int size = 14;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave,
                };
                var dark = new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b, 0.95f);
                var light = new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b, 0.72f);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                        tex.SetPixel(x, y, (x + y) % 7 < 5 ? dark : light);
                tex.Apply();
                return s_stripes = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            }
        }
    }
}
