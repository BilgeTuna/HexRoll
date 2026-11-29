using HexRoll.AI;

namespace HexRoll.Game
{
    public enum GameMode
    {
        VsEasy,
        VsMedium,
        VsHard,
        /// <summary>Aynı cihazda iki kişi.</summary>
        LocalTwoPlayer
    }

    public enum GamePhase
    {
        Menu,
        WaitingForRoll,
        Rolling,
        SelectingMove,
        PlacingStones,
        SelectingSabotage,
        Burning,
        AIThinking,
        GameOver
    }

    public static class GameModeExtensions
    {
        public static bool HasAI(this GameMode mode) => mode != GameMode.LocalTwoPlayer;

        public static AIDifficulty ToDifficulty(this GameMode mode)
        {
            switch (mode)
            {
                case GameMode.VsMedium: return AIDifficulty.Medium;
                case GameMode.VsHard: return AIDifficulty.Hard;
                default: return AIDifficulty.Easy;
            }
        }

        public static string DisplayName(this GameMode mode)
        {
            switch (mode)
            {
                case GameMode.VsEasy: return "Kolay";
                case GameMode.VsMedium: return "Orta";
                case GameMode.VsHard: return "Zor";
                default: return "2 Kişilik";
            }
        }
    }
}
