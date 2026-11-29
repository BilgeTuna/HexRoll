using System;
using HexRoll.Core;
using HexRoll.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HexRoll.UI
{
    /// <summary>Tüm ekran arayüzü: üst/alt bilgi şeritleri, ipucu, zar butonu, menü ve oyun sonu.</summary>
    public sealed class UIManager : MonoBehaviour
    {
        [Serializable]
        public sealed class SideHud
        {
            public Image background;
            public TMP_Text nameText;
            public TMP_Text handText;
            public TMP_Text scoreText;
        }

        [Header("Bilgi şeritleri")]
        [SerializeField] private SideHud playerHud = new SideHud();
        [SerializeField] private SideHud opponentHud = new SideHud();
        [SerializeField] private Color hudIdleColor = new Color(0.08f, 0.09f, 0.13f, 0.85f);
        [SerializeField] private Color hudActiveColor = new Color(0.12f, 0.35f, 0.55f, 0.95f);

        [Header("Oyun içi")]
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button rollButton;
        [SerializeField] private TMP_Text rollButtonLabel;

        [Header("Ana menü")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Button easyButton;
        [SerializeField] private Button mediumButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private Button twoPlayerButton;

        [Header("Oyun sonu")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultDetail;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button menuButton;

        public event Action RollPressed;
        public event Action<GameMode> ModeSelected;
        public event Action ReplayPressed;
        public event Action MenuPressed;

        private void Awake()
        {
            rollButton.onClick.AddListener(() => RollPressed?.Invoke());
            easyButton.onClick.AddListener(() => ModeSelected?.Invoke(GameMode.VsEasy));
            mediumButton.onClick.AddListener(() => ModeSelected?.Invoke(GameMode.VsMedium));
            hardButton.onClick.AddListener(() => ModeSelected?.Invoke(GameMode.VsHard));
            twoPlayerButton.onClick.AddListener(() => ModeSelected?.Invoke(GameMode.LocalTwoPlayer));
            replayButton.onClick.AddListener(() => ReplayPressed?.Invoke());
            menuButton.onClick.AddListener(() => MenuPressed?.Invoke());
        }

        public void ShowMenu(bool visible) => menuPanel.SetActive(visible);

        public void ShowGameOver(string title, string detail)
        {
            resultTitle.text = title;
            resultDetail.text = detail;
            gameOverPanel.SetActive(true);
        }

        public void HideGameOver() => gameOverPanel.SetActive(false);

        public void SetHint(string text) => hintText.text = text;

        public void SetRollButton(bool visible, string label = "ZAR AT")
        {
            rollButton.gameObject.SetActive(visible);
            if (rollButtonLabel != null) rollButtonLabel.text = label;
        }

        public void UpdateHud(MatchState state, string playerName, string opponentName, Side? activeSide)
        {
            Fill(playerHud, state.Get(Side.Player), playerName, activeSide == Side.Player);
            Fill(opponentHud, state.Get(Side.Opponent), opponentName, activeSide == Side.Opponent);
        }

        private void Fill(SideHud hud, PlayerState p, string displayName, bool active)
        {
            hud.nameText.text = displayName;
            hud.handText.text = p.IsFinished ? "Taş bitti" : $"Elde: {p.StonesInHand}";
            hud.scoreText.text = $"Puan: {p.Score}";
            if (hud.background != null) hud.background.color = active ? hudActiveColor : hudIdleColor;
        }
    }
}
