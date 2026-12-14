using System.Collections.Generic;

namespace ArcaneGambit.Rules
{
    /// <summary>The enum name is also the illustration name (Resources/Art/Card_{Id}) and the localization key.</summary>
    public enum CardId
    {
        RaiseShields, OrganizedRetreat, BracedSpears, SovereignsGuard,
        ReinforcedShield, ReinforcedArmor, WarHammer,
        ExtraRations, ForcedMarch, CrossbowVolley, ImprovisedPalisade,
        SeersOmen,
        CloseRanks, Countercharge, SmokeScreen, HeroicInterposition,
        CampaignHorseshoes, CrossbowPavise, MarshalsBanner, JoustingLance,
        CavalryFeint, CoordinatedAdvance, SiegeOrder, LineSwap,
        ScoutsAhead, SupplyWagon,
        AntiCavalryStakes, ShallowDitch,
        Fireball, DawnPrayer, VigilSeal, OracleEcho,
        Blizzard, Gale, LightningStorm, Fog, Mud, MoonlessNight,
        // v0.4 additions; appended because online play sends cards by enum value.
        DisperseRanks, WarAlarm,
        PiercingBolts, WickerShield,
        FlankManeuver, MountedPatrol, FrontalShot, FieldRam, RoyalEscort, ColumnMarch, AdvanceSignal, FrontalAssault,
        SpoilsOfWar, ResourceRedistribution, RoyalMessenger, BorderReinforcement, RecoverArms,
        Campfire,
        TranspositionRitual,
        Downpour,
    }

    public enum CardKind { Reaction, Equipment, Tactic, Supply, Fortification, Arcane, Condition }

    public enum PieceLink { None, Or, And, Versus }

    /// <summary>The pieces printed beside a card's type line. With Versus, the second piece is the enemy's.</summary>
    public readonly struct PieceRequirement
    {
        public readonly UnitType First, Second;
        public readonly PieceLink Link;
        public readonly bool Enemy;

        public PieceRequirement(UnitType first, PieceLink link, UnitType second, bool enemy)
        {
            First = first; Link = link; Second = second; Enemy = enemy;
        }

        public bool IsEnemy(int index) => Enemy || (index == 1 && Link == PieceLink.Versus);
    }

    public sealed class CardInfo
    {
        readonly bool _reaction;

        public CardId Id { get; }
        public CardKind Kind { get; }
        public int Cost { get; }
        public int MinCost { get; }
        public bool CostUndefined { get; }
        public bool IsRitual { get; }
        public PieceRequirement? Pieces { get; private set; }

        public bool IsReaction => Kind == CardKind.Reaction || _reaction;
        public bool IsWeather => Kind == CardKind.Condition;

        public CardInfo(CardId id, CardKind kind, int cost, bool reaction = false, int? minCost = null,
            bool costUndefined = false, bool ritual = false)
        {
            Id = id; Kind = kind; Cost = cost; _reaction = reaction;
            MinCost = minCost ?? cost; CostUndefined = costUndefined; IsRitual = ritual;
        }

        internal CardInfo Needs(UnitType first, PieceLink link = PieceLink.None, UnitType second = default)
        {
            Pieces = new PieceRequirement(first, link, second, false);
            return this;
        }

        internal CardInfo Targets(UnitType first, PieceLink link = PieceLink.None, UnitType second = default)
        {
            Pieces = new PieceRequirement(first, link, second, true);
            return this;
        }
    }

    public static class CardCatalog
    {
        static readonly Dictionary<CardId, CardInfo> s_cards = new Dictionary<CardId, CardInfo>();

