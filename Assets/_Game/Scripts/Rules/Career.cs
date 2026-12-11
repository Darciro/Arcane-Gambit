using System;
using System.Collections.Generic;

namespace ArcaneGambit.Rules
{
    public enum Rank { Soldier, Corporal, Sergeant, Lieutenant, Captain, Major, Colonel, Commander, General, WarMarshal }

    public enum Decoration { TacticalReaction, CombinedArms, Reinforcement, SovereignGuard, Comeback }

    public enum CareerMode { PublicMatch, PrivateRoom, VersusAi, Practice }

    public enum MatchOutcome { Victory, Defeat, Draw, Abandoned }

    public sealed class CareerAward
    {
        public MatchOutcome Outcome;
        public CareerMode Mode;
        public int BaseXp;
        public IReadOnlyList<Decoration> Decorations = Array.Empty<Decoration>();
        public int RawBonusXp;
        public int AppliedBonusXp;
        public int FactorPercent;
        public int Total;
    }

    /// <summary>
    /// The commander's career: 30 levels, 10 ranks and the experience a finished match is worth. Experience
    /// never changes the board; it only records how much the player has fought.
    /// </summary>
    public static class Career
    {
        public const int MaxLevel = 30;
        public const int VictoryXp = 120, DefeatXp = 80, DrawXp = 100;
        public const int BonusCap = 40;
        public const int ComebackDeficit = 5;
        public const bool ComebackEnabled = true;

        public static readonly Rank[] Ranks =
        {
            Rank.Soldier, Rank.Corporal, Rank.Sergeant, Rank.Lieutenant, Rank.Captain,
            Rank.Major, Rank.Colonel, Rank.Commander, Rank.General, Rank.WarMarshal,
        };

        public static readonly Decoration[] Decorations =
        {
            Decoration.TacticalReaction, Decoration.CombinedArms, Decoration.Reinforcement,
            Decoration.SovereignGuard, Decoration.Comeback,
        };

        static readonly int[] s_rankLevels = { 1, 3, 6, 9, 12, 15, 18, 21, 25, 30 };

        /// <summary>The career experience at which <paramref name="level"/> begins.</summary>
        public static long RequiredXp(int level)
        {
            long n = Math.Clamp(level, 1, MaxLevel) - 1L;
            return 100L * n + 10L * n * (n - 1L);
        }

        public static int Level(long totalXp)
        {
            int level = 1;
            while (level < MaxLevel && totalXp >= RequiredXp(level + 1)) level++;
            return level;
        }

        public static int RankLevel(Rank rank) => s_rankLevels[(int)rank];

        public static Rank RankAt(int level)
        {
            var rank = Rank.Soldier;
            for (int i = 0; i < s_rankLevels.Length; i++)
                if (level >= s_rankLevels[i]) rank = (Rank)i;
            return rank;
        }

        public static Rank RankOf(long totalXp) => RankAt(Level(totalXp));

        public static Rank? NextRank(Rank rank) => rank == Rank.WarMarshal ? (Rank?)null : rank + 1;

        /// <summary>Progress inside the current level; both are zero at the top level.</summary>
        public static (long into, long need) LevelProgress(long totalXp)
        {
            int level = Level(totalXp);
            if (level >= MaxLevel) return (0, 0);
            return (totalXp - RequiredXp(level), RequiredXp(level + 1) - RequiredXp(level));
        }

        public static int DecorationXp(Decoration decoration) => decoration == Decoration.Comeback ? 15 : 10;

        public static int FactorPercent(CareerMode mode) => mode switch
        {
            CareerMode.PublicMatch => 100,
            CareerMode.PrivateRoom or CareerMode.VersusAi => 75,
            _ => 0,
        };

        public static int BaseXp(MatchOutcome outcome) => outcome switch
        {
            MatchOutcome.Victory => VictoryXp,
            MatchOutcome.Defeat => DefeatXp,
            MatchOutcome.Draw => DrawXp,
            _ => 0,
        };

        public static int Calculate(int baseXp, int rawBonusXp, int factorPercent)
        {
            if (baseXp <= 0 || factorPercent <= 0) return 0;
            int bonus = Math.Clamp(rawBonusXp, 0, BonusCap);
            return (baseXp + bonus) * factorPercent / 100;
        }

        public static CareerAward Award(MatchOutcome outcome, CareerMode mode, IReadOnlyList<Decoration> decorations)
        {
            int baseXp = BaseXp(outcome), factor = FactorPercent(mode);
            bool eligible = baseXp > 0 && factor > 0;
            var kept = eligible ? decorations : Array.Empty<Decoration>();
            int raw = 0;
            foreach (var d in kept) raw += DecorationXp(d);
            return new CareerAward
            {
                Outcome = outcome,
                Mode = mode,
                BaseXp = eligible ? baseXp : 0,
                Decorations = kept,
                RawBonusXp = raw,
                AppliedBonusXp = Math.Min(BonusCap, raw),
                FactorPercent = factor,
                Total = Calculate(baseXp, raw, factor),
            };
        }

        public static CareerAward Award(Match match, Side side, CareerMode mode)
        {
            var outcome = match.Phase != Phase.GameOver || match.Winner == null ? MatchOutcome.Abandoned
                : match.Winner == side ? MatchOutcome.Victory : MatchOutcome.Defeat;
            return Award(outcome, mode, Earned(match, side));
        }

        /// <summary>Each decoration <paramref name="side"/> earned in the match, once, in the order of <see cref="Decorations"/>.</summary>
        public static List<Decoration> Earned(Match match, Side side)
        {
            var earned = new HashSet<Decoration>();
            var captors = new HashSet<UnitType>();
            LogEntry declared = null;
            bool reacted = false;
            foreach (var e in match.Log)
            {
                switch (e.Kind)
                {
                    case LogKind.CaptureDeclared:
                        declared = e;
                        reacted = false;
                        break;
                    case LogKind.Reacted:
                        reacted = declared != null;
                        break;
                    case LogKind.Blocked:
                    case LogKind.Retreated:
                    case LogKind.Intercepted:
                        if (declared == null) break;
                        if (declared.Side != side)
                        {
                            // One resolution earns one defensive decoration: guarding the Sovereign outranks the reaction.
                            if (declared.OtherUnit == UnitType.Sovereign) earned.Add(Decoration.SovereignGuard);
                            else if (reacted && !(e.Kind == LogKind.Blocked && e.Flag)) earned.Add(Decoration.TacticalReaction);
                        }
                        // An interposed guard can still fall to the same capture.
                        if (e.Kind != LogKind.Intercepted) declared = null;
                        break;
                    case LogKind.UnitCaptured:
                        if (e.Side != side && e.Unit != UnitType.Sovereign)
                        {
                            captors.Add(e.OtherUnit);
                            if (captors.Count >= 2) earned.Add(Decoration.CombinedArms);
                            if (e.Flag) earned.Add(Decoration.Reinforcement);
                        }
                        declared = null;
                        break;
                }
            }
            if (ComebackEnabled && match.Winner == side && match.Get(side).WorstDeficit >= ComebackDeficit)
                earned.Add(Decoration.Comeback);

            var ordered = new List<Decoration>();
            foreach (var d in Decorations)
                if (earned.Contains(d)) ordered.Add(d);
            return ordered;
        }
    }
}
