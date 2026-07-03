using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Enemies;
using BulletHeaven.Player;
using BulletHeaven.Structures;

namespace BulletHeaven.UI
{
    // Always-on in-run overlay: HP bar, XP bar, wave/tier badge, resource counter, boss-wave flash.
    public class HUDUI : MonoBehaviour
    {
        private const float BossFlashDuration = 2f;
        private const float WaveFlashDuration = 1.5f;

        private PlayerStatsRuntime _player;
        private WaveSpawner        _waveSpawner;
        private float              _bossFlashRemaining;
        private float              _waveFlashRemaining;

        // Cached GUIStyles -- OnGUI runs every frame, so allocating these inline would GC every frame.
        private GUIStyle _hpStyle;
        private GUIStyle _baseHpStyle;
        private GUIStyle _xpStyle;
        private GUIStyle _badgeStyle;
        private GUIStyle _resourceStyle;
        private GUIStyle _bossFlashStyle;
        private GUIStyle _buildPhaseStyle;

        void Start()
        {
            var playerGO = GameObject.FindGameObjectWithTag("Player");
            if (playerGO != null) _player = playerGO.GetComponent<PlayerStatsRuntime>();

            _waveSpawner = FindAnyObjectByType<WaveSpawner>();
            if (_waveSpawner != null)
            {
                _waveSpawner.OnBossWaveStarted   += HandleBossWaveStarted;
                _waveSpawner.OnBuildPhaseEnded   += HandleBuildPhaseEnded;
            }
        }

        void OnDestroy()
        {
            if (_waveSpawner != null)
            {
                _waveSpawner.OnBossWaveStarted   -= HandleBossWaveStarted;
                _waveSpawner.OnBuildPhaseEnded   -= HandleBuildPhaseEnded;
            }
        }

        void Update()
        {
            if (_bossFlashRemaining > 0f)
                _bossFlashRemaining -= Time.deltaTime;
            if (_waveFlashRemaining > 0f)
                _waveFlashRemaining -= Time.deltaTime;
        }

        private void HandleBossWaveStarted()  => _bossFlashRemaining = BossFlashDuration;
        private void HandleBuildPhaseEnded()  => _waveFlashRemaining = WaveFlashDuration;

        void OnGUI()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.CurrentState == GameState.GameOver) return;

