using System.Collections.Generic;
using ArcaneGambit.Rules;
using NUnit.Framework;

namespace ArcaneGambit.Tests
{
    public sealed class DeckRulesTests
    {
        [Test]
        public void Presets_AreValidDecks()
        {
            Assert.That(DeckRules.IsValid(CardCatalog.Vanguard()), Is.True);
            Assert.That(DeckRules.IsValid(CardCatalog.Bastion()), Is.True);
        }

        [Test]
        public void Collection_HoldsEveryCardOnce_GroupedByKind()
        {
            var all = DeckRules.Collection;
            Assert.That(all.Count, Is.EqualTo(58));
            Assert.That(new HashSet<CardId>(all).Count, Is.EqualTo(58));
            for (int i = 1; i < all.Count; i++)
                Assert.That(CardCatalog.Get(all[i - 1]).Kind, Is.LessThanOrEqualTo(CardCatalog.Get(all[i]).Kind));
            Assert.That(all[0], Is.EqualTo(CardId.RaiseShields));
        }

        [Test]
        public void Add_StopsAtTwoCopies()
        {
            var counts = new Dictionary<CardId, int>();
            Assert.That(DeckRules.Add(counts, CardId.Fireball), Is.EqualTo(DeckAdd.Added));
            Assert.That(DeckRules.Add(counts, CardId.Fireball), Is.EqualTo(DeckAdd.Added));
            Assert.That(DeckRules.Add(counts, CardId.Fireball), Is.EqualTo(DeckAdd.CopyLimit));
            Assert.That(counts[CardId.Fireball], Is.EqualTo(2));
        }

        [Test]
        public void Add_StopsAtThirtyTwoCards()
        {
            var counts = new Dictionary<CardId, int>();
            foreach (var id in DeckRules.Collection)
            {
                if (DeckRules.Total(counts) >= DeckRules.MaxCards) break;
                counts[id] = 2;
            }
            Assert.That(DeckRules.Total(counts), Is.EqualTo(DeckRules.MaxCards));
            Assert.That(DeckRules.Add(counts, CardId.Downpour), Is.EqualTo(DeckAdd.Full));
            Assert.That(DeckRules.IsReady(DeckRules.Total(counts)), Is.True);
        }

        [Test]
        public void Remove_DropsTheEntryWithTheLastCopy()
        {
            var counts = new Dictionary<CardId, int> { [CardId.Mud] = 1 };
            Assert.That(DeckRules.Remove(counts, CardId.Mud), Is.True);
            Assert.That(counts.ContainsKey(CardId.Mud), Is.False);
            Assert.That(DeckRules.Remove(counts, CardId.Mud), Is.False);
        }

        [Test]
        public void Fill_FromEmpty_BalancesTheKinds()
        {
            var counts = new Dictionary<CardId, int>();
            Assert.That(DeckRules.Fill(counts), Is.EqualTo(DeckRules.MinCards));
            var perKind = new Dictionary<CardKind, int>();
            foreach (var pair in counts)
            {
                var kind = CardCatalog.Get(pair.Key).Kind;
                perKind[kind] = (perKind.TryGetValue(kind, out int n) ? n : 0) + pair.Value;
            }
            Assert.That(perKind[CardKind.Reaction], Is.EqualTo(6));
            Assert.That(perKind[CardKind.Equipment], Is.EqualTo(4));
            Assert.That(perKind[CardKind.Tactic], Is.EqualTo(6));
            Assert.That(perKind[CardKind.Supply], Is.EqualTo(3));
            Assert.That(perKind[CardKind.Fortification], Is.EqualTo(2));
            Assert.That(perKind[CardKind.Arcane], Is.EqualTo(2));
            Assert.That(perKind[CardKind.Condition], Is.EqualTo(1));
            Assert.That(DeckRules.IsValid(DeckRules.Expand(counts)), Is.True);
        }

        [Test]
        public void Fill_KeepsWhatIsThere_AndLeavesAReadyDeckAlone()
        {
            var counts = DeckRules.Count(CardCatalog.Vanguard());
            Assert.That(DeckRules.Fill(counts), Is.EqualTo(0));

            var partial = new Dictionary<CardId, int> { [CardId.Fireball] = 2, [CardId.Gale] = 1 };
            DeckRules.Fill(partial);
            Assert.That(DeckRules.Total(partial), Is.EqualTo(DeckRules.MinCards));
            Assert.That(partial[CardId.Fireball], Is.EqualTo(2));
            Assert.That(partial[CardId.Gale], Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void IsValid_RejectsShortLongAndTripledDecks()
        {
            var deck = CardCatalog.Vanguard();
            deck.RemoveAt(0);
            Assert.That(DeckRules.IsValid(deck), Is.False);

            var tripled = CardCatalog.Vanguard();
            tripled.Add(CardId.RaiseShields);
            Assert.That(DeckRules.IsValid(tripled), Is.False);
        }
    }
}
