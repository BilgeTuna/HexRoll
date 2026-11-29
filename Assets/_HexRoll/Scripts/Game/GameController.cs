using System.Collections;
using System.Collections.Generic;
using HexRoll.AI;
using HexRoll.Core;
using HexRoll.UI;
using HexRoll.View;
using UnityEngine;

namespace HexRoll.Game
{
    /// <summary>
    /// Oyun akışını yöneten durum makinesi. Kuralları MatchState'e, görseli BoardView/DiceView'e,
    /// ekran yazılarını UIManager'a, AI kararlarını IAIStrategy'ye bırakır.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [Header("Bağlantılar")]
        [SerializeField] private BoardView board;
        [SerializeField] private DiceView dice;
        [SerializeField] private UIManager ui;

        [Header("Zamanlama")]
        [SerializeField] private float aiRollDelay = 0.6f;
        [SerializeField] private float aiThinkDelay = 0.7f;
        [SerializeField] private float afterRollPause = 0.25f;
        [SerializeField] private float betweenTurnsDelay = 0.45f;
        [SerializeField] private float autoSabotagePause = 0.8f;

        [Header("Test")]
        [Tooltip("0 = her oyunda farklı zarlar. Başka bir sayı verirsen aynı zar dizisi tekrarlanır.")]
        [SerializeField] private int randomSeed;

        public GamePhase Phase { get; private set; } = GamePhase.Menu;

        private MatchState _state;
        private GameMode _mode;
        private IAIStrategy _ai;
        private System.Random _rng;
        private Coroutine _matchLoop;

        // Oyuncu girdisi
        private bool _rollRequested;
        private int _pickedColumn;
        private Side _pickSide;
        private List<int> _pickableColumns = new List<int>();

        private void OnEnable()
        {
            board.ColumnClicked += OnColumnClicked;
            ui.RollPressed += OnRollPressed;
            ui.ModeSelected += StartMatch;
            ui.ReplayPressed += OnReplay;
            ui.MenuPressed += EnterMenu;
        }

        private void OnDisable()
        {
            board.ColumnClicked -= OnColumnClicked;
            ui.RollPressed -= OnRollPressed;
            ui.ModeSelected -= StartMatch;
            ui.ReplayPressed -= OnReplay;
            ui.MenuPressed -= EnterMenu;
        }

        private void Start() => EnterMenu();

        // ---------------- Akış ----------------

        private void EnterMenu()
        {
            StopMatch();
            Phase = GamePhase.Menu;
            _state = new MatchState();
            board.SyncImmediate(_state);
            board.ClearHighlights();
            dice.ResetIdle();
            ui.HideGameOver();
            ui.SetRollButton(false);
            ui.SetHint("");
            ui.UpdateHud(_state, "Sen", "Rakip", null);
            ui.ShowMenu(true);
        }

        private void StartMatch(GameMode mode)
        {
            StopMatch();
            _mode = mode;
            _rng = randomSeed != 0 ? new System.Random(randomSeed) : new System.Random();
            _ai = mode.HasAI() ? AIFactory.Create(mode.ToDifficulty(), _rng) : null;
            _state = new MatchState(Side.Player);

            board.SyncImmediate(_state);
            board.ClearHighlights();
            dice.ResetIdle();
            ui.ShowMenu(false);
            ui.HideGameOver();
            _matchLoop = StartCoroutine(MatchLoop());
        }

        private void OnReplay() => StartMatch(_mode);

        private void StopMatch()
        {
            if (_matchLoop != null) StopCoroutine(_matchLoop);
            _matchLoop = null;
            StopAllCoroutines();
        }

        private IEnumerator MatchLoop()
        {
            while (!_state.IsGameOver)
            {
                yield return TurnRoutine();
                _state.EndTurn();
                RefreshHud();
                yield return new WaitForSeconds(betweenTurnsDelay);
            }
            ShowResult();
        }

