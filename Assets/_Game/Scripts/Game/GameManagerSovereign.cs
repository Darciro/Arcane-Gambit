using System.Collections.Generic;
using ArcaneGambit.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArcaneGambit.Game
{
    /// <summary>
    /// The Sovereign's specialization (ai-resources/arcane-gambit-soberanos-prompt-dev.md): the choice before the
    /// match, the seal on each army, the power's sheet and confirmation, and the target it may ask for. The match is
    /// first built without powers so the board can be drawn, then built again from the same seed once both are known.
    /// </summary>
    public sealed partial class GameManager
    {
        enum SovereignStage { None, Picking, Waiting, Reveal }

        const string LastSovereignKey = "ag.sovereign.last";

        sealed class PowerSeal
        {
            public Image Ring, Icon;
            public GameObject Strike;
            public TextMeshProUGUI Label;
            public float Size;
        }

        SovereignStage _sovereignStage;
        int _sovereignPick, _matchSeed;
        SovereignId _mySovereign, _foeSovereign;
        bool _powerConfirm;
        Side? _powerSheet;
        Coord? _powerTarget;
        Button _powerButton;

        static Color Faded => new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.4f);

        static Sprite PowerIcon(SovereignId id) => Ui.Art($"Sovereign_{id}_Ability");
        static Sprite Avatar(SovereignId id) => Ui.Art($"Sovereign_{id}_Avatar");
        static Sprite Portrait(SovereignId id) => Ui.Art($"Sovereign_{id}_Portrait");

        Match CreateMatch(SovereignId mine, SovereignId foe)
        {
            var white = _human == Side.White ? mine : foe;
            var black = _human == Side.White ? foe : mine;
            // Online peers only share the seed, so both play the presets until decks travel with the invite.
            if (_net != null) return new Match(_matchSeed, CardCatalog.Vanguard(), CardCatalog.Bastion(), true, white, black);
            var own = DeckStore.CombatCards();
            var ai = DeckStore.CombatId == DeckStore.BastionId ? CardCatalog.Vanguard() : CardCatalog.Bastion();
            return _human == Side.White
                ? new Match(_matchSeed, own, ai, true, white, black)
                : new Match(_matchSeed, ai, own, true, white, black);
        }

        void ResetSovereigns()
        {
            _sovereignStage = SovereignStage.Picking;
            _mySovereign = _foeSovereign = SovereignId.None;
            _powerConfirm = false;
            _powerSheet = null;
            _powerTarget = null;
            var last = SovereignCatalog.Parse(PlayerPrefs.GetString(LastSovereignKey, ""));
            _sovereignPick = Mathf.Max(0, System.Array.IndexOf(SovereignCatalog.Selectable, last));
        }

        void PickSovereign(int index)
        {
            if (_sovereignStage != SovereignStage.Picking) return;
            int n = SovereignCatalog.Selectable.Length;
            _sovereignPick = (index % n + n) % n;
            RefreshOverlay();
        }

        void ConfirmSovereign()
        {
            if (_sovereignStage != SovereignStage.Picking) return;
            _mySovereign = SovereignCatalog.Selectable[_sovereignPick];
            PlayerPrefs.SetString(LastSovereignKey, SovereignCatalog.Key(_mySovereign));
            if (_net == null)
            {
                _foeSovereign = SovereignCatalog.PickForAi(_matchSeed);
                _sovereignStage = SovereignStage.Reveal;
            }
            else
            {
                _net.SendSovereign(_mySovereign);
                _sovereignStage = SovereignStage.Waiting;
                PollOpponentSovereign();
            }
            RefreshOverlay();
        }

        void PollOpponentSovereign()
        {
            if (_sovereignStage != SovereignStage.Waiting || _net == null || _net.OpponentSovereign == SovereignId.None) return;
            _foeSovereign = _net.OpponentSovereign;
            _sovereignStage = SovereignStage.Reveal;
            RefreshOverlay();
        }

        // Same seed and same setup: the units keep their ids, so the pieces already on the board stay valid.
        void ContinueFromReveal()
        {
            if (_sovereignStage != SovereignStage.Reveal) return;
            _sovereignStage = SovereignStage.None;
            _match = CreateMatch(_mySovereign, _foeSovereign);
            _logSeen = 0;
            _logShown = -1;
            Sync();
        }

        void OnSovereignKeys(int step, bool enter)
        {
            if (_sovereignStage == SovereignStage.Picking)
            {
                if (step != 0) PickSovereign(_sovereignPick + step);
                else if (enter) ConfirmSovereign();
            }
            else if (_sovereignStage == SovereignStage.Reveal && enter) ContinueFromReveal();
        }

        string OpponentLabel => _net != null ? Loc.Format("ui.sovereign.reveal.foe", Loc.SideName(Opponent), _net.OpponentName)
            : Loc.Format("ui.sovereign.reveal.ai", Loc.SideName(Opponent));

        // ---------------------------------------------------------------- the choice, desktop

        void BuildSovereignChoice()
        {
            if (_sovereignStage == SovereignStage.Reveal)
            {
                if (UiProfile.Mobile) BuildRevealMobile();
                else BuildReveal();
                return;
            }
            if (UiProfile.Mobile)
            {
                BuildSovereignChoiceMobile();
                return;
            }
            var options = SovereignCatalog.Selectable;
            int n = options.Length;
            bool waiting = _sovereignStage == SovereignStage.Waiting;
            const float w = 1320f, h = 860f, gap = 28f, cardY = 214f, cardHeight = 496f;
            float cardWidth = Mathf.Min(372f, (w - 80f - gap * (n - 1)) / n);
            var panel = OverlayPanel(w, h);
            Eyebrow(panel, Loc.Get(ModeKey("ui.sovereign.pick.eyebrow")), 40f);
            Title(panel, Loc.Get("ui.sovereign.pick.title"), 72f, 52f);
            Ui.Text(panel, Loc.Get("ui.sovereign.pick.lead"), Ui.ItalicFont, 23f, Ui.Ink, 0f, 156f, w, 32f,
                TextAlignmentOptions.Top);

            float left = (w - (n * cardWidth + (n - 1) * gap)) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var id = options[i];
                bool chosen = i == _sovereignPick;
                float x = left + i * (cardWidth + gap), y = cardY - (chosen ? 10f : 0f);
                if (chosen) Ui.Sliced(panel, "Glow", Ui.Glow, x - 4f, y - 4f, cardWidth + 8f, cardHeight + 8f);
                var box = Ui.Sliced(panel, "Sovereign", chosen ? Ui.Selection : Ui.Outline, x, y, cardWidth, cardHeight,
                    raycast: true);
                if (!chosen) box.color = new Color(1f, 1f, 1f, 0.55f);
                const float portraitWidth = 162f, portraitHeight = 216f;
                Ui.Image(box.transform, "Portrait", Portrait(id), (cardWidth - portraitWidth) * 0.5f, 22f, portraitWidth,
                    portraitHeight);
                Ui.Text(box.transform, Ui.Initial(Loc.SovereignName(id), 118), Ui.TitleFont, 28f, Ui.InkText, 0f, 250f,
                    cardWidth, 36f, TextAlignmentOptions.Top);
                Ui.Text(box.transform, Loc.SovereignStyle(id), Ui.ItalicFont, 19f, Ui.Rubric, 0f, 288f, cardWidth, 26f,
                    TextAlignmentOptions.Top);
                Ui.Line(box.transform, 24f, 324f, cardWidth - 48f, 1f, 0.35f);
                PowerHeading(box.transform, id, 24f, 336f, cardWidth - 48f, 36f, 21f);
                Ui.Text(box.transform, Loc.PowerText(id), Ui.BodyFont, 18f, Ui.InkText, 24f, 382f, cardWidth - 48f, 96f);
                if (chosen)
                    Badge(box.rectTransform, Loc.Get(waiting ? "ui.sovereign.pick.confirmed" : "ui.sovereign.pick.selected"),
                        cardWidth);
                if (!waiting)
                {
                    int index = i;
                    Ui.MakeButton(box, () => PickSovereign(index)).transition = Selectable.Transition.None;
                }
            }

            Ui.Text(panel, Loc.Get("ui.sovereign.rule"), Ui.ItalicFont, 19f, Ui.InkBody, 60f, 728f, w - 120f, 28f,
                TextAlignmentOptions.Top);
            if (waiting)
            {
                Ui.Text(panel, Loc.Format("ui.sovereign.pick.waiting", _net?.OpponentName), Ui.TitleFont, 24f, Ui.Rubric, 0f,
                    770f, w, 32f, TextAlignmentOptions.Top);
                Ui.Text(panel, Loc.Get("ui.sovereign.pick.hidden"), Ui.ItalicFont, 18f, Ui.InkBody, 0f, 806f, w, 26f,
                    TextAlignmentOptions.Top);
                return;
            }
            Row(panel, 772f, 18f,
                FitButton(panel, Loc.Get("ui.sovereign.pick.back"), false, 56f, 22f, 30f, LoadMenu),
                FitButton(panel, Loc.Format("ui.sovereign.pick.confirm", Loc.SovereignName(options[_sovereignPick])), true,
                    64f, 25f, 48f, ConfirmSovereign));
        }

        static void PowerHeading(Transform parent, SovereignId id, float x, float y, float w, float icon, float font)
        {
            Ui.Image(parent, "Power", PowerIcon(id), x, y, icon, icon).color = Ui.Ink;
            var name = Ui.Text(parent, Loc.PowerName(id), Ui.TitleFont, font, Ui.InkText, x + icon + 10f, y, w - icon - 10f,
                icon, TextAlignmentOptions.MidlineLeft);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(name, font * 0.7f);
        }

        static void Badge(RectTransform box, string label, float width, float height = 28f, float font = 16f)
        {
            var badge = Ui.Sliced(box, "Badge", Ui.Pill(Ui.Rubric, Ui.Rubric, Mathf.RoundToInt(height * 0.5f), 0f), 0f, 0f, 0f,
                height);
            var text = Ui.Text(badge.transform, label, Ui.TitleFont, font, Ui.Cream, height * 0.5f, 0f, 0f, height,
                TextAlignmentOptions.MidlineLeft);
            text.characterSpacing = 8f;
            Fit(text);
            float bw = text.rectTransform.sizeDelta.x + height;
            badge.rectTransform.sizeDelta = new Vector2(bw, height);
            badge.rectTransform.anchoredPosition = new Vector2((width - bw) * 0.5f, height * 0.5f);
        }

        void BuildReveal()
        {
            const float w = 1000f, h = 600f, column = 380f;
            var panel = OverlayPanel(w, h);
            Eyebrow(panel, Loc.Get("ui.sovereign.reveal.eyebrow"), 40f).color = Ui.Rubric;
            Title(panel, Loc.Get("ui.sovereign.reveal.title"), 72f, 46f);
            RevealColumn(panel, Loc.Format("ui.sovereign.reveal.you", Loc.SideName(_human)), _mySovereign, _human,
                (w * 0.5f - column) * 0.5f, 158f, column, 1f);
            RevealColumn(panel, OpponentLabel, _foeSovereign, Opponent, w * 0.5f + (w * 0.5f - column) * 0.5f, 158f, column, 1f);
            Ui.Text(panel, "×", Ui.TitleFont, 54f, Ui.Rubric, w * 0.5f - 40f, 230f, 80f, 70f, TextAlignmentOptions.Top);
            Row(panel, 508f, 0f, FitButton(panel, Loc.Get("ui.sovereign.reveal.continue"), true, 64f, 25f, 48f,
                ContinueFromReveal));
        }

        static void RevealColumn(RectTransform panel, string label, SovereignId id, Side side, float x, float y, float w,
            float k)
        {
            var heading = Ui.Label(panel, label, x, y, w, 24f * k, TextAlignmentOptions.Top);
            heading.fontSize = 17f * k;
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            float avatar = 132f * k;
            AvatarRing(panel, id, side, x + (w - avatar) * 0.5f, y + 34f * k, avatar);
            Ui.Text(panel, Ui.Initial(Loc.SovereignName(id), 118), Ui.TitleFont, 30f * k, Ui.InkText, x, y + 178f * k, w,
                38f * k, TextAlignmentOptions.Top);
            Ui.Text(panel, Loc.PowerName(id), Ui.TitleFont, 21f * k, Ui.Rubric, x, y + 220f * k, w, 28f * k,
                TextAlignmentOptions.Top);
            Ui.Text(panel, Loc.PowerText(id), Ui.BodyFont, 17f * k, Ui.InkText, x, y + 252f * k, w, 80f * k,
                TextAlignmentOptions.Top);
        }

        // The side shows in the ring, never in the portrait: light for White, dark for Black.
        static void AvatarRing(Transform parent, SovereignId id, Side side, float x, float y, float size)
        {
            int radius = Mathf.RoundToInt(size * 0.5f);
            var ring = side == Side.White ? Ui.Pill(Ui.Cream, Ui.Ink, radius, 2f) : Ui.Pill(Ui.Ink, Ui.InkText, radius, 2f);
            var face = Ui.Sliced(parent, "Avatar", ring, x, y, size, size);
            float inset = Mathf.Max(3f, size * 0.06f);
            Ui.Image(face.transform, "Portrait", Avatar(id), inset, inset, size - inset * 2f, size - inset * 2f);
        }

        // ---------------------------------------------------------------- the choice, phone

        void BuildSovereignChoiceMobile()
        {
            var options = SovereignCatalog.Selectable;
            int n = options.Length;
            var id = options[_sovereignPick];
            bool waiting = _sovereignStage == SovereignStage.Waiting;
            const float w = 800f, h = 362f, leftWidth = 250f, rx = 272f, rw = w - rx - 24f;
            var panel = MobileModal(w, h);

            const float portraitWidth = 150f, portraitHeight = 200f, portraitY = 46f;
            float px = (leftWidth - portraitWidth) * 0.5f;
            Ui.Sliced(panel, "Niche", Ui.Selection, px - 8f, portraitY - 8f, portraitWidth + 16f, portraitHeight + 16f);
            Ui.Image(panel, "Portrait", Portrait(id), px, portraitY, portraitWidth, portraitHeight);
            var tag = Ui.Rect(panel, "Tag", 0f, portraitY - 26f, leftWidth, 0f);
            Badge(tag, Loc.Get(waiting ? "ui.sovereign.pick.confirmed" : "ui.sovereign.pick.selected"), leftWidth, 22f, 12f);
            if (!waiting && n > 1)
            {
                foreach (int dir in new[] { -1, 1 })
                {
                    float bx = dir < 0 ? 6f : leftWidth - 50f;
                    var arrow = Ui.IconButton(panel, bx, portraitY + portraitHeight * 0.5f - 22f, () => PickSovereign(_sovereignPick + dir));
                    Ui.Chevron(arrow.transform, 22f - dir * 2f, 22f, 10f, dir, Ui.Ink);
                }
            }
            Ui.Text(panel, Loc.Format("ui.sovereign.pick.count", _sovereignPick + 1, n), Ui.TitleFont, 14f, Ui.InkBody, 0f,
                portraitY + portraitHeight + 18f, leftWidth, 20f, TextAlignmentOptions.Top).characterSpacing = 10f;
            Ui.Line(panel, leftWidth + 10f, 24f, 1f, h - 48f, 0.35f);

            MobileEyebrow(panel, Loc.Get(ModeKey("ui.sovereign.pick.eyebrow")), rx, 20f, rw).alignment =
                TextAlignmentOptions.TopLeft;
            Ui.Text(panel, Ui.Initial(Loc.Get("ui.sovereign.pick.title"), 118), Ui.TitleFont, 26f, Ui.InkText, rx, 38f, rw,
                34f).textWrappingMode = TextWrappingModes.NoWrap;
            const float avatar = 40f, avatarGap = 10f;
            for (int i = 0; i < n; i++)
            {
                float ax = rx + i * (avatar + avatarGap);
                if (i == _sovereignPick)
                    Ui.Sliced(panel, "Chosen", Ui.Pill(Color.clear, Ui.Rubric, 24, 2.5f), ax - 4f, 78f, avatar + 8f, avatar + 8f);
                AvatarRing(panel, options[i], _human, ax, 82f, avatar);
                if (waiting) continue;
                int index = i;
                var hit = Ui.Image(panel, "Pick", Ui.Solid, ax, 82f, avatar, avatar, raycast: true);
                hit.color = Color.clear;
                Ui.MakeButton(hit, () => PickSovereign(index)).transition = Selectable.Transition.None;
            }
            Ui.Text(panel, $"{Loc.SovereignName(id)} · {Loc.SovereignStyle(id)}", Ui.TitleFont, 16f, Ui.Rubric, rx, 132f, rw,
                22f).textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Line(panel, rx, 158f, rw, 1f, 0.35f);
            PowerHeading(panel, id, rx, 166f, rw, 26f, 17f);
            AutoSize(Ui.Text(panel, Loc.PowerText(id), Ui.BodyFont, 14.5f, Ui.InkText, rx, 198f, rw, 44f), 11.5f);
            AutoSize(Ui.Text(panel, Loc.Get("ui.sovereign.rule"), Ui.ItalicFont, 12.5f, Ui.InkBody, rx, 246f, rw, 34f), 10.5f);

            const float footY = 296f;
            if (waiting)
            {
                AutoSize(Ui.Text(panel, Loc.Format("ui.sovereign.pick.waiting", _net?.OpponentName), Ui.TitleFont, 16f,
                    Ui.Rubric, rx, footY, rw, 22f), 12f);
                AutoSize(Ui.Text(panel, Loc.Get("ui.sovereign.pick.hidden"), Ui.ItalicFont, 12.5f, Ui.InkBody, rx, footY + 24f,
                    rw, 20f), 10f);
                return;
            }
            var back = Ui.IconButton(panel, rx, footY, LoadMenu);
            Ui.Chevron(back.transform, 20f, 22f, 10f, -1, Ui.Ink);
            var confirm = PillButton(panel, Loc.Format("ui.sovereign.pick.confirm", Loc.SovereignName(id)), true, rx + 54f,
                footY, rw - 54f, 44f, ConfirmSovereign, 16f);
            AutoSize(confirm.GetComponentInChildren<TextMeshProUGUI>(), 11f);
        }

        void BuildRevealMobile()
        {
            const float w = 600f, h = 320f, column = 230f;
            var panel = MobileModal(w, h);
            MobileEyebrow(panel, Loc.Get("ui.sovereign.reveal.eyebrow"), 0f, 18f, w).color = Ui.Rubric;
            Ui.Text(panel, Ui.Initial(Loc.Get("ui.sovereign.reveal.title"), 118), Ui.TitleFont, 24f, Ui.InkText, 0f, 36f, w,
                32f, TextAlignmentOptions.Top).textWrappingMode = TextWrappingModes.NoWrap;
            const float k = 0.55f;
            RevealColumn(panel, Loc.Format("ui.sovereign.reveal.you", Loc.SideName(_human)), _mySovereign, _human,
                (w * 0.5f - column) * 0.5f + 10f, 80f, column, k);
            RevealColumn(panel, OpponentLabel, _foeSovereign, Opponent, w * 0.5f + (w * 0.5f - column) * 0.5f - 10f, 80f,
                column, k);
            Ui.Text(panel, "×", Ui.TitleFont, 34f, Ui.Rubric, w * 0.5f - 30f, 116f, 60f, 44f, TextAlignmentOptions.Top);
            const float buttonWidth = 280f;
            PillButton(panel, Loc.Get("ui.sovereign.reveal.continue"), true, (w - buttonWidth) * 0.5f, h - 62f, buttonWidth,
                44f, ContinueFromReveal, 16f);
        }

        // ---------------------------------------------------------------- the seal on the armies

        PowerSeal BuildSeal(Transform parent, Side side, float x, float y, float size, float labelX, float labelY,
            float labelWidth, float font, TextAlignmentOptions align)
        {
            var seal = new PowerSeal { Size = size };
            seal.Ring = Ui.Sliced(parent, "Power Seal", Ui.Pill(Ui.Parchment, Ui.Ink, Mathf.RoundToInt(size * 0.5f), 1.5f),
                x, y, size, size, raycast: true);
            float icon = size * 0.58f;
            seal.Icon = Ui.Image(seal.Ring.transform, "Icon", null, (size - icon) * 0.5f, (size - icon) * 0.5f + size * 0.04f,
                icon, icon);
            Ui.Image(seal.Ring.transform, "Crown", Ui.Art("Icon_SealCrown"), size * 0.29f, -size * 0.17f, size * 0.42f,
                size * 0.21f);
            var strike = Ui.Rect(seal.Ring.transform, "Strike", 0f, 0f, size, size);
            Ui.Stroke(strike, size * 0.5f, size * 0.5f, size * 1.1f, -45f, Ui.Rubric, Mathf.Max(2f, size * 0.06f));
            seal.Strike = strike.gameObject;
            seal.Label = Ui.Text(parent, "", Ui.TitleFont, font, Ui.Rubric, labelX, labelY, labelWidth, font * 1.3f, align);
            seal.Label.textWrappingMode = TextWrappingModes.NoWrap;
            seal.Label.characterSpacing = 6f;
            Ui.MakeButton(seal.Ring, () => OnSealClicked(side)).transition = Selectable.Transition.None;
            return seal;
        }

        void RefreshSeal(ArmyPanel ui, Side side)
        {
            var seal = ui.Seal;
            if (seal == null) return;
            var p = _match.Get(side);
            bool shown = p.Sovereign != SovereignId.None && !_awaitingStart;
            seal.Ring.gameObject.SetActive(shown);
            seal.Label.gameObject.SetActive(shown);
            if (!shown) return;
            bool used = p.SovereignUsed, ready = side == _human && PowerReady;
            int radius = Mathf.RoundToInt(seal.Size * 0.5f);
            seal.Ring.sprite = ready ? Ui.Pill(Ui.Parchment, Ui.Rubric, radius, 2.5f)
                : side == _human && !used ? Ui.Pill(Ui.Parchment, Ui.Ink, radius, 1.5f)
                : Ui.Pill(new Color(Ui.Parchment.r, Ui.Parchment.g, Ui.Parchment.b, 0.5f), Faded, radius, 1.5f);
            seal.Icon.sprite = PowerIcon(p.Sovereign);
            seal.Icon.color = used ? Faded : ready ? Ui.Rubric : Ui.Ink;
            seal.Strike.SetActive(used);
            seal.Label.text = used ? Loc.Get("ui.sovereign.used") : ready ? Loc.Get("ui.sovereign.use") : "";
            seal.Label.color = used ? Ui.InkSoft : Ui.Rubric;
        }

        void OnSealClicked(Side side)
        {
            if (_awaitingStart || _match.Phase == Phase.GameOver) return;
            if (side == _human) OnPowerClicked();
            else
            {
                _powerSheet = side;
                RefreshOverlay();
            }
        }

        // ---------------------------------------------------------------- the power

        bool HasPower => _match != null && _match.Get(_human).Sovereign != SovereignId.None;

        bool PowerShown => HasPower && !_awaitingStart && _match.Phase != Phase.GameOver;

        bool PowerReady => HumanTurn && _mode != Mode.Card && _mode != Mode.Power
            && _match.SovereignState(_human) == SovereignStatus.Ready;

        void OnPowerClicked()
        {
            if (!PowerShown) return;
            if (PowerReady)
            {
                ClearMode();
                _powerConfirm = true;
            }
            else _powerSheet = _human;
            Refresh();
        }

        void OnPowerConfirmed()
        {
            _powerConfirm = false;
            if (!HumanTurn || _match.SovereignState(_human) != SovereignStatus.Ready)
            {
                RefreshOverlay();
                return;
            }
            ClearMode();
            if (SovereignCatalog.Targeted(_match.Get(_human).Sovereign))
            {
                _mode = Mode.Power;
                Refresh();
                return;
            }
            Submit(Command.Sovereign());
            Sync();
        }

        void ClosePowerModals()
        {
            _powerConfirm = false;
            _powerSheet = null;
            RefreshOverlay();
        }

        List<Coord> PowerSquares()
        {
            var squares = new List<Coord>();
            if (_match.SovereignState(_human) != SovereignStatus.Ready) return squares;
            switch (_match.Get(_human).Sovereign)
            {
                case SovereignId.Guardian:
                    foreach (var u in _match.GuardTargets(_human)) squares.Add(u.Pos);
                    break;
                case SovereignId.Arcane:
                    foreach (var marker in _match.DispelMarkers())
                        if (!squares.Contains(marker.Pos)) squares.Add(marker.Pos);
                    break;
            }
            return squares;
        }

        void OnPowerSquare(Coord c)
        {
            if (!PowerSquares().Contains(c)) return;
            _powerTarget = c;
            Refresh();
        }

        void ConfirmPowerTarget()
        {
            if (_mode != Mode.Power || !(_powerTarget is Coord target) || !HumanTurn) return;
            var command = Command.Sovereign(target);
            if (_match.Get(_human).Sovereign == SovereignId.Arcane)
            {
                var marker = _match.DispelMarkers().Find(m => m.Pos == target);
                if (marker == null) return;
                command = Command.Sovereign(target, marker.Kind);
            }
            ClearMode();
            Submit(command);
            Sync();
        }

        string PowerTargetLabel(bool phone)
        {
            if (!(_powerTarget is Coord target)) return Loc.Get("ui.action.playCard");
            if (_match.Get(_human).Sovereign == SovereignId.Arcane)
            {
                var marker = _match.DispelMarkers().Find(m => m.Pos == target);
                return Loc.Format("ui.sovereign.dispel", marker != null ? $"{Loc.MarkerName(marker.Kind)} · {target}" : target.ToString());
            }
            return Loc.Format(phone ? "ui.m.sovereign.protect" : "ui.sovereign.protect", target);
        }

        // Fills the aiming step of the action panel; the cells are those of a card's caption.
        void PowerAction(List<(string label, string value, string sub, bool marked)> cells, out string step, out string hint)
        {
            var id = _match.Get(_human).Sovereign;
            step = Loc.PowerName(id);
            hint = _powerTarget is Coord t ? Loc.Format("ui.sovereign.aim.chosen", t) : Loc.Get("ui.sovereign.aim." + id);
            cells.Add((Loc.Get("ui.sovereign.target"), _powerTarget?.ToString() ?? Loc.Get("ui.sovereign.targetNone"),
                Loc.Get("ui.sovereign.targetSub"), _powerTarget != null));
        }

        void RefreshPowerButton()
        {
            if (_powerButton == null) return;
            bool shown = PowerShown && _mode != Mode.Card && _mode != Mode.Power;
            _powerButton.gameObject.SetActive(shown);
            if (!shown) return;
            var p = _match.Get(_human);
            bool ready = PowerReady;
            string state = p.SovereignUsed ? Loc.Get("ui.sovereign.used")
                : ready ? Loc.Get("ui.sovereign.use") : Loc.Get("ui.sovereign.unavailable");
            SetPill(_powerButton, Loc.Format("ui.sovereign.button", state), ready);
            // Dimmed is not disabled: the sheet then says why it cannot be used.
            _powerButton.interactable = true;
        }

        // On the phone the turn's pill confirms the target while one is being chosen, and can never end the turn then.
        void RefreshEndTurnForPower()
        {
            if (!UiProfile.Mobile || _mode != Mode.Power) return;
            SetPill(_endTurn, _powerTarget != null ? PowerTargetLabel(phone: true) : Loc.Get("ui.endTurn"),
                _powerTarget != null && HumanTurn);
        }

        string PowerStateLine(Side side)
        {
            var p = _match.Get(side);
            if (side != _human)
            {
                if (!p.SovereignUsed) return Loc.Format("ui.sovereign.state.foeReady", Loc.Army(side));
                int turn = 0;
                foreach (var e in _match.Log)
                    if (e.Kind == LogKind.SovereignPower && e.Side == side) turn = e.Turn;
                return Loc.Format("ui.sovereign.state.foeUsed", Loc.Army(side), Ui.Roman(Mathf.Max(1, turn)));
            }
            if (p.SovereignUsed) return Loc.Get("ui.sovereign.state.used");
            if (PowerReady) return Loc.Get("ui.sovereign.state.ready");
            var status = _match.SovereignState(side);
            string why = _mode == Mode.Card && status == SovereignStatus.Ready ? Loc.Get("ui.sovereign.why.card")
                : status == SovereignStatus.Ready ? Loc.Get("ui.sovereign.why.NotYourTurn")
                : Loc.Get("ui.sovereign.why." + status);
            return Loc.Format("ui.sovereign.state.unavailable", why);
        }

        string PublicLine(SovereignId id)
        {
            string text = Loc.Format("ui.sovereign.confirm.public", Loc.Get($"sovereign.{id}.public"));
            var p = _match.Get(_human);
            if (id == SovereignId.Diplomat && p.Morale + 2 > Match.MaxMorale)
                text = Loc.Format("ui.sovereign.confirm.cap", Match.MaxMorale - p.Morale) + " " + text;
            return text;
        }

        // ---------------------------------------------------------------- confirmation and sheet

        void BuildPowerConfirm()
        {
            var id = _match.Get(_human).Sovereign;
            string go = Loc.Get(SovereignCatalog.Targeted(id) ? "ui.sovereign.confirm.target" : "ui.sovereign.confirm.use");
            UnityAction cancel = ClosePowerModals;
            if (UiProfile.Mobile)
            {
                BuildPowerConfirmMobile(id, go, cancel);
                return;
            }
            const float w = 860f, h = 540f, pad = 60f;
            var panel = OverlayPanel(w, h);
            Eyebrow(panel, Loc.Get("ui.sovereign.kind"), 40f).color = Ui.Rubric;
            Title(panel, Loc.Format("ui.sovereign.confirm.title", Loc.PowerName(id)), 74f, 44f);

            const float stateY = 156f, blockWidth = 300f;
            float arrowX = (w - 80f) * 0.5f;
            StateBlock(panel, Loc.Get("ui.sovereign.confirm.now"), Loc.Get("ui.sovereign.confirm.nowText"), pad, stateY,
                blockWidth, Ui.Rubric);
            Arrow(panel, arrowX, stateY + 30f, 80f);
            StateBlock(panel, Loc.Get("ui.sovereign.confirm.after"), Loc.Get("ui.sovereign.confirm.afterText"),
                w - pad - blockWidth, stateY, blockWidth, Ui.InkSoft);
            Divider(panel, 236f);

            var what = Ui.Label(panel, Loc.Get("ui.sovereign.confirm.what"), pad, 256f, w - pad * 2f);
            what.fontSize = 16f;
            PowerHeading(panel, id, pad, 284f, w - pad * 2f, 34f, 22f);
            Ui.Text(panel, Loc.PowerText(id), Ui.BodyFont, 21f, Ui.InkText, pad, 326f, w - pad * 2f, 56f);
            Ui.Text(panel, Loc.Get("ui.sovereign.confirm.once"), Ui.ItalicFont, 18f, Ui.InkBody, pad, 386f, w - pad * 2f, 24f);
            Ui.Text(panel, PublicLine(id), Ui.ItalicFont, 18f, Ui.InkBody, pad, 412f, w - pad * 2f, 24f);
            Row(panel, 456f, 14f,
                FitButton(panel, Loc.Get("ui.sovereign.confirm.cancel"), false, 58f, 22f, 30f, cancel),
                FitButton(panel, go, true, 58f, 22f, 34f, OnPowerConfirmed));
        }

        static void StateBlock(RectTransform panel, string label, string text, float x, float y, float w, Color color)
        {
            var heading = Ui.Label(panel, label, x, y, w, 22f, TextAlignmentOptions.Top);
            heading.fontSize = 16f;
            Ui.Text(panel, text, Ui.TitleFont, 21f, color, x, y + 26f, w, 30f, TextAlignmentOptions.Top);
        }

        void BuildPowerConfirmMobile(SovereignId id, string go, UnityAction cancel)
        {
            const float w = 500f, h = 312f, pad = 24f, gap = 8f, half = (w - pad * 2f - gap) * 0.5f;
            var panel = MobileModal(w, h);
            MobileEyebrow(panel, Loc.Get("ui.sovereign.kind"), 0f, 18f, w).color = Ui.Rubric;
            AutoSize(Ui.Text(panel, Ui.Initial(Loc.Format("ui.sovereign.confirm.title", Loc.PowerName(id)), 118), Ui.TitleFont,
                26f, Ui.InkText, pad, 36f, w - pad * 2f, 34f, TextAlignmentOptions.Top), 18f).textWrappingMode =
                TextWrappingModes.NoWrap;
            var what = Ui.Label(panel, Loc.Get("ui.sovereign.confirm.what"), pad, 80f, w - pad * 2f, 16f);
            what.fontSize = 12f;
            PowerHeading(panel, id, pad, 98f, w - pad * 2f, 24f, 16f);
            AutoSize(Ui.Text(panel, Loc.PowerText(id), Ui.BodyFont, 15f, Ui.InkText, pad, 128f, w - pad * 2f, 44f), 11.5f);
            AutoSize(Ui.Text(panel, Loc.Get("ui.sovereign.confirm.once"), Ui.ItalicFont, 13f, Ui.InkBody, pad, 178f,
                w - pad * 2f, 18f), 10.5f);
            AutoSize(Ui.Text(panel, PublicLine(id), Ui.ItalicFont, 13f, Ui.InkBody, pad, 200f, w - pad * 2f, 36f), 10.5f);
            Ui.Button(panel, Loc.Get("ui.sovereign.confirm.cancel"), false, pad, h - 64f, half, 44f, cancel, 17f);
            Ui.Button(panel, go, true, pad + half + gap, h - 64f, half, 44f, OnPowerConfirmed, 17f);
        }

        void BuildPowerSheet(Side side)
        {
            var p = _match.Get(side);
            var id = p.Sovereign;
            string eyebrow = side == _human ? Loc.Get("ui.sovereign.sheet.mine")
                : Loc.Format("ui.sovereign.sheet.foe", Loc.SideName(side));
            bool m = UiProfile.Mobile;
            float w = m ? 500f : 820f, h = m ? 300f : 470f, pad = m ? 24f : 52f, k = m ? 0.62f : 1f;
            var panel = m ? MobileModal(w, h) : OverlayPanel(w, h);
            var top = Ui.Label(panel, eyebrow, pad, m ? 18f : 38f, w - pad * 2f, 22f * k);
            top.fontSize = m ? 13f : 18f;
            top.color = Ui.Rubric;
            float avatar = m ? 76f : 128f, textX = pad + avatar + (m ? 16f : 28f), textWidth = w - textX - pad;
            float y = m ? 46f : 80f;
            AvatarRing(panel, id, side, pad, y, avatar);
            Ui.Text(panel, Ui.Initial(Loc.SovereignName(id), 118), Ui.TitleFont, 32f * k, Ui.InkText, textX, y, textWidth,
                42f * k).textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Text(panel, Loc.SovereignStyle(id), Ui.ItalicFont, 20f * k + (m ? 2f : 0f), Ui.Rubric, textX, y + 42f * k,
                textWidth, 26f * k);
            PowerHeading(panel, id, textX, y + 76f * k, textWidth, 32f * k + (m ? 4f : 0f), 22f * k + (m ? 3f : 0f));
            y += Mathf.Max(avatar, 112f * k) + (m ? 10f : 18f);
            AutoSize(Ui.Text(panel, Loc.PowerText(id), Ui.BodyFont, m ? 14.5f : 21f, Ui.InkText, pad, y, w - pad * 2f,
                m ? 40f : 56f), m ? 11f : 16f);
            y += m ? 44f : 62f;
            AutoSize(Ui.Text(panel, PowerStateLine(side), Ui.TitleFont, m ? 14f : 20f, p.SovereignUsed ? Ui.InkSoft : Ui.Rubric,
                pad, y, w - pad * 2f, m ? 20f : 28f), m ? 11f : 15f);
            y += m ? 22f : 32f;
            AutoSize(Ui.Text(panel, Loc.Get("ui.sovereign.rule"), Ui.ItalicFont, m ? 12.5f : 17f, Ui.InkBody, pad, y,
                w - pad * 2f, m ? 32f : 48f), m ? 10f : 13f);
            float buttonWidth = m ? 180f : 220f, buttonHeight = m ? 44f : 56f;
            Ui.Button(panel, Loc.Get("ui.sovereign.close"), false, (w - buttonWidth) * 0.5f, h - buttonHeight - (m ? 14f : 26f),
                buttonWidth, buttonHeight, ClosePowerModals, m ? 17f : 21f);
        }

        // ---------------------------------------------------------------- the opponent's power

        // Only what the log makes public: the power, and for the War Council how many cards, shown face down.
        void ShowFoePower(LogEntry e)
        {
            bool m = UiProfile.Mobile;
            float w = ToastW, height = m ? 112f : 164f, visual = m ? 52f : 92f, visualX = m ? 12f : 28f;
            var toast = Toast(height, dark: false);
            float visualY = (height - visual) * 0.5f;
            if (e.Power == SovereignId.Strategist && e.Amount > 0)
            {
                float back = visual * 0.72f;
                for (int i = 0; i < e.Amount; i++)
                {
                    var card = Ui.Image(toast, "Back", Ui.Art("CardBack"), visualX + i * visual * 0.16f,
                        visualY + (visual - back * 1.4f) * 0.5f, back, back * 1.4f);
                    Ui.Centered(card.rectTransform).localRotation = Quaternion.Euler(0f, 0f, (1 - i) * 8f);
                }
            }
            else AvatarRing(toast, e.Power, e.Side, visualX, visualY, visual);

            float textX = visualX + visual + (m ? 12f : 32f), textWidth = w - textX - (m ? 14f : 28f);
            var eyebrow = Ui.Label(toast, Loc.Get("ui.sovereign.kind"), textX, m ? 10f : 18f, textWidth, m ? 16f : 22f);
            eyebrow.fontSize = m ? 12f : 16f;
            AutoSize(Ui.Text(toast, Ui.Initial(Loc.Format("ui.sovereign.foeUsed.title", Loc.Army(e.Side)), 120), Ui.TitleFont,
                m ? 19f : 30f, Ui.InkText, textX, m ? 26f : 42f, textWidth, m ? 26f : 40f), m ? 13f : 20f)
                .textWrappingMode = TextWrappingModes.NoWrap;
            string text = e.Power == SovereignId.Strategist
                ? Loc.PowerName(e.Power) + " · " + Loc.Format(e.Amount == 1 ? "ui.sovereign.foeUsed.card"
                    : "ui.sovereign.foeUsed.cards", Loc.Army(e.Side), e.Amount)
                : Loc.LogLine(e);
            AutoSize(Ui.Text(toast, text, Ui.BodyFont, m ? 13.5f : 19f, Ui.InkText,
                textX, m ? 56f : 88f, textWidth, m ? 48f : 60f), m ? 10.5f : 14f);
        }
    }
}
