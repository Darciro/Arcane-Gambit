using System;
using System.Collections.Generic;

namespace ArcaneGambit.Rules
{
    /// <summary>Plain C#, deterministic per seed. Illegal commands return false and have no effect.</summary>
    public sealed class Match
    {
        public const int Size = 8;
        public const int MaxMorale = 8;
        public const int MoralePerTurn = 2;
        public const int DominionMorale = 1;
        public const int ShotRange = 3;
        public const int SightRange = 2;
        public const int FireballRange = 2;
        public const int DownpourFireballRange = 1;
        public const int MaxConditions = 3;
        public const int WagonMorale = 2;
        public const int SpoilsMorale = 2;
        const int FortificationTurns = 4;
        const int CampfireTurns = 2;
        const int LightningCandidates = 3;

        public static readonly UnitType[] Recruitable =
            { UnitType.Infantry, UnitType.Cavalry, UnitType.Crossbowmen, UnitType.SiegeEngineers, UnitType.Marshal };

        static readonly Coord[] s_orthogonal = { new Coord(1, 0), new Coord(-1, 0), new Coord(0, 1), new Coord(0, -1) };
        static readonly Coord[] s_diagonal = { new Coord(1, 1), new Coord(1, -1), new Coord(-1, 1), new Coord(-1, -1) };
        static readonly Coord[] s_all =
        {
            new Coord(1, 0), new Coord(-1, 0), new Coord(0, 1), new Coord(0, -1),
            new Coord(1, 1), new Coord(1, -1), new Coord(-1, 1), new Coord(-1, -1),
        };
        static readonly Coord[] s_knight =
        {
            new Coord(1, 2), new Coord(2, 1), new Coord(2, -1), new Coord(1, -2),
            new Coord(-1, -2), new Coord(-2, -1), new Coord(-2, 1), new Coord(-1, 2),
        };

        readonly Random _rng;
        readonly Player[] _players;
        readonly List<Unit> _units = new List<Unit>();
        readonly List<Marker> _markers = new List<Marker>();
        readonly List<LogEntry> _log = new List<LogEntry>();
        readonly List<MatchEvent> _events = new List<MatchEvent>();
        readonly List<CardId> _foresight = new List<CardId>();
        readonly List<CardId> _conditions = new List<CardId>();
        readonly List<Side> _conditionOwners = new List<Side>();
        int _nextUnitId = 1;

        public int Turn { get; private set; }
        /// <summary>A round is a White turn followed by a Black turn.</summary>
        public int Round => (Turn + 1) / 2;
        public Side Current { get; private set; }
        public Phase Phase { get; private set; }
        public Side? Winner { get; private set; }
        public PendingCapture Pending { get; private set; }
        public CardId ForesightCard { get; private set; }
        /// <summary>The pending choice is the Strategist's War Council, not a card; ForesightCard is then meaningless.</summary>
        public bool ForesightBySovereign { get; private set; }

        public IReadOnlyList<Unit> Units => _units;
        public IReadOnlyList<Marker> Markers => _markers;
        public IReadOnlyList<LogEntry> Log => _log;
        public IReadOnlyList<CardId> ForesightOptions => _foresight;
        /// <summary>Oldest first; their effects stack.</summary>
        public IReadOnlyList<CardId> Conditions => _conditions;

        public bool HasCondition(CardId card) => _conditions.Contains(card);

        public Side ConditionOwner(CardId card) => _conditionOwners[_conditions.IndexOf(card)];

        public Player Get(Side side) => _players[(int)side];
        public Player CurrentPlayer => Get(Current);

        public static int Cost(UnitType type) => type switch
        {
            UnitType.Infantry => 1,
            UnitType.Cavalry => 3,
            UnitType.Crossbowmen => 2,
            UnitType.SiegeEngineers => 4,
            UnitType.Marshal => 5,
            _ => 0,
        };

