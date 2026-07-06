using UnityEngine;

namespace BulletHeaven.VFX
{
    // Renderer-agnostic hit-flash target. Resolves once at construction to whichever
    // renderer the GameObject has today (SpriteRenderer) or will have after a Phase 2
    // model swap (MeshRenderer/SkinnedMeshRenderer via MaterialPropertyBlock) so callers
    // never need to know which. HasTarget is false (no-op) if neither is present.
    public sealed class FlashableRenderer
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit/Simple Lit/Unlit
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");   // fallback for un-upgraded Standard-shader imports

        private readonly SpriteRenderer _sprite;
        private readonly Renderer _renderer; // covers MeshRenderer + SkinnedMeshRenderer
        private readonly MaterialPropertyBlock _mpb;
        private readonly int _colorProp;

        public Color BaseColor { get; }
        public bool HasTarget => _sprite != null || _renderer != null;

        public FlashableRenderer(GameObject root)
        {
            _sprite = root.GetComponentInChildren<SpriteRenderer>();
            if (_sprite != null)
            {
                BaseColor = _sprite.color;
                return;
            }

            _renderer = root.GetComponentInChildren<Renderer>();
            if (_renderer == null) return;

            _mpb = new MaterialPropertyBlock();
            var mat = _renderer.sharedMaterial;
            _colorProp = mat != null && mat.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
            BaseColor = mat != null && mat.HasProperty(_colorProp) ? mat.GetColor(_colorProp) : Color.white;
        }

        public void SetColor(Color c)
        {
            if (_sprite != null)
            {
                _sprite.color = c;
                return;
            }
            if (_renderer == null) return;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(_colorProp, c);
            _renderer.SetPropertyBlock(_mpb);
        }

        public void ResetColor() => SetColor(BaseColor);
    }
}
