namespace HexRoll.Core
{
    /// <summary>Oyunun sabit kuralları. Denge ayarı gerekirse sadece burası değişir.</summary>
    public static class GameRules
    {
        public const int ColumnCount = 6;
        public const int StartingStones = 16;
        public const int PointsPerStone = 1;
        public const int EmptyColumnPenalty = -3;
        /// <summary>Zarlar toplamı bu değere eşit veya küçükse birleştirilebilir.</summary>
        public const int MaxCombinedSum = 6;

        public static bool IsValidColumn(int column) => column >= 1 && column <= ColumnCount;
    }

    /// <summary>Player = alt taraf (sen), Opponent = üst taraf (AI veya 2. oyuncu).</summary>
    public enum Side
    {
        Player = 0,
        Opponent = 1
    }

    public static class SideExtensions
    {
        public static Side Other(this Side side) => side == Side.Player ? Side.Opponent : Side.Player;
    }
}