        public static int Distance(Coord a, Coord b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        public static Match CreateDefault(int seed) =>
            new Match(seed, CardCatalog.Vanguard(), CardCatalog.Bastion());

        public Match(int seed, IEnumerable<CardId> whiteDeck, IEnumerable<CardId> blackDeck, bool standardSetup = true,
            SovereignId whiteSovereign = SovereignId.None, SovereignId blackSovereign = SovereignId.None)
        {
            _rng = new Random(seed);
            _players = new[]
            {
                new Player(Side.White) { Sovereign = whiteSovereign },
                new Player(Side.Black) { Sovereign = blackSovereign },
            };
            SetupPlayer(Get(Side.White), whiteDeck);
            SetupPlayer(Get(Side.Black), blackDeck);

            if (standardSetup)
            {
                Place(Side.White, UnitType.Sovereign, Coord.Parse("e1"));
                Place(Side.White, UnitType.Infantry, Coord.Parse("d2"));
                Place(Side.White, UnitType.Infantry, Coord.Parse("f2"));
                Place(Side.Black, UnitType.Sovereign, Coord.Parse("e8"));
                Place(Side.Black, UnitType.Infantry, Coord.Parse("d7"));
                Place(Side.Black, UnitType.Infantry, Coord.Parse("f7"));
            }

            StartTurn(Side.White);
        }

        /// <summary>The copy gets its own RNG; only the initial shuffle draws from it, so play continues identically.</summary>
        public Match Clone() => new Match(this);

        Match(Match source)
        {
            _rng = new Random(source.Turn);
            _players = new[] { CopyPlayer(source._players[0]), CopyPlayer(source._players[1]) };
            foreach (var u in source._units) _units.Add(u.Copy());
            foreach (var m in source._markers)
                _markers.Add(new Marker { Kind = m.Kind, Pos = m.Pos, Owner = m.Owner, ExpiresTurn = m.ExpiresTurn });
            _foresight.AddRange(source._foresight);
            _conditions.AddRange(source._conditions);
            _conditionOwners.AddRange(source._conditionOwners);
            _nextUnitId = source._nextUnitId;
            Turn = source.Turn;
            Current = source.Current;
            Phase = source.Phase;
            Winner = source.Winner;
            ForesightCard = source.ForesightCard;
            ForesightBySovereign = source.ForesightBySovereign;

            var pc = source.Pending;
            if (pc != null)
                Pending = new PendingCapture
                {
                    Attacker = FindUnit(pc.Attacker.Id), Defender = FindUnit(pc.Defender.Id),
                    From = pc.From, Target = pc.Target, Card = pc.Card, Piercing = pc.Piercing,
                };
        }

        static Player CopyPlayer(Player source)
        {
            var p = new Player(source.Side)
            {
                Morale = source.Morale, MoveMade = source.MoveMade, BannerUsed = source.BannerUsed,
                ExtraMoves = source.ExtraMoves, ExtraMoveCard = source.ExtraMoveCard, WagonReady = source.WagonReady,
                CapturedThisTurn = source.CapturedThisTurn, CaptorId = source.CaptorId,
                WorstDeficit = source.WorstDeficit, Sovereign = source.Sovereign,
                SovereignUsed = source.SovereignUsed, SovereignMoves = source.SovereignMoves,
            };
            foreach (var pair in source.Reserve) p.Reserve[pair.Key] = pair.Value;
            p.Deck.AddRange(source.Deck);
            p.Hand.AddRange(source.Hand);
            p.Discard.AddRange(source.Discard);
            return p;
        }

        void SetupPlayer(Player player, IEnumerable<CardId> deck)
        {
            player.Reserve[UnitType.Infantry] = 6;
            player.Reserve[UnitType.Cavalry] = 2;
            player.Reserve[UnitType.Crossbowmen] = 2;
            player.Reserve[UnitType.SiegeEngineers] = 2;
            player.Reserve[UnitType.Marshal] = 1;

            player.Deck.AddRange(deck);
            for (int i = player.Deck.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
            }
        }

        public Unit At(Coord c)
        {
            foreach (var u in _units) if (u.Pos == c) return u;
            return null;
        }

        public Unit FindUnit(int id)
        {
            foreach (var u in _units) if (u.Id == id) return u;
            return null;
        }

        public bool HasMarker(Coord c, MarkerKind kind)
        {
            foreach (var m in _markers) if (m.Pos == c && m.Kind == kind) return true;
            return false;
        }

        bool Impassable(Coord c) => HasMarker(c, MarkerKind.Palisade) || HasMarker(c, MarkerKind.Ditch);

        bool BlocksShot(Coord c) => HasMarker(c, MarkerKind.Palisade) || HasMarker(c, MarkerKind.Smoke);

        bool IsFree(Coord c) => c.InBoard && At(c) == null && !Impassable(c);

        bool CanBuild(Coord c) => IsFree(c) && !HasMarker(c, MarkerKind.Stakes);

        bool CanEnd(Unit u, Coord c)
        {
            if (u.Type != UnitType.Cavalry) return true;
            foreach (var m in _markers)
                if (m.Pos == c && m.Kind == MarkerKind.Stakes && m.Owner != u.Side) return false;
            return true;
        }

        bool BonusAllowed(Unit u) => !HasCondition(CardId.Blizzard) && Turn > u.BonusLockTurn;

        bool ExtraStepAllowed(Unit u) => BonusAllowed(u) && !HasCondition(CardId.Mud);

        bool CanStep(Unit u) => u.HasHorseshoes && u.Jumped && ExtraStepAllowed(u);

        public bool CanAct(Unit u) =>
            Phase == Phase.Maneuvers && u != null && u.Side == Current && u.RecruitedTurn != Turn;

        /// <summary>Whether the current player may still make the turn's own move.</summary>
        public bool MoveLeft => Phase == Phase.Maneuvers && !CurrentPlayer.MoveMade;

        /// <summary>The current player has not moved yet and has a legal move, so the turn cannot end.</summary>
        public bool MustMove => MoveLeft && HasLegalMove();

        public bool CanEndTurn => Phase == Phase.Maneuvers && !MustMove;

        bool HasLegalMove()
        {
            foreach (var type in Recruitable)
                if (CanRecruit(type)) return true;
            foreach (var u in _units)
                if (CanAct(u) && (Reach(u, captures: false).Count > 0 || CaptureTargets(u).Count > 0)) return true;
            return false;
        }

        /// <summary>Forced March moves any unit, even one that already moved, without capturing; Advance Signal
        /// moves or captures with an Infantry other than the captor.</summary>
        public bool ExtraMoveFor(Unit u, bool capture)
        {
            var p = CurrentPlayer;
            if (p.ExtraMoves <= 0 || !CanAct(u) || !BonusAllowed(u)) return false;
            return p.ExtraMoveCard == CardId.AdvanceSignal
                ? u.Type == UnitType.Infantry && u.Id != p.CaptorId
                : !capture;
        }

        // The narrowest allowance that covers the move goes first: Forced March, the Sovereign's, Advance Signal,
        // and the turn's own move last, since it can do everything the others can.
        void SpendMove(Unit u, bool capture)
        {
            var p = CurrentPlayer;
            bool extra = ExtraMoveFor(u, capture);
            if (extra && p.ExtraMoveCard != CardId.AdvanceSignal) p.ExtraMoves--;
            else if (!capture && p.SovereignMoves > 0) p.SovereignMoves--;
            else if (extra) p.ExtraMoves--;
            else p.MoveMade = true;
        }

        void GrantExtraMove(CardId card)
        {
            var p = CurrentPlayer;
            p.ExtraMoves = 1;
            p.ExtraMoveCard = card;
        }

        /// <summary>Non-Sovereign units of the side standing in the enemy half of the board.</summary>
        public int Dominion(Side side)
        {
            int count = 0;
            foreach (var u in _units)
                if (u.Side == side && u.Type != UnitType.Sovereign && InEnemyHalf(side, u.Pos)) count++;
            return count;
        }

        public static bool InEnemyHalf(Side side, Coord c) => side == Side.White ? c.Y >= Size / 2 : c.Y < Size / 2;

        public bool HoldsDominion(Side side) => Dominion(side) > Dominion(side.Other());

        public List<Coord> MoveTargets(Unit u)
        {
            if (!CanAct(u)) return new List<Coord>();
            bool allowed = MoveLeft || CurrentPlayer.SovereignMoves > 0 || ExtraMoveFor(u, capture: false);
            var result = allowed ? Reach(u, captures: false) : new List<Coord>();
            if (CanStep(u)) result.AddRange(StepSquares(u));
            return result;
        }

        public List<Coord> CaptureTargets(Unit u)
        {
            if (!CanAct(u) || !(MoveLeft || ExtraMoveFor(u, capture: true))) return new List<Coord>();
            var result = Reach(u, captures: true);
            if (u.HasLance)
                foreach (var via in StepSquares(u))
                    foreach (var c in Reach(u, via, ReachMode.Capture))
                        if (!result.Contains(c)) result.Add(c);
            return result;
        }

        enum ReachMode { Move, Capture, Threat }

        public List<Coord> Reach(Unit u, bool captures) => Reach(u, u.Pos, captures ? ReachMode.Capture : ReachMode.Move);

        public List<Coord> ThreatSquares(Unit u, Coord from) => Reach(u, from, ReachMode.Threat);

        List<Coord> Reach(Unit u, Coord from, ReachMode mode)
        {
            var result = new List<Coord>();
            int f = u.Side.Forward();
            switch (u.Type)
            {
                case UnitType.Infantry:
                    if (mode == ReachMode.Move) Consider(u, from + new Coord(0, f), mode, result);
                    else
                    {
                        Consider(u, from + new Coord(-1, f), mode, result);
                        Consider(u, from + new Coord(1, f), mode, result);
                    }
                    break;
                case UnitType.Cavalry:
                    foreach (var d in s_knight) Consider(u, from + d, mode, result);
                    break;
                case UnitType.Crossbowmen: Slide(u, from, s_diagonal, 2, mode, result); break;
                case UnitType.SiegeEngineers: Slide(u, from, s_orthogonal, 1, mode, result); break;
                case UnitType.Marshal: Slide(u, from, s_all, 2, mode, result); break;
                case UnitType.Sovereign: Slide(u, from, s_all, 1, mode, result); break;
            }
            return result;
        }

        Unit OtherAt(Unit u, Coord c)
        {
            var occupant = At(c);
            return occupant == u ? null : occupant;
        }

        void Consider(Unit u, Coord c, ReachMode mode, List<Coord> result)
        {
            if (!c.InBoard || Impassable(c) || !CanEnd(u, c)) return;
            var occupant = OtherAt(u, c);
            if (mode == ReachMode.Threat) result.Add(c);
            else if (occupant == null) { if (mode == ReachMode.Move) result.Add(c); }
            else if (mode == ReachMode.Capture && occupant.Side != u.Side) result.Add(c);
        }

        void Slide(Unit u, Coord from, Coord[] dirs, int max, ReachMode mode, List<Coord> result)
        {
            foreach (var d in dirs)
            {
                for (int step = 1; step <= max; step++)
                {
                    var c = from + d * step;
                    if (!c.InBoard || Impassable(c)) break;
                    var occupant = OtherAt(u, c);
                    if (occupant == null)
                    {
                        if (mode != ReachMode.Capture) result.Add(c);
                        continue;
                    }
                    if (mode == ReachMode.Threat || (mode == ReachMode.Capture && occupant.Side != u.Side)) result.Add(c);
                    break;
                }
            }
        }

        List<Coord> StepSquares(Unit u)
        {
            var result = new List<Coord>();
            foreach (var d in s_all)
                if (IsFree(u.Pos + d) && CanEnd(u, u.Pos + d)) result.Add(u.Pos + d);
            return result;
        }

        public bool IsThreatened(Unit target)
        {
            foreach (var enemy in _units)
            {
                if (enemy.Side == target.Side) continue;
                if (Reach(enemy, captures: true).Contains(target.Pos)) return true;
            }
            return false;
        }

        public List<Coord> RecruitSquares()
        {
            var result = new List<Coord>();
            int[] rows = Current == Side.White ? new[] { 0, 1 } : new[] { 7, 6 };
            foreach (int y in rows)
                for (int x = 0; x < Size; x++)
                {
                    var c = new Coord(x, y);
                    if (IsFree(c)) result.Add(c);
                }
            return result;
        }

        public bool CanRecruit(UnitType type)
        {
            var p = CurrentPlayer;
            return Phase == Phase.Maneuvers && type != UnitType.Sovereign
                && p.Reserve.TryGetValue(type, out int left) && left > 0
                && p.Morale >= Cost(type) && (!p.MoveMade || p.SovereignMoves > 0) && RecruitSquares().Count > 0;
        }

        public Unit Place(Side side, UnitType type, Coord c)
        {
            var u = new Unit { Id = _nextUnitId++, Side = side, Type = type, Pos = c };
            _units.Add(u);
            return u;
        }

        public bool Recruit(UnitType type, Coord c)
        {
            if (!CanRecruit(type) || !RecruitSquares().Contains(c)) return false;
            var p = CurrentPlayer;
            p.Morale -= Cost(type);
            p.Reserve[type]--;
            if (p.SovereignMoves > 0) p.SovereignMoves--;
            else p.MoveMade = true;
            var u = Place(Current, type, c);
            u.RecruitedTurn = Turn;
            AddLog(LogKind.Recruited, Current, unit: type, to: c);
            Emit(EventKind.Recruited, u.Id, c, c);
            return true;
        }

        public bool Move(Unit u, Coord to)
        {
            if (!MoveTargets(u).Contains(to)) return false;
            var from = u.Pos;
            // A cavalry jump never lands on an adjacent square, so an adjacent target is the horseshoe step.
            if (CanStep(u) && Distance(from, to) == 1)
            {
                u.HasHorseshoes = false;
                u.Jumped = false;
                Shift(u, to, LogKind.ExtraStep);
                return true;
            }
            SpendMove(u, capture: false);
            u.MovedThisTurn = true;
            u.Jumped = u.Type == UnitType.Cavalry;
            Shift(u, to, LogKind.Moved);
            return true;
        }

        void Shift(Unit u, Coord to, LogKind kind)
        {
            var from = u.Pos;
            u.Pos = to;
            AddLog(kind, u.Side, unit: u.Type, from: from, to: to);
            Emit(EventKind.Moved, u.Id, from, to);
        }

        public bool DeclareCapture(Unit attacker, Coord target)
        {
            if (!CaptureTargets(attacker).Contains(target)) return false;
            SpendMove(attacker, capture: true);
            attacker.Jumped = false;
            CardId? card = null;
            if (attacker.HasLance)
            {
                attacker.HasLance = false;
                if (!Reach(attacker, captures: true).Contains(target))
                    foreach (var via in StepSquares(attacker))
                    {
                        if (!Reach(attacker, via, ReachMode.Capture).Contains(target)) continue;
                        Shift(attacker, via, LogKind.Moved);
                        card = CardId.JoustingLance;
                        break;
                    }
            }
            StartCapture(attacker, At(target), card);
            return true;
        }

        void StartCapture(Unit attacker, Unit defender, CardId? card, bool piercing = false)
        {
            Pending = new PendingCapture
            {
                Attacker = attacker, Defender = defender, From = attacker.Pos, Target = defender.Pos, Card = card,
                Piercing = piercing,
            };
            // Side/Unit/From = attacker; OtherUnit/To = defender; Card = declaring card; Flag = the attacker stays put.
            AddLog(LogKind.CaptureDeclared, attacker.Side, unit: attacker.Type, from: attacker.Pos,
                otherUnit: defender.Type, to: defender.Pos, card: card ?? default, flag: !Pending.Advances);
            Emit(EventKind.CaptureDeclared, attacker.Id, attacker.Pos, defender.Pos);

            if (ReactionOptions().Count > 0) Phase = Phase.Reaction;
            else Resolve(null);
        }

        public List<CardId> ReactionOptions()
        {
            var result = new List<CardId>();
            if (Pending == null) return result;
            var defender = Get(Pending.Defender.Side);
            foreach (var id in defender.Hand)
            {
                if (!CardCatalog.Get(id).IsReaction || result.Contains(id)) continue;
                if (ReactionApplies(id, Pending) && defender.Morale >= ReactionCost(id)) result.Add(id);
            }
            return result;
        }

        /// <summary>Whether the pending capture allows this reaction, ignoring Morale and the hand.</summary>
        public bool ReactionApplies(CardId id) => Pending != null && ReactionApplies(id, Pending);

        bool ReactionApplies(CardId id, PendingCapture pc)
        {
            var d = pc.Defender;
            return id switch
            {
                CardId.RaiseShields => d.Type == UnitType.Infantry,
                CardId.BracedSpears => d.Type == UnitType.Infantry && pc.Attacker.Type == UnitType.Cavalry && pc.Advances,
                CardId.OrganizedRetreat => RetreatSquare(d).HasValue,
                CardId.SovereignsGuard => d.Type == UnitType.Sovereign && GuardFor(d) != null,
                CardId.CloseRanks => d.Type == UnitType.Infantry && GuardFor(d) != null,
                CardId.Countercharge => d.Type == UnitType.Cavalry && pc.Advances && Distance(pc.From, d.Pos) == 1
                    && CounterchargeSquare(d).HasValue,
                CardId.SmokeScreen => pc.Ranged,
                CardId.HeroicInterposition => !pc.Arcane && GuardFor(d) != null,
                CardId.DisperseRanks => d.Type == UnitType.Infantry && pc.Advances && SidestepSquare(d).HasValue,
                CardId.WarAlarm => d.Type != UnitType.Sovereign,
                CardId.VigilSeal => d.Type == UnitType.Sovereign && (pc.Card.HasValue || pc.Attacker.HasHammer),
                _ => false,
            };
        }

        /// <summary>What the defender would pay for this reaction against the pending capture.</summary>
        public int ReactionCost(CardId id)
        {
            int cost = CardCatalog.Get(id).Cost;
            if (Pending == null) return cost;
            if (id == CardId.BracedSpears && GuardFor(Pending.Defender) != null) cost = 0;
            if (Pending.Attacker.FeintTurn == Turn) cost++;
            return cost;
        }

        public Coord? RetreatSquare(Unit u)
        {
            var c = u.Pos + new Coord(0, -u.Side.Forward());
            return IsFree(c) ? c : (Coord?)null;
        }

        public Coord? CounterchargeSquare(Unit cavalry)
        {
            var squares = Reach(cavalry, captures: false);
            return squares.Count > 0 ? squares[0] : (Coord?)null;
        }

        /// <summary>The free square beside the unit for Disperse Ranks, preferring one no enemy threatens.</summary>
        public Coord? SidestepSquare(Unit u)
        {
            Coord? fallback = null;
            foreach (var c in LateralSquares(u))
            {
                if (!Exposed(c, u.Side)) return c;
                fallback ??= c;
            }
            return fallback;
        }

        List<Coord> LateralSquares(Unit u)
        {
            var result = new List<Coord>();
            foreach (int dx in new[] { -1, 1 })
                if (IsFree(u.Pos + new Coord(dx, 0))) result.Add(u.Pos + new Coord(dx, 0));
            return result;
        }

        bool Exposed(Coord c, Side side)
        {
            foreach (var e in _units)
                if (e.Side != side && ThreatSquares(e, e.Pos).Contains(c)) return true;
            return false;
        }

        /// <summary>An allied Infantry adjacent to the unit, if any.</summary>
        public Unit GuardFor(Unit unit)
        {
            foreach (var d in s_all)
            {
                var u = At(unit.Pos + d);
                if (u != null && u.Side == unit.Side && u.Type == UnitType.Infantry) return u;
            }
            return null;
        }

        public bool React(CardId? card)
        {
            if (Phase != Phase.Reaction || Pending == null) return false;
            var defender = Get(Pending.Defender.Side);
            if (card.HasValue)
            {
                if (!ReactionOptions().Contains(card.Value)) return false;
                int cost = ReactionCost(card.Value);
                defender.Morale -= cost;
                defender.Hand.Remove(card.Value);
                defender.Discard.Add(card.Value);
                Pending.Attacker.FeintTurn = 0;
                // Amount = Morale paid.
                AddLog(LogKind.Reacted, defender.Side, card: card.Value, amount: cost);
                Emit(EventKind.CardPlayed, Pending.Defender.Id);
            }
            Resolve(card);
            return true;
        }

        void Resolve(CardId? reaction)
        {
            var pc = Pending;
            Pending = null;
            Phase = Phase.Maneuvers;
            var attacker = pc.Attacker;
            var defender = pc.Defender;

            switch (reaction)
            {
                case CardId.RaiseShields:
                case CardId.BracedSpears:
                case CardId.VigilSeal:
                    Block(pc, reaction.Value, byEquipment: false);
                    return;

                case CardId.CloseRanks:
                    defender.BonusLockTurn = GuardFor(defender).BonusLockTurn = Turn + 1;
                    Block(pc, reaction.Value, byEquipment: false);
                    return;

                case CardId.SmokeScreen:
                    AddMarker(MarkerKind.Smoke, defender.Pos, defender.Side, RoundEnd(0));
                    Block(pc, reaction.Value, byEquipment: false);
                    return;

                case CardId.OrganizedRetreat:
                case CardId.Countercharge:
                case CardId.DisperseRanks:
                {
                    var back = reaction switch
                    {
                        CardId.OrganizedRetreat => RetreatSquare(defender).Value,
                        CardId.Countercharge => CounterchargeSquare(defender).Value,
                        _ => SidestepSquare(defender).Value,
                    };
                    bool attackerStays = !pc.Advances || reaction == CardId.Countercharge;
                    var defenderFrom = defender.Pos;
                    defender.Pos = back;
                    Emit(EventKind.Retreated, defender.Id, defenderFrom, back);
                    if (attackerStays) Emit(EventKind.Blocked, attacker.Id, pc.From, pc.Target);
                    else
                    {
                        attacker.Pos = pc.Target;
                        Emit(EventKind.Moved, attacker.Id, pc.From, pc.Target);
                    }
                    // Side/Unit/To = defender and its new square; OtherUnit/From = attacker and the vacated square;
                    // Card = reaction; Flag = the attacker stays put.
                    AddLog(LogKind.Retreated, defender.Side, unit: defender.Type, to: back,
                        otherUnit: attacker.Type, from: pc.Target, card: reaction.Value, flag: attackerStays);
                    return;
                }

                case CardId.SovereignsGuard:
                case CardId.HeroicInterposition:
                {
                    var guard = GuardFor(defender);
                    var targetPos = defender.Pos;
                    defender.Pos = guard.Pos;
                    guard.Pos = targetPos;
                    Emit(EventKind.Intercepted, guard.Id, defender.Pos, targetPos);
                    Emit(EventKind.Moved, defender.Id, targetPos, defender.Pos);
                    // Unit/To = the protected unit and where it stepped aside to.
                    AddLog(LogKind.Intercepted, defender.Side, unit: defender.Type, to: defender.Pos);
                    defender = guard;
                    break;
                }
            }

            if (pc.Ranged && !pc.Piercing && defender.RangedProtection > 0)
            {
                defender.RangedProtection--;
                Block(pc, default, byEquipment: true);
                return;
            }
            if (defender.Protection > 0)
            {
                defender.Protection--;
                if (attacker.HasHammer && pc.Advances)
                {
                    attacker.HasHammer = false;
                    AddLog(LogKind.ProtectionBroken, attacker.Side);
                }
                else
                {
                    Block(pc, default, byEquipment: true);
                    return;
                }
            }

            _units.Remove(defender);
            Emit(EventKind.Captured, defender.Id, defender.Pos, defender.Pos);
            if (pc.Advances)
            {
                var from = attacker.Pos;
                attacker.Pos = defender.Pos;
                Emit(EventKind.Moved, attacker.Id, from, attacker.Pos);
            }
            // Side/Unit/To = the captured unit; OtherUnit = the captor; Flag = the captor was recruited during the match.
            AddLog(LogKind.UnitCaptured, defender.Side, unit: defender.Type, to: defender.Pos,
                otherUnit: attacker.Type, flag: attacker.RecruitedTurn >= 0);
            var captor = Get(attacker.Side);
            captor.CapturedThisTurn = true;
            captor.CaptorId = attacker.Id;
            if (reaction == CardId.WarAlarm) DrawAndLog(Get(defender.Side), 2);

            if (defender.Type == UnitType.Sovereign)
            {
                Winner = attacker.Side;
                Phase = Phase.GameOver;
                AddLog(LogKind.Victory, attacker.Side);
                Emit(EventKind.GameOver, attacker.Id);
            }
        }

        void Block(PendingCapture pc, CardId card, bool byEquipment)
        {
            // Card = blocking reaction; Flag = blocked by equipped protection instead.
            AddLog(LogKind.Blocked, pc.Defender.Side, card: card, flag: byEquipment);
            Emit(EventKind.Blocked, pc.Attacker.Id, pc.From, pc.Target);
        }

        public bool EndTurn()
        {
            if (!CanEndTurn) return false;
            var p = CurrentPlayer;
            p.WorstDeficit = Math.Max(p.WorstDeficit, Material(Current.Other()) - Material(Current));
            StartTurn(Current.Other());
            return true;
        }

        /// <summary>The recruit cost of a side's units on the board, Sovereign excluded.</summary>
        public int Material(Side side)
        {
            int total = 0;
            foreach (var u in _units)
                if (u.Side == side) total += Cost(u.Type);
            return total;
        }

        void StartTurn(Side side)
        {
            Turn++;
            Current = side;
            Phase = Phase.Maneuvers;
            bool roundStart = Turn % 2 == 1;
            if (roundStart) StrikeLightning();

            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (Turn < _markers[i].ExpiresTurn) continue;
                Emit(EventKind.MarkerRemoved, -1, _markers[i].Pos, _markers[i].Pos);
                _markers.RemoveAt(i);
            }
            if (roundStart && HasCondition(CardId.LightningStorm)) MarkLightning();

            var p = Get(side);
            int before = p.Morale;
            p.Morale = Math.Min(MaxMorale, p.Morale + MoralePerTurn + (p.WagonReady ? WagonMorale : 0));
            p.WagonReady = false;
            foreach (var each in _players)
            {
                each.CapturedThisTurn = false;
                each.CaptorId = 0;
                each.SovereignMoves = 0;
            }
            p.MoveMade = p.BannerUsed = false;
            p.ExtraMoves = 0;
            foreach (var u in _units)
            {
                u.MovedThisTurn = false;
                u.Jumped = false;
            }
            int gained = p.Morale - before;

            bool dominion = HoldsDominion(side);
            int dominionGain = 0;
            if (dominion)
            {
                int held = p.Morale;
                p.Morale = Math.Min(MaxMorale, p.Morale + DominionMorale);
                dominionGain = p.Morale - held;
            }

            bool drew = Draw(p);
            // Amount = Morale gained, the dominion's excluded; Flag = a card was drawn.
            AddLog(LogKind.Preparation, side, amount: gained, flag: drew);
            // Amount = Morale gained, 0 when already at the cap.
            if (dominion) AddLog(LogKind.Dominion, side, amount: dominionGain);
            Emit(EventKind.TurnStarted);
        }

