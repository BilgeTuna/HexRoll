using System;
using System.Collections.Generic;
using HexRoll.Core;

namespace HexRoll.AI
{
    public enum AIDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    /// <summary>AI karar arayüzü. Unity'den bağımsızdır; bekleme ve animasyonu GameController yapar.</summary>
    public interface IAIStrategy
    {
        Move ChooseMove(MatchState state, DiceRoll roll, IReadOnlyList<Move> legalMoves);
        int ChooseSabotageTarget(MatchState state, DiceRoll roll, IReadOnlyList<int> targets);
    }

    public static class AIFactory
    {
        public static IAIStrategy Create(AIDifficulty difficulty, Random rng)
        {
            switch (difficulty)
            {
                case AIDifficulty.Easy: return new EasyAI(rng);
                case AIDifficulty.Medium: return new MediumAI(rng);
                case AIDifficulty.Hard: return new HardAI(rng);
                default: throw new ArgumentOutOfRangeException(nameof(difficulty));
            }
        }
    }

    /// <summary>Kolay: tamamen rastgele.</summary>
    public sealed class EasyAI : IAIStrategy
    {
        private readonly Random _rng;
        public EasyAI(Random rng) { _rng = rng; }

        public Move ChooseMove(MatchState state, DiceRoll roll, IReadOnlyList<Move> legalMoves)
            => legalMoves[_rng.Next(legalMoves.Count)];

        public int ChooseSabotageTarget(MatchState state, DiceRoll roll, IReadOnlyList<int> targets)
            => targets[_rng.Next(targets.Count)];
    }

    /// <summary>Orta: önce kendi boş sütunlarını kapatır, sabotajı rastgele seçer.</summary>
    public sealed class MediumAI : IAIStrategy
    {
        private readonly Random _rng;
        public MediumAI(Random rng) { _rng = rng; }

        public Move ChooseMove(MatchState state, DiceRoll roll, IReadOnlyList<Move> legalMoves)
        {
            PlayerState me = state.Current;
            return AIUtil.PickBest(legalMoves, m => AIUtil.EmptyColumnsCovered(me, m), _rng);
        }

        public int ChooseSabotageTarget(MatchState state, DiceRoll roll, IReadOnlyList<int> targets)
            => targets[_rng.Next(targets.Count)];
    }

    /// <summary>
    /// Zor: her seçeneği (hamle veya sabotaj hedefi) yüzlerce kez oyun sonuna kadar hızlıca simüle eder
    /// (Monte Carlo) ve kazanma ihtimali en yüksek olanı seçer. Simülasyonlarda iki taraf da "Orta" gibi oynar.
    /// </summary>
    public sealed class HardAI : IAIStrategy
    {
        private readonly Random _rng;
        private readonly MediumAI _rolloutPolicy;

        /// <summary>Seçenek başına simülasyon sayısı. Artırınca güçlenir ama yavaşlar.</summary>
        public int RolloutsPerOption = 300;

        public HardAI(Random rng)
        {
            _rng = rng;
            _rolloutPolicy = new MediumAI(rng);
        }

        public Move ChooseMove(MatchState state, DiceRoll roll, IReadOnlyList<Move> legalMoves)
        {
            if (legalMoves.Count == 1) return legalMoves[0];
            Side me = state.CurrentSide;
            return AIUtil.PickBest(legalMoves, m => Estimate(me, () =>
            {
                MatchState sim = state.Clone();
                sim.ApplyMove(m);
                ResolveSabotage(sim, roll);
                sim.EndTurn();
                return sim;
            }), _rng);
        }

        public int ChooseSabotageTarget(MatchState state, DiceRoll roll, IReadOnlyList<int> targets)
        {
            if (targets.Count == 1) return targets[0];
            Side me = state.CurrentSide;
            return AIUtil.PickBest(targets, c => Estimate(me, () =>
            {
                MatchState sim = state.Clone();
                sim.ApplySabotage(c);
                sim.EndTurn();
                return sim;
            }), _rng);
        }

        private double Estimate(Side me, Func<MatchState> start)
        {
            double total = 0;
            for (int i = 0; i < RolloutsPerOption; i++)
            {
                MatchState sim = start();
                PlayOut(sim);
                int diff = sim.Get(me).Score - sim.Get(me.Other()).Score;
                // Kazanmak asıl hedef; puan farkı küçük bir eşitlik bozucu.
                total += (diff > 0 ? 1.0 : diff < 0 ? 0.0 : 0.5) + diff * 0.01;
            }
            return total / RolloutsPerOption;
        }

        private void PlayOut(MatchState sim)
        {
            int guard = 0;
            while (!sim.IsGameOver && guard++ < 200)
            {
                DiceRoll roll = DiceRoll.Random(_rng);
                List<Move> moves = sim.GetLegalMoves(roll);
                sim.ApplyMove(_rolloutPolicy.ChooseMove(sim, roll, moves));
                ResolveSabotage(sim, roll);
                sim.EndTurn();
            }
        }

        private void ResolveSabotage(MatchState sim, DiceRoll roll)
        {
            if (!roll.IsDouble) return;
            List<int> targets = sim.GetSabotageTargets(roll);
            if (targets.Count > 0) sim.ApplySabotage(_rolloutPolicy.ChooseSabotageTarget(sim, roll, targets));
        }
    }

    internal static class AIUtil
    {
        public static int EmptyColumnsCovered(PlayerState me, Move m)
        {
            int covered = 0;
            if (me.GetCount(m.ColumnA) == 0) covered++;
            if (m.ColumnB > 0 && m.ColumnB != m.ColumnA && me.GetCount(m.ColumnB) == 0) covered++;
            return covered;
        }

        /// <summary>En yüksek puanlı seçeneği döner; eşitlikte rastgele seçer.</summary>
        public static T PickBest<T>(IReadOnlyList<T> options, Func<T, double> score, Random rng)
        {
            if (options == null || options.Count == 0) throw new ArgumentException("Seçenek yok.", nameof(options));
            double best = double.NegativeInfinity;
            var bests = new List<T>(options.Count);
            for (int i = 0; i < options.Count; i++)
            {
                double s = score(options[i]);
                if (s > best + 1e-9)
                {
                    best = s;
                    bests.Clear();
                    bests.Add(options[i]);
                }
                else if (Math.Abs(s - best) <= 1e-9)
                {
                    bests.Add(options[i]);
                }
            }
            return bests[rng.Next(bests.Count)];
        }
    }
}
