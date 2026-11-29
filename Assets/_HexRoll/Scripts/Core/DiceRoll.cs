using System;

namespace HexRoll.Core
{
    public readonly struct DiceRoll
    {
        public readonly int A;
        public readonly int B;

        public DiceRoll(int a, int b)
        {
            if (a < 1 || a > 6) throw new ArgumentOutOfRangeException(nameof(a));
            if (b < 1 || b > 6) throw new ArgumentOutOfRangeException(nameof(b));
            A = a;
            B = b;
        }

        public bool IsDouble => A == B;
        public int Sum => A + B;
        public bool CanCombine => Sum <= GameRules.MaxCombinedSum;

        public static DiceRoll Random(System.Random rng) => new DiceRoll(rng.Next(1, 7), rng.Next(1, 7));

        public override string ToString() => $"{A}-{B}";
    }
}