        /// <summary>The first turn after the end of the round <paramref name="roundsLater"/> rounds from now.</summary>
        int RoundEnd(int roundsLater) => 2 * (Round + roundsLater) + 1;

        void AddMarker(MarkerKind kind, Coord c, Side owner, int expiresTurn)
        {
            _markers.Add(new Marker { Kind = kind, Pos = c, Owner = owner, ExpiresTurn = expiresTurn });
            Emit(EventKind.MarkerPlaced, -1, c, c);
        }

        void ClearLightning()
        {
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (_markers[i].Kind != MarkerKind.Lightning) continue;
                Emit(EventKind.MarkerRemoved, -1, _markers[i].Pos, _markers[i].Pos);
                _markers.RemoveAt(i);
            }
        }

        /// <summary>Three squares are drawn and whoever played the storm marks the one that hurts the enemy most.</summary>
        void MarkLightning()
        {
            var squares = new List<Coord>();
            for (int x = 0; x < Size; x++)
                for (int y = 0; y < Size; y++)
                {
                    var c = new Coord(x, y);
                    if (At(c)?.Type != UnitType.Sovereign) squares.Add(c);
                }
            var owner = ConditionOwner(CardId.LightningStorm);
            Coord mark = default;
            int best = int.MinValue;
            for (int i = 0; i < LightningCandidates && squares.Count > 0; i++)
            {
                int k = _rng.Next(squares.Count);
                var c = squares[k];
                squares.RemoveAt(k);
                var victim = At(c);
                int score = victim == null ? 0 : (Cost(victim.Type) + 1) * (victim.Side == owner ? -1 : 1);
                if (score <= best) continue;
                best = score;
                mark = c;
            }
            AddMarker(MarkerKind.Lightning, mark, owner, int.MaxValue);
            AddLog(LogKind.LightningMarked, owner, to: mark);
        }