        private IEnumerator TurnRoutine()
        {
            Side side = _state.CurrentSide;
            RefreshHud();

            // 1) Zar at
            if (IsHuman(side))
            {
                Phase = GamePhase.WaitingForRoll;
                _rollRequested = false;
                ui.SetHint($"{NameOf(side)}: zar at");
                ui.SetRollButton(true, _mode.HasAI() ? "ZAR AT" : $"ZAR AT ({NameOf(side)})");
                yield return new WaitUntil(() => _rollRequested);
                ui.SetRollButton(false);
            }
            else
            {
                Phase = GamePhase.AIThinking;
                ui.SetHint($"{NameOf(side)} zar atıyor...");
                yield return new WaitForSeconds(aiRollDelay);
            }

            DiceRoll roll = DiceRoll.Random(_rng);
            Phase = GamePhase.Rolling;
            yield return dice.Roll(roll, side);
            yield return new WaitForSeconds(afterRollPause);

            // 2) Hamle seç
            List<Move> moves = _state.GetLegalMoves(roll);
            Move move;
            if (IsHuman(side))
            {
                Phase = GamePhase.SelectingMove;
                HighlightMoves(side, moves);
                ui.SetHint(MoveHint(roll, moves));
                yield return WaitForPick(side, CollectColumns(moves));
                MoveRules.TryFindMoveForColumn(moves, _pickedColumn, out move);
            }
            else
            {
                Phase = GamePhase.AIThinking;
                ui.SetHint($"{NameOf(side)}: {roll.A} ve {roll.B} attı, düşünüyor...");
                yield return new WaitForSeconds(aiThinkDelay);
                move = _ai.ChooseMove(_state, roll, moves);
            }

            // 3) Taşları yerleştir
            board.ClearHighlights();
            Phase = GamePhase.PlacingStones;
            _state.ApplyMove(move);
            yield return board.AnimatePlacement(side, move);
            RefreshHud();

            // 4) Çift attıysa sabotaj
            if (roll.IsDouble) yield return SabotageRoutine(side, roll);
        }

        private IEnumerator SabotageRoutine(Side side, DiceRoll roll)
        {
            Side victim = side.Other();
            List<int> targets = _state.GetSabotageTargets(roll);

            if (targets.Count == 0)
            {
                ui.SetHint($"Çift {roll.A}! Ama {NameOf(victim)} tarafında yakılacak taş yok.");
                yield return new WaitForSeconds(autoSabotagePause * 1.5f);
                yield break;
            }

            int column;
            if (targets.Count == 1)
            {
                column = targets[0];
                board.Get(victim, column).SetHighlight(ColumnHighlight.Danger);
                ui.SetHint($"ÇİFT {roll.A}! {NameOf(victim)} tarafının {column}. sütunundan 1 taş yanıyor!");
                yield return new WaitForSeconds(autoSabotagePause);
            }
            else if (IsHuman(side))
            {
                Phase = GamePhase.SelectingSabotage;
                foreach (int c in targets) board.Get(victim, c).SetHighlight(ColumnHighlight.Danger);
                ui.SetHint($"ÇİFT {roll.A}! Rakibin {roll.A}. sütunu boş. Yakmak için kırmızı bir sütuna dokun.");
                yield return WaitForPick(victim, targets);
                column = _pickedColumn;
            }
            else
            {
                Phase = GamePhase.AIThinking;
                ui.SetHint($"ÇİFT {roll.A}! {NameOf(side)} yakacak sütunu seçiyor...");
                foreach (int c in targets) board.Get(victim, c).SetHighlight(ColumnHighlight.Danger);
                yield return new WaitForSeconds(aiThinkDelay);
                column = _ai.ChooseSabotageTarget(_state, roll, targets);
            }

            board.ClearHighlights();
            Phase = GamePhase.Burning;
            _state.ApplySabotage(column);
            yield return board.Get(victim, column).AnimateBurnOne();
            RefreshHud();
        }

