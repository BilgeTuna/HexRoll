using System;

namespace HexRoll.Core
{
    public enum MoveType
    {
        /// <summary>Zarlar ayrı: A ve B sütunlarına birer taş (çiftte aynı sütuna 2 taş).</summary>
        Split,
        /// <summary>Son taş A sütununa.</summary>
        SingleA,
        /// <summary>Son taş B sütununa.</summary>
        SingleB,
        /// <summary>Zarlar birleşik: toplam sütununa 1 taş.</summary>
        Combined
    }

    public readonly struct Move
    {
        public readonly MoveType Type;
        /// <summary>İlk hedef sütun (1-6).</summary>
        public readonly int ColumnA;
        /// <summary>İkinci hedef sütun, yoksa 0.</summary>
        public readonly int ColumnB;

        private Move(MoveType type, int columnA, int columnB)
        {
            Type = type;
            ColumnA = columnA;
            ColumnB = columnB;
        }

        public int StoneCount => ColumnB > 0 ? 2 : 1;

        public bool Targets(int column) => ColumnA == column || ColumnB == column;

        public int[] TargetColumns() => ColumnB > 0 ? new[] { ColumnA, ColumnB } : new[] { ColumnA };

        public static Move Create(MoveType type, DiceRoll roll)
        {
            switch (type)
            {
                case MoveType.Split: return new Move(type, roll.A, roll.B);
                case MoveType.SingleA: return new Move(type, roll.A, 0);
                case MoveType.SingleB: return new Move(type, roll.B, 0);
                case MoveType.Combined:
                    if (!roll.CanCombine) throw new InvalidOperationException($"{roll} birleştirilemez.");
                    return new Move(type, roll.Sum, 0);
                default: throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        public override string ToString() => ColumnB > 0 ? $"{Type}({ColumnA},{ColumnB})" : $"{Type}({ColumnA})";
    }
}