        static CardCatalog()
        {
            Add(CardId.RaiseShields, CardKind.Reaction, 1).Needs(UnitType.Infantry);
            Add(CardId.OrganizedRetreat, CardKind.Reaction, 2);
            Add(CardId.BracedSpears, CardKind.Reaction, 1, minCost: 0)
                .Needs(UnitType.Infantry, PieceLink.Versus, UnitType.Cavalry);
            Add(CardId.SovereignsGuard, CardKind.Reaction, 2).Needs(UnitType.Infantry, PieceLink.And, UnitType.Sovereign);
            Add(CardId.CloseRanks, CardKind.Reaction, 1).Needs(UnitType.Infantry);
            Add(CardId.Countercharge, CardKind.Reaction, 2).Needs(UnitType.Cavalry);
            Add(CardId.SmokeScreen, CardKind.Reaction, 2);
            Add(CardId.HeroicInterposition, CardKind.Reaction, 2).Needs(UnitType.Infantry);
            Add(CardId.DisperseRanks, CardKind.Reaction, 1).Needs(UnitType.Infantry);
            Add(CardId.WarAlarm, CardKind.Reaction, 1);
            Add(CardId.ReinforcedShield, CardKind.Equipment, 2);
            Add(CardId.ReinforcedArmor, CardKind.Equipment, 2).Needs(UnitType.SiegeEngineers);
            Add(CardId.WarHammer, CardKind.Equipment, 2).Needs(UnitType.Cavalry, PieceLink.Or, UnitType.Marshal);
            Add(CardId.CampaignHorseshoes, CardKind.Equipment, 1).Needs(UnitType.Cavalry);
            Add(CardId.CrossbowPavise, CardKind.Equipment, 2).Needs(UnitType.Crossbowmen);
            Add(CardId.MarshalsBanner, CardKind.Equipment, 2).Needs(UnitType.Marshal, PieceLink.And, UnitType.Infantry);
            Add(CardId.JoustingLance, CardKind.Equipment, 2).Needs(UnitType.Cavalry);
            Add(CardId.PiercingBolts, CardKind.Equipment, 2).Needs(UnitType.Crossbowmen);
            Add(CardId.WickerShield, CardKind.Equipment, 1).Needs(UnitType.Infantry);
            Add(CardId.ForcedMarch, CardKind.Tactic, 2);
            Add(CardId.CrossbowVolley, CardKind.Tactic, 2).Needs(UnitType.Crossbowmen);
            Add(CardId.CavalryFeint, CardKind.Tactic, 2).Needs(UnitType.Cavalry);
            Add(CardId.CoordinatedAdvance, CardKind.Tactic, 2).Needs(UnitType.Infantry);
            Add(CardId.SiegeOrder, CardKind.Tactic, 2).Needs(UnitType.SiegeEngineers);
            Add(CardId.LineSwap, CardKind.Tactic, 1).Needs(UnitType.Infantry);
            Add(CardId.FlankManeuver, CardKind.Tactic, 1).Needs(UnitType.Infantry);
            Add(CardId.MountedPatrol, CardKind.Tactic, 1).Needs(UnitType.Cavalry);
            Add(CardId.FrontalShot, CardKind.Tactic, 2).Needs(UnitType.Crossbowmen);
            Add(CardId.FieldRam, CardKind.Tactic, 2).Needs(UnitType.SiegeEngineers);
            Add(CardId.RoyalEscort, CardKind.Tactic, 2).Needs(UnitType.Sovereign, PieceLink.And, UnitType.Infantry);
            Add(CardId.ColumnMarch, CardKind.Tactic, 1).Needs(UnitType.Infantry);
            Add(CardId.AdvanceSignal, CardKind.Tactic, 1).Needs(UnitType.Infantry);
            Add(CardId.FrontalAssault, CardKind.Tactic, 2).Needs(UnitType.Infantry);
            Add(CardId.ExtraRations, CardKind.Supply, 1);
            Add(CardId.ScoutsAhead, CardKind.Supply, 1);
            Add(CardId.SupplyWagon, CardKind.Supply, 1);
            Add(CardId.SpoilsOfWar, CardKind.Supply, 1);
            Add(CardId.ResourceRedistribution, CardKind.Supply, 1);
            Add(CardId.RoyalMessenger, CardKind.Supply, 2);
            Add(CardId.BorderReinforcement, CardKind.Supply, 1).Needs(UnitType.Infantry);
            Add(CardId.RecoverArms, CardKind.Supply, 2);
            Add(CardId.ImprovisedPalisade, CardKind.Fortification, 2)
                .Needs(UnitType.Infantry, PieceLink.Or, UnitType.SiegeEngineers);
            Add(CardId.AntiCavalryStakes, CardKind.Fortification, 2)
                .Needs(UnitType.Infantry, PieceLink.Versus, UnitType.Cavalry);
            Add(CardId.ShallowDitch, CardKind.Fortification, 2).Needs(UnitType.SiegeEngineers);
            Add(CardId.Campfire, CardKind.Fortification, 1)
                .Needs(UnitType.Infantry, PieceLink.Or, UnitType.SiegeEngineers);
            Add(CardId.SeersOmen, CardKind.Arcane, 2);
            Add(CardId.Fireball, CardKind.Arcane, 3, ritual: true)
                .Targets(UnitType.Infantry, PieceLink.Or, UnitType.Crossbowmen);
            Add(CardId.DawnPrayer, CardKind.Arcane, 2);
            Add(CardId.VigilSeal, CardKind.Arcane, 2, reaction: true).Needs(UnitType.Sovereign);
            Add(CardId.OracleEcho, CardKind.Arcane, 2, ritual: true);
            Add(CardId.TranspositionRitual, CardKind.Arcane, 2, ritual: true);
            Add(CardId.Blizzard, CardKind.Condition, 2);
            Add(CardId.Gale, CardKind.Condition, 1);
            Add(CardId.LightningStorm, CardKind.Condition, 3);
            Add(CardId.Fog, CardKind.Condition, 2);
            Add(CardId.Mud, CardKind.Condition, 1);
            Add(CardId.MoonlessNight, CardKind.Condition, 1);
            Add(CardId.Downpour, CardKind.Condition, 1);
        }

