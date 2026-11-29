using System;

namespace HexRoll.Core
{
    /// <summary>Bir oyuncunun elindeki taşlar ve 6 sütunundaki taş sayıları.</summary>
    public sealed class PlayerState
    {
        private readonly int[] _columns = new int[GameRules.ColumnCount];

        public int StonesInHand { get; private set; }

        public PlayerState(int startingStones)
        {
            if (startingStones < 0) throw new ArgumentOutOfRangeException(nameof(startingStones));
            StonesInHand = startingStones;
        }

        public bool IsFinished => StonesInHand == 0;

        public int GetCount(int column) => _columns[ToIndex(column)];

        public int StonesOnBoard
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _columns.Length; i++) total += _columns[i];
                return total;
            }
        }

        public int EmptyColumnCount
        {
            get
            {
                int empty = 0;
                for (int i = 0; i < _columns.Length; i++) if (_columns[i] == 0) empty++;
                return empty;
            }
        }

        /// <summary>Anlık puan: her taş +1, her boş sütun -3.</summary>
        public int Score => StonesOnBoard * GameRules.PointsPerStone + EmptyColumnCount * GameRules.EmptyColumnPenalty;

        public void PlaceStone(int column)
        {
            if (StonesInHand <= 0) throw new InvalidOperationException("Elde taş yok.");
            _columns[ToIndex(column)]++;
            StonesInHand--;
        }

        public void Apply(Move move)
        {
            if (move.StoneCount > StonesInHand) throw new InvalidOperationException($"{move} için yeterli taş yok.");
            PlaceStone(move.ColumnA);
            if (move.ColumnB > 0) PlaceStone(move.ColumnB);
        }

        /// <summary>Sütundan 1 taşı oyundan tamamen siler (ele dönmez).</summary>
        public void BurnStone(int column)
        {
            int i = ToIndex(column);
            if (_columns[i] <= 0) throw new InvalidOperationException($"{column}. sütunda yakılacak taş yok.");
            _columns[i]--;
        }

        public PlayerState Clone()
        {
            var copy = new PlayerState(StonesInHand);
            Array.Copy(_columns, copy._columns, _columns.Length);
            return copy;
        }

        private static int ToIndex(int column)
        {
            if (!GameRules.IsValidColumn(column)) throw new ArgumentOutOfRangeException(nameof(column), column, "Sütun 1-6 arası olmalı.");
            return column - 1;
        }
    }
}
