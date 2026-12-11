using System.Collections.Generic;
using ArcaneGambit.Rules;
using NUnit.Framework;

namespace ArcaneGambit.Tests
{
    public sealed class CareerTests
    {
        static Coord C(string s) => Coord.Parse(s);

        static Match Empty()
        {
            var m = new Match(1, new List<CardId>(), new List<CardId>(), standardSetup: false);
            m.Get(Side.White).Morale = Match.MaxMorale;
            m.Get(Side.Black).Morale = Match.MaxMorale;
            return m;
        }

        static void Pass(Match m)
        {
            m.CurrentPlayer.MoveMade = true;
            m.EndTurn();
        }

        [TestCase(0, 1)]
        [TestCase(99, 1)]
        [TestCase(100, 2)]
        [TestCase(219, 2)]
        [TestCase(220, 3)]
        [TestCase(11019, 29)]
        [TestCase(11020, 30)]
        [TestCase(12000, 30)]
        public void Level_FollowsTheCurve(long xp, int level)
        {
            Assert.That(Career.Level(xp), Is.EqualTo(level));
        }

        [Test]
        public void Curve_MatchesTheTable()
        {
            Assert.That(Career.RequiredXp(2), Is.EqualTo(100));
            Assert.That(Career.RequiredXp(12), Is.EqualTo(2200));
            Assert.That(Career.RequiredXp(30), Is.EqualTo(11020));
            Assert.That(Career.RequiredXp(30) - Career.RequiredXp(29), Is.EqualTo(660));
        }

        [Test]
        public void Ranks_StartAtTheirLevels()
        {
            Assert.That(Career.RankOf(0), Is.EqualTo(Rank.Soldier));
            Assert.That(Career.RankOf(219), Is.EqualTo(Rank.Soldier));
            Assert.That(Career.RankOf(220), Is.EqualTo(Rank.Corporal));
            Assert.That(Career.RankOf(2260), Is.EqualTo(Rank.Captain));
            Assert.That(Career.RankOf(11020), Is.EqualTo(Rank.WarMarshal));
            Assert.That(Career.RankLevel(Rank.General), Is.EqualTo(25));
            Assert.That(Career.NextRank(Rank.WarMarshal), Is.Null);
        }

        [Test]
        public void LevelProgress_IsZeroAtTheTop()
        {
            Assert.That(Career.LevelProgress(2260), Is.EqualTo((60L, 320L)));
            Assert.That(Career.LevelProgress(12000), Is.EqualTo((0L, 0L)));
        }

        [TestCase(120, 45, 100, 160)]
        [TestCase(120, 20, 100, 140)]
        [TestCase(80, 10, 75, 67)]
        [TestCase(120, 20, 75, 105)]
        [TestCase(120, 40, 75, 120)]
        [TestCase(0, 20, 100, 0)]
        [TestCase(120, 20, 0, 0)]
        public void Calculate_CapsBonusAndAppliesFactorOnce(int baseXp, int bonus, int factor, int expected)
        {
            Assert.That(Career.Calculate(baseXp, bonus, factor), Is.EqualTo(expected));
        }

        [Test]
        public void Award_AbandonedMatchKeepsNoDecorations()
        {
            var award = Career.Award(MatchOutcome.Abandoned, CareerMode.VersusAi,
                new[] { Decoration.TacticalReaction, Decoration.CombinedArms });
            Assert.That(award.Total, Is.EqualTo(0));
            Assert.That(award.Decorations, Is.Empty);
        }

        [Test]
        public void Award_PracticeEarnsNothing()
        {
            Assert.That(Career.Award(MatchOutcome.Victory, CareerMode.Practice, new Decoration[0]).Total, Is.EqualTo(0));
        }

        [Test]
        public void Award_ShowsRawAndCappedBonus()
        {
            var award = Career.Award(MatchOutcome.Victory, CareerMode.PublicMatch, Career.Decorations);
            Assert.That(award.RawBonusXp, Is.EqualTo(55));
            Assert.That(award.AppliedBonusXp, Is.EqualTo(40));
            Assert.That(award.Total, Is.EqualTo(160));
        }

        [Test]
        public void Award_UnfinishedMatchIsAbandoned()
        {
            var award = Career.Award(Empty(), Side.White, CareerMode.VersusAi);
            Assert.That(award.Outcome, Is.EqualTo(MatchOutcome.Abandoned));
            Assert.That(award.Total, Is.EqualTo(0));
        }

