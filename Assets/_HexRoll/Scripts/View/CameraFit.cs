using UnityEngine;

namespace HexRoll.View
{
    /// <summary>
    /// Kamerayı ekran oranına göre (dikey telefon, tablet vb.) tahtayı tamamen gösterecek şekilde konumlar.
    /// Üst ve alttaki arayüz şeritleri için ekranın bir kısmını boş bırakır.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        [SerializeField] private BoardView board;
        [Tooltip("Kameranın masaya bakış açısı. 90 = tam tepeden.")]
        [Range(45f, 90f)] [SerializeField] private float pitch = 72f;
        [Tooltip("Ekranın üstünde arayüze ayrılan oran")]
        [Range(0f, 0.4f)] [SerializeField] private float topReserved = 0.1f;
        [Tooltip("Ekranın altında arayüze ayrılan oran")]
        [Range(0f, 0.4f)] [SerializeField] private float bottomReserved = 0.2f;
        [SerializeField] private float sideMargin = 0.35f;
        [SerializeField] private Vector2 fallbackBoardSize = new Vector2(5.9f, 13f);

        private Camera _camera;

        private void LateUpdate() => Fit();

        public void Fit()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            Vector2 size = board != null ? board.BoardSize : fallbackBoardSize;

            float usable = Mathf.Max(0.2f, 1f - topReserved - bottomReserved);
            float tanHalf = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float tilt = Mathf.Sin(pitch * Mathf.Deg2Rad); // eğik bakışta derinlik kısalır

            float neededHeight = size.y * tilt / usable;
            float neededWidth = (size.x + sideMargin * 2f) / Mathf.Max(0.1f, _camera.aspect);
            float frustumHeight = Mathf.Max(neededHeight, neededWidth);
            float distance = frustumHeight * 0.5f / tanHalf;

            // Tahtayı ayrılmış şeritlerin arasındaki bölgenin ortasına kaydır.
            float shift = (bottomReserved - topReserved) * 0.5f * frustumHeight / tilt;
            Vector3 lookAt = new Vector3(0f, 0f, -shift);

            Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.SetPositionAndRotation(lookAt - rotation * Vector3.forward * distance, rotation);
        }
    }
}
