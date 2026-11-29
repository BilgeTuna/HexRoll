using System.Collections;
using HexRoll.Core;
using UnityEngine;

namespace HexRoll.View
{
    /// <summary>
    /// İki 3D zar. Sonuç kural motorunda belirlenir; zar, atan oyuncunun tarafından fırlatılıp
    /// yuvarlanarak o sonuçta durur.
    /// </summary>
    public sealed class DiceView : MonoBehaviour
    {
        [SerializeField] private Material dieMaterial;
        [SerializeField] private Material pipMaterial;
        [SerializeField] private float dieSize = 0.62f;
        [SerializeField] private float restSpacing = 0.95f;
        [SerializeField] private float throwDistance = 3.2f;
        [SerializeField] private float throwHeight = 1.6f;
        [SerializeField] private float rollDuration = 0.9f;

        private Transform _dieA;
        private Transform _dieB;

        // Değer -> o değerin yüzünün yerel normali. Karşılıklı yüzler toplamı 7.
        private static readonly Vector3[] FaceNormals =
        {
            Vector3.zero, Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down
        };

        private void Awake() => Rebuild();

        public void Rebuild()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) ColumnView.SafeDestroy(transform.GetChild(i).gameObject);
            _dieA = CreateDie("DieA");
            _dieB = CreateDie("DieB");
            ResetIdle();
        }

        public void ResetIdle()
        {
            PlaceAtRest(_dieA, -1, 1, 15f);
            PlaceAtRest(_dieB, 1, 6, -20f);
        }

        public IEnumerator Roll(DiceRoll roll, Side roller)
        {
            Coroutine a = StartCoroutine(RollDie(_dieA, -1, roll.A, roller, 0f));
            Coroutine b = StartCoroutine(RollDie(_dieB, 1, roll.B, roller, 0.08f));
            yield return a;
            yield return b;
        }

        private IEnumerator RollDie(Transform die, int slot, int value, Side roller, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float half = dieSize * 0.5f;
            Vector3 end = new Vector3(slot * restSpacing * 0.5f + Random.Range(-0.08f, 0.08f), half, Random.Range(-0.1f, 0.1f));
            float dir = roller == Side.Player ? -1f : 1f;
            Vector3 start = new Vector3(end.x * 0.4f + Random.Range(-0.6f, 0.6f), half, dir * throwDistance);

            Quaternion target = Quaternion.AngleAxis(Random.Range(-25f, 25f), Vector3.up) * FaceUpRotation(value);
            Vector3 axis = new Vector3(-dir, 0f, Random.Range(-0.4f, 0.4f)).normalized; // ileri doğru yuvarlanma
            float totalSpin = 360f * Random.Range(2, 4);

            die.gameObject.SetActive(true);
            yield return Tweens.Run(rollDuration, t =>
            {
                float e = Tweens.EaseOutCubic(t);
                Vector3 p = Vector3.LerpUnclamped(start, end, e);
                // Zıplama: azalan iki sıçrama
                float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.2f)) * (1f - t) * throwHeight;
                p.y = half + bounce + (1f - e) * 0.9f; // eldeyken yüksekten başlar
                die.localPosition = p;
                die.localRotation = Quaternion.AngleAxis((1f - e) * totalSpin, axis) * target;
            });
        }

        private void PlaceAtRest(Transform die, int slot, int value, float yaw)
        {
            die.localPosition = new Vector3(slot * restSpacing * 0.5f, dieSize * 0.5f, 0f);
            die.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * FaceUpRotation(value);
        }

        private static Quaternion FaceUpRotation(int value) => Quaternion.FromToRotation(FaceNormals[value], Vector3.up);

        private Transform CreateDie(string dieName)
        {
            GameObject die = GameObject.CreatePrimitive(PrimitiveType.Cube);
            die.name = dieName;
            ColumnView.SafeDestroy(die.GetComponent<Collider>());
            die.transform.SetParent(transform, false);
            die.transform.localScale = Vector3.one * dieSize;
            die.GetComponent<Renderer>().sharedMaterial = dieMaterial;

            for (int value = 1; value <= 6; value++) AddPips(die.transform, value);
            return die.transform;
        }

        private void AddPips(Transform die, int value)
        {
            Vector3 normal = FaceNormals[value];
            Quaternion rot = Quaternion.LookRotation(normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up);
            Vector3 right = rot * Vector3.right;
            Vector3 up = rot * Vector3.up;
            const float o = 0.26f;

            foreach (Vector2 p in PipLayout(value))
            {
                GameObject pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pip.name = $"Pip{value}";
                ColumnView.SafeDestroy(pip.GetComponent<Collider>());
                pip.transform.SetParent(die, false);
                pip.transform.localRotation = rot;
                pip.transform.localScale = new Vector3(0.19f, 0.19f, 0.06f);
                pip.transform.localPosition = normal * 0.5f + right * (p.x * o) + up * (p.y * o);
                pip.GetComponent<Renderer>().sharedMaterial = pipMaterial;
            }
        }

        private static Vector2[] PipLayout(int value)
        {
            switch (value)
            {
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { new Vector2(-1, -1), new Vector2(1, 1) };
                case 3: return new[] { new Vector2(-1, -1), Vector2.zero, new Vector2(1, 1) };
                case 4: return new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 1) };
                case 5: return new[] { new Vector2(-1, -1), new Vector2(-1, 1), Vector2.zero, new Vector2(1, -1), new Vector2(1, 1) };
                default: return new[] { new Vector2(-1, -1), new Vector2(-1, 0), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(1, 0), new Vector2(1, 1) };
            }
        }
    }
}