            DrawHPBar();
            DrawBaseHPBar();
            DrawXPBar();
            DrawWaveTierBadge(gm);
            DrawResourceCounter(gm);
            if (_waveSpawner != null && _waveSpawner.InBuildPhase) DrawBuildPhaseBanner();
            else if (_waveFlashRemaining > 0f) DrawWaveIncomingFlash();
            if (_bossFlashRemaining > 0f) DrawBossFlash();
        }

        private void DrawHPBar()
        {
            if (_player == null) return;

            float barW = Screen.width * 0.25f;
            float barH = Screen.height * 0.04f;
            var   bgRect = new Rect(Screen.width * 0.02f + MobileUI.SafeLeft, Screen.height * 0.02f + MobileUI.SafeTop, barW, barH);

            float pct = _player.MaxHP > 0f ? Mathf.Clamp01(_player.CurrentHP / _player.MaxHP) : 0f;

            GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            GUI.DrawTexture(bgRect, Texture2D.whiteTexture);
            GUI.color = new Color(0.8f, 0.15f, 0.15f, 1f);
            GUI.DrawTexture(new Rect(bgRect.x, bgRect.y, bgRect.width * pct, bgRect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _hpStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _hpStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.02f);
            GUI.Label(bgRect, $"HP {Mathf.CeilToInt(_player.CurrentHP)}/{Mathf.CeilToInt(_player.MaxHP)}", _hpStyle);

            int lives = GameManager.Instance != null ? GameManager.Instance.RunData.LivesRemaining : 0;
            if (lives > 0)
            {
                var livesRect = new Rect(bgRect.x, bgRect.y + bgRect.height + 4f, bgRect.width, bgRect.height * 0.8f);
                GUI.Label(livesRect, $"Lives: {lives}", _hpStyle);
            }
        }

        private void DrawBaseHPBar()
        {
            var core = BaseCore.Instance;
            if (core == null) return;

            float barW = Screen.width * 0.3f;
            float barH = Screen.height * 0.035f;
            var   bgRect = new Rect((Screen.width - barW) * 0.5f, Screen.height * 0.02f + MobileUI.SafeTop, barW, barH);

            float pct = core.MaxHP > 0f ? Mathf.Clamp01(core.CurrentHP / core.MaxHP) : 0f;

            GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            GUI.DrawTexture(bgRect, Texture2D.whiteTexture);
            // healthy cyan → danger red as the core drops below 50%
            GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.15f, 1f), new Color(0.2f, 0.7f, 0.9f, 1f), Mathf.InverseLerp(0f, 0.5f, pct));
            GUI.DrawTexture(new Rect(bgRect.x, bgRect.y, bgRect.width * pct, bgRect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _baseHpStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _baseHpStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.018f);
            GUI.Label(bgRect, $"BASE {Mathf.CeilToInt(core.CurrentHP)}/{Mathf.CeilToInt(core.MaxHP)}", _baseHpStyle);
        }

        private void DrawXPBar()
        {
            if (XPManager.Instance == null) return;

            float barW = Screen.width * 0.6f;
            float barH = Screen.height * 0.03f;
            var   bgRect = new Rect((Screen.width - barW) * 0.5f, Screen.height * 0.95f - MobileUI.SafeBottom, barW, barH);

            float pct = XPManager.Instance.XPToNextLevel > 0f
                ? Mathf.Clamp01(XPManager.Instance.XPIntoLevel / XPManager.Instance.XPToNextLevel)
                : 0f;

            GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            GUI.DrawTexture(bgRect, Texture2D.whiteTexture);
            GUI.color = new Color(0.2f, 0.5f, 0.9f, 1f);
            GUI.DrawTexture(new Rect(bgRect.x, bgRect.y, bgRect.width * pct, bgRect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _xpStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _xpStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.018f);
            GUI.Label(bgRect, $"LV {XPManager.Instance.CurrentLevel}", _xpStyle);
        }

        private void DrawWaveTierBadge(GameManager gm)
        {
            int tier = TierManager.Instance != null ? TierManager.Instance.CurrentTierNumber : gm.RunData.CurrentTier;

            _badgeStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, normal = { textColor = Color.white } };
            _badgeStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.025f);
            var rect = new Rect(Screen.width - Screen.width * 0.27f - MobileUI.SafeRight, Screen.height * 0.02f + MobileUI.SafeTop, Screen.width * 0.25f, Screen.height * 0.08f);
            GUI.Label(rect, $"Tier {tier}   Wave {gm.RunData.CurrentWave}", _badgeStyle);
        }

        private void DrawResourceCounter(GameManager gm)
        {
            _resourceStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerRight, normal = { textColor = Color.white } };
            _resourceStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);
            var scrapRect = new Rect(Screen.width - Screen.width * 0.27f - MobileUI.SafeRight, Screen.height * 0.85f - MobileUI.SafeBottom, Screen.width * 0.25f, Screen.height * 0.05f);
            GUI.Label(scrapRect, $"Scrap: {gm.RunData.CurrentScrap}", _resourceStyle);
            var rect = new Rect(Screen.width - Screen.width * 0.27f - MobileUI.SafeRight, Screen.height * 0.9f - MobileUI.SafeBottom, Screen.width * 0.25f, Screen.height * 0.05f);
            GUI.Label(rect, $"Resources: {gm.RunData.ResourcesEarnedThisRun}", _resourceStyle);
        }

        private void DrawBuildPhaseBanner()
        {
            _buildPhaseStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(0.6f, 0.9f, 1f) } };
            _buildPhaseStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.026f);

            string preview = "";
            var wp = _waveSpawner.NextWavePreview;
            if (wp != null && wp.entries.Count > 0)
            {
                var parts = new System.Text.StringBuilder();
                for (int i = 0; i < wp.entries.Count; i++)
                {
                    if (i > 0) parts.Append(", ");
                    parts.Append(wp.entries[i].count).Append("x ").Append(wp.entries[i].enemyName.Replace("Enemy", ""));
                }
                preview = $"\nNext wave {wp.waveNumber}: {parts}";
            }

            GUI.Label(new Rect(0, Screen.height * 0.1f + MobileUI.SafeTop, Screen.width, Screen.height * 0.1f),
                      $"BUILD PHASE  {Mathf.CeilToInt(_waveSpawner.BuildPhaseRemaining)}s{preview}", _buildPhaseStyle);
        }

        private void DrawWaveIncomingFlash()
        {
            _buildPhaseStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(0.6f, 0.9f, 1f) } };
            _buildPhaseStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
            GUI.Label(new Rect(0, Screen.height * 0.1f + MobileUI.SafeTop, Screen.width, Screen.height * 0.08f),
                      "WAVE INCOMING!", _buildPhaseStyle);
        }

        private void DrawBossFlash()
        {
            float alpha = Mathf.PingPong(_bossFlashRemaining * 4f, 1f);
            GUI.color = new Color(0.8f, 0f, 0f, alpha * 0.3f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            _bossFlashStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal    = { textColor = new Color(1f, 0.2f, 0.2f) }
            };
            _bossFlashStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.08f);
            GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, Screen.height * 0.2f), "BOSS WAVE", _bossFlashStyle);
        }
    }
}