        void StrikeLightning()
        {
            Coord? mark = null;
            foreach (var m in _markers) if (m.Kind == MarkerKind.Lightning) mark = m.Pos;
            if (!mark.HasValue) return;
            ClearLightning();
            var victim = At(mark.Value);
            bool hit = victim != null && victim.Type != UnitType.Sovereign;
            if (hit)
            {
                _units.Remove(victim);
                Emit(EventKind.Captured, victim.Id, victim.Pos, victim.Pos);
            }
            // Flag = a unit was struck (Side/Unit = that unit).
            AddLog(LogKind.LightningStruck, hit ? victim.Side : Current, unit: hit ? victim.Type : default,
                to: mark.Value, flag: hit);
        }

        void AddCondition(CardId card, Side owner)
        {
            if (_conditions.Count == MaxConditions) RemoveCondition(_conditions[0], displaced: true);
            _conditions.Add(card);
            _conditionOwners.Add(owner);
        }

        void RemoveCondition(CardId card, bool displaced)
        {
            int index = _conditions.IndexOf(card);
            _conditions.RemoveAt(index);
            _conditionOwners.RemoveAt(index);
            if (card == CardId.LightningStorm) ClearLightning();
            // Flag = pushed out by a new condition rather than dispelled.
            AddLog(LogKind.WeatherCleared, Current, card: card, flag: displaced);
        }

