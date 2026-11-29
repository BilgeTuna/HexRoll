using System;
using System.Collections;
using HexRoll.Core;
using UnityEngine;

namespace HexRoll.View
{
    /// <summary>
    /// 12 sütunu (alt 6 = oyuncu, üst 6 = rakip) oluşturur ve yönetir.
    /// Tüm ölçü ve renkler Inspector'daki Style alanından ayarlanır.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        [Serializable]
        public sealed class Style
        {
            [Header("Malzemeler")]
            public Material barMaterial;
            public Material playerStoneMaterial;
            public Material opponentStoneMaterial;

            [Header("Yerleşim")]
            public float columnSpacing = 0.98f;
            public float barWidth = 0.78f;
            public float barLength = 4.2f;
            public float barHeight = 0.1f;
            [Tooltip("Tahtanın ortasından her iki tarafın çubuklarına kadar olan boşluk")]
            public float centerGap = 1.25f;
            public float labelOffset = 0.38f;

            [Header("Taşlar")]
            public float stoneDiameter = 0.62f;
            public float stoneHeight = 0.13f;
            public float stoneSpacing = 0.66f;

            [Header("Yazılar")]
            public float numberFontSize = 5f;
            public float countFontSize = 3.2f;
            public Color labelColor = new Color(0.85f, 0.88f, 0.95f);

            [Header("Renkler")]
            public Color barColor = new Color(0.22f, 0.25f, 0.33f);
            public Color primaryHighlight = new Color(0.2f, 0.75f, 1f);
            public Color secondaryHighlight = new Color(1f, 0.78f, 0.2f);
            public Color dangerHighlight = new Color(1f, 0.25f, 0.2f);
            public Color burnColor = new Color(1f, 0.35f, 0.1f);

            [Header("Animasyon")]
            public float dropDuration = 0.45f;
            public float burnDuration = 0.6f;
        }

        [SerializeField] private Style style = new Style();

        private readonly ColumnView[,] _columns = new ColumnView[2, GameRules.ColumnCount];

        public event Action<ColumnView> ColumnClicked;

        /// <summary>Tahtanın kapladığı alan (kamera ayarı için).</summary>
        public Vector2 BoardSize => new Vector2(
            style.columnSpacing * GameRules.ColumnCount,
            2f * (style.centerGap + style.barLength + style.labelOffset * 2f));

        private void Awake() => Rebuild();

        /// <summary>Sütunları baştan oluşturur. Editörde önizleme için de çağrılabilir.</summary>
        public void Rebuild()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                ColumnView.SafeDestroy(transform.GetChild(i).gameObject);
            }

            float half = (GameRules.ColumnCount - 1) * 0.5f;
            float zOffset = style.centerGap + style.labelOffset + style.barLength * 0.5f;

            foreach (Side side in new[] { Side.Player, Side.Opponent })
            {
                float z = side == Side.Player ? -zOffset : zOffset;
                for (int n = 1; n <= GameRules.ColumnCount; n++)
                {
                    var go = new GameObject($"{side}_Column_{n}");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3((n - 1 - half) * style.columnSpacing, 0f, z);
                    go.AddComponent<BoxCollider>();
                    var column = go.AddComponent<ColumnView>();
                    column.Init(side, n, style);
                    column.Clicked += OnColumnClicked;
                    _columns[(int)side, n - 1] = column;
                }
            }
        }

        public ColumnView Get(Side side, int number) => _columns[(int)side, number - 1];

        public void SyncImmediate(MatchState state)
        {
            foreach (Side side in new[] { Side.Player, Side.Opponent })
            {
                PlayerState p = state.Get(side);
                for (int n = 1; n <= GameRules.ColumnCount; n++) Get(side, n).SetCountImmediate(p.GetCount(n));
            }
        }

        public void ClearHighlights()
        {
            foreach (ColumnView c in _columns) if (c != null) c.SetHighlight(ColumnHighlight.None);
        }

        public IEnumerator AnimatePlacement(Side side, Move move)
        {
            foreach (int column in move.TargetColumns())
            {
                yield return Get(side, column).AnimateAddOne();
            }
        }

        private void OnColumnClicked(ColumnView column) => ColumnClicked?.Invoke(column);
    }
}
