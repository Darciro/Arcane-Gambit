using System;
using System.Collections.Generic;
using ArcaneGambit.FX;
using ArcaneGambit.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    public sealed class CareerResult
    {
        public CareerAward Award;
        public long XpBefore, XpAfter;

        public int LevelBefore => Career.Level(XpBefore);
        public int LevelAfter => Career.Level(XpAfter);
        public Rank RankBefore => Career.RankOf(XpBefore);
        public Rank RankAfter => Career.RankOf(XpAfter);
        public bool Promoted => RankAfter > RankBefore;
    }

    /// <summary>
    /// The career is local until there is an authoritative service: PlayerPrefs "career.v1", written whole, so an
    /// award and the id of its match are saved together and a match never pays twice.
    /// </summary>
    public static class CareerStore
    {
        const string Key = "career.v1";
        const int KeptMatchIds = 64;

        [Serializable]
        sealed class Profile
        {
            public int schema = 1;
            public long totalXp;
            public int matches, victories, highestRank;
            public int[] decorations = new int[Career.Decorations.Length];
            public List<string> processed = new List<string>();
        }

        static Profile s_profile;
        static string s_lastMatch;
        static CareerResult s_last;

        /// <summary>Raised after the saved career changes, so open screens can show it at once.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_profile = null;
            s_lastMatch = null;
            s_last = null;
            Changed = null;
        }

        static Profile Current
        {
            get
            {
                if (s_profile != null) return s_profile;
                Profile p = null;
                string json = PlayerPrefs.GetString(Key, "");
                if (!string.IsNullOrEmpty(json))
                    try { p = JsonUtility.FromJson<Profile>(json); }
                    catch (ArgumentException) { p = null; }
                p ??= new Profile();
                if (p.decorations == null || p.decorations.Length != Career.Decorations.Length)
                {
                    var counts = new int[Career.Decorations.Length];
                    if (p.decorations != null) Array.Copy(p.decorations, counts, Mathf.Min(counts.Length, p.decorations.Length));
                    p.decorations = counts;
                }
                p.processed ??= new List<string>();
                return s_profile = p;
            }
        }

        public static long TotalXp => Current.totalXp;
        public static int Level => Career.Level(TotalXp);
        // A rebalanced curve never takes back a rank already earned.
        public static Rank CurrentRank => (Rank)Mathf.Max((int)Career.RankOf(TotalXp), Current.highestRank);
        public static int Matches => Current.matches;
        public static int Victories => Current.victories;
        public static int Promotions => (int)CurrentRank;

        public static int DecorationCount(Decoration d) => Current.decorations[(int)d];

        public static int AllDecorations
        {
            get
            {
                int total = 0;
                foreach (int n in Current.decorations) total += n;
                return total;
            }
        }

        public static CareerResult Record(string matchId, CareerAward award)
        {
            if (matchId == s_lastMatch && s_last != null) return s_last;
            var p = Current;
            long before = p.totalXp;
            if (award.Total > 0 && !p.processed.Contains(matchId))
            {
                p.totalXp += award.Total;
                p.matches++;
                if (award.Outcome == MatchOutcome.Victory) p.victories++;
                foreach (var d in award.Decorations) p.decorations[(int)d]++;
                p.highestRank = Mathf.Max(p.highestRank, (int)Career.RankOf(p.totalXp));
                p.processed.Add(matchId);
                if (p.processed.Count > KeptMatchIds) p.processed.RemoveRange(0, p.processed.Count - KeptMatchIds);
                Save(p);
            }
            s_lastMatch = matchId;
            return s_last = new CareerResult { Award = award, XpBefore = before, XpAfter = p.totalXp };
        }

        /// <summary>Development cheat: grants XP outside any match, saved at once. Ranks earned stay earned.</summary>
        public static void GrantXp(long xp)
        {
            var p = Current;
            p.totalXp = Math.Max(0L, p.totalXp + xp);
            p.highestRank = Mathf.Max(p.highestRank, (int)Career.RankOf(p.totalXp));
            Save(p);
        }

        /// <summary>Drops the cached profile so the next read comes from PlayerPrefs, e.g. after the saves are wiped.</summary>
        public static void Forget()
        {
            s_profile = null;
            s_lastMatch = null;
            s_last = null;
            Changed?.Invoke();
        }

        static void Save(Profile p)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(p));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>Pieces of the career shared by the menu, the match's end and the waiting room.</summary>
    public static class CareerUi
    {
        // The insignia art carries its shadow in a margin of 4 units around the 100-unit badge.
        const float Bleed = 0.04f;

        public static readonly Color Well = new Color(0.890f, 0.827f, 0.694f);
        public static readonly Color BarFill = new Color(1f, 0.98f, 0.933f, 0.55f);
        static readonly Color Dotted = new Color(0.231f, 0.165f, 0.102f, 0.45f);

        static Sprite s_hatch, s_dots, s_ribbon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_hatch = s_dots = s_ribbon = null;

        public static string RankName(Rank rank) => Loc.Get("rank." + rank);
        public static string Reward(Rank rank) => Loc.Get($"rank.{rank}.reward");
        public static string Unlock(Rank rank) => Loc.Get($"rank.{rank}.unlock");
        public static string DecorationName(Decoration d) => Loc.Get($"decoration.{d}.name");
        public static string DecorationText(Decoration d) => Loc.Get($"decoration.{d}.text");

        public static float LevelFraction(long xp)
        {
            var (into, need) = Career.LevelProgress(xp);
            return need == 0 ? 1f : (float)into / need;
        }

        /// <summary>The badge fills <paramref name="size"/>; its shadow spills past it.</summary>
        public static Image Insignia(Transform parent, Rank rank, float x, float y, float size)
        {
            float bleed = size * Bleed;
            var img = Ui.Image(parent, "Insignia", Ui.Art("Rank_" + rank), x - bleed, y - bleed, size + bleed * 2f,
                size + bleed * 2f);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>A bordered bar; segments go into the returned inner area.</summary>
        public static RectTransform Bar(Transform parent, float x, float y, float w, float h)
        {
            var box = Ui.Sliced(parent, "Bar", Ui.Boxed(BarFill, Ui.Ink, 1, 0, 0), x, y, w, h).rectTransform;
            return Ui.Rect(box, "Inner", 1f, 1f, w - 2f, h - 2f);
        }

        public static Image Segment(RectTransform inner, float from, float to, Color color, Sprite sprite = null)
        {
            float w = inner.sizeDelta.x;
            from = Mathf.Clamp01(from);
            to = Mathf.Clamp(to, from, 1f);
            var img = Ui.Image(inner, "Fill", sprite != null ? sprite : Ui.Solid, w * from, 0f, w * (to - from),
                inner.sizeDelta.y);
            img.color = color;
            if (sprite != null) img.type = Image.Type.Tiled;
            return img;
        }

        public static Sprite Hatch => s_hatch != null ? s_hatch : s_hatch = Pattern(14, 14, (x, y) =>
            (x + y) % 7 < 2 ? Ui.InkSoft : new Color(Ui.InkSoft.r, Ui.InkSoft.g, Ui.InkSoft.b, 0.3f));

        public static void DottedRule(Transform parent, float x, float y, float w)
        {
            if (s_dots == null) s_dots = Pattern(3, 1, (px, _) => px == 0 ? Color.white : Color.clear);
            var rule = Ui.Image(parent, "Rule", s_dots, x, y, w, 1f);
            rule.type = Image.Type.Tiled;
            rule.color = Dotted;
        }

        static Sprite Pattern(int w, int h, Func<int, int, Color> paint)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = paint(x, y);
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Insignia, rank and level on one centred line, as the waiting room shows them beside a war name.</summary>
        public static void RankLine(Transform parent, int level, float x, float y, float w, float icon, float font,
            float gap)
        {
            var rank = Career.RankAt(level);
            var line = Ui.Rect(parent, "Rank", x, y, w, icon);
            var name = Ui.Text(line, RankName(rank), Ui.TitleFont, font, Ui.Ink, 0f, 0f, w, icon,
                TextAlignmentOptions.MidlineLeft);
            name.characterSpacing = 6f;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            var lv = Ui.Text(line, Loc.Format("ui.mp.room.rankLevel", level), Ui.BodyFont, font, Ui.InkBody, 0f, 0f, w,
                icon, TextAlignmentOptions.MidlineLeft);
            lv.textWrappingMode = TextWrappingModes.NoWrap;
            float nameW = name.GetPreferredValues(name.text).x, lvW = lv.GetPreferredValues(lv.text).x;
            float space = font * 0.3f, left = (w - (icon + gap + nameW + space + lvW)) * 0.5f;
            Insignia(line, rank, left, 0f, icon);
            name.rectTransform.anchoredPosition = new Vector2(left + icon + gap, 0f);
            lv.rectTransform.anchoredPosition = new Vector2(left + icon + gap + nameW + space, 0f);
        }

        static string ModeLabel(CareerMode mode) => Loc.Get("ui.gameOver.mode." + mode);

        public static string Factor(int percent) => Loc.Format("ui.career.factorValue", Loc.Decimal(percent / 100f));

        static List<(string label, string value)> Rows(CareerAward a)
        {
            var rows = new List<(string, string)>
            {
                (Loc.Get(a.Outcome == MatchOutcome.Victory ? "ui.gameOver.xpVictory" : "ui.gameOver.xpDefeat"), "+" + a.BaseXp),
            };
            foreach (var d in a.Decorations) rows.Add((DecorationName(d), "+" + Career.DecorationXp(d)));
            if (a.RawBonusXp > a.AppliedBonusXp) rows.Add((Loc.Get("ui.gameOver.cap"), "−" + (a.RawBonusXp - a.AppliedBonusXp)));
            if (a.FactorPercent != 100) rows.Add((ModeLabel(a.Mode), Factor(a.FactorPercent)));
            return rows;
        }

        public static string LevelText(CareerResult r) => r.LevelAfter == r.LevelBefore
            ? Loc.Format("ui.gameOver.levelSame", r.LevelAfter, r.Award.Total)
            : Loc.Format("ui.gameOver.levelUp", r.LevelBefore, Stamped(r.LevelAfter));

        public static string Stamped(int level) => $"<color={Ui.ToHex(Ui.Rubric)}>{level}</color>";

        public static string UnlockNames(CareerResult r)
        {
            var names = new List<string>();
            for (var rank = r.RankBefore + 1; rank <= r.RankAfter; rank++) names.Add(Unlock(rank));
            return string.Join("; ", names);
        }

        public static string NextText(long xp)
        {
            int level = Career.Level(xp);
            if (level >= Career.MaxLevel) return Loc.Get("ui.gameOver.max");
            var (into, need) = Career.LevelProgress(xp);
            string text = Loc.Format("ui.gameOver.next", Loc.Number(into), Loc.Number(need));
            if (Career.NextRank(Career.RankAt(level)) is Rank next)
                text += Loc.Format("ui.gameOver.nextRank", RankName(next), Loc.Number(Career.RequiredXp(Career.RankLevel(next)) - xp));
            return text;
        }

        // Every rank passed in one match is listed, so a double promotion shows both rewards.
        public static string UnlockText(CareerResult r) => Loc.Format("ui.gameOver.unlocked", UnlockNames(r));

        /// <summary>The level bar before and after: what was there is hatched, the match's gain in rubric.</summary>
        public static (float old, float now) BarSpan(CareerResult r)
        {
            float now = LevelFraction(r.XpAfter);
            float old = r.LevelAfter == r.LevelBefore && r.LevelAfter < Career.MaxLevel ? LevelFraction(r.XpBefore) : 0f;
            return (old, now);
        }

        // The right half stacks taller after a promotion, so a short breakdown still leaves it room.
        public static float SummaryHeight(CareerResult r) =>
            Mathf.Max(100f + Rows(r.Award).Count * 30f, r.Promoted ? 214f : 150f);

        /// <summary>The "Experiência de carreira" box of the match's end.</summary>
        public static void Summary(RectTransform parent, CareerResult r, float x, float y, float w, bool animate)
        {
            var rows = Rows(r.Award);
            float h = SummaryHeight(r);
            var box = Ui.Sliced(parent, "Career", Ui.Boxed(Well, Ui.Ink), x, y, w, h).rectTransform;
            var reveal = animate ? box.gameObject.AddComponent<CareerReveal>() : null;
            float leftW = Mathf.Round(w * 0.425f), lx = 24f, lw = leftW - 48f;

            var label = Ui.Label(box, Loc.Get("ui.gameOver.career"), lx, 16f, lw, 20f);
            label.characterSpacing = 16f;
            float ry = 42f;
            foreach (var (text, value) in rows)
            {
                var row = Ui.Rect(box, "Row", lx, ry, lw, 30f);
                DottedRule(row, 0f, 0f, lw);
                Ui.Text(row, text, Ui.BodyFont, 19f, Ui.InkText, 0f, 2f, lw - 70f, 28f).textWrappingMode =
                    TextWrappingModes.NoWrap;
                Ui.Text(row, value, Ui.TitleFont, 20f, Ui.InkText, 0f, 2f, lw, 28f, TextAlignmentOptions.TopRight);
                reveal?.Rows.Add(row);
                ry += 30f;
            }
            var totalRow = Ui.Rect(box, "Total", lx, ry, lw, 40f);
            Ui.Line(totalRow, 0f, 0f, lw, 1.5f);
            var total = Ui.Text(totalRow, Loc.Get("ui.gameOver.total"), Ui.TitleFont, 20f, Ui.InkText, 0f, 9f, lw, 28f);
            total.characterSpacing = 4f;
            var totalValue = Ui.Text(totalRow, Loc.Format("ui.gameOver.totalValue", r.Award.Total), Ui.TitleFont, 30f,
                Ui.Rubric, 0f, 3f, lw, 36f, TextAlignmentOptions.TopRight);

            Ui.Line(box, leftW, 5f, 1f, h - 10f, 0.45f);
            float rx = leftW + 24f, info = rx + 108f, iw = w - info - 24f;
            bool promoted = r.Promoted;
            var next = Ui.Text(box, NextText(r.XpAfter), Ui.ItalicFont, 17f, Ui.InkBody, info, 0f, iw, 22f);
            float nextH = Mathf.Max(22f, next.GetPreferredValues(next.text, iw, 0f).y);
            TextMeshProUGUI unlock = null;
            float unlockH = 0f;
            if (promoted)
            {
                unlock = Ui.Text(box, UnlockText(r), Ui.BodyFont, 17f, Ui.Rubric, info, 0f, iw, 22f);
                unlockH = Mathf.Max(22f, unlock.GetPreferredValues(unlock.text, iw, 0f).y);
            }
            float stack = 30f + 6f + 23f + 6f + 12f + 6f + nextH + (promoted ? 26f + 6f + 6f + unlockH : 0f);
            float sy = (h - stack) * 0.5f;

            var oldInsignia = reveal != null && promoted
                ? Ui.Centered(Insignia(box, r.RankBefore, rx, (h - 88f) * 0.5f, 88f).rectTransform)
                : null;
            var insignia = Ui.Centered(Insignia(box, r.RankAfter, rx, (h - 88f) * 0.5f, 88f).rectTransform);
            RectTransform tag = null;
            if (promoted)
            {
                var tagText = Ui.Text(box, Loc.Get("ui.gameOver.promoted"), Ui.TitleFont, 15f, Ui.Cream, 0f, 0f, 200f, 26f,
                    TextAlignmentOptions.Center);
                tagText.characterSpacing = 12f;
                tagText.textWrappingMode = TextWrappingModes.NoWrap;
                float tw = tagText.GetPreferredValues(tagText.text).x + 24f;
                var face = Ui.Image(box, "Promoted", Ui.Solid, info, sy, tw, 26f);
                face.color = Ui.Rubric;
                tagText.transform.SetParent(face.transform, false);
                tagText.rectTransform.anchoredPosition = Vector2.zero;
                tagText.rectTransform.sizeDelta = new Vector2(tw, 26f);
                tag = face.rectTransform;
                sy += 32f;
            }
            var rank = Ui.Text(box, RankName(r.RankAfter), Ui.TitleFont, 30f, Ui.InkText, info, sy - 2f, iw, 34f);
            rank.textWrappingMode = TextWrappingModes.NoWrap;
            sy += 36f;
            var level = Ui.Text(box, LevelText(r), Ui.BodyFont, 19f, Ui.InkText, info, sy, iw, 24f);
            sy += 29f;
            var bar = Bar(box, info, sy, iw, 12f);
            var (old, now) = BarSpan(r);
            var hatch = old > 0f || reveal != null ? Segment(bar, 0f, old, Color.white, Hatch) : null;
            var gain = Segment(bar, old, now, Ui.Rubric);
            sy += 18f;
            next.rectTransform.anchoredPosition = new Vector2(info, -sy);
            sy += nextH + 6f;
            if (unlock != null) unlock.rectTransform.anchoredPosition = new Vector2(info, -sy);

            if (reveal == null) return;
            reveal.Begin(r, false, parent.parent as RectTransform, totalRow, totalValue, "ui.gameOver.totalValue", bar,
                hatch, gain, level, next, rank, insignia, oldInsignia, tag, unlock);
        }

        /// <summary>The phone's match end has no room for the breakdown: insignia, the gain, the level and its bar.</summary>
        public static void SummaryMobile(RectTransform parent, CareerResult r, float x, float y, float w, bool animate)
        {
            const float icon = 56f, h = 80f;
            var root = Ui.Rect(parent, "Career", x, y, w, h);
            var reveal = animate ? root.gameObject.AddComponent<CareerReveal>() : null;
            var oldInsignia = reveal != null && r.Promoted
                ? Ui.Centered(Insignia(root, r.RankBefore, 0f, (h - icon) * 0.5f, icon).rectTransform)
                : null;
            var insignia = Ui.Centered(Insignia(root, r.RankAfter, 0f, (h - icon) * 0.5f, icon).rectTransform);
            float ix = icon + 12f, iw = w - ix;
            var rank = Ui.Text(root, RankName(r.RankAfter), Ui.TitleFont, 18f, Ui.InkText, ix, 2f, iw - 70f, 22f);
            rank.textWrappingMode = TextWrappingModes.NoWrap;
            var total = Ui.Text(root, Loc.Format("ui.m.gameOver.gain", r.Award.Total), Ui.TitleFont, 18f, Ui.Rubric, ix, 2f,
                iw, 22f, TextAlignmentOptions.TopRight);
            total.textWrappingMode = TextWrappingModes.NoWrap;
            var level = Ui.Text(root, LevelTextMobile(r), Ui.BodyFont, 13.5f, Ui.InkText, ix, 26f, iw, 18f);
            level.textWrappingMode = TextWrappingModes.NoWrap;
            var bar = Bar(root, ix, 47f, iw, 8f);
            var (old, now) = BarSpan(r);
            var hatch = old > 0f || reveal != null ? Segment(bar, 0f, old, Color.white, Hatch) : null;
            var gain = Segment(bar, old, now, Ui.Rubric);
            var next = Ui.Text(root, NextText(r.XpAfter), Ui.ItalicFont, 12f, Ui.InkBody, ix, 59f, iw, 18f);
            next.textWrappingMode = TextWrappingModes.NoWrap;
            next.enableAutoSizing = true;
            next.fontSizeMin = 9.5f;
            next.fontSizeMax = 12f;

            if (reveal == null) return;
            root.gameObject.AddComponent<Image>().color = Color.clear;
            reveal.Begin(r, true, parent.parent as RectTransform, total.rectTransform, total, "ui.m.gameOver.gain", bar,
                hatch, gain, level, next, rank, insignia, oldInsignia, null, null);
        }

        public static string LevelTextMobile(CareerResult r) => r.Promoted
            ? LevelText(r) + $" · <color={Ui.ToHex(Ui.Rubric)}>{Loc.Get("ui.gameOver.promoted")}</color>"
            : LevelText(r);

        public static Sprite Ribbon => s_ribbon != null ? s_ribbon : s_ribbon = Notched();

        static Sprite Notched()
        {
            const int notch = 16, w = notch * 2 + 2, h = 42;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float cut = notch * (1f - Mathf.Abs((y + 0.5f) * 2f / h - 1f));
                for (int x = 0; x < w; x++)
                {
                    float edge = Mathf.Min(x + 0.5f, w - x - 0.5f);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge - cut + 0.5f));
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(notch, 0, notch, 0));
        }
    }

    /// <summary>
    /// The match's end tells the experience once: the lines one by one, the total counting, the bar filling level by
    /// level and, after a new rank, the promotion ceremony over the modal. A tap on the box ends the bar; a tap on the
    /// ceremony ends it. Reduced motion fades the box in and plays a shorter, still ceremony.
    /// </summary>
    sealed class CareerReveal : MonoBehaviour
    {
        const float Delay = 0.4f, LineStep = 0.22f, LineIn = 0.26f, Count = 0.52f, Pop = 0.52f;
        const float CeremonyEnd = 5.1f, ReducedEnd = 3.3f;
        static readonly Color FlashColor = new Color(0.965f, 0.925f, 0.839f, 0f);
        static readonly Color Shade = new Color(0.102f, 0.067f, 0.031f, 0.74f);
        static readonly float[] SparkAngles = { -25f, 20f, 55f, 90f, 125f, 160f, 205f, 250f };
        static readonly float[] DropAngles = { 0f, 28f, 55f, 85f, 112f, 140f, 170f, 198f, 226f, 255f, 282f, 310f, 336f };
        static readonly float[] TrembleTimes = { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f }, TrembleAngles = { 0f, -3f, 3f, -2f, 2f, 0f };
        static readonly float[] ShakeTimes = { 0f, 0.15f, 0.35f, 0.55f, 0.75f, 1f };
        static readonly float[] ShakeX = { 0f, -7f, 6f, -4f, 2f, 0f }, ShakeY = { 0f, 4f, -3f, 2f, -1f, 0f };

        struct Span
        {
            public int Level;
            public float From, To, Start, End;
            public Vector4 Curve;
        }

        struct Mote
        {
            public RectTransform Rt;
            public Image Image;
            public Vector2 Dir;
            public bool Far;
        }

        public readonly List<RectTransform> Rows = new List<RectTransform>();

        CareerResult _r;
        bool _phone, _reduced, _promoted;
        RectTransform _layer, _totalRow, _barInner, _barBox, _insignia, _oldInsignia, _tag, _chip;
        TextMeshProUGUI _total, _level, _next, _rank, _unlock;
        string _totalKey, _nextBefore, _nextAfter, _levelAfter, _rankBefore, _rankAfter;
        Image _hatch, _gain, _flash;
        CanvasGroup _box, _totalGroup, _chipGroup, _newGroup, _oldGroup, _tagGroup, _unlockGroup;
        CanvasGroup[] _rowGroups;
        float[] _rowY;
        float _totalY, _levelY, _tagY, _unlockY, _chipY;
        Span[] _spans;
        readonly List<Mote> _sparks = new List<Mote>();
        readonly List<(float time, Sfx sfx)> _cues = new List<(float, Sfx)>();
        float _t, _c = -1f, _tTotal, _tEnd, _ceremonyAt, _barDone;
        int _shown = -1;
        Vector2 _layerHome, _sparkHome;

        RectTransform _cer, _disc, _rays, _plate, _ctx, _eyebrow, _nameMask, _ribbon, _reward;
        Image _scrim, _ringOuter, _ringInner, _burst;
        RectTransform _discOld, _discNew;
        CanvasGroup _discGroup, _plateGroup, _raysGroup, _discOldGroup, _discNewGroup, _ctxGroup, _eyebrowGroup,
            _nameGroup, _ribbonGroup, _rewardGroup, _continueGroup;
        TextMeshProUGUI _name, _nameShadow;
        readonly List<Mote> _drops = new List<Mote>();
        Vector2 _slot, _center;
        float _slotScale, _unit, _eyebrowY, _rewardY, _nameW;

        public void Begin(CareerResult r, bool phone, RectTransform layer, RectTransform totalRow,
            TextMeshProUGUI total, string totalKey, RectTransform bar, Image hatch, Image gain, TextMeshProUGUI level,
            TextMeshProUGUI next, TextMeshProUGUI rank, RectTransform insignia, RectTransform oldInsignia,
            RectTransform tag, TextMeshProUGUI unlock)
        {
            _r = r;
            _phone = phone;
            _reduced = FxSettings.ReduceFlashesAndShakes;
            _promoted = r.Promoted && oldInsignia != null;
            _layer = layer;
            _layerHome = layer.anchoredPosition;
            _total = total;
            _totalKey = totalKey;
            _barInner = bar;
            _barBox = (RectTransform)bar.parent;
            _hatch = hatch;
            _gain = gain;
            _level = level;
            _next = next;
            _rank = rank;
            _insignia = insignia;
            _oldInsignia = oldInsignia;
            _tag = tag;
            _unlock = unlock;

            _box = gameObject.AddComponent<CanvasGroup>();
            if (TryGetComponent<Image>(out var face))
            {
                face.raycastTarget = true;
                var skip = gameObject.AddComponent<Button>();
                skip.transition = Selectable.Transition.None;
                skip.onClick.AddListener(SkipBar);
            }

            _rowGroups = new CanvasGroup[Rows.Count];
            _rowY = new float[Rows.Count];
            for (int i = 0; i < Rows.Count; i++)
            {
                _rowGroups[i] = Rows[i].gameObject.AddComponent<CanvasGroup>();
                _rowY[i] = Rows[i].anchoredPosition.y;
            }
            _totalRow = totalRow;
            Pivot(totalRow, new Vector2(1f, 0.5f));
            _totalY = totalRow.anchoredPosition.y;
            _totalGroup = totalRow.gameObject.AddComponent<CanvasGroup>();
            Pivot(_barBox, new Vector2(0.5f, 0.5f));
            Pivot(level.rectTransform, new Vector2(0f, 0.5f));
            _levelY = level.rectTransform.anchoredPosition.y;

            _nextBefore = CareerUi.NextText(r.XpBefore);
            _nextAfter = next.text;
            _levelAfter = level.text;
            _rankBefore = CareerUi.RankName(r.RankBefore);
            _rankAfter = rank.text;
            if (_promoted)
            {
                _newGroup = insignia.gameObject.AddComponent<CanvasGroup>();
                _oldGroup = oldInsignia.gameObject.AddComponent<CanvasGroup>();
                if (tag != null)
                {
                    _tagGroup = tag.gameObject.AddComponent<CanvasGroup>();
                    _tagY = tag.anchoredPosition.y;
                }
                if (unlock != null)
                {
                    _unlockGroup = unlock.gameObject.AddComponent<CanvasGroup>();
                    _unlockY = unlock.rectTransform.anchoredPosition.y;
                }
            }

            Plan();
            if (!_reduced) BuildBarFx();
            Pose();
        }

        void Plan()
        {
            int l0 = _r.LevelBefore, l1 = Mathf.Max(l0, _r.LevelAfter), m = l1 - l0 + 1;
            _tTotal = Delay + 0.15f + Rows.Count * LineStep + 0.06f;
            float t = _tTotal + 0.62f;
            _spans = new Span[m];
            for (int j = 0; j < m; j++)
            {
                bool last = j == m - 1;
                float duration = m == 1 ? 0.95f : last ? 0.82f : 0.68f;
                var curve = m == 1 ? new Vector4(0.2f, 0.7f, 0.25f, 1f)
                    : last ? new Vector4(0.15f, 0.75f, 0.3f, 1f) : new Vector4(0.45f, 0f, 0.85f, 0.55f);
                int level = l0 + j;
                float from = j == 0 ? Fraction(_r.XpBefore, level) : 0f, to = last ? Fraction(_r.XpAfter, level) : 1f;
                if (level >= Career.MaxLevel) (from, to, duration) = (0f, 1f, 0f);
                _spans[j] = new Span { Level = level, From = from, To = to, Start = t, End = t + duration, Curve = curve };
                t += duration + (last ? 0f : Pop);
            }
            _tEnd = _spans[m - 1].End;
            _ceremonyAt = _reduced ? Delay + 0.7f : _tEnd + 0.7f;
            _barDone = _reduced ? Delay + 0.3f : _tEnd + 1f;
            if (_reduced) return;
            for (int i = 0; i < Rows.Count; i++) _cues.Add((LineAt(i), Sfx.CareerLine));
            _cues.Add((_tTotal + Count, Sfx.CareerTotal));
            for (int j = 0; j < m - 1; j++) _cues.Add((_spans[j].End, Sfx.CareerLevel));
        }

        static float Fraction(long xp, int level)
        {
            if (level >= Career.MaxLevel) return 1f;
            long from = Career.RequiredXp(level), to = Career.RequiredXp(level + 1);
            return Mathf.Clamp01((float)(xp - from) / (to - from));
        }

        static float LineAt(int i) => Delay + 0.15f + i * LineStep;

        void BuildBarFx()
        {
            _flash = Ui.Image(_barBox, "Flash", Ui.Solid, 0f, 0f, 0f, 0f);
            Ui.Stretch(_flash.rectTransform);
            _flash.color = FlashColor;

            if (_spans.Length > 1)
            {
                var box = (RectTransform)transform;
                _sparkHome = box.InverseTransformPoint(_barInner.TransformPoint(new Vector3(_barInner.rect.xMax,
                    _barInner.rect.center.y)));
                float scale = _phone ? 0.6f : 1f;
                for (int i = 0; i < SparkAngles.Length; i++)
                {
                    bool ink = i % 3 == 2, far = i % 3 == 1;
                    float size = (ink ? 7f : 10f) * scale;
                    var img = Place(box, "Spark", Ui.Solid, ink ? Ui.Ink : Ui.Rubric, _sparkHome, new Vector2(size, size),
                        new Vector2(0f, 1f));
                    img.enabled = false;
                    float a = SparkAngles[i] * Mathf.Deg2Rad;
                    _sparks.Add(new Mote
                    {
                        Rt = img.rectTransform, Image = img, Dir = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * scale, Far = far,
                    });
                }
            }

            if (_phone) return;
            var label = Ui.Text(_barInner, Loc.Format("ui.m.gameOver.gain", _r.Award.Total), Ui.TitleFont, 15f, Ui.Cream,
                0f, 0f, 200f, 22f, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float w = label.GetPreferredValues(label.text).x + 20f;
            var chip = Ui.Image(_barInner, "Chip", Ui.Solid, 0f, 0f, w, 22f);
            chip.color = Ui.Rubric;
            _chip = chip.rectTransform;
            _chip.pivot = new Vector2(0.5f, 0f);
            _chipY = 9f;
            Ui.Diamond(_chip, w * 0.5f, 22f, 8f, Ui.Rubric);
            label.transform.SetParent(_chip, false);
            label.rectTransform.anchoredPosition = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(w, 22f);
            _chipGroup = _chip.gameObject.AddComponent<CanvasGroup>();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime, before = _t;
            _t += dt;
            foreach (var (time, sfx) in _cues)
                if (time > before && time <= _t) GameAudio.Play(sfx);
            if (_c >= 0f) _c += dt;
            else if (_promoted && _t >= _ceremonyAt) StartCeremony();
            Pose();
            if (_promoted ? _c >= (_reduced ? ReducedEnd : CeremonyEnd) : _t >= _barDone) Finish();
        }

        void SkipBar()
        {
            if (_c >= 0f) return;
            _t = Mathf.Max(_t, _promoted ? _ceremonyAt : _barDone);
            Pose();
        }

        void SkipCeremony() => _c = Mathf.Max(_c, _reduced ? ReducedEnd : CeremonyEnd);

        void Finish()
        {
            if (_cer != null) Destroy(_cer.gameObject);
            _cer = null;
            _layer.anchoredPosition = _layerHome;
            enabled = false;
        }

        void OnDestroy()
        {
            if (_cer != null) Destroy(_cer.gameObject);
            if (_layer != null) _layer.anchoredPosition = _layerHome;
        }

        void Pose()
        {
            PoseBox(_t);
            PosePromotion(_c);
            if (_cer != null) PoseCeremony(_c);
        }

        void PoseBox(float t)
        {
            if (_reduced)
            {
                _box.alpha = Ease(P(t, Delay, 0.3f));
                return;
            }
            for (int i = 0; i < Rows.Count; i++)
            {
                float e = Ui.CubicBezier(0.2f, 0.8f, 0.2f, 1f, P(t, LineAt(i), LineIn));
                _rowGroups[i].alpha = e;
                Rows[i].anchoredPosition = new Vector2(Rows[i].anchoredPosition.x, _rowY[i] - 12f * (1f - e));
            }
            float te = Ui.CubicBezier(0.2f, 0.8f, 0.2f, 1f, P(t, _tTotal - 0.06f, LineIn));
            _totalGroup.alpha = te;
            _totalRow.anchoredPosition = new Vector2(_totalRow.anchoredPosition.x, _totalY - 12f * (1f - te));
            float count = P(t, _tTotal, Count);
            int shown = Mathf.RoundToInt(_r.Award.Total * (1f - Mathf.Pow(1f - count, 3f)));
            if (shown != _shown) _total.text = Loc.Format(_totalKey, _shown = shown);
            float pulse = Out(P(t, _tTotal + Count, 0.38f));
            float s = pulse < 0.35f ? 1f + 0.06f * pulse / 0.35f : 1.06f - 0.06f * (pulse - 0.35f) / 0.65f;
            _totalRow.localScale = new Vector3(s, s, 1f);

            int j = 0;
            while (j < _spans.Length - 1 && t >= _spans[j].End + Pop - 0.03f) j++;
            var span = _spans[j];
            float fill = Mathf.LerpUnclamped(span.From, span.To,
                Curve(span.Curve, P(t, span.Start, span.End - span.Start)));
            SetSpan(_hatch, 0f, span.From);
            SetSpan(_gain, span.From, fill);

            int passed = 0;
            float barY = 1f, flash = 0f;
            for (int k = 0; k < _spans.Length - 1; k++)
            {
                float end = _spans[k].End;
                if (t >= end) passed++;
                float q = P(t, end, 0.44f);
                if (q > 0f && q < 1f)
                    barY = q < 0.3f ? 1f + 0.5f * Spring(q / 0.3f) : 1.5f - 0.5f * Spring((q - 0.3f) / 0.7f);
                float f = P(t, end, Pop);
                if (f > 0f && f < 1f) flash = f < 0.16f ? 0.9f * f / 0.16f : 0.9f * (1f - Out((f - 0.16f) / 0.84f));
            }
            PoseSparks(passed > 0 ? P(t, _spans[passed - 1].End, 0.64f) : 0f);
            _barBox.localScale = new Vector3(1f, barY, 1f);
            _flash.color = new Color(FlashColor.r, FlashColor.g, FlashColor.b, flash);

            var levelRt = _level.rectTransform;
            if (t < _tEnd + 0.12f)
            {
                int level = _spans[0].Level + passed;
                Set(_level, Loc.Format("ui.gameOver.level", passed > 0 ? CareerUi.Stamped(level) : level.ToString()));
                float q = passed > 0 ? P(t, _spans[passed - 1].End, 0.46f) : 1f;
                float alpha = 1f, scale = 1f, lift = 0f, turn = 0f;
                if (q < 0.6f)
                {
                    float k = Spring(q / 0.6f);
                    alpha = Mathf.Clamp01(k);
                    scale = Mathf.LerpUnclamped(1.7f, 0.9f, k);
                    lift = Mathf.LerpUnclamped(0.55f * levelRt.rect.height, 0f, k);
                    turn = Mathf.LerpUnclamped(10f, 0f, k);
                }
                else if (q < 1f) scale = Mathf.LerpUnclamped(0.9f, 1f, Spring((q - 0.6f) / 0.4f));
                _level.alpha = alpha;
                levelRt.localScale = new Vector3(scale, scale, 1f);
                levelRt.localRotation = Quaternion.Euler(0f, 0f, turn);
                levelRt.anchoredPosition = new Vector2(levelRt.anchoredPosition.x, _levelY + lift);
                Set(_next, _nextBefore);
                _next.alpha = 1f;
            }
            else
            {
                float e = Ease(P(t, _tEnd + 0.12f, 0.3f));
                Set(_level, _levelAfter);
                _level.alpha = e;
                levelRt.localScale = Vector3.one;
                levelRt.localRotation = Quaternion.identity;
                levelRt.anchoredPosition = new Vector2(levelRt.anchoredPosition.x, _levelY);
                Set(_next, _nextAfter);
                _next.alpha = e;
            }

            if (_chip == null) return;
            float chipIn = Out(P(t, span.Start, 0.22f)), chipOut = In(P(t, _tEnd + 0.7f, 0.32f));
            _chipGroup.alpha = chipIn * (1f - chipOut);
            float chipScale = Mathf.Lerp(0.9f, 1f, chipIn);
            _chip.localScale = new Vector3(chipScale, chipScale, 1f);
            _chip.anchoredPosition = new Vector2(_barInner.rect.width * fill, _chipY - 8f * (1f - chipIn));
        }

        void PoseSparks(float q)
        {
            float e = Ui.CubicBezier(0.15f, 0.8f, 0.3f, 1f, q);
            bool live = q > 0f && q < 1f;
            foreach (var spark in _sparks)
            {
                spark.Image.enabled = live;
                if (!live) continue;
                float reach = Mathf.Lerp(6f, spark.Far ? 66f : 46f, e), scale = Mathf.Lerp(0.3f, spark.Far ? 0.8f : 1f, e);
                spark.Rt.anchoredPosition = _sparkHome + spark.Dir * reach;
                spark.Rt.localScale = new Vector3(scale, scale, 1f);
                spark.Rt.localRotation = Quaternion.Euler(0f, 0f, 45f - (spark.Far ? -90f : 90f) * e);
                var c = spark.Image.color;
                c.a = e < 0.15f ? e / 0.15f : 1f - (e - 0.15f) / 0.85f;
                spark.Image.color = c;
            }
        }

        void PosePromotion(float c)
        {
            if (!_promoted) return;
            _oldGroup.alpha = c < 0.06f ? 1f : 0f;
            float stamp = _reduced ? 2.92f : 4.54f, swap = _reduced ? 2.92f : 4.58f;
            float q = P(c, stamp, _reduced ? 0.26f : 0.34f);
            if (_reduced)
            {
                _newGroup.alpha = Ease(q);
                _insignia.localScale = Vector3.one;
                _insignia.localRotation = Quaternion.identity;
            }
            else
            {
                float p = Spring(q), scale = p < 0.7f ? Mathf.LerpUnclamped(1.5f, 0.95f, p / 0.7f)
                    : Mathf.LerpUnclamped(0.95f, 1f, (p - 0.7f) / 0.3f);
                _newGroup.alpha = Mathf.Clamp01(p / 0.7f);
                _insignia.localScale = new Vector3(scale, scale, 1f);
                _insignia.localRotation = Quaternion.Euler(0f, 0f, 8f * (1f - Mathf.Min(1f, p)));
            }
            if (c < swap)
            {
                Set(_rank, _rankBefore);
                _rank.alpha = 1f;
            }
            else
            {
                Set(_rank, _rankAfter);
                _rank.alpha = Ease(P(c, swap, 0.3f));
            }
            if (_tagGroup != null)
            {
                float e = Ease(P(c, _reduced ? 2.95f : 4.64f, 0.3f));
                _tagGroup.alpha = e;
                _tag.anchoredPosition = new Vector2(_tag.anchoredPosition.x, _tagY - (_reduced ? 0f : 8f * (1f - e)));
            }
            if (_unlockGroup != null)
            {
                float e = Ease(P(c, _reduced ? 3f : 4.76f, 0.3f));
                _unlockGroup.alpha = e;
                var rt = _unlock.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, _unlockY - (_reduced ? 0f : 8f * (1f - e)));
            }
        }

        void StartCeremony()
        {
            _c = 0f;
            GameAudio.Play(Sfx.CareerPromotion);
            BuildCeremony();
        }

        void BuildCeremony()
        {
            var size = _layer.rect.size;
            var design = UiProfile.Design;
            _unit = _phone ? 200f / 260f : 1f;
            float d = 260f * _unit;
            _cer = Ui.Rect(_layer, "Promotion", 0f, 0f, size.x, size.y);
            _center = _phone ? new Vector2(size.x * 0.31f, -size.y * 0.5f) : new Vector2(size.x * 0.5f, -size.y * 0.39f);

            _scrim = Ui.Image(_cer, "Scrim", Ui.Solid, 0f, 0f, 0f, 0f);
            var scrim = Ui.Stretch(_scrim.rectTransform);
            scrim.offsetMin = -design;
            scrim.offsetMax = design;
            _scrim.color = Color.clear;

            _disc = Ui.Rect(_cer, "Disc", 0f, 0f, d, d);
            _disc.pivot = new Vector2(0.5f, 0.5f);
            _disc.anchoredPosition = _center;
            _discGroup = _disc.gameObject.AddComponent<CanvasGroup>();
            var mid = new Vector2(0.5f, 0.5f);

            _rays = Hold(_disc, "Rays", 0f);
            _raysGroup = _rays.gameObject.AddComponent<CanvasGroup>();
            var rayColor = new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.42f);
            for (int i = 0; i < 32; i++)
            {
                bool major = i % 2 == 0;
                float r0 = (major ? 196f : 204f) * _unit, r1 = (major ? 372f : 318f) * _unit;
                var arm = Hold(_rays, "Ray", 11.25f * i);
                var ray = Place(arm, "Line", Ui.Solid, rayColor, new Vector2(r0, 0f), new Vector2(r1 - r0, major ? 2.4f : 1.2f), mid);
                ray.rectTransform.pivot = new Vector2(0f, 0.5f);
            }

            float plate = d * 0.5f + 34f * _unit;
            var plateImage = Place(_disc, "Plate", Ui.Pill(Ui.Cream, Ui.Ink, Mathf.RoundToInt(plate), 2f), Color.white,
                Vector2.zero, Vector2.one * plate * 2f, mid);
            plateImage.type = Image.Type.Sliced;
            _plate = plateImage.rectTransform;
            _plateGroup = _plate.gameObject.AddComponent<CanvasGroup>();
            float inner = plate - 7f;
            Place(_plate, "Line", Ui.Pill(Color.clear, Ui.Ink, Mathf.RoundToInt(inner), 1.5f), Color.white, Vector2.zero,
                Vector2.one * inner * 2f, mid).type = Image.Type.Sliced;

            _ringOuter = Ring(176f, 3f);
            _ringInner = Ring(168f, 1.2f);
            _burst = Place(_disc, "Burst", Ui.Pill(Color.clear, Ui.RubricLight, Mathf.RoundToInt(170f * _unit), 3f),
                Color.clear, Vector2.zero, Vector2.one * 340f * _unit, mid);
            _burst.type = Image.Type.Sliced;

            for (int i = 0; i < DropAngles.Length; i++)
            {
                float angle = DropAngles[i];
                bool small = i % 3 == 1 || i == DropAngles.Length - 1, light = i % 2 == 1, far = i % 3 == 2;
                var color = light ? Ui.Parchment : Ui.RubricLight;
                var arm = Hold(_disc, "Drop", angle);
                float dot = (small ? 8f : 12f) * _unit;
                var img = Place(arm, "Ink", Ui.Pill(color, color, 6, 0f), Color.white, new Vector2(0f, 150f * _unit),
                    new Vector2(dot, dot), mid);
                img.enabled = false;
                _drops.Add(new Mote { Rt = img.rectTransform, Image = img, Far = far });
            }

            _discOld = Ui.Centered(CareerUi.Insignia(_disc, _r.RankBefore, 0f, 0f, d).rectTransform);
            _discOldGroup = _discOld.gameObject.AddComponent<CanvasGroup>();
            _discNew = Ui.Centered(CareerUi.Insignia(_disc, _r.RankAfter, 0f, 0f, d).rectTransform);
            _discNewGroup = _discNew.gameObject.AddComponent<CanvasGroup>();

            var slot = _cer.InverseTransformPoint(_insignia.TransformPoint(_insignia.rect.center));
            _slot = new Vector2(slot.x, slot.y);
            _slotScale = _insignia.rect.width * _insignia.lossyScale.x / (_discOld.rect.width * _cer.lossyScale.x);

            BuildCeremonyText(size);

            var skip = Ui.Image(_cer, "Skip", Ui.Solid, 0f, 0f, 0f, 0f, raycast: true);
            var hit = Ui.Stretch(skip.rectTransform);
            hit.offsetMin = -design;
            hit.offsetMax = design;
            skip.color = Color.clear;
            var button = skip.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(SkipCeremony);
        }

        Image Ring(float radius, float width)
        {
            float r = radius * _unit;
            var ring = Place(_disc, "Ring", Ui.Pill(Color.clear, Ui.RubricLight, Mathf.RoundToInt(r), width), Color.white,
                Vector2.zero, Vector2.one * r * 2f, new Vector2(0.5f, 0.5f));
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Right;
            ring.fillClockwise = true;
            ring.fillAmount = 0f;
            return ring;
        }

        void BuildCeremonyText(Vector2 size)
        {
            float f = _phone ? 0.62f : 1f;
            float w = _phone ? size.x * 0.44f : size.x, x = _phone ? size.x * 0.53f : 0f;
            float y = _phone ? (size.y - 236f * f) * 0.5f : -_center.y + 204f;
            _ctx = Ui.Rect(_cer, "Text", x, y, w, 236f * f);
            _ctxGroup = _ctx.gameObject.AddComponent<CanvasGroup>();

            var eyebrow = Ui.Text(_ctx, Loc.Get("ui.promo.eyebrow"), Ui.TitleFont, Mathf.Max(12f, 20f * f), Ui.Parchment,
                0f, 0f, w, 26f * f, TextAlignmentOptions.Top);
            eyebrow.characterSpacing = 24f;
            _eyebrow = eyebrow.rectTransform;
            _eyebrowY = _eyebrow.anchoredPosition.y;
            _eyebrowGroup = _eyebrow.gameObject.AddComponent<CanvasGroup>();

            float nameH = 72f * f;
            _nameMask = Ui.Rect(_ctx, "Name", 0f, 36f * f, w, nameH);
            Pivot(_nameMask, new Vector2(0.5f, 0.5f));
            _nameMask.gameObject.AddComponent<RectMask2D>();
            _nameGroup = _nameMask.gameObject.AddComponent<CanvasGroup>();
            _nameW = w;
            string rank = CareerUi.RankName(_r.RankAfter);
            _nameShadow = CenteredText(_nameMask, rank, 64f * f, new Color(0f, 0f, 0f, 0.35f), w, nameH, -2f);
            _name = CenteredText(_nameMask, rank, 64f * f, Ui.Cream, w, nameH, 0f);

            var ribbonText = Ui.Text(_ctx, Loc.Format("ui.promo.ribbon." + _r.RankAfter, Career.RankLevel(_r.RankAfter)),
                Ui.TitleFont, Mathf.Max(12f, 19f * f), Ui.Cream, 0f, 0f, w, 42f * f, TextAlignmentOptions.Center);
            ribbonText.characterSpacing = 8f;
            ribbonText.textWrappingMode = TextWrappingModes.NoWrap;
            float rw = Mathf.Min(w, ribbonText.GetPreferredValues(ribbonText.text).x + 88f * f);
            var ribbon = Ui.Image(_ctx, "Ribbon", CareerUi.Ribbon, (w - rw) * 0.5f, 116f * f, rw, 42f * f);
            ribbon.type = Image.Type.Sliced;
            ribbon.pixelsPerUnitMultiplier = 1f / f;
            ribbon.color = Ui.Rubric;
            _ribbon = Ui.Centered(ribbon.rectTransform);
            _ribbonGroup = _ribbon.gameObject.AddComponent<CanvasGroup>();
            ribbonText.transform.SetParent(_ribbon, false);
            Ui.Stretch(ribbonText.rectTransform);

            var reward = Ui.Text(_ctx, Loc.Format("ui.gameOver.unlocked",
                    $"<color={Ui.ToHex(Ui.Cream)}>{CareerUi.UnlockNames(_r)}</color>"), Ui.BodyFont, Mathf.Max(12f, 21f * f),
                Ui.Parchment, 0f, 170f * f, w, 30f * f, TextAlignmentOptions.Top);
            reward.textWrappingMode = TextWrappingModes.NoWrap;
            reward.enableAutoSizing = true;
            reward.fontSizeMin = 10f;
            reward.fontSizeMax = reward.fontSize;
            _reward = reward.rectTransform;
            _rewardY = _reward.anchoredPosition.y;
            _rewardGroup = _reward.gameObject.AddComponent<CanvasGroup>();

            var more = Ui.Text(_ctx, Loc.Get(_phone ? "ui.m.promo.continue" : "ui.promo.continue"), Ui.ItalicFont,
                Mathf.Max(11f, 17f * f), Ui.Table, 0f, 208f * f, w, 24f * f, TextAlignmentOptions.Top);
            _continueGroup = more.gameObject.AddComponent<CanvasGroup>();
        }

        static TextMeshProUGUI CenteredText(RectTransform parent, string text, float size, Color color, float w, float h,
            float drop)
        {
            var tmp = Ui.Text(parent, text, Ui.TitleFont, size, color, 0f, 0f, w, h, TextAlignmentOptions.Center);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = tmp.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, drop);
            return tmp;
        }

        void PoseCeremony(float c)
        {
            float span = _reduced ? 3f : 4.6f, rise = span * 0.07f;
            float shade = c < rise ? c / rise : c > span - rise ? 1f - (c - (span - rise)) / rise : 1f;
            _scrim.color = new Color(Shade.r, Shade.g, Shade.b, Shade.a * Mathf.Clamp01(shade));
            float life = _reduced ? 2.9f : 4.3f;
            _ctxGroup.alpha = 1f - P(c, life * 0.94f, life * 0.06f);

            if (_reduced)
            {
                _disc.anchoredPosition = _center;
                _disc.localScale = Vector3.one;
                _discGroup.alpha = Ease(P(c, 0f, 0.22f)) * (1f - Ease(P(c, 2.65f, 0.26f)));
                _plateGroup.alpha = 1f;
                _ringOuter.fillAmount = _ringInner.fillAmount = 1f;
                _raysGroup.alpha = 0f;
                _burst.color = Color.clear;
                float swap = Ease(P(c, 0.38f, 0.26f));
                _discOldGroup.alpha = 1f - swap;
                _discNewGroup.alpha = swap;
                float text = Ease(P(c, 0.7f, 0.26f));
                _eyebrowGroup.alpha = _nameGroup.alpha = _ribbonGroup.alpha = _rewardGroup.alpha = text;
                _nameMask.sizeDelta = new Vector2(_nameW, _nameMask.sizeDelta.y);
                _name.characterSpacing = _nameShadow.characterSpacing = 4f;
                _continueGroup.alpha = Ease(P(c, 1.1f, 0.26f));
                return;
            }

            float fly = Ui.CubicBezier(0.2f, 0.8f, 0.2f, 1f, P(c, 0.06f, 0.42f))
                        * (1f - Ui.CubicBezier(0.55f, 0f, 0.35f, 1f, P(c, 4.1f, 0.46f)));
            _disc.anchoredPosition = Vector2.LerpUnclamped(_slot, _center, fly);
            float discScale = Mathf.LerpUnclamped(_slotScale, 1f, fly);
            _disc.localScale = new Vector3(discScale, discScale, 1f);
            _discGroup.alpha = c < 4.1f + 0.46f * 0.96f ? 1f : 0f;

            float plateIn = Out(P(c, 0.18f, 0.28f)), plateOut = 1f - In(P(c, 4.16f, 0.22f));
            _plateGroup.alpha = plateIn * plateOut;
            float plateScale = Mathf.Lerp(0.8f, 1f, plateIn);
            _plate.localScale = new Vector3(plateScale, plateScale, 1f);
            _ringOuter.fillAmount = _ringInner.fillAmount = Out(P(c, 0.48f, 0.38f));
            _ringOuter.color = _ringInner.color = new Color(1f, 1f, 1f, plateOut);

            float tremble = P(c, 0.52f, 0.38f);
            _discOld.localRotation = Quaternion.Euler(0f, 0f, -Keys(tremble, TrembleTimes, TrembleAngles));
            float ink = In(P(c, 0.9f, 0.18f));
            _discOldGroup.alpha = 1f - ink;
            _discOld.localScale = Vector3.one * (1f - 0.16f * ink);

            float q = P(c, 1f, 0.46f), alpha, scale, turn;
            if (q < 0.5f)
            {
                float k = Ui.CubicBezier(0.5f, 0f, 0.9f, 0.4f, q / 0.5f);
                (alpha, scale, turn) = (k, Mathf.Lerp(1.9f, 0.9f, k), Mathf.Lerp(-14f, 1f, k));
            }
            else if (q < 0.72f)
            {
                float k = Out((q - 0.5f) / 0.22f);
                (alpha, scale, turn) = (1f, Mathf.Lerp(0.9f, 1.05f, k), Mathf.Lerp(1f, 0f, k));
            }
            else (alpha, scale, turn) = (1f, Mathf.Lerp(1.05f, 1f, (q - 0.72f) / 0.28f), 0f);
            _discNewGroup.alpha = alpha;
            _discNew.localScale = new Vector3(scale, scale, 1f);
            _discNew.localRotation = Quaternion.Euler(0f, 0f, -turn);

            float shake = P(c, 1.23f, 0.3f);
            var offset = new Vector2(Keys(shake, ShakeTimes, ShakeX), -Keys(shake, ShakeTimes, ShakeY)) * _unit;
            _layer.anchoredPosition = _layerHome + offset;

            float burst = Ui.CubicBezier(0.2f, 0.8f, 0.3f, 1f, P(c, 1.23f, 0.62f));
            float burstScale = Mathf.Lerp(0.85f, 1.9f, burst);
            _burst.rectTransform.localScale = new Vector3(burstScale, burstScale, 1f);
            float burstAlpha = c < 1.23f || burst >= 1f ? 0f
                : burst < 0.12f ? 0.95f * burst / 0.12f : 0.95f * (1f - (burst - 0.12f) / 0.88f);
            _burst.color = new Color(1f, 1f, 1f, burstAlpha);

            float raysIn = Out(P(c, 1.23f, 0.5f));
            _raysGroup.alpha = raysIn * (1f - In(P(c, 4.04f, 0.3f)));
            float raysScale = Mathf.Lerp(0.75f, 1f, raysIn);
            _rays.localScale = new Vector3(raysScale, raysScale, 1f);
            _rays.localRotation = Quaternion.Euler(0f, 0f, -12f * P(c, 1.23f, 3.2f));

            float drop = P(c, 1.23f, 0.56f), de = Ui.CubicBezier(0.15f, 0.8f, 0.3f, 1f, drop);
            foreach (var d in _drops)
            {
                bool live = drop > 0f && drop < 1f;
                d.Image.enabled = live;
                if (!live) continue;
                d.Rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(150f, d.Far ? 276f : 232f, de) * _unit);
                float s = Mathf.Lerp(0.4f, d.Far ? 0.9f : 1f, de);
                d.Rt.localScale = new Vector3(s, s, 1f);
                d.Image.color = new Color(1f, 1f, 1f, de < 0.12f ? de / 0.12f : 1f - (de - 0.12f) / 0.88f);
            }

            float eyebrow = Out(P(c, 1.45f, 0.3f));
            _eyebrowGroup.alpha = eyebrow;
            _eyebrow.anchoredPosition = new Vector2(_eyebrow.anchoredPosition.x, _eyebrowY - 8f * (1f - eyebrow));
            float reveal = Ui.CubicBezier(0.2f, 0.8f, 0.2f, 1f, P(c, 1.55f, 0.46f));
            _nameMask.sizeDelta = new Vector2(_nameW * reveal, _nameMask.sizeDelta.y);
            _nameGroup.alpha = Mathf.Lerp(0.3f, 1f, reveal);
            _name.characterSpacing = _nameShadow.characterSpacing = Mathf.Lerp(16f, 4f, reveal);
            float unroll = Ui.CubicBezier(0.2f, 0.8f, 0.2f, 1f, P(c, 1.95f, 0.38f));
            _ribbonGroup.alpha = unroll;
            _ribbon.localScale = new Vector3(unroll, 1f, 1f);
            float reward = Out(P(c, 2.3f, 0.32f));
            _rewardGroup.alpha = reward;
            _reward.anchoredPosition = new Vector2(_reward.anchoredPosition.x, _rewardY - 8f * (1f - reward));
            _continueGroup.alpha = Ease(P(c, 2.7f, 0.4f));
        }

        static float Keys(float t, float[] times, float[] values)
        {
            for (int i = 1; i < times.Length; i++)
                if (t <= times[i])
                    return Mathf.Lerp(values[i - 1], values[i], (t - times[i - 1]) / (times[i] - times[i - 1]));
            return values[values.Length - 1];
        }

        static RectTransform Hold(Transform parent, string name, float angle)
        {
            var rt = Ui.Rect(parent, name, 0f, 0f, 0f, 0f);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, -angle);
            return rt;
        }

        void SetSpan(Image image, float from, float to)
        {
            if (image == null) return;
            float w = _barInner.rect.width;
            var rt = image.rectTransform;
            rt.anchoredPosition = new Vector2(w * from, rt.anchoredPosition.y);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, w * (to - from)), rt.sizeDelta.y);
            image.enabled = to - from > 0.0005f;
        }

        static Image Place(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size,
            Vector2 anchor)
        {
            var img = Ui.Image(parent, name, sprite, 0f, 0f, size.x, size.y);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            img.color = color;
            return img;
        }

        static void Pivot(RectTransform rt, Vector2 pivot)
        {
            rt.anchoredPosition += Vector2.Scale(pivot - rt.pivot, rt.rect.size);
            rt.pivot = pivot;
        }

        static void Set(TextMeshProUGUI text, string value)
        {
            if (text.text != value) text.text = value;
        }

        static float P(float t, float start, float duration) =>
            duration <= 0f ? (t >= start ? 1f : 0f) : Mathf.Clamp01((t - start) / duration);

        static float Curve(Vector4 c, float t) => Ui.CubicBezier(c.x, c.y, c.z, c.w, t);
        static float Spring(float t) => Ui.CubicBezier(0.34f, 1.56f, 0.64f, 1f, t);
        static float Ease(float t) => Ui.CubicBezier(0.25f, 0.1f, 0.25f, 1f, t);
        static float Out(float t) => Ui.CubicBezier(0f, 0f, 0.58f, 1f, t);
        static float In(float t) => Ui.CubicBezier(0.42f, 0f, 1f, 1f, t);
    }

    /// <summary>
    /// "Carreira do comandante" (Interface — PC): the current rank, the ten ranks and how experience is earned,
    /// opened from the menu's insignia. Read-only; Esc or the back link closes it.
    /// </summary>
    public sealed class CareerModal
    {
        const float W = 1680f, H = 888f, Pad = 52f, HeroY = 131f, HeroH = 189f, TrackY = 342f, BoxH = 231f, Bottom = 32f;
        static readonly Color Scrim = new Color(0.125f, 0.082f, 0.039f, 0.62f);
        static readonly Color BoxFill = new Color(1f, 0.98f, 0.933f, 0.3f);
        static readonly Color Rule = new Color(0.231f, 0.165f, 0.102f, 0.45f);

        readonly Func<RectTransform> _parent;
        readonly Action _closed;
        RectTransform _layer;

        public CareerModal(Func<RectTransform> parent, Action closed)
        {
            _parent = parent;
            _closed = closed;
            Build();
        }

        public void Relayout()
        {
            if (_layer != null) UnityEngine.Object.Destroy(_layer.gameObject);
            Build();
        }

        public void Update(Keyboard keys)
        {
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Close();
        }

        public void Close()
        {
            if (_layer != null) UnityEngine.Object.Destroy(_layer.gameObject);
            _layer = null;
            _closed();
        }

        void Build()
        {
            _layer = Ui.Stretch(Ui.Rect(_parent(), "Career", 0, 0, 0, 0));
            var scrim = Ui.Stretch(Ui.Image(_layer, "Scrim", Ui.Solid, 0, 0, 0, 0, raycast: true).rectTransform);
            scrim.GetComponent<Image>().color = Scrim;
            var dismiss = scrim.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.onClick.AddListener(Close);

            var design = UiProfile.Design;
            var panel = Ui.Modal(UiProfile.ModalStage(_layer, W, H), (design.x - W) * 0.5f, (design.y - H) * 0.5f, W, H);
            BackLink(panel);
            var eyebrow = Ui.Label(panel, Loc.Get("ui.career.eyebrow"), 0f, 36f, W, 24f, TextAlignmentOptions.Top);
            eyebrow.fontSize = 18f;
            eyebrow.characterSpacing = 20f;
            eyebrow.color = Ui.Rubric;
            Ui.Text(panel, Ui.RomanInitial(Loc.Get("ui.career.title")), Ui.TitleFont, 44f, Ui.InkText, 0f, 64f, W, 56f,
                TextAlignmentOptions.Top);

            long xp = CareerStore.TotalXp;
            int level = Career.Level(xp);
            Hero(panel, xp, level);
            float columnsY = Track(panel, xp, level) + 20f;
            Columns(panel, columnsY);

            // The ten columns are as tall as their wrapped text, so the panel follows them.
            float h = columnsY + BoxH + Bottom;
            if (Mathf.Approximately(h, H)) return;
            float y = (design.y - h) * 0.5f;
            var shadow = (RectTransform)panel.parent.GetChild(panel.GetSiblingIndex() - 1);
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, -y);
            panel.sizeDelta = new Vector2(W, h);
            shadow.anchoredPosition = new Vector2(shadow.anchoredPosition.x, -(y + 4f));
            shadow.sizeDelta = new Vector2(shadow.sizeDelta.x, h + 66f);
        }

        void BackLink(RectTransform panel)
        {
            const float x = 40f, y = 30f, h = 44f, icon = 20f;
            var label = Ui.Text(panel, Loc.Get("ui.career.back"), Ui.TitleFont, 20f, Ui.Ink, 0f, 0f, 300f, h,
                TextAlignmentOptions.MidlineLeft);
            label.characterSpacing = 4f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float textW = label.GetPreferredValues(label.text).x, w = 10f + icon + 8f + textW + 10f;
            var face = Ui.Image(panel, "Back", Ui.Solid, x, y, w, h, raycast: true);
            face.color = Color.clear;
            var button = Ui.MakeButton(face, Close);
            button.transition = Selectable.Transition.None;
            var glyph = Ui.Image(face.transform, "Icon", Ui.Art("Icon_Back"), 10f, (h - icon) * 0.5f, icon, icon);
            glyph.color = Ui.Ink;
            label.transform.SetParent(face.transform, false);
            label.rectTransform.anchoredPosition = new Vector2(10f + icon + 8f, 0f);
            label.rectTransform.sizeDelta = new Vector2(textW + 4f, h);
            Ui.OnHover(face.gameObject, () => label.color = glyph.color = Ui.Rubric,
                () => label.color = glyph.color = Ui.Ink);

            var key = Ui.Text(panel, Loc.Get("ui.career.esc"), Ui.TitleFont, 14f, Ui.InkSoft, 0f, 0f, 60f, 22f,
                TextAlignmentOptions.Center);
            key.characterSpacing = 10f;
            float keyW = key.GetPreferredValues(key.text).x + 16f;
            var frame = Ui.Sliced(panel, "Key", Ui.Pill(Color.clear, Rule, 3, 1f), x + w + 10f, y + (h - 22f) * 0.5f, keyW, 22f);
            key.transform.SetParent(frame.transform, false);
            key.rectTransform.anchoredPosition = Vector2.zero;
            key.rectTransform.sizeDelta = new Vector2(keyW, 22f);
        }

        static void Hero(RectTransform panel, long xp, int level)
        {
            const float w = W - Pad * 2f, x = 180f, cw = 696f, statsW = 640f;
            var hero = Ui.Sliced(panel, "Hero", Ui.Boxed(CareerUi.Well, Ui.Ink), Pad, HeroY, w, HeroH).rectTransform;
            var rank = CareerStore.CurrentRank;
            CareerUi.Insignia(hero, rank, 28f, (HeroH - 120f) * 0.5f, 120f);

            var label = Ui.Label(hero, Loc.Get("ui.career.current"), x, 18f, cw, 22f);
            label.fontSize = 16f;
            Ui.Text(hero, CareerUi.RankName(rank), Ui.TitleFont, 44f, Ui.InkText, x, 40f, cw, 50f).textWrappingMode =
                TextWrappingModes.NoWrap;
            Ui.Text(hero, Loc.Format("ui.career.level", level, Loc.Number(xp)), Ui.BodyFont, 21f, Ui.InkText, x, 93f, cw, 26f);
            var bar = CareerUi.Bar(hero, x, 124f, 560f, 12f);
            CareerUi.Segment(bar, 0f, CareerUi.LevelFraction(xp), Ui.Rubric);
            Ui.Text(hero, NextText(xp, level), Ui.ItalicFont, 18f, Ui.InkBody, x, 142f, cw, 26f).textWrappingMode =
                TextWrappingModes.NoWrap;

            var stats = new[]
            {
                (CareerStore.Matches, "ui.career.matches"),
                (CareerStore.Victories, "ui.career.victories"),
                (CareerStore.AllDecorations, "ui.career.decorations"),
                (CareerStore.Promotions, "ui.career.promotions"),
            };
            float sx = w - 28f - statsW, col = statsW / stats.Length, top = (HeroH - 76f) * 0.5f;
            for (int i = 0; i < stats.Length; i++)
            {
                float cx = sx + col * i;
                Ui.Line(hero, cx, top, 1f, 76f, 0.45f);
                Ui.Text(hero, stats[i].Item1.ToString(), Ui.TitleFont, 40f, Ui.InkText, cx, top + 4f, col, 44f,
                    TextAlignmentOptions.Top);
                Ui.Text(hero, Loc.Get(stats[i].Item2), Ui.BodyFont, 17f, Ui.Ink, cx + 6f, top + 50f, col - 12f, 22f,
                    TextAlignmentOptions.Top);
            }
        }

        static string NextText(long xp, int level)
        {
            if (level >= Career.MaxLevel) return Loc.Get("ui.career.max");
            var (into, need) = Career.LevelProgress(xp);
            string text = Loc.Format("ui.career.next", Loc.Number(into), Loc.Number(need), level + 1);
            if (Career.NextRank(Career.RankAt(level)) is Rank next)
                text += Loc.Format("ui.career.nextRank", CareerUi.RankName(next), Career.RankLevel(next),
                    Loc.Number(Career.RequiredXp(Career.RankLevel(next)) - xp));
            return text;
        }

        /// <summary>Returns where the track ends.</summary>
        static float Track(RectTransform panel, long xp, int level)
        {
            const float w = W - Pad * 2f, icon = 84f;
            var heading = Ui.Text(panel, Loc.Get("ui.career.ranks"), Ui.TitleFont, 26f, Ui.InkText, Pad, TrackY, w, 30f);
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            float headingW = heading.GetPreferredValues(heading.text).x;
            Ui.Text(panel, Loc.Get("ui.career.ranksNote"), Ui.ItalicFont, 18f, Ui.InkBody, Pad + headingW + 20f, TrackY + 5f,
                w - headingW - 20f, 26f).textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Line(panel, Pad, TrackY + 37f, w, 1f);

            float top = TrackY + 50f, col = w / Career.Ranks.Length, lineY = top + 44f;
            var current = Career.RankAt(level);
            int now = (int)current;
            var highlight = Ui.Image(panel, "Current", Ui.Solid, Pad + col * now, top, col, 0f);
            highlight.color = new Color(Ui.Rubric.r, Ui.Rubric.g, Ui.Rubric.b, 0.08f);
            var outline = Ui.Sliced(panel, "Outline", Ui.Boxed(Color.clear, Ui.Rubric, 2, 0, 0), Pad + col * now, top, col, 0f);

            float lineX = Pad + col * 0.5f, lineW = col * (Career.Ranks.Length - 1);
            Ui.Dashed(panel, new Vector2(lineX, -lineY), new Vector2(lineX + lineW, -lineY), Ui.Ink, 4f, 6f, 5f);
            float span = now;
            if (Career.NextRank(current) is Rank next)
            {
                long from = Career.RequiredXp(Career.RankLevel(current)), to = Career.RequiredXp(Career.RankLevel(next));
                span += Mathf.Clamp01((float)(xp - from) / (to - from));
            }
            Ui.Image(panel, "Progress", Ui.Solid, lineX, lineY - 3f, lineW * span / (Career.Ranks.Length - 1), 6f).color = Ui.Rubric;

            float row = 0f;
            foreach (var rank in Career.Ranks)
            {
                int i = (int)rank;
                bool locked = i > now;
                float x = Pad + col * i, tw = col - 12f;
                var img = CareerUi.Insignia(panel, rank, x + (col - icon) * 0.5f, top + 2f, icon);
                if (locked) img.color = new Color(1f, 1f, 1f, 0.4f);

                float y = top + 94f;
                var name = Ui.Text(panel, CareerUi.RankName(rank), Ui.TitleFont, 19f,
                    i == now ? Ui.Rubric : locked ? Ui.InkFaded : Ui.InkText, x + 6f, y, tw, 22f, TextAlignmentOptions.Top);
                name.lineSpacing = -10f;
                y += Mathf.Max(21f, name.GetPreferredValues(name.text, tw, 0f).y) + 3f;
                var lv = Ui.Text(panel, Loc.Format("ui.career.rankLevel", Career.RankLevel(rank)), Ui.TitleFont, 15f,
                    locked ? Ui.InkFaded : Ui.Rubric, x + 6f, y, tw, 20f, TextAlignmentOptions.Top);
                lv.characterSpacing = 8f;
                y += 23f;
                var reward = Ui.Text(panel, CareerUi.Reward(rank), Ui.BodyFont, 15f, locked ? Ui.InkFaded : Ui.InkBody,
                    x + 6f, y, tw, 20f, TextAlignmentOptions.Top);
                reward.lineSpacing = -10f;
                y += reward.GetPreferredValues(reward.text, tw, 0f).y + 12f;
                row = Mathf.Max(row, y - top);
            }
            highlight.rectTransform.sizeDelta = outline.rectTransform.sizeDelta = new Vector2(col, row);

            var tag = Ui.Text(panel, Loc.Get("ui.career.now"), Ui.TitleFont, 13f, Ui.Cream, 0f, 0f, col, 22f,
                TextAlignmentOptions.Center);
            tag.characterSpacing = 12f;
            tag.textWrappingMode = TextWrappingModes.NoWrap;
            float tagW = tag.GetPreferredValues(tag.text).x + 20f;
            var face = Ui.Image(panel, "Now", Ui.Solid, Pad + col * (now + 0.5f) - tagW * 0.5f, top - 11f, tagW, 22f);
            face.color = Ui.Rubric;
            tag.transform.SetParent(face.transform, false);
            tag.rectTransform.anchoredPosition = Vector2.zero;
            tag.rectTransform.sizeDelta = new Vector2(tagW, 22f);
            return top + row;
        }

        static RectTransform Box(RectTransform panel, string title, float x, float y, float w, float h)
        {
            var box = Ui.Sliced(panel, "Box", Ui.Boxed(BoxFill, Ui.Ink, 2, 0, 0), x, y, w, h).rectTransform;
            Ui.Text(box, title, Ui.TitleFont, 26f, Ui.InkText, 22f, 14f, w - 44f, 32f).textWrappingMode = TextWrappingModes.NoWrap;
            return box;
        }

        static void Columns(RectTransform panel, float boxY)
        {
            const float w = W - Pad * 2f, gap = 24f, h = BoxH, top = 53f, row = 32f;
            float leftW = Mathf.Round((w - gap) * 0.45f), rightW = w - gap - leftW;

            var left = Box(panel, Loc.Get("ui.career.howTo"), Pad, boxY, leftW, h);
            var rules = new[]
            {
                (Loc.Get("ui.career.victory"), "+" + Career.VictoryXp),
                (Loc.Get("ui.career.defeat"), "+" + Career.DefeatXp),
                (Loc.Get("ui.career.bonus"), Loc.Format("ui.career.bonusValue", Career.BonusCap)),
                (Loc.Get("ui.career.factor"), CareerUi.Factor(Career.FactorPercent(CareerMode.VersusAi))),
            };
            float y = top, iw = leftW - 44f;
            foreach (var (text, value) in rules)
            {
                CareerUi.DottedRule(left, 22f, y, iw);
                Ui.Text(left, text, Ui.BodyFont, 19f, Ui.InkText, 22f, y + 3f, iw - 90f, 28f).textWrappingMode =
                    TextWrappingModes.NoWrap;
                Ui.Text(left, value, Ui.TitleFont, 20f, Ui.Rubric, 22f, y + 3f, iw, 28f, TextAlignmentOptions.TopRight);
                y += row;
            }
            Ui.Text(left, Loc.Get("ui.career.rulesNote"), Ui.ItalicFont, 17f, Ui.InkBody, 22f, y + 6f, iw, 48f);

            var right = Box(panel, Loc.Get("ui.career.received"), Pad + leftW + gap, boxY, rightW, h);
            const float nameW = 190f, valueW = 44f, countW = 48f, colGap = 14f;
            float textX = 22f + nameW + colGap, textW = rightW - 44f - nameW - valueW - countW - colGap * 3f;
            y = top;
            foreach (var d in Career.Decorations)
            {
                CareerUi.DottedRule(right, 22f, y, rightW - 44f);
                var name = Ui.Text(right, CareerUi.DecorationName(d), Ui.TitleFont, 18f, Ui.InkText, 22f, y + 4f, nameW, 26f);
                name.characterSpacing = 2f;
                name.textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text(right, CareerUi.DecorationText(d), Ui.BodyFont, 17f, Ui.Ink, textX, y + 4f, textW, 26f)
                    .textWrappingMode = TextWrappingModes.NoWrap;
                Ui.Text(right, "+" + Career.DecorationXp(d), Ui.TitleFont, 20f, Ui.Rubric, textX + textW + colGap, y + 3f,
                    valueW, 28f);
                Ui.Text(right, Loc.Format("ui.career.count", CareerStore.DecorationCount(d)), Ui.TitleFont, 18f, Ui.InkText,
                    textX + textW + valueW + colGap * 2f, y + 4f, countW, 26f, TextAlignmentOptions.TopRight);
                y += row;
            }
        }
    }
}
