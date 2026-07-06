using System.Collections;
using UnityEngine;
using BulletHeaven.Core;

namespace BulletHeaven.VFX
{
    // Pooled floating combat-text. Plain TextMesh (legacy 3D Text) — the project
    // has no TMP reference, and TextMesh renders fine in world space via the
    // existing orthographic camera with zero new dependencies.
    [RequireComponent(typeof(TextMesh))]
    public class DamageNumber : MonoBehaviour
    {
        [SerializeField] private float          riseDistance = 0.6f;
        [SerializeField] private float          duration     = 0.6f;
        [SerializeField] private AnimationCurve moveCurve    = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve alphaCurve   = AnimationCurve.Linear(0f, 1f, 1f, 0f);

        private TextMesh  _text;
        private Coroutine _routine;

        void Awake() => _text = GetComponent<TextMesh>();

        public void Show(GameObjectPool pool, Vector2 worldPos, float amount)
        {
            transform.position = worldPos;
            _text.text = Mathf.RoundToInt(amount).ToString();
            SetAlpha(1f);

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(Animate(pool, worldPos));
        }

        private IEnumerator Animate(GameObjectPool pool, Vector2 startPos)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float n = Mathf.Clamp01(t / duration);
                transform.position = startPos + Vector2.up * (riseDistance * moveCurve.Evaluate(n));
                SetAlpha(alphaCurve.Evaluate(n));
                yield return null;
            }
            _routine = null;
            pool.Release(gameObject);
        }

        private void SetAlpha(float a)
        {
            var c = _text.color;
            c.a = a;
            _text.color = c;
        }
    }
}
