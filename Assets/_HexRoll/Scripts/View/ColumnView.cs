using System;
using System.Collections;
using System.Collections.Generic;
using HexRoll.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HexRoll.View
{
    public enum ColumnHighlight
    {
        None,
        /// <summary>Zarları ayrı oynama / son taş hedefi.</summary>
        Primary,
        /// <summary>Zarları birleştirme hedefi.</summary>
        Secondary,
        /// <summary>Sabotaj (yakma) hedefi.</summary>
        Danger
    }

    /// <summary>
    /// Tek bir sütun: çubuk, numara etiketi, taş sayısı ve taşların 3D dizilimi.
    /// Dokunmayı EventSystem + kameradaki PhysicsRaycaster üzerinden alır.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ColumnView : MonoBehaviour, IPointerClickHandler
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public Side Side { get; private set; }
        public int Number { get; private set; }
        public int DisplayedCount => _stones.Count;
        public ColumnHighlight Highlight { get; private set; }

        public event Action<ColumnView> Clicked;

        private BoardView.Style _style;
        private Renderer _barRenderer;
        private TextMeshPro _numberLabel;
        private TextMeshPro _countLabel;
        private MaterialPropertyBlock _block;
        private readonly List<Transform> _stones = new List<Transform>();
        private Vector3 _towardCenter;
        private float _outerEndZ;

        public void Init(Side side, int number, BoardView.Style style)
        {
            Side = side;
            Number = number;
            _style = style;
            _block = new MaterialPropertyBlock();
            _towardCenter = side == Side.Player ? Vector3.forward : Vector3.back;
            _outerEndZ = -_towardCenter.z * style.barLength * 0.5f;

            // Çubuk
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "Bar";
            DestroyCollider(bar);
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = new Vector3(0f, style.barHeight * 0.5f, 0f);
            bar.transform.localScale = new Vector3(style.barWidth, style.barHeight, style.barLength);
            _barRenderer = bar.GetComponent<Renderer>();
            _barRenderer.sharedMaterial = style.barMaterial;

            // Numara etiketi: çubuğun merkeze bakan ucunda
            _numberLabel = CreateLabel("Number", number.ToString(), style.numberFontSize,
                _towardCenter * (style.barLength * 0.5f + style.labelOffset));
            // Taş sayısı: çubuğun dış ucunda
            _countLabel = CreateLabel("Count", "0", style.countFontSize,
                -_towardCenter * (style.barLength * 0.5f + style.labelOffset * 0.8f));

            var box = GetComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.3f, 0f);
            box.size = new Vector3(style.columnSpacing, 0.6f, style.barLength + style.labelOffset * 2.5f);

            SetHighlight(ColumnHighlight.None);
        }

        private TextMeshPro CreateLabel(string objectName, string text, float fontSize, Vector3 localPos)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos + Vector3.up * 0.02f;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // masaya yatık, ekranda düz okunur
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = _style.labelColor;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(_style.columnSpacing, 0.6f);
            return tmp;
        }

        public void SetCountImmediate(int count)
        {
            while (_stones.Count > count) RemoveTopStoneImmediate();
            while (_stones.Count < count) SpawnStone(_stones.Count);
            RefreshCountLabel();
        }

        /// <summary>Üstten düşen tek bir taş ekler.</summary>
        public IEnumerator AnimateAddOne()
        {
            int index = _stones.Count;
            Transform stone = SpawnStone(index);
            Vector3 target = StoneLocalPosition(index);
            Vector3 start = target + Vector3.up * 2.2f;
            stone.localPosition = start;
            RefreshCountLabel();
            yield return Tweens.Run(_style.dropDuration, t =>
            {
                stone.localPosition = Vector3.LerpUnclamped(start, target, Tweens.EaseOutBounce(t));
            });
        }

        /// <summary>En üstteki taşı kırmızı parlatıp küçülterek yok eder.</summary>
        public IEnumerator AnimateBurnOne()
        {
            if (_stones.Count == 0) yield break;
            Transform stone = _stones[_stones.Count - 1];
            _stones.RemoveAt(_stones.Count - 1);
            RefreshCountLabel();

            var r = stone.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            Vector3 startScale = stone.localScale;
            Vector3 startPos = stone.localPosition;
            yield return Tweens.Run(_style.burnDuration, t =>
            {
                block.SetColor(BaseColorId, Color.Lerp(_style.burnColor, Color.black, t));
                r.SetPropertyBlock(block);
                float s = t < 0.3f ? Mathf.Lerp(1f, 1.35f, t / 0.3f) : Mathf.Lerp(1.35f, 0f, (t - 0.3f) / 0.7f);
                stone.localScale = startScale * s;
                stone.localPosition = startPos + Vector3.up * (t * 0.6f);
            });
            SafeDestroy(stone.gameObject);
        }

        public void SetHighlight(ColumnHighlight highlight)
        {
            Highlight = highlight;
            if (highlight == ColumnHighlight.None) ApplyBarColor(_style.barColor, 1f);
        }

        private void Update()
        {
            if (Highlight == ColumnHighlight.None || _style == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            Color target = Highlight == ColumnHighlight.Primary ? _style.primaryHighlight
                : Highlight == ColumnHighlight.Secondary ? _style.secondaryHighlight
                : _style.dangerHighlight;
            ApplyBarColor(Color.Lerp(_style.barColor, target, 0.55f + 0.45f * pulse), 1f + 0.08f * pulse);
        }

        private void ApplyBarColor(Color color, float labelScale)
        {
            if (_barRenderer == null) return;
            _block.SetColor(BaseColorId, color);
            _barRenderer.SetPropertyBlock(_block);
            if (_numberLabel != null)
            {
                _numberLabel.transform.localScale = Vector3.one * labelScale;
                _numberLabel.color = Highlight == ColumnHighlight.None ? _style.labelColor : Color.white;
            }
        }

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(this);

        private Transform SpawnStone(int index)
        {
            GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stone.name = "Stone";
            DestroyCollider(stone);
            stone.transform.SetParent(transform, false);
            float d = _style.stoneDiameter;
            stone.transform.localScale = new Vector3(d, _style.stoneHeight * 0.5f, d); // silindir 2 birim yüksek
            stone.transform.localPosition = StoneLocalPosition(index);
            stone.GetComponent<Renderer>().sharedMaterial =
                Side == Side.Player ? _style.playerStoneMaterial : _style.opponentStoneMaterial;
            _stones.Add(stone.transform);
            return stone.transform;
        }

        private Vector3 StoneLocalPosition(int index)
        {
            int perRow = Mathf.Max(1, Mathf.FloorToInt((_style.barLength - 0.1f) / _style.stoneSpacing));
            int layer = index / perRow;
            int slot = index % perRow;
            float along = _outerEndZ + _towardCenter.z * (_style.stoneSpacing * (slot + 0.5f) + 0.05f
                                                           + layer * _style.stoneSpacing * 0.3f);
            float y = _style.barHeight + _style.stoneHeight * (0.5f + layer);
            return new Vector3(0f, y, along);
        }

        private void RemoveTopStoneImmediate()
        {
            Transform top = _stones[_stones.Count - 1];
            _stones.RemoveAt(_stones.Count - 1);
            SafeDestroy(top.gameObject);
        }

        private void RefreshCountLabel()
        {
            if (_countLabel != null) _countLabel.text = _stones.Count.ToString();
        }

        private static void DestroyCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) SafeDestroy(c);
        }

        internal static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