        bool Draw(Player p)
        {
            if (p.Deck.Count == 0) return false;
            p.Hand.Add(p.Deck[p.Deck.Count - 1]);
            p.Deck.RemoveAt(p.Deck.Count - 1);
            return true;
        }

        int Draw(Player p, int count)
        {
            int drawn = 0;
            while (drawn < count && Draw(p)) drawn++;
            return drawn;
        }

        void DrawAndLog(Player p, int count)
        {
            int drawn = Draw(p, count);
            // Amount = cards drawn.
            if (drawn > 0) AddLog(LogKind.CardDrawn, p.Side, amount: drawn);
        }

        public static int PickCount(CardId card) => card switch
        {
            CardId.ReinforcedShield or CardId.ReinforcedArmor or CardId.WarHammer or CardId.CampaignHorseshoes
                or CardId.CrossbowPavise or CardId.MarshalsBanner or CardId.JoustingLance or CardId.CavalryFeint
                or CardId.PiercingBolts or CardId.WickerShield
                or CardId.ImprovisedPalisade or CardId.ShallowDitch or CardId.Campfire or CardId.BorderReinforcement => 1,
            CardId.CrossbowVolley or CardId.SiegeOrder or CardId.Fireball or CardId.ExtraRations or CardId.LineSwap
                or CardId.AntiCavalryStakes or CardId.FlankManeuver or CardId.MountedPatrol or CardId.FrontalShot
                or CardId.FieldRam or CardId.RoyalEscort or CardId.ColumnMarch
                or CardId.FrontalAssault or CardId.TranspositionRitual => 2,
            CardId.CoordinatedAdvance => 4,
            _ => 0,
        };

        /// <summary>Anti-Cavalry Stakes may stop after its first square ("up to 2").</summary>
        public static bool PicksComplete(CardId card, int picks) =>
            picks == PickCount(card) || (card == CardId.AntiCavalryStakes && picks == 1);

        public static bool CountsAsMove(CardId card) =>
            card is CardId.CrossbowVolley or CardId.SiegeOrder or CardId.CoordinatedAdvance or CardId.LineSwap
                or CardId.FlankManeuver or CardId.MountedPatrol or CardId.FrontalShot or CardId.FieldRam
                or CardId.RoyalEscort or CardId.ColumnMarch or CardId.FrontalAssault or CardId.BorderReinforcement
                or CardId.TranspositionRitual;

        public static bool DeclaresCapture(CardId card) =>
            card is CardId.CrossbowVolley or CardId.SiegeOrder or CardId.Fireball or CardId.FrontalShot
                or CardId.FrontalAssault;

        /// <summary>A Tactic involving an allied Infantry next to a Marshal's Banner costs 1 less.</summary>
        public int CardCost(CardId card, IReadOnlyList<Coord> picks)
        {
            int cost = CardCatalog.Get(card).Cost;
            foreach (var c in picks)
            {
                var u = At(c);
                if (u != null && Banners(card, u)) return Math.Max(0, cost - 1);
            }
            return cost;
        }

        bool Banners(CardId card, Unit target)
        {
            if (CardCatalog.Get(card).Kind != CardKind.Tactic || target.Type != UnitType.Infantry || target.Side != Current
                || CurrentPlayer.BannerUsed)
                return false;
            foreach (var u in _units)
                if (u.HasBanner && u.Side == target.Side && Distance(u.Pos, target.Pos) == 1) return true;
            return false;
        }

        public bool CanPlay(CardId card)
        {
            var p = CurrentPlayer;
            var info = CardCatalog.Get(card);
            if (Phase != Phase.Maneuvers || info.IsReaction || !p.Hand.Contains(card)) return false;
            // The banner's discount depends on the picks, so only the final pick is held to the exact cost.
            bool bannered = info.Kind == CardKind.Tactic && !p.BannerUsed && _units.Exists(u => u.HasBanner && u.Side == Current);
            if (p.Morale < info.Cost - (bannered ? 1 : 0)) return false;
            if (CountsAsMove(card) && p.MoveMade) return false;
            if (info.IsWeather) return !HasCondition(card);
            switch (card)
            {
                case CardId.SeersOmen:
                case CardId.ScoutsAhead:
                case CardId.RoyalMessenger:
                    return p.Deck.Count > 0;
                case CardId.OracleEcho: return EchoOptions(p).Count > 0;
                case CardId.RecoverArms: return ArmsOptions(p).Count > 0;
                case CardId.ResourceRedistribution: return p.Hand.Count > 1 && p.Deck.Count > 0;
                case CardId.ForcedMarch: return !HasCondition(CardId.Blizzard);
                case CardId.SupplyWagon: return !p.WagonReady;
                case CardId.SpoilsOfWar: return p.CapturedThisTurn;
                case CardId.DawnPrayer: return _conditions.Count > 0 || p.Deck.Count > 0;
                case CardId.AdvanceSignal:
                    return p.CapturedThisTurn && _units.Exists(u => u.Side == Current && u.Type == UnitType.Infantry
                        && u.Id != p.CaptorId && CanAct(u) && BonusAllowed(u)
                        && (Reach(u, captures: false).Count > 0 || Reach(u, captures: true).Count > 0));
                case CardId.BorderReinforcement when !p.Reserve.TryGetValue(UnitType.Infantry, out int left) || left == 0:
                    return false;
            }
            return PickCount(card) == 0 || CardTargets(card, Array.Empty<Coord>()).Count > 0;
        }