        static CardInfo Add(CardId id, CardKind kind, int cost, bool reaction = false, int? minCost = null,
            bool costUndefined = false, bool ritual = false) =>
            s_cards[id] = new CardInfo(id, kind, cost, reaction, minCost, costUndefined, ritual);

        public static CardInfo Get(CardId id) => s_cards[id];

        public static List<CardId> Vanguard() => Build(
            (CardId.RaiseShields, 2), (CardId.BracedSpears, 1),
            (CardId.SovereignsGuard, 1), (CardId.HeroicInterposition, 1), (CardId.Countercharge, 1),
            (CardId.ReinforcedShield, 1), (CardId.WarHammer, 1), (CardId.CampaignHorseshoes, 1),
            (CardId.JoustingLance, 1), (CardId.MarshalsBanner, 1),
            (CardId.ForcedMarch, 1), (CardId.CrossbowVolley, 2), (CardId.CavalryFeint, 1), (CardId.CoordinatedAdvance, 1),
            (CardId.ExtraRations, 1), (CardId.ScoutsAhead, 1), (CardId.SupplyWagon, 1),
            (CardId.SeersOmen, 1), (CardId.Fireball, 1),
            (CardId.Gale, 1), (CardId.LightningStorm, 1), (CardId.MoonlessNight, 1));

        public static List<CardId> Bastion() => Build(
            (CardId.RaiseShields, 2), (CardId.OrganizedRetreat, 1), (CardId.BracedSpears, 1),
            (CardId.SovereignsGuard, 1), (CardId.CloseRanks, 1), (CardId.SmokeScreen, 1),
            (CardId.ReinforcedShield, 1), (CardId.ReinforcedArmor, 1), (CardId.CrossbowPavise, 1),
            (CardId.SiegeOrder, 1), (CardId.LineSwap, 1), (CardId.CrossbowVolley, 1),
            (CardId.SupplyWagon, 1),
            (CardId.ImprovisedPalisade, 2), (CardId.AntiCavalryStakes, 1), (CardId.ShallowDitch, 1),
            (CardId.VigilSeal, 1), (CardId.OracleEcho, 1), (CardId.DawnPrayer, 1),
            (CardId.Blizzard, 1), (CardId.Fog, 1), (CardId.Mud, 1));

