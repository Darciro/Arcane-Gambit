using System.Collections.Generic;
using ArcaneGambit.Rules;
using NUnit.Framework;

namespace ArcaneGambit.Tests
{
    public sealed class SovereignTests
    {
        static Coord C(string s) => Coord.Parse(s);

        static Match Empty(SovereignId white = SovereignId.None, SovereignId black = SovereignId.None)
        {
            var m = new Match(1, new List<CardId>(), new List<CardId>(), false, white, black);
            m.Get(Side.White).Morale = Match.MaxMorale;
            m.Get(Side.Black).Morale = Match.MaxMorale;
            return m;
        }

        static void Pass(Match m)
        {
            m.CurrentPlayer.MoveMade = true;
            m.EndTurn();
        }

        static LogEntry Last(Match m, LogKind kind)
        {
            for (int i = m.Log.Count - 1; i >= 0; i--)
                if (m.Log[i].Kind == kind) return m.Log[i];
            return null;
        }

        [Test]
        public void BothSides_MayPickTheSamePower_AndTheCloneKeepsIt()
        {
            var m = new Match(3, CardCatalog.Vanguard(), CardCatalog.Bastion(), true, SovereignId.Guardian, SovereignId.Guardian);
            Assert.That(m.Get(Side.White).Sovereign, Is.EqualTo(SovereignId.Guardian));
            Assert.That(m.Get(Side.Black).Sovereign, Is.EqualTo(SovereignId.Guardian));
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.Ready));
            Assert.That(m.SovereignState(Side.Black), Is.EqualTo(SovereignStatus.NotYourTurn));