        public List<Coord> CardTargets(CardId card, IReadOnlyList<Coord> picks)
        {
            var result = new List<Coord>();
            var first = picks.Count > 0 ? At(picks[0]) : null;

            void Own(Predicate<Unit> match)
            {
                foreach (var u in _units) if (u.Side == Current && match(u)) result.Add(u.Pos);
            }

            void Squares(Predicate<Coord> match)
            {
                for (int x = 0; x < Size; x++)
                    for (int y = 0; y < Size; y++)
                        if (match(new Coord(x, y))) result.Add(new Coord(x, y));
            }

            void Pairs(Predicate<Unit> who, Func<Unit, List<Coord>> where)
            {
                if (picks.Count == 0) Own(u => who(u) && where(u).Count > 0);
                else if (first != null) result.AddRange(where(first));
            }

            switch (card)
            {
                case CardId.ReinforcedShield: Own(u => u.Protection == 0); break;
                case CardId.ReinforcedArmor: Own(u => u.Type == UnitType.SiegeEngineers && u.RangedProtection == 0); break;
                case CardId.CrossbowPavise: Own(u => u.Type == UnitType.Crossbowmen && u.RangedProtection == 0); break;
                case CardId.WarHammer:
                    Own(u => (u.Type == UnitType.Cavalry || u.Type == UnitType.Marshal) && !u.HasHammer);
                    break;
                case CardId.CampaignHorseshoes: Own(u => u.Type == UnitType.Cavalry && !u.HasHorseshoes); break;
                case CardId.JoustingLance: Own(u => u.Type == UnitType.Cavalry && !u.HasLance); break;
                case CardId.MarshalsBanner: Own(u => u.Type == UnitType.Marshal && !u.HasBanner); break;
                case CardId.CavalryFeint: Own(u => u.Type == UnitType.Cavalry && u.FeintTurn != Turn); break;
                case CardId.PiercingBolts: Own(u => u.Type == UnitType.Crossbowmen && !u.HasPiercing); break;
                case CardId.WickerShield: Own(u => u.Type == UnitType.Infantry && u.RangedProtection == 0); break;

                case CardId.ImprovisedPalisade:
                    Squares(c => CanBuild(c) && NextToOwn(c, UnitType.Infantry, UnitType.SiegeEngineers));
                    break;
                case CardId.ShallowDitch: Squares(c => CanBuild(c) && NextToOwn(c, UnitType.SiegeEngineers)); break;
                case CardId.Campfire:
                    Squares(c => CanBuild(c) && NextToOwn(c, UnitType.Infantry, UnitType.SiegeEngineers));
                    break;
                case CardId.BorderReinforcement:
                    Squares(c => c.Y == ThirdRank && IsFree(c) && NextToOwn(c, UnitType.Infantry));
                    break;
                case CardId.AntiCavalryStakes:
                    if (picks.Count == 0) Squares(c => CanBuild(c) && NextToOwn(c, UnitType.Infantry));
                    else Squares(c => c != picks[0] && CanBuild(c) && SharedInfantry(c, picks[0]));
                    break;

                case CardId.CrossbowVolley:
                case CardId.SiegeOrder:
                {
                    var type = card == CardId.CrossbowVolley ? UnitType.Crossbowmen : UnitType.SiegeEngineers;
                    var dirs = card == CardId.CrossbowVolley ? s_diagonal : s_orthogonal;
                    if (picks.Count == 0) Own(u => u.Type == type && CanAct(u) && ShotTargets(u, dirs).Count > 0);
                    else result.AddRange(ShotTargets(first, dirs));
                    break;
                }
                case CardId.Fireball:
                    if (picks.Count == 0) Own(u => FireballTargets(u).Count > 0);
                    else result.AddRange(FireballTargets(first));
                    break;

                case CardId.ExtraRations:
                    if (picks.Count == 0) Own(u => u.MovedThisTurn && ExtraStepAllowed(u) && StepSquares(u).Count > 0);
                    else result.AddRange(StepSquares(first));
                    break;

                case CardId.LineSwap: Pairs(Swappable, SwapPartners); break;
                case CardId.FlankManeuver: Pairs(u => u.Type == UnitType.Infantry && CanAct(u), LateralSquares); break;
                case CardId.MountedPatrol: Pairs(u => u.Type == UnitType.Cavalry && CanAct(u), PatrolSquares); break;
                case CardId.FrontalShot: Pairs(u => u.Type == UnitType.Crossbowmen && CanAct(u), PointBlankTargets); break;
                case CardId.FieldRam: Pairs(u => u.Type == UnitType.SiegeEngineers && CanAct(u), RamSquares); break;
                case CardId.RoyalEscort: Pairs(u => u.Type == UnitType.Sovereign && CanAct(u), EscortPartners); break;
                case CardId.ColumnMarch: Pairs(u => u.Type == UnitType.Infantry && CanAct(u), ColumnSquares); break;
                case CardId.FrontalAssault: Pairs(u => u.Type == UnitType.Infantry && CanAct(u), AssaultTargets); break;
                case CardId.TranspositionRitual: Pairs(u => u.Type != UnitType.Sovereign && CanAct(u), RitualPartners); break;

                case CardId.CoordinatedAdvance:
                    switch (picks.Count)
                    {
                        case 0:
                            Own(u => u.Type == UnitType.Infantry && CanAct(u) && Reach(u, captures: false).Count > 0);
                            break;
                        case 1: result.AddRange(Reach(first, captures: false)); break;
                        case 2:
                            Own(u => u.Type == UnitType.Infantry && u != first && CanAct(u)
                                && AdvanceAfter(first, picks[1], u).Count > 0);
                            break;
                        default: result.AddRange(AdvanceAfter(first, picks[1], At(picks[2]))); break;
                    }
                    break;
            }

            if (picks.Count == PickCount(card) - 1)
            {
                var full = new List<Coord>(picks) { default };
                result.RemoveAll(c =>
                {
                    full[full.Count - 1] = c;
                    return CurrentPlayer.Morale < CardCost(card, full);
                });
            }
            return result;
        }

        int ThirdRank => Current == Side.White ? 2 : Size - 3;

        List<Coord> PatrolSquares(Unit u)
        {
            var result = new List<Coord>();
            foreach (var d in s_orthogonal)
                if (IsFree(u.Pos + d) && CanEnd(u, u.Pos + d)) result.Add(u.Pos + d);
            return result;
        }

        List<Coord> PointBlankTargets(Unit shooter)
        {
            var result = new List<Coord>();
            foreach (var d in s_orthogonal)
            {
                var c = shooter.Pos + d;
                var occupant = c.InBoard ? At(c) : null;
                if (occupant != null && occupant.Side != shooter.Side && occupant.Type != UnitType.Sovereign && !BlocksShot(c))
                    result.Add(c);
            }
            return result;
        }

        List<Coord> RamSquares(Unit engineers)
        {
            var result = new List<Coord>();
            foreach (var d in s_orthogonal)
                if (HasMarker(engineers.Pos + d, MarkerKind.Palisade)) result.Add(engineers.Pos + d);
            return result;
        }

        List<Coord> EscortPartners(Unit sovereign)
        {
            var result = new List<Coord>();
            foreach (var d in s_all)
            {
                var other = At(sovereign.Pos + d);
                if (other != null && other.Side == sovereign.Side && other.Type == UnitType.Infantry && CanAct(other))
                    result.Add(other.Pos);
            }
            return result;
        }

        List<Coord> ColumnSquares(Unit infantry)
        {
            var step = new Coord(0, infantry.Side.Forward());
            var result = new List<Coord>();
            if (IsFree(infantry.Pos + step) && IsFree(infantry.Pos + step * 2)) result.Add(infantry.Pos + step * 2);
            return result;
        }

        List<Coord> AssaultTargets(Unit infantry)
        {
            var c = infantry.Pos + new Coord(0, infantry.Side.Forward());
            var occupant = c.InBoard ? At(c) : null;
            var result = new List<Coord>();
            if (occupant != null && occupant.Side != infantry.Side && occupant.Type != UnitType.Sovereign) result.Add(c);
            return result;
        }

        List<Coord> RitualPartners(Unit u)
        {
            var result = new List<Coord>();
            foreach (var other in _units)
                if (other != u && other.Side == u.Side && other.Type != UnitType.Sovereign && CanAct(other)
                    && Distance(other.Pos, u.Pos) <= 2)
                    result.Add(other.Pos);
            return result;
        }

        bool NextToOwn(Coord c, params UnitType[] types)
        {
            foreach (var u in _units)
                if (u.Side == Current && Array.IndexOf(types, u.Type) >= 0 && Distance(u.Pos, c) == 1) return true;
            return false;
        }

        bool SharedInfantry(Coord a, Coord b)
        {
            foreach (var u in _units)
                if (u.Side == Current && u.Type == UnitType.Infantry && Distance(u.Pos, a) == 1 && Distance(u.Pos, b) == 1)
                    return true;
            return false;
        }

        List<Coord> ShotTargets(Unit shooter, Coord[] dirs)
        {
            var result = new List<Coord>();
            if (shooter == null) return result;
            int range = HasCondition(CardId.Gale) ? Math.Max(1, ShotRange - 1) : ShotRange;
            bool fog = HasCondition(CardId.Fog);
            if (fog) range = Math.Min(range, SightRange);
            foreach (var d in dirs)
                for (int step = 1; step <= range; step++)
                {
                    var c = shooter.Pos + d * step;
                    if (!c.InBoard || BlocksShot(c)) break;
                    var occupant = At(c);
                    if (occupant == null) continue;
                    bool observed = Observed(shooter.Side, c);
                    bool seen = (!fog || observed) && (step <= SightRange || !HasCondition(CardId.MoonlessNight) || observed);
                    if (occupant.Side != shooter.Side && occupant.Type != UnitType.Sovereign && seen) result.Add(c);
                    break;
                }
            return result;
        }

        bool Observed(Side side, Coord c)
        {
            foreach (var u in _units) if (u.Side == side && Distance(u.Pos, c) == 1) return true;
            return false;
        }

        List<Coord> FireballTargets(Unit caster)
        {
            var result = new List<Coord>();
            if (caster == null) return result;
            int range = HasCondition(CardId.Downpour) ? DownpourFireballRange : FireballRange;
            foreach (var u in _units)
                if (u.Side != caster.Side && (u.Type == UnitType.Infantry || u.Type == UnitType.Crossbowmen)
                    && Distance(u.Pos, caster.Pos) <= range)
                    result.Add(u.Pos);
            return result;
        }

        bool Swappable(Unit u) => u.Type == UnitType.Infantry && CanAct(u);

