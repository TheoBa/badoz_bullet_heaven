using System;
using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;

namespace BulletHeaven.Meta
{
    // Hub-side idle payout: every encampment generates macro-resources while
    // you're away, scaled by its deepest wave cleared (1 res/hour per wave,
    // capped at 8 hours of accrual). Collected automatically on hub load.
    public class IdleIncomeManager : MonoBehaviour
    {
        private const float RatePerWavePerHour = 1f;
        private const float MaxAccrualHours    = 8f;
        private const float ToastDuration      = 6f;

        private int      _collected;
        private float    _toastUntil = -1f;
        private GUIStyle _toastStyle;

        void Start()
        {
            var save    = SaveManager.Instance;
            var catalog = Resources.Load<EncampmentCatalog>("EncampmentCatalog");
            if (save == null || catalog == null || catalog.encampments == null) return;

            long now   = DateTime.UtcNow.Ticks;
            int  total = 0;

            foreach (var enc in catalog.encampments)
            {
                if (enc == null) continue;
                var state = save.Data.GetOrCreateEncampment(enc.encampmentId);

                // First visit (or nothing cleared yet) just arms the timer.
                if (state.lastIdleCollectionUtcTicks == 0 || state.maxWaveCleared <= 0)
                {
                    state.lastIdleCollectionUtcTicks = now;
                    continue;
                }

                double hours = Math.Min(
                    (now - state.lastIdleCollectionUtcTicks) / (double)TimeSpan.TicksPerHour,
                    MaxAccrualHours);
                int award = (int)(hours * RatePerWavePerHour * state.maxWaveCleared);

                // Only reset the clock when something was paid, so short hub
                // visits don't repeatedly floor sub-1 accruals down to zero.
                if (award > 0)
                {
                    total += award;
                    state.lastIdleCollectionUtcTicks = now;
                }
            }

            if (total > 0)
            {
                save.Data.macroResources += total;
                _collected  = total;
                _toastUntil = Time.time + ToastDuration;
            }
            save.Save();
        }

        void OnGUI()
        {
            if (Time.time >= _toastUntil) return;

            _toastStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal    = { textColor = new Color(0.5f, 0.95f, 0.6f) }
            };
            _toastStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.03f);
            GUI.Label(new Rect(0, Screen.height * 0.92f, Screen.width, Screen.height * 0.06f),
                      $"Idle income collected: +{_collected} resources", _toastStyle);
        }
    }
}