            var copy = m.Clone();
            Assert.That(copy.Get(Side.Black).Sovereign, Is.EqualTo(SovereignId.Guardian));
            Assert.That(Lockstep.Fingerprint(copy), Is.EqualTo(Lockstep.Fingerprint(m)));
        }

        [Test]
        public void Catalog_OffersOnlyTheMvp_AndKeysRoundTrip()
        {
            Assert.That(SovereignCatalog.Selectable,
                Is.EquivalentTo(new[] { SovereignId.Conqueror, SovereignId.Guardian, SovereignId.Strategist }));
            Assert.That(SovereignCatalog.IsSelectable(SovereignId.Arcane), Is.False);
            Assert.That(SovereignCatalog.IsSelectable(SovereignId.None), Is.False);
            foreach (var id in SovereignCatalog.All)
                Assert.That(SovereignCatalog.Parse(SovereignCatalog.Key(id)), Is.EqualTo(id));
            Assert.That(SovereignCatalog.Parse("bogus"), Is.EqualTo(SovereignId.None));
            for (int seed = 0; seed < 50; seed++)
                Assert.That(SovereignCatalog.IsSelectable(SovereignCatalog.PickForAi(seed)), Is.True);
        }

        [Test]
        public void LegacyMatch_HasNoPower()
        {
            var m = Empty();
            m.Place(Side.White, UnitType.Infantry, C("d3"));
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.NoPower));
            Assert.That(m.UseSovereign(), Is.False);
        }

        [Test]
        public void Power_OutsideOwnManeuvers_IsRefusedWithoutChange()
        {
            var m = Empty(SovereignId.Diplomat, SovereignId.Diplomat);
            m.Get(Side.Black).Morale = 3;
            int before = Lockstep.Fingerprint(m);
            Assert.That(Command.Sovereign().Apply(m, Side.Black), Is.False);
            Assert.That(Lockstep.Fingerprint(m), Is.EqualTo(before));

            var p = m.CurrentPlayer;
            p.Deck.AddRange(new[] { CardId.RaiseShields, CardId.ForcedMarch, CardId.CrossbowVolley });
            p.Hand.Add(CardId.SeersOmen);
            Assert.That(m.PlayCard(CardId.SeersOmen, new Coord[0]), Is.True);
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.WrongPhase));
            Assert.That(m.UseSovereign(), Is.False);
            m.ChooseForesight(0);

            m.Resign(Side.White);
            Assert.That(m.SovereignState(Side.Black), Is.EqualTo(SovereignStatus.WrongPhase));
            Assert.That(m.UseSovereign(), Is.False);
        }

        [Test]
        public void Power_IsOncePerMatch()
        {
            var m = Empty(SovereignId.Diplomat);
            m.CurrentPlayer.Morale = 2;
            Assert.That(Command.Sovereign().Apply(m, Side.White), Is.True);
            Assert.That(Command.Sovereign().Apply(m, Side.White), Is.False, "duplicate command");
            Pass(m);
            Pass(m);
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.Used));
            Assert.That(m.UseSovereign(), Is.False);
        }

        [Test]
        public void Conqueror_AfterTheTurnsMove_MovesAgainWithoutCapturing()
        {
            var m = Empty(SovereignId.Conqueror);
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d3"));
            m.Place(Side.Black, UnitType.Infantry, C("e5"));
            var p = m.CurrentPlayer;

            Assert.That(m.Move(infantry, C("d4")), Is.True);
            Assert.That(m.MoveTargets(infantry), Is.Empty);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(p.SovereignMoves, Is.EqualTo(1));
            Assert.That(p.SovereignUsed, Is.True);
            Assert.That(p.Morale, Is.EqualTo(Match.MaxMorale));
            Assert.That(p.BannerUsed, Is.False);
            Assert.That(m.CaptureTargets(infantry), Is.Empty, "the Sovereign's move never captures");
            Assert.That(m.Move(infantry, C("d5")), Is.True, "even the unit that already moved");
            Assert.That(p.SovereignMoves, Is.EqualTo(0));
            Assert.That(m.MoveTargets(infantry), Is.Empty);
            Assert.That(Last(m, LogKind.SovereignPower).Power, Is.EqualTo(SovereignId.Conqueror));
        }

        [Test]
        public void Conqueror_BeforeTheTurnsMove_RecruitsWithIt_AndTheTurnStillCaptures()
        {
            var m = Empty(SovereignId.Conqueror);
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d4"));
            m.Place(Side.Black, UnitType.Infantry, C("e5"));
            var p = m.CurrentPlayer;

            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.MustMove, Is.True, "the turn's own move is still due");
            Assert.That(m.Recruit(UnitType.Infantry, C("a1")), Is.True);
            Assert.That(p.Morale, Is.EqualTo(Match.MaxMorale - Match.Cost(UnitType.Infantry)));
            Assert.That(p.SovereignMoves, Is.EqualTo(0));
            Assert.That(p.MoveMade, Is.False);
            Assert.That(m.EndTurn(), Is.False);
            Assert.That(m.CaptureTargets(infantry), Does.Contain(C("e5")));
        }

        [Test]
        public void Conqueror_And_ForcedMarch_KeepSeparateCounters()
        {
            var m = Empty(SovereignId.Conqueror);
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d2"));
            var p = m.CurrentPlayer;
            p.Hand.Add(CardId.ForcedMarch);

            Assert.That(m.Move(infantry, C("d3")), Is.True);
            Assert.That(m.PlayCard(CardId.ForcedMarch, new Coord[0]), Is.True);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(p.ExtraMoves, Is.EqualTo(1));
            Assert.That(p.SovereignMoves, Is.EqualTo(1));

            Assert.That(m.Move(infantry, C("d4")), Is.True);
            Assert.That(p.ExtraMoves, Is.EqualTo(0), "Forced March goes first");
            Assert.That(p.SovereignMoves, Is.EqualTo(1));
            Assert.That(m.Move(infantry, C("d5")), Is.True);
            Assert.That(p.SovereignMoves, Is.EqualTo(0));
        }

        [Test]
        public void Conqueror_IsNotSuspendedByBlizzard()
        {
            var m = Empty(SovereignId.Conqueror);
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d2"));
            m.CurrentPlayer.Hand.Add(CardId.Blizzard);
            Assert.That(m.PlayCard(CardId.Blizzard, new Coord[0]), Is.True);
            Pass(m);
            Pass(m);

            Assert.That(m.Move(infantry, C("d3")), Is.True);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.Move(infantry, C("d4")), Is.True);
        }

        [Test]
        public void Conqueror_Leftover_ExpiresWithTheTurn()
        {
            var m = Empty(SovereignId.Conqueror);
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d2"));
            Assert.That(m.Move(infantry, C("d3")), Is.True);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.CanEndTurn, Is.True, "an unspent Sovereign move never holds the turn");
            Assert.That(m.EndTurn(), Is.True);
            Assert.That(m.Get(Side.White).SovereignMoves, Is.EqualTo(0));
            Pass(m);
            Assert.That(m.Get(Side.White).SovereignMoves, Is.EqualTo(0));
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.Used));
            Assert.That(m.Move(infantry, C("d4")), Is.True);
            Assert.That(m.MoveTargets(infantry), Is.Empty, "only the turn's own move this time");
        }

        [Test]
        public void Conqueror_WithNothingToMoveOrRecruit_IsUnavailable()
        {
            var m = Empty(SovereignId.Conqueror);
            m.CurrentPlayer.Morale = 0;
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.NoTarget));
            Assert.That(m.UseSovereign(), Is.False);
            Assert.That(m.CurrentPlayer.SovereignUsed, Is.False);
        }

        [Test]
        public void Guardian_ProtectsOnlyAdjacentInfantry_DiagonalsIncluded()
        {
            var m = Empty(SovereignId.Guardian);
            m.Place(Side.White, UnitType.Sovereign, C("e1"));
            var diagonal = m.Place(Side.White, UnitType.Infantry, C("d2"));
            m.Place(Side.White, UnitType.Infantry, C("e3"));
            m.Place(Side.White, UnitType.Cavalry, C("f1"));
            m.Place(Side.Black, UnitType.Infantry, C("e2"));
            var p = m.CurrentPlayer;

            Assert.That(m.GuardTargets(Side.White), Is.EqualTo(new[] { diagonal }));
            foreach (var square in new[] { "e3", "f1", "e2", "e1", "h8" })
                Assert.That(m.UseSovereign(C(square)), Is.False, square);
            Assert.That(m.UseSovereign(), Is.False, "the Guardian needs a target");
            Assert.That(p.SovereignUsed, Is.False);

            Assert.That(m.UseSovereign(C("d2")), Is.True);
            Assert.That(diagonal.Protection, Is.EqualTo(1));
            Assert.That(diagonal.RangedProtection, Is.EqualTo(0));
            Assert.That(p.MoveMade, Is.False);
            Assert.That(p.Morale, Is.EqualTo(Match.MaxMorale));
            var entry = Last(m, LogKind.SovereignPower);
            Assert.That(entry.To, Is.EqualTo(C("d2")));
            Assert.That(entry.Power, Is.EqualTo(SovereignId.Guardian));
        }

        [Test]
        public void Guardian_NeedsAnUnprotectedTarget_ButARecruitWillDo()
        {
            var m = Empty(SovereignId.Guardian);
            m.Place(Side.White, UnitType.Sovereign, C("e1"));
            var guarded = m.Place(Side.White, UnitType.Infantry, C("d2"));
            guarded.Protection = 1;
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.NoTarget));

            Assert.That(m.Recruit(UnitType.Infantry, C("f1")), Is.True);
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.Ready));
            Assert.That(m.UseSovereign(C("f1")), Is.True);
            Assert.That(m.At(C("f1")).Protection, Is.EqualTo(1));
        }

        [Test]
        public void Guardian_Protection_BlocksOneCapture_LikeTheShield()
        {
            var m = Empty(SovereignId.Guardian);
            m.Place(Side.White, UnitType.Sovereign, C("e1"));
            var guarded = m.Place(Side.White, UnitType.Infantry, C("d2"));
            var attacker = m.Place(Side.Black, UnitType.Infantry, C("e3"));
            Assert.That(m.UseSovereign(C("d2")), Is.True);
            Pass(m);

            Assert.That(m.DeclareCapture(attacker, C("d2")), Is.True);
            Assert.That(guarded.Protection, Is.EqualTo(0));
            Assert.That(m.At(C("d2")), Is.SameAs(guarded));
        }

        [Test]
        public void Strategist_WithAnEmptyDeck_IsUnavailable()
        {
            var m = Empty(SovereignId.Strategist);
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.EmptyDeck));
            Assert.That(m.UseSovereign(), Is.False);
        }

        [Test]
        public void Strategist_WithOneCard_DrawsIt()
        {
            var m = Empty(SovereignId.Strategist);
            var p = m.CurrentPlayer;
            p.Deck.Add(CardId.ForcedMarch);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.Phase, Is.EqualTo(Phase.Maneuvers));
            Assert.That(p.Hand, Does.Contain(CardId.ForcedMarch));
            Assert.That(p.Deck, Is.Empty);
            Assert.That(Last(m, LogKind.ForesightDrawn).Flag, Is.True);
        }

        [Test]
        public void Strategist_LooksAtThree_DrawsOne_RestToTheBottomInOrder()
        {
            var m = Empty(SovereignId.Strategist);
            var p = m.CurrentPlayer;
            p.Deck.AddRange(new[] { CardId.RaiseShields, CardId.WarHammer, CardId.ForcedMarch, CardId.Fog });

            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.Phase, Is.EqualTo(Phase.Foresight));
            Assert.That(m.ForesightBySovereign, Is.True);
            Assert.That(m.ForesightOptions, Is.EqualTo(new[] { CardId.Fog, CardId.ForcedMarch, CardId.WarHammer }));
            Assert.That(Last(m, LogKind.SovereignPower).Amount, Is.EqualTo(3));
            Assert.That(m.CurrentPlayer.SovereignUsed, Is.True, "spent before the cards are seen");

            int before = Lockstep.Fingerprint(m);
            Assert.That(m.ChooseForesight(3), Is.False);
            Assert.That(Lockstep.Fingerprint(m), Is.EqualTo(before));
            Assert.That(m.UseSovereign(), Is.False);
            Assert.That(m.Clone().ForesightBySovereign, Is.True);

            Assert.That(m.ChooseForesight(0), Is.True);
            Assert.That(p.Hand, Is.EqualTo(new[] { CardId.Fog }));
            Assert.That(p.Deck, Is.EqualTo(new[] { CardId.WarHammer, CardId.ForcedMarch, CardId.RaiseShields }));
            Assert.That(m.Phase, Is.EqualTo(Phase.Maneuvers));
            Assert.That(m.ForesightBySovereign, Is.False);
            var drawn = Last(m, LogKind.ForesightDrawn);
            Assert.That(drawn.Flag, Is.True);
        }

        [Test]
        public void Strategist_TwoCards_AndDuplicates()
        {
            var m = Empty(SovereignId.Strategist);
            var p = m.CurrentPlayer;
            p.Deck.AddRange(new[] { CardId.Fog, CardId.Fog });
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.ForesightOptions.Count, Is.EqualTo(2));
            Assert.That(m.ChooseForesight(1), Is.True);
            Assert.That(p.Hand, Is.EqualTo(new[] { CardId.Fog }));
            Assert.That(p.Deck, Is.EqualTo(new[] { CardId.Fog }));
        }

        [Test]
        public void CardForesight_IsUnchanged_AfterThePowerWasUsed()
        {
            var m = Empty(SovereignId.Strategist);
            var p = m.CurrentPlayer;
            p.Deck.AddRange(new[] { CardId.RaiseShields, CardId.WarHammer, CardId.ForcedMarch, CardId.Fog, CardId.Mud });
            Assert.That(m.UseSovereign(), Is.True);
            m.ChooseForesight(0);
            p.Hand.Add(CardId.SeersOmen);
            Assert.That(m.PlayCard(CardId.SeersOmen, new Coord[0]), Is.True);
            Assert.That(m.ForesightBySovereign, Is.False);
            Assert.That(m.ForesightCard, Is.EqualTo(CardId.SeersOmen));
            Assert.That(m.ChooseForesight(0), Is.True);
            Assert.That(Last(m, LogKind.ForesightDrawn).Card, Is.EqualTo(CardId.SeersOmen));
        }

        [Test]
        public void Arcane_RemovesOneMarker_NeverTheLightning()
        {
            var m = Empty(SovereignId.Arcane);
            m.Place(Side.White, UnitType.Infantry, C("d3"));
            m.CurrentPlayer.Hand.Add(CardId.AntiCavalryStakes);
            Assert.That(m.PlayCard(CardId.AntiCavalryStakes, new[] { C("c4"), C("e4") }), Is.True);

            Assert.That(m.DispelMarkers(), Has.Count.EqualTo(2));
            Assert.That(m.UseSovereign(C("c4"), MarkerKind.Palisade), Is.False, "wrong kind");
            Assert.That(m.UseSovereign(C("d4"), MarkerKind.Stakes), Is.False, "nothing there");
            Assert.That(m.UseSovereign(C("c4")), Is.False);
            Assert.That(m.UseSovereign(C("c4"), MarkerKind.Stakes), Is.True);
            Assert.That(m.HasMarker(C("c4"), MarkerKind.Stakes), Is.False);
            Assert.That(m.HasMarker(C("e4"), MarkerKind.Stakes), Is.True);
            var entry = Last(m, LogKind.SovereignPower);
            Assert.That(entry.Flag, Is.True);
            Assert.That(entry.Amount, Is.EqualTo((int)MarkerKind.Stakes));
        }

        [Test]
        public void Arcane_DispelsTheStorm_AndItsLightning()
        {
            var m = Empty(SovereignId.Arcane);
            m.CurrentPlayer.Hand.AddRange(new[] { CardId.LightningStorm, CardId.Fog });
            Assert.That(m.PlayCard(CardId.LightningStorm, new Coord[0]), Is.True);
            m.CurrentPlayer.Morale = Match.MaxMorale;
            Assert.That(m.PlayCard(CardId.Fog, new Coord[0]), Is.True);
            Pass(m);
            Pass(m);
            Marker mark = null;
            foreach (var marker in m.Markers) if (marker.Kind == MarkerKind.Lightning) mark = marker;
            Assert.That(mark, Is.Not.Null);
            Assert.That(m.UseSovereign(mark.Pos, MarkerKind.Lightning), Is.False);
            Assert.That(m.UseSovereign(condition: CardId.Mud), Is.False, "not in play");

            Assert.That(m.UseSovereign(condition: CardId.LightningStorm), Is.True);
            Assert.That(m.Conditions, Is.EqualTo(new[] { CardId.Fog }));
            Assert.That(m.HasMarker(mark.Pos, MarkerKind.Lightning), Is.False);
            Assert.That(Last(m, LogKind.WeatherCleared).Card, Is.EqualTo(CardId.LightningStorm));
        }

        [TestCase(0, 2)]
        [TestCase(6, 8)]
        [TestCase(7, 8)]
        public void Diplomat_GainsUpToTheCap(int morale, int after)
        {
            var m = Empty(SovereignId.Diplomat);
            m.CurrentPlayer.Morale = morale;
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(m.CurrentPlayer.Morale, Is.EqualTo(after));
            Assert.That(Last(m, LogKind.SovereignPower).Amount, Is.EqualTo(after - morale));
        }

        [Test]
        public void Diplomat_AtTheCap_IsUnavailable()
        {
            var m = Empty(SovereignId.Diplomat);
            Assert.That(m.SovereignState(Side.White), Is.EqualTo(SovereignStatus.MoraleFull));
            Assert.That(m.UseSovereign(), Is.False);
        }

        [Test]
        public void CloneAndFingerprint_FollowThePower()
        {
            var m = Empty(SovereignId.Conqueror);
            m.Place(Side.White, UnitType.Infantry, C("d2"));
            var copy = m.Clone();
            int before = Lockstep.Fingerprint(m);
            Assert.That(m.UseSovereign(), Is.True);
            Assert.That(Lockstep.Fingerprint(m), Is.Not.EqualTo(before));
            Assert.That(copy.Get(Side.White).SovereignUsed, Is.False);
            Assert.That(Lockstep.Fingerprint(copy), Is.EqualTo(before));
            Assert.That(m.Clone().Get(Side.White).SovereignMoves, Is.EqualTo(1));
        }

        [Test]
        public void SovereignCaptured_EndsTheMatch_WhateverThePower()
        {
            var m = Empty(SovereignId.Guardian, SovereignId.Strategist);
            var attacker = m.Place(Side.White, UnitType.Infantry, C("d7"));
            m.Place(Side.Black, UnitType.Sovereign, C("e8"));
            m.Place(Side.White, UnitType.Sovereign, C("e1"));
            Assert.That(m.DeclareCapture(attacker, C("e8")), Is.True);
            if (m.Phase == Phase.Reaction) m.React(null);
            Assert.That(m.Winner, Is.EqualTo(Side.White));
            Assert.That(Command.Sovereign().Apply(m, Side.Black), Is.False);
        }
    }
}
