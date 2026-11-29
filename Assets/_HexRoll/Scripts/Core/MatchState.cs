using System;
using System.Collections.Generic;

namespace HexRoll.Core
{
    /// <summary>Bir maçın tüm durumu: iki oyuncu ve sıranın kimde olduğu.</summary>
    public sealed class MatchState
    {
        private readonly PlayerState[] _players;

        public Side CurrentSide { get; private set; }

        public MatchState(Side firstSide = Side.Player, int startingStones = GameRules.StartingStones)
        {
            _players = new[] { new PlayerState(startingStones), new PlayerState(startingStones) };
            CurrentSide = firstSide;
        }

        private MatchState(PlayerState player, PlayerState opponent, Side current)
        {
            _players = new[] { player, opponent };
            CurrentSide = current;
        }

        public PlayerState Get(Side side) => _players[(int)side];
        public PlayerState Current => Get(CurrentSide);
        public PlayerState Waiting => Get(CurrentSide.Other());

        public bool IsGameOver => _players[0].IsFinished && _players[1].IsFinished;

        public List<Move> GetLegalMoves(DiceRoll roll) => MoveRules.GetLegalMoves(roll, Current.StonesInHand);

        public void ApplyMove(Move move)
        {
            if (Current.IsFinished) throw new InvalidOperationException("Sıradaki oyuncunun taşı yok.");
            Current.Apply(move);
        }

        public List<int> GetSabotageTargets(DiceRoll roll) => MoveRules.GetSabotageTargets(roll, Waiting);

        public void ApplySabotage(int column) => Waiting.BurnStone(column);

        /// <summary>
        /// Sırayı devreder. Rakibin taşı bittiyse aynı oyuncu oynamaya devam eder
        /// (bekleyen oyuncu zar atamaz).
        /// </summary>
        public void EndTurn()
        {
            if (IsGameOver) return;
            Side next = CurrentSide.Other();
            if (!Get(next).IsFinished) CurrentSide = next;
        }

        /// <summary>Kazanan taraf; berabere ise null. Sadece oyun bittiğinde anlamlıdır.</summary>
        public Side? GetLeader()
        {
            int p = Get(Side.Player).Score;
            int o = Get(Side.Opponent).Score;
            if (p == o) return null;
            return p > o ? Side.Player : Side.Opponent;
        }

        public MatchState Clone() => new MatchState(_players[0].Clone(), _players[1].Clone(), CurrentSide);
    }
}