        static List<CardId> Build(params (CardId id, int copies)[] entries)
        {
            var list = new List<CardId>();
            foreach (var (id, copies) in entries)
                for (int i = 0; i < copies; i++) list.Add(id);
            return list;
        }
    }

    public enum DeckAdd { Added, CopyLimit, Full }

    /// <summary>What a player-built deck may hold. Counts map each card to its copies; absent means none.</summary>
    public static class DeckRules
    {
        public const int MinCards = 24, MaxCards = 32, MaxCopies = 2, MaxOwnDecks = 3, MaxNameLength = 20;

        static readonly (CardKind kind, int copies)[] FillTargets =
        {
            (CardKind.Reaction, 6), (CardKind.Equipment, 4), (CardKind.Tactic, 6), (CardKind.Supply, 3),
            (CardKind.Fortification, 2), (CardKind.Arcane, 2), (CardKind.Condition, 1),
        };

        static List<CardId> s_collection;

        /// <summary>Every card once, grouped by kind in catalog order.</summary>
        public static IReadOnlyList<CardId> Collection
        {
            get
            {
                if (s_collection != null) return s_collection;
                var all = new List<CardId>((CardId[])System.Enum.GetValues(typeof(CardId)));
                var order = new Dictionary<CardId, int>();
                for (int i = 0; i < all.Count; i++) order[all[i]] = i;
                all.Sort((a, b) =>
                {
                    int kind = CardCatalog.Get(a).Kind.CompareTo(CardCatalog.Get(b).Kind);
                    return kind != 0 ? kind : order[a].CompareTo(order[b]);
                });
                return s_collection = all;
            }
        }

        public static int Total(IReadOnlyDictionary<CardId, int> counts)
        {
            int total = 0;
            foreach (var pair in counts) total += pair.Value;
            return total;
        }

        public static int Copies(IReadOnlyDictionary<CardId, int> counts, CardId id) =>
            counts.TryGetValue(id, out int n) ? n : 0;

        public static bool IsReady(int total) => total >= MinCards && total <= MaxCards;

        public static DeckAdd CanAdd(IReadOnlyDictionary<CardId, int> counts, CardId id)
        {
            if (Copies(counts, id) >= MaxCopies) return DeckAdd.CopyLimit;
            return Total(counts) >= MaxCards ? DeckAdd.Full : DeckAdd.Added;
        }

        public static DeckAdd Add(Dictionary<CardId, int> counts, CardId id)
        {
            var result = CanAdd(counts, id);
            if (result == DeckAdd.Added) counts[id] = Copies(counts, id) + 1;
            return result;
        }

        public static bool Remove(Dictionary<CardId, int> counts, CardId id)
        {
            int n = Copies(counts, id);
            if (n == 0) return false;
            if (n == 1) counts.Remove(id);
            else counts[id] = n - 1;
            return true;
        }

        /// <summary>
        /// Tops the deck up to the minimum, each time from the kind furthest below its share, with the card of that
        /// kind the deck holds fewest copies of (the cheaper one on a tie). Returns how many cards it added.
        /// </summary>
        public static int Fill(Dictionary<CardId, int> counts)
        {
            var perKind = new Dictionary<CardKind, int>();
            foreach (var pair in counts)
            {
                var kind = CardCatalog.Get(pair.Key).Kind;
                perKind[kind] = (perKind.TryGetValue(kind, out int n) ? n : 0) + pair.Value;
            }

            int added = 0;
            while (Total(counts) < MinCards)
            {
                CardId? pick = null;
                int bestGap = int.MinValue;
                foreach (var (kind, copies) in FillTargets)
                {
                    int gap = copies - (perKind.TryGetValue(kind, out int n) ? n : 0);
                    if (gap <= bestGap) continue;
                    var card = FillPick(counts, kind);
                    if (card == null) continue;
                    bestGap = gap;
                    pick = card;
                }
                if (pick == null) break;
                var id = pick.Value;
                counts[id] = Copies(counts, id) + 1;
                var k = CardCatalog.Get(id).Kind;
                perKind[k] = (perKind.TryGetValue(k, out int had) ? had : 0) + 1;
                added++;
            }
            return added;
        }

