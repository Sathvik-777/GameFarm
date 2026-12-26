using UnityEngine;

namespace ProjectGF.PrismRicochet
{
    /// <summary>
    /// Generates crisp OLED-neon procedural sprites (rounded crystal bevel, glowing plasma orb,
    /// hollow pickup/shockwave ring, and 1x1 white quad) once at startup for ₹0 asset cost.
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        private static Sprite _crystalSprite;
        private static Sprite _orbSprite;
        private static Sprite _ringSprite;
        private static Sprite _whiteSprite;

        public static Sprite GetCrystalSprite()
        {
            if (_crystalSprite != null) return _crystalSprite;

            const int size = 64;
            const float radius = 11f;
            Texture2D tex = CreateTexture("PrismCrystal", size);
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = SignedDistanceRoundedBox(x + 0.5f, y + 0.5f, size, size, radius, 2f);
                    if (dist > 1.0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(1.0f - dist);
                    bool isBorder = dist > -2.4f;
                    bool isTopBevel = !isBorder && y > size * 0.56f && x > 5 && x < size - 5 && y < size - 5;

                    float brightness = isBorder ? 1.0f : (isTopBevel ? 0.94f : 0.80f);
                    byte c = (byte)Mathf.RoundToInt(brightness * 255f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(c, c, c, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _crystalSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _crystalSprite;
        }

        public static Sprite GetOrbSprite()
        {
            if (_orbSprite != null) return _orbSprite;

            const int size = 48;
            Texture2D tex = CreateTexture("PlasmaOrb", size);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r >= 1.0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float core = r < 0.62f ? 1.0f : Mathf.Clamp01(1.0f - (r - 0.62f) / 0.38f);
                    byte a = (byte)Mathf.RoundToInt(core * core * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _orbSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.62f);
            return _orbSprite;
        }

        public static Sprite GetRingSprite()
        {
            if (_ringSprite != null) return _ringSprite;

            const int size = 64;
            Texture2D tex = CreateTexture("ShockRing", size);
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float band = 1.0f - Mathf.Abs(r - 0.78f) / 0.14f;
                    float centerDot = 1.0f - r / 0.18f;
                    float alpha = Mathf.Clamp01(Mathf.Max(band, centerDot));
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _ringSprite;
        }

        public static Sprite GetWhiteSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;

            Texture2D tex = CreateTexture("WhiteQuad", 4);
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _whiteSprite;
        }

        public static Color ResolveCrystalColor(int hp, BlockKind kind)
        {
            if (kind == BlockKind.Nova) return new Color(0.96f, 0.25f, 0.37f, 1f);
            if (kind == BlockKind.Splitter) return new Color(0.66f, 0.33f, 0.97f, 1f);
            if (kind == BlockKind.Pickup) return new Color(0.20f, 0.83f, 0.60f, 1f);

            if (hp <= 3) return new Color(0.05f, 0.65f, 0.91f, 1f);
            if (hp <= 8) return new Color(0.06f, 0.73f, 0.51f, 1f);
            if (hp <= 16) return new Color(0.96f, 0.62f, 0.04f, 1f);
            if (hp <= 30) return new Color(0.98f, 0.45f, 0.09f, 1f);
            if (hp <= 55) return new Color(0.93f, 0.28f, 0.60f, 1f);
            return new Color(0.55f, 0.36f, 0.96f, 1f);
        }

        private static Texture2D CreateTexture(string name, int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static float SignedDistanceRoundedBox(float px, float py, float width, float height, float cornerRadius, float margin)
        {
            float halfW = width * 0.5f - margin - cornerRadius;
            float halfH = height * 0.5f - margin - cornerRadius;
            float qx = Mathf.Abs(px - width * 0.5f) - halfW;
            float qy = Mathf.Abs(py - height * 0.5f) - halfH;
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - cornerRadius;
        }
    }
}