        private void ShowResult()
        {
            Phase = GamePhase.GameOver;
            ui.SetRollButton(false);
            ui.SetHint("");
            RefreshHud(null);

            PlayerState p = _state.Get(Side.Player);
            PlayerState o = _state.Get(Side.Opponent);
            Side? leader = _state.GetLeader();

            string title;
            if (leader == null) title = "Berabere!";
            else if (_mode.HasAI()) title = leader == Side.Player ? "Kazandın!" : "Kaybettin";
            else title = $"{NameOf(leader.Value)} kazandı!";

            string detail =
                $"{NameOf(Side.Player)}: {p.Score} puan  ({p.StonesOnBoard} taş, {p.EmptyColumnCount} boş sütun)\n" +
                $"{NameOf(Side.Opponent)}: {o.Score} puan  ({o.StonesOnBoard} taş, {o.EmptyColumnCount} boş sütun)";
            ui.ShowGameOver(title, detail);
        }

        // ---------------- Girdi ----------------

        private void OnRollPressed()
        {
            if (Phase == GamePhase.WaitingForRoll) _rollRequested = true;
        }

        private void OnColumnClicked(ColumnView column)
        {
            bool picking = Phase == GamePhase.SelectingMove || Phase == GamePhase.SelectingSabotage;
            if (!picking || column.Side != _pickSide || !_pickableColumns.Contains(column.Number)) return;
            _pickedColumn = column.Number;
        }

        private IEnumerator WaitForPick(Side side, List<int> columns)
        {
            _pickSide = side;
            _pickableColumns = columns;
            _pickedColumn = 0;
            yield return new WaitUntil(() => _pickedColumn != 0);
            _pickableColumns = new List<int>();
        }

        // ---------------- Yardımcılar ----------------

        private bool IsHuman(Side side) => side == Side.Player || !_mode.HasAI();

        private string NameOf(Side side)
        {
            if (_mode.HasAI()) return side == Side.Player ? "Sen" : $"Rakip ({_mode.DisplayName()})";
            return side == Side.Player ? "1. Oyuncu" : "2. Oyuncu";
        }

        private void RefreshHud() => RefreshHud(_state.IsGameOver ? (Side?)null : _state.CurrentSide);

        private void RefreshHud(Side? active) =>
            ui.UpdateHud(_state, NameOf(Side.Player), NameOf(Side.Opponent), active);

        private void HighlightMoves(Side side, List<Move> moves)
        {
            board.ClearHighlights();
            foreach (Move m in moves)
            {
                ColumnHighlight h = m.Type == MoveType.Combined ? ColumnHighlight.Secondary : ColumnHighlight.Primary;
                foreach (int c in m.TargetColumns()) board.Get(side, c).SetHighlight(h);
            }
        }

        private static List<int> CollectColumns(List<Move> moves)
        {
            var columns = new List<int>();
            foreach (Move m in moves)
            foreach (int c in m.TargetColumns())
                if (!columns.Contains(c)) columns.Add(c);
            return columns;
        }

        private static string MoveHint(DiceRoll roll, List<Move> moves)
        {
            bool combine = moves.Exists(m => m.Type == MoveType.Combined);
            string combineText = combine ? $"\n<color=#FFC833>Sarı</color>: birleştir, {roll.Sum}. sütuna 1 taş" : "";

            if (moves.Exists(m => m.Type == MoveType.Split))
            {
                string split = roll.IsDouble
                    ? $"<color=#33BFFF>Mavi</color>: {roll.A}. sütuna 2 taş"
                    : $"<color=#33BFFF>Mavi</color>: {roll.A}. ve {roll.B}. sütuna birer taş";
                return $"{roll.A} ve {roll.B} geldi. Bir sütuna dokun.\n{split}{combineText}";
            }

            string last = roll.IsDouble
                ? $"<color=#33BFFF>Mavi</color>: son taşı {roll.A}. sütuna koy"
                : $"<color=#33BFFF>Mavi</color>: son taşı {roll.A}. veya {roll.B}. sütuna koy";
            return $"Son taşın! {roll.A} ve {roll.B} geldi.\n{last}{combineText}";
        }
    }
}
