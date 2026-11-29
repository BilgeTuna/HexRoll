using System.Collections.Generic;

namespace HexRoll.Core
{
    /// <summary>Hangi hamlelerin ve sabotaj hedeflerinin geçerli olduğunu belirler.</summary>
    public static class MoveRules
    {
        public static List<Move> GetLegalMoves(DiceRoll roll, int stonesInHand)
        {
            var moves = new List<Move>(3);
            if (stonesInHand <= 0) return moves;

            if (stonesInHand >= 2)
            {
                moves.Add(Move.Create(MoveType.Split, roll));
            }
            else
            {
                moves.Add(Move.Create(MoveType.SingleA, roll));
                if (!roll.IsDouble) moves.Add(Move.Create(MoveType.SingleB, roll));
            }

            if (roll.CanCombine) moves.Add(Move.Create(MoveType.Combined, roll));
            return moves;
        }

        /// <summary>
        /// Dokunulan sütuna karşılık gelen hamleyi bulur. Toplam sütunu her zaman iki zardan da
        /// büyük olduğu için bir sütun en fazla bir hamleye denk gelir.
        /// </summary>
        public static bool TryFindMoveForColumn(IReadOnlyList<Move> moves, int column, out Move move)
        {
            for (int i = 0; i < moves.Count; i++)
            {
                if (moves[i].Targets(column))
                {
                    move = moves[i];
                    return true;
                }
            }
            move = default;
            return false;
        }

        /// <summary>
        /// Çift atıldığında yakılabilecek rakip sütunları. Rakibin zar sayısındaki sütununda taş varsa
        /// tek hedef odur; yoksa taş olan her sütun seçilebilir; hiç taş yoksa liste boştur.
        /// </summary>
        public static List<int> GetSabotageTargets(DiceRoll roll, PlayerState victim)
        {
            var targets = new List<int>(GameRules.ColumnCount);
            if (!roll.IsDouble) return targets;

            if (victim.GetCount(roll.A) > 0)
            {
                targets.Add(roll.A);
                return targets;
            }

            for (int c = 1; c <= GameRules.ColumnCount; c++)
            {
                if (victim.GetCount(c) > 0) targets.Add(c);
            }
            return targets;
        }
    }
}