        static CardId? FillPick(IReadOnlyDictionary<CardId, int> counts, CardKind kind)
        {
            CardId? best = null;
            foreach (var id in Collection)
            {
                var info = CardCatalog.Get(id);
                if (info.Kind != kind || Copies(counts, id) >= MaxCopies) continue;
                if (best == null) { best = id; continue; }
                int copies = Copies(counts, id), bestCopies = Copies(counts, best.Value);
                if (copies < bestCopies || copies == bestCopies && info.Cost < CardCatalog.Get(best.Value).Cost) best = id;
            }
            return best;
        }

        public static Dictionary<CardId, int> Count(IEnumerable<CardId> cards)
        {
            var counts = new Dictionary<CardId, int>();
            foreach (var id in cards) counts[id] = Copies(counts, id) + 1;
            return counts;
        }

        public static List<CardId> Expand(IReadOnlyDictionary<CardId, int> counts)
        {
            var list = new List<CardId>();
            foreach (var id in Collection)
                for (int i = Copies(counts, id); i > 0; i--) list.Add(id);
            return list;
        }

        /// <summary>A deck that can go into a match: within the size limits and the copy limit.</summary>
        public static bool IsValid(IEnumerable<CardId> cards)
        {
            var counts = Count(cards);
            foreach (var pair in counts)
                if (pair.Value > MaxCopies) return false;
            return IsReady(Total(counts));
        }
    }

    /// <summary>Values are stored nowhere: network and settings use <see cref="SovereignCatalog.Key"/>.</summary>
    public enum SovereignId { None, Conqueror, Guardian, Strategist, Arcane, Diplomat }

    public enum SovereignStatus { Ready, Used, NoPower, NotYourTurn, WrongPhase, NoTarget, EmptyDeck, MoraleFull }

    public static class SovereignCatalog
    {
        public static readonly SovereignId[] All =
            { SovereignId.Conqueror, SovereignId.Guardian, SovereignId.Strategist, SovereignId.Arcane, SovereignId.Diplomat };

        /// <summary>The expansion powers are implemented but not offered yet.</summary>
        public static readonly SovereignId[] Selectable =
            { SovereignId.Conqueror, SovereignId.Guardian, SovereignId.Strategist };

        public static bool IsSelectable(SovereignId id) => System.Array.IndexOf(Selectable, id) >= 0;

        /// <summary>The power asks for a target on the board before it resolves.</summary>
        public static bool Targeted(SovereignId id) => id is SovereignId.Guardian or SovereignId.Arcane;

        public static string Key(SovereignId id) => id switch
        {
            SovereignId.Conqueror => "conqueror",
            SovereignId.Guardian => "guardian",
            SovereignId.Strategist => "strategist",
            SovereignId.Arcane => "arcane",
            SovereignId.Diplomat => "diplomat",
            _ => "none",
        };

        public static SovereignId Parse(string key) => key switch
        {
            "conqueror" => SovereignId.Conqueror,
            "guardian" => SovereignId.Guardian,
            "strategist" => SovereignId.Strategist,
            "arcane" => SovereignId.Arcane,
            "diplomat" => SovereignId.Diplomat,
            _ => SovereignId.None,
        };

        // Its own generator, so the pick never shifts the match's shuffle.
        public static SovereignId PickForAi(int seed) =>
            Selectable[new System.Random(seed ^ 0x5A17E).Next(Selectable.Length)];
    }
}
