using UnityEngine;
using BulletHeaven.Core;
using BulletHeaven.Player;

namespace BulletHeaven.World
{
    // Walk-up tech vendor: when the player touches its trigger, a tech id is
    // added to SaveData.unlockedTechIds, revealing the gated StructureConfig
    // in the designer palette. One-shot: hides once its tech is known.
    [RequireComponent(typeof(CircleCollider2D))]
    public class NpcInteractable : MonoBehaviour
    {
        [SerializeField] private string techId          = "tech_laser";
        [SerializeField] private string techDisplayName = "Laser Turret";

        private const float BannerDuration = 5f;

        private float    _bannerUntil = -1f;
        private GUIStyle _bannerStyle;

        void Awake()
        {
            GetComponent<CircleCollider2D>().isTrigger = true;
            EnsureVisual();
        }

        void Start()
        {
            var save = SaveManager.Instance;
            if (save != null && save.Data.unlockedTechIds.Contains(techId))
                gameObject.SetActive(false); // nothing left to teach
        }

        void OnTriggerEnter2D(Collider2D col)
        {
            if (col.GetComponent<PlayerStatsRuntime>() == null) return;

            var save = SaveManager.Instance;
            if (save == null || save.Data.unlockedTechIds.Contains(techId)) return;

            save.Data.unlockedTechIds.Add(techId);
            save.Save();
            _bannerUntil = Time.time + BannerDuration;
            GetComponent<CircleCollider2D>().enabled = false;
        }

        void OnGUI()
        {
            if (Time.time >= _bannerUntil) return;

            _bannerStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal    = { textColor = new Color(1f, 0.9f, 0.4f) }
            };
            _bannerStyle.fontSize = Mathf.RoundToInt(Screen.height * 0.035f);
            GUI.Label(new Rect(0, Screen.height * 0.2f, Screen.width, Screen.height * 0.08f),
                      $"TECH UNLOCKED: {techDisplayName} — now available in the Base Designer!",
                      _bannerStyle);
        }

        // Placeholder look: a small gold diamond, generated so the scene object
        // needs no sprite asset wiring.
        private void EnsureVisual()
        {
            if (GetComponent<SpriteRenderer>() != null) return;

            const int size = 24;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2(size / 2f, size / 2f);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    // Manhattan distance carves the diamond.
                    float d = Mathf.Abs(x - center.x) + Mathf.Abs(y - center.y);
                    tex.SetPixel(x, y, d <= size / 2f - 1 ? new Color(1f, 0.85f, 0.3f) : Color.clear);
                }
            tex.Apply();

            var sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite       = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sr.sortingOrder = 2;
        }
    }
}