        List<Coord> SwapPartners(Unit u)
        {
            var result = new List<Coord>();
            if (u == null) return result;
            foreach (var d in s_all)
            {
                var other = At(u.Pos + d);
                if (other != null && other.Side == u.Side && Swappable(other)) result.Add(other.Pos);
            }
            return result;
        }

        List<Coord> AdvanceAfter(Unit first, Coord firstTo, Unit second)
        {
            if (second == null) return new List<Coord>();
            var from = first.Pos;
            first.Pos = firstTo;
            var result = Reach(second, captures: false);
            first.Pos = from;
            return result;
        }

        static List<CardId> EchoOptions(Player p) => DiscardOptions(p, info => info.Kind != CardKind.Arcane);

        static List<CardId> ArmsOptions(Player p) => DiscardOptions(p, info => info.Kind == CardKind.Equipment);

        /// <summary>Distinct matching cards of the discard, most recent first.</summary>
        static List<CardId> DiscardOptions(Player p, Predicate<CardInfo> match)
        {
            var result = new List<CardId>();
            for (int i = p.Discard.Count - 1; i >= 0; i--)
            {
                var id = p.Discard[i];
                if (match(CardCatalog.Get(id)) && !result.Contains(id)) result.Add(id);
            }
            return result;
        }

        public bool PlayCard(CardId card, IReadOnlyList<Coord> picks)
        {
            if (!CanPlay(card) || !PicksComplete(card, picks.Count)) return false;
            var chosen = new List<Coord>();
            foreach (var pick in picks)
            {
                if (!CardTargets(card, chosen).Contains(pick)) return false;
                chosen.Add(pick);
            }

            var p = CurrentPlayer;
            int cost = CardCost(card, picks);
            if (p.Morale < cost) return false;
            p.Morale -= cost;
            p.Hand.Remove(card);
            p.Discard.Add(card);
            if (cost < CardCatalog.Get(card).Cost) p.BannerUsed = true;
            if (CountsAsMove(card)) p.MoveMade = true;
            var target = picks.Count > 0 ? At(picks[0]) : null;
            // Flag = the card targets a unit (Unit/To = that unit).
            AddLog(LogKind.CardPlayed, Current, card: card, flag: target != null,
                unit: target?.Type ?? default, to: target?.Pos ?? default);
            Emit(EventKind.CardPlayed, target?.Id ?? -1);

            switch (card)
            {
                case CardId.ReinforcedShield: Equip(target, u => u.Protection = 1); break;
                case CardId.ReinforcedArmor: Equip(target, u => u.RangedProtection = 2); break;
                case CardId.CrossbowPavise: Equip(target, u => u.RangedProtection = 1); break;
                case CardId.WarHammer: Equip(target, u => u.HasHammer = true); break;
                case CardId.CampaignHorseshoes: Equip(target, u => u.HasHorseshoes = true); break;
                case CardId.JoustingLance: Equip(target, u => u.HasLance = true); break;
                case CardId.MarshalsBanner: Equip(target, u => u.HasBanner = true); break;
                case CardId.PiercingBolts: Equip(target, u => u.HasPiercing = true); break;
                case CardId.WickerShield: Equip(target, u => u.RangedProtection = 1); break;
                case CardId.CavalryFeint: target.FeintTurn = Turn; break;

                case CardId.ImprovisedPalisade: Fortify(card, MarkerKind.Palisade, picks, Turn + FortificationTurns); break;
                case CardId.ShallowDitch: Fortify(card, MarkerKind.Ditch, picks, Turn + FortificationTurns); break;
                case CardId.AntiCavalryStakes: Fortify(card, MarkerKind.Stakes, picks, RoundEnd(1)); break;
                case CardId.Campfire: Fortify(card, MarkerKind.Smoke, picks, Turn + CampfireTurns); break;

                case CardId.ForcedMarch:
                case CardId.AdvanceSignal:
                    GrantExtraMove(card);
                    break;
                case CardId.ExtraRations:
                    Shift(target, picks[1], LogKind.ExtraStep);
                    break;
                case CardId.CrossbowVolley:
                case CardId.SiegeOrder:
                case CardId.Fireball:
                case CardId.FrontalShot:
                case CardId.FrontalAssault:
                {
                    bool piercing = target.HasPiercing && card is CardId.CrossbowVolley or CardId.FrontalShot;
                    if (piercing) target.HasPiercing = false;
                    StartCapture(target, At(picks[1]), card, piercing);
                    break;
                }
                case CardId.LineSwap:
                case CardId.RoyalEscort:
                case CardId.TranspositionRitual:
                    Swap(target, At(picks[1]));
                    break;
                case CardId.FlankManeuver:
                case CardId.MountedPatrol:
                case CardId.ColumnMarch:
                    target.MovedThisTurn = true;
                    Shift(target, picks[1], LogKind.Moved);
                    break;
                case CardId.FieldRam:
                    Demolish(picks[1]);
                    target.MovedThisTurn = true;
                    Shift(target, picks[1], LogKind.Moved);
                    break;
                case CardId.BorderReinforcement:
                {
                    p.Reserve[UnitType.Infantry]--;
                    var recruit = Place(Current, UnitType.Infantry, picks[0]);
                    recruit.RecruitedTurn = Turn;
                    AddLog(LogKind.Recruited, Current, unit: UnitType.Infantry, to: picks[0]);
                    Emit(EventKind.Recruited, recruit.Id, picks[0], picks[0]);
                    break;
                }
                case CardId.CoordinatedAdvance:
                {
                    var second = At(picks[2]);
                    target.MovedThisTurn = second.MovedThisTurn = true;
                    Shift(target, picks[1], LogKind.Moved);
                    Shift(second, picks[3], LogKind.Moved);
                    break;
                }

                case CardId.SeersOmen:
                case CardId.ScoutsAhead:
                    _foresight.Clear();
                    for (int i = 0; i < (card == CardId.SeersOmen ? 3 : 2) && p.Deck.Count > 0; i++)
                    {
                        _foresight.Add(p.Deck[p.Deck.Count - 1]);
                        p.Deck.RemoveAt(p.Deck.Count - 1);
                    }
                    OpenForesight(card);
                    break;
                case CardId.OracleEcho:
                case CardId.RecoverArms:
                case CardId.ResourceRedistribution:
                    _foresight.Clear();
                    _foresight.AddRange(card switch
                    {
                        CardId.OracleEcho => EchoOptions(p),
                        CardId.RecoverArms => ArmsOptions(p),
                        _ => p.Hand,
                    });
                    OpenForesight(card);
                    break;
                case CardId.SupplyWagon:
                    p.WagonReady = true;
                    break;
                case CardId.SpoilsOfWar:
                    p.Morale = Math.Min(MaxMorale, p.Morale + SpoilsMorale);
                    break;
                case CardId.RoyalMessenger:
                    DrawAndLog(p, 2);
                    break;
                case CardId.DawnPrayer:
                    if (_conditions.Count > 0) RemoveCondition(_conditions[_conditions.Count - 1], displaced: false);
                    else DrawAndLog(p, 1);
                    break;

                default:
                    if (CardCatalog.Get(card).IsWeather) AddCondition(card, Current);
                    break;
            }
            return true;
        }

        void Swap(Unit a, Unit b)
        {
            var from = a.Pos;
            var to = b.Pos;
            a.Pos = to;
            b.Pos = from;
            // Unit/From and OtherUnit/To = the two units before the swap.
            AddLog(LogKind.Swapped, Current, unit: a.Type, from: from, otherUnit: b.Type, to: to);
            Emit(EventKind.Moved, a.Id, from, to);
            Emit(EventKind.Moved, b.Id, to, from);
        }

        void Demolish(Coord c)
        {
            for (int i = _markers.Count - 1; i >= 0; i--)
            {
                if (_markers[i].Pos != c || _markers[i].Kind != MarkerKind.Palisade) continue;
                Emit(EventKind.MarkerRemoved, -1, c, c);
                _markers.RemoveAt(i);
            }
            AddLog(LogKind.Demolished, Current, card: CardId.FieldRam, to: c);
        }

        void Equip(Unit target, Action<Unit> gear)
        {
            gear(target);
            Emit(EventKind.Equipped, target.Id, target.Pos, target.Pos);
        }

        void Fortify(CardId card, MarkerKind kind, IReadOnlyList<Coord> squares, int expiresTurn)
        {
            foreach (var c in squares)
            {
                AddMarker(kind, c, Current, expiresTurn);
                AddLog(LogKind.Fortified, Current, card: card, to: c);
            }
        }