        [Test]
        public void ReactionThatSavesAUnit_IsTacticalReaction_Once()
        {
            var m = Empty();
            var cavalry = m.Place(Side.White, UnitType.Cavalry, C("f3"));
            m.Place(Side.Black, UnitType.Infantry, C("e5"));
            m.Get(Side.Black).Hand.Add(CardId.RaiseShields);
            m.Get(Side.Black).Hand.Add(CardId.RaiseShields);

            m.DeclareCapture(cavalry, C("e5"));
            m.React(CardId.RaiseShields);
            m.DeclareCapture(cavalry, C("e5"));
            m.React(CardId.RaiseShields);

            Assert.That(Career.Earned(m, Side.Black), Is.EqualTo(new[] { Decoration.TacticalReaction }));
            Assert.That(Career.Earned(m, Side.White), Is.Empty);
        }

        [Test]
        public void GuardedSovereign_IsSovereignGuardOnly()
        {
            var m = Empty();
            var cavalry = m.Place(Side.White, UnitType.Cavalry, C("f6"));
            m.Place(Side.Black, UnitType.Sovereign, C("g8"));
            m.Place(Side.Black, UnitType.Infantry, C("f8"));
            m.Get(Side.Black).Hand.Add(CardId.SovereignsGuard);

            m.DeclareCapture(cavalry, C("g8"));
            m.React(CardId.SovereignsGuard);

            Assert.That(Career.Earned(m, Side.Black), Is.EqualTo(new[] { Decoration.SovereignGuard }));
        }

        [Test]
        public void ProtectionThatStopsACapture_IsNotATacticalReaction()
        {
            var m = Empty();
            var engineers = m.Place(Side.White, UnitType.SiegeEngineers, C("d4"));
            m.Place(Side.Black, UnitType.SiegeEngineers, C("d5")).Protection = 1;

            m.DeclareCapture(engineers, C("d5"));

            Assert.That(Career.Earned(m, Side.Black), Is.Empty);
        }

        [Test]
        public void CapturesByTwoClasses_AreCombinedArms()
        {
            var m = Empty();
            var cavalry = m.Place(Side.White, UnitType.Cavalry, C("f3"));
            var infantry = m.Place(Side.White, UnitType.Infantry, C("d4"));
            m.Place(Side.Black, UnitType.Infantry, C("e5"));
            m.Place(Side.Black, UnitType.Infantry, C("c5"));

            m.DeclareCapture(cavalry, C("e5"));
            Assert.That(Career.Earned(m, Side.White), Is.Empty, "one class is not enough");
            Pass(m);
            Pass(m);
            m.DeclareCapture(infantry, C("c5"));

            Assert.That(Career.Earned(m, Side.White), Is.EqualTo(new[] { Decoration.CombinedArms }));
        }

        [Test]
        public void CaptureByARecruit_IsReinforcement()
        {
            var m = Empty();
            Assert.That(m.Recruit(UnitType.Cavalry, C("b1")), Is.True);
            var cavalry = m.At(C("b1"));
            m.Place(Side.Black, UnitType.Infantry, C("c3"));
            Pass(m);
            Pass(m);

            Assert.That(m.DeclareCapture(cavalry, C("c3")), Is.True);

            Assert.That(Career.Earned(m, Side.White), Is.EqualTo(new[] { Decoration.Reinforcement }));
        }

        [Test]
        public void VictoryAfterAFiveMaterialDeficit_IsComeback()
        {
            var m = Empty();
            var cavalry = m.Place(Side.White, UnitType.Cavalry, C("f6"));
            m.Place(Side.Black, UnitType.Sovereign, C("g8"));
            m.Place(Side.Black, UnitType.Marshal, C("a8"));
            m.Place(Side.Black, UnitType.SiegeEngineers, C("b8"));
            Pass(m);
            Pass(m);

            m.DeclareCapture(cavalry, C("g8"));

            Assert.That(m.Winner, Is.EqualTo(Side.White));
            Assert.That(m.Get(Side.White).WorstDeficit, Is.EqualTo(6));
            Assert.That(Career.Earned(m, Side.White), Does.Contain(Decoration.Comeback));
            var award = Career.Award(m, Side.White, CareerMode.VersusAi);
            Assert.That(award.Outcome, Is.EqualTo(MatchOutcome.Victory));
            Assert.That(award.Total, Is.EqualTo((120 + 15) * 75 / 100));
            Assert.That(Career.Award(m, Side.Black, CareerMode.VersusAi).Total, Is.EqualTo(60));
        }
    }
}