        void OpenForesight(CardId card)
        {
            ForesightCard = card;
            ForesightBySovereign = false;
            Phase = Phase.Foresight;
        }

        public bool ChooseForesight(int index)
        {
            if (Phase != Phase.Foresight || index < 0 || index >= _foresight.Count) return false;
            var p = CurrentPlayer;
            var chosen = _foresight[index];
            switch (ForesightBySovereign ? (CardId?)null : ForesightCard)
            {
                case CardId.OracleEcho:
                    p.Discard.Remove(chosen);
                    p.Deck.Add(chosen);
                    break;
                case CardId.RecoverArms:
                    p.Discard.Remove(chosen);
                    p.Hand.Add(chosen);
                    break;
                case CardId.ResourceRedistribution:
                    p.Hand.Remove(chosen);
                    p.Discard.Add(chosen);
                    Draw(p, 2);
                    break;
                default:
                    for (int i = 0; i < _foresight.Count; i++)
                        if (i != index) p.Deck.Insert(0, _foresight[i]);
                    p.Hand.Add(chosen);
                    break;
            }
            _foresight.Clear();
            Phase = Phase.Maneuvers;
            // Card = the card that opened the choice; Flag = it was the War Council instead, and Card is unset.
            AddLog(LogKind.ForesightDrawn, Current, card: ForesightBySovereign ? default : ForesightCard,
                flag: ForesightBySovereign);
            ForesightBySovereign = false;
            return true;
        }

        public SovereignStatus SovereignState(Side side)
        {
            var p = Get(side);
            if (p.Sovereign == SovereignId.None) return SovereignStatus.NoPower;
            if (p.SovereignUsed) return SovereignStatus.Used;
            if (Phase == Phase.GameOver) return SovereignStatus.WrongPhase;
            if (Current != side) return SovereignStatus.NotYourTurn;
            if (Phase != Phase.Maneuvers) return SovereignStatus.WrongPhase;
            return p.Sovereign switch
            {
                SovereignId.Conqueror => HasSovereignMove() ? SovereignStatus.Ready : SovereignStatus.NoTarget,
                SovereignId.Guardian => GuardTargets(side).Count > 0 ? SovereignStatus.Ready : SovereignStatus.NoTarget,
                SovereignId.Strategist => p.Deck.Count > 0 ? SovereignStatus.Ready : SovereignStatus.EmptyDeck,
                SovereignId.Arcane => _conditions.Count > 0 || DispelMarkers().Count > 0
                    ? SovereignStatus.Ready : SovereignStatus.NoTarget,
                SovereignId.Diplomat => p.Morale < MaxMorale ? SovereignStatus.Ready : SovereignStatus.MoraleFull,
                _ => SovereignStatus.NoPower,
            };
        }

        bool HasSovereignMove()
        {
            var p = CurrentPlayer;
            foreach (var type in Recruitable)
                if (p.Reserve.TryGetValue(type, out int left) && left > 0 && p.Morale >= Cost(type)
                    && RecruitSquares().Count > 0) return true;
            foreach (var u in _units)
                if (CanAct(u) && Reach(u, captures: false).Count > 0) return true;
            return false;
        }

        /// <summary>The side's Infantry next to its Sovereign, diagonals included, still without Protection.</summary>
        public List<Unit> GuardTargets(Side side)
        {
            var result = new List<Unit>();
            var sovereign = _units.Find(u => u.Side == side && u.Type == UnitType.Sovereign);
            if (sovereign == null) return result;
            foreach (var u in _units)
                if (u.Side == side && u.Type == UnitType.Infantry && u.Protection == 0
                    && Distance(u.Pos, sovereign.Pos) == 1) result.Add(u);
            return result;
        }

        /// <summary>Markers the Arcane can lift: anything built or thrown, never the storm's lightning.</summary>
        public List<Marker> DispelMarkers() => _markers.FindAll(m => m.Kind != MarkerKind.Lightning);

        /// <summary>
        /// Spends the current player's once-per-match power. The Guardian names the Infantry's square; the Arcane names
        /// either a condition or a marker by square and kind. False, with nothing changed, when it cannot resolve.
        /// </summary>
        public bool UseSovereign(Coord? square = null, MarkerKind? marker = null, CardId? condition = null)
        {
            if (SovereignState(Current) != SovereignStatus.Ready) return false;
            var p = CurrentPlayer;
            var power = p.Sovereign;
            switch (power)
            {
                case SovereignId.Conqueror:
                    p.SovereignUsed = true;
                    p.SovereignMoves = 1;
                    AddLog(LogKind.SovereignPower, Current, power: power);
                    break;

                case SovereignId.Guardian:
                {
                    var target = square is Coord c ? At(c) : null;
                    if (target == null || !GuardTargets(Current).Contains(target)) return false;
                    p.SovereignUsed = true;
                    // Unit/To = the Infantry that is now protected.
                    AddLog(LogKind.SovereignPower, Current, unit: target.Type, to: target.Pos, power: power);
                    Equip(target, u => u.Protection = 1);
                    break;
                }

                case SovereignId.Strategist:
                {
                    p.SovereignUsed = true;
                    int count = Math.Min(3, p.Deck.Count);
                    // Amount = cards looked at, the only thing the opponent learns.
                    AddLog(LogKind.SovereignPower, Current, amount: count, power: power);
                    if (count == 1)
                    {
                        Draw(p);
                        AddLog(LogKind.ForesightDrawn, Current, flag: true);
                        break;
                    }
                    _foresight.Clear();
                    for (int i = 0; i < count; i++)
                    {
                        _foresight.Add(p.Deck[p.Deck.Count - 1]);
                        p.Deck.RemoveAt(p.Deck.Count - 1);
                    }
                    ForesightCard = default;
                    ForesightBySovereign = true;
                    Phase = Phase.Foresight;
                    break;
                }

                case SovereignId.Arcane:
                    if (condition is CardId card)
                    {
                        if (!_conditions.Contains(card) || square != null || marker != null) return false;
                        p.SovereignUsed = true;
                        // Card = the condition dispelled; its own WeatherCleared entry follows.
                        AddLog(LogKind.SovereignPower, Current, card: card, power: power);
                        RemoveCondition(card, displaced: false);
                        break;
                    }
                    if (square is not Coord at || marker is not MarkerKind kind || kind == MarkerKind.Lightning) return false;
                    int index = _markers.FindIndex(m => m.Pos == at && m.Kind == kind);
                    if (index < 0) return false;
                    p.SovereignUsed = true;
                    // Flag = a marker went, of kind Amount on square To.
                    AddLog(LogKind.SovereignPower, Current, to: at, amount: (int)kind, flag: true, power: power);
                    _markers.RemoveAt(index);
                    Emit(EventKind.MarkerRemoved, -1, at, at);
                    break;

                case SovereignId.Diplomat:
                {
                    p.SovereignUsed = true;
                    int before = p.Morale;
                    p.Morale = Math.Min(MaxMorale, p.Morale + 2);
                    // Amount = Morale actually gained.
                    AddLog(LogKind.SovereignPower, Current, amount: p.Morale - before, power: power);
                    break;
                }

                default:
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Ends the match at once in favour of the other side, whatever phase it is in. No command or card does this:
        /// it is the hook for tools such as the Editor's debug menu. False if the match was already over.
        /// </summary>
        public bool Resign(Side side)
        {
            if (Phase == Phase.GameOver) return false;
            var winner = side.Other();
            Pending = null;
            Winner = winner;
            Phase = Phase.GameOver;
            AddLog(LogKind.Victory, winner);
            var sovereign = _units.Find(u => u.Side == winner && u.Type == UnitType.Sovereign);
            Emit(EventKind.GameOver, sovereign?.Id ?? -1);
            return true;
        }

        void AddLog(LogKind kind, Side side, UnitType unit = default, Coord from = default, Coord to = default,
            UnitType otherUnit = default, CardId card = default, int amount = 0, bool flag = false,
            SovereignId power = default) =>
            _log.Add(new LogEntry(Turn, kind, side, unit, from, to, otherUnit, card, amount, flag, power));

        void Emit(EventKind kind, int unitId = -1, Coord from = default, Coord to = default) =>
            _events.Add(new MatchEvent(kind, unitId, from, to));

        public List<MatchEvent> DrainEvents()
        {
            var copy = new List<MatchEvent>(_events);
            _events.Clear();
            return copy;
        }
    }
}
