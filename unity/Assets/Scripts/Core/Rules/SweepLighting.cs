// HR//0D -- additive fixed-source lighting for the pixel-art after-hours walk.
// Assembly: HRZeroDay.Core (pure C#: no UnityEngine dependency).
//
// The room contains three fixed ceiling emitters: a violet UV tube at world x=195 and two green
// fluorescents at x=477 and x=763. Sources add in linear RGB; they do not pick a fake "opposite" hue.
// The sprite/material's own RGB is its reflectance, so a blue tuxedo, pale shirt, skin and steel respond
// differently to the same light. The caller may mask a blocked source for a shadow: all other unblocked
// sources and the low neutral fill remain, which is why a shadow is not forced to black or a guessed hue.
//
// This is intentionally a small stylised game model, not a claim of physically based spectral rendering.
// A 5-bit output quantiser keeps the live CPU pass stepped instead of introducing smooth gradients.
using System;

namespace HRZeroDay.Core.Rules
{
    public static class SweepLighting
    {
        public const int SourceCount = 3;
        public const int FirstSourceX = 195;
        public const int SecondSourceX = 477;
        public const int ThirdSourceX = 763;
        public const int SourceY = 31;       // top-down room pixels, aligned with the authored ceiling fixtures
        public const int FloorY = 460;
        public const int SourceRadius = 720;
        public const float AmbientFill = 0.62f;
        public const float SourceStrength = 0.78f;
        // A restrained, broad spill layer: under one sixth of direct peak power and shorter range than the key.
        // It softens the fixtures' local pools without washing out materials or erasing pixel-art shadows.
        public const int GlowRadius = 560;
        public const float GlowStrength = 0.12f;
        // Edge-only accent, not an expanded outline: it adds 0.65 of direct emitter power at a perfectly
        // source-facing silhouette pixel, then falls with angle squared and source distance.
        public const float EdgeStrength = 0.65f;
        public const float WindowShadowFactor = 0.78f; // readable architectural shade, never a blackout
        public const int WindowSourceX = 350;
        public const int WindowSourceY = 342;           // fixed city-glass source, aligned with the visible opening windows
        public const int WindowSourceRadius = 440;
        public const float WindowSourceStrength = 0.18f; // cool exterior fill, deliberately below the ceiling keys
        public const int WindowShadowTop = 402;        // lower edge of the opening-view window/mullion cast
        public const int WindowShadowBottom = 460;     // authored floor contact row
        private static readonly int[] WindowXs = { 80, 340, 600, 820 };
        public const int WalkerHalfWidth = 24;  // 48 room-pixel draw width
        public const int WalkerHeight = 72;     // 96 source px at 75% scale

        private static readonly int[] Xs = { FirstSourceX, SecondSourceX, ThirdSourceX };
        // Relative spectral power for authored violet and green fixtures. These are light colours,
        // not material tints; contributions are accumulated before the surface reflectance is applied.
        private static readonly float[,] Spectra =
        {
            { 0.50f, 0.22f, 1.00f },
            { 0.32f, 1.00f, 0.38f },
            { 0.32f, 1.00f, 0.38f }
        };

        /// <summary>Soft glow spill only, before surface reflectance. It is deliberately weaker and shorter-range than direct light.</summary>
        public static void GlowIrradianceAt(int worldX, int worldY, int blockedSources,
                                            out float red, out float green, out float blue)
        {
            red = green = blue = 0f;
            for (int i = 0; i < SourceCount; i++)
            {
                if ((blockedSources & (1 << i)) != 0) continue;
                double dx = worldX - Xs[i];
                double dy = worldY - SourceY;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                float falloff = 1f - (float)(distance / GlowRadius);
                if (falloff <= 0f) continue;
                float power = GlowStrength * falloff;
                red += power * Spectra[i, 0];
                green += power * Spectra[i, 1];
                blue += power * Spectra[i, 2];
            }
        }

        /// <summary>Direct fixed-source irradiance only, excluding the ambient floor and soft glow spill.</summary>
        public static void DirectIrradianceAt(int worldX, int worldY, int blockedSources,
                                              out float red, out float green, out float blue)
        {
            red = green = blue = 0f;
            for (int i = 0; i < SourceCount; i++)
            {
                if ((blockedSources & (1 << i)) != 0) continue;
                double dx = worldX - Xs[i];
                double dy = worldY - SourceY;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                float falloff = 1f - (float)(distance / SourceRadius);
                if (falloff <= 0f) continue;
                float power = SourceStrength * falloff;
                red += power * Spectra[i, 0];
                green += power * Spectra[i, 1];
                blue += power * Spectra[i, 2];
            }
        }

        /// <summary>Sum ambient, fixed direct sources and their mild glow layer at a world pixel.</summary>
        public static void IrradianceAt(int worldX, int worldY, int blockedSources,
                                        out float red, out float green, out float blue)
        {
            DirectIrradianceAt(worldX, worldY, blockedSources, out red, out green, out blue);
            red += AmbientFill;
            green += AmbientFill;
            blue += AmbientFill;
            float glowR, glowG, glowB;
            GlowIrradianceAt(worldX, worldY, blockedSources, out glowR, out glowG, out glowB);
            red += glowR;
            green += glowG;
            blue += glowB;
            // One fixed cool exterior fill from the visible city glazing. It is weaker than the ceiling
            // keys and never follows the walker; mullion bands attenuate it with the same shared shade below.
            double wx = worldX - WindowSourceX;
            double wy = worldY - WindowSourceY;
            float windowFalloff = 1f - (float)(Math.Sqrt(wx * wx + wy * wy) / WindowSourceRadius);
            if (windowFalloff > 0f)
            {
                float exterior = WindowSourceStrength * windowFalloff;
                red += exterior * 0.20f;
                green += exterior * 0.34f;
                blue += exterior * 0.66f;
            }
            if (IsInArchitecturalShadow(worldX, worldY))
            {
                red *= WindowShadowFactor;
                green *= WindowShadowFactor;
                blue *= WindowShadowFactor;
            }
        }

        /// <summary>
        /// Window-mullion shadows projected down and slightly right from the lower window sill to the
        /// floor. This same coordinate-only test is used by the room raster and the walker raster, so the
        /// character actually enters/exits the architectural bands rather than merely being tinted nearby.
        /// </summary>
        public static bool IsInArchitecturalShadow(int worldX, int worldY)
        {
            if (worldY < WindowShadowTop || worldY > WindowShadowBottom) return false;
            float drift = (worldY - WindowShadowTop) * 0.42f;
            for (int i = 0; i < WindowXs.Length; i++)
            {
                float centre = WindowXs[i] + 45f + drift; // the authored vertical mullion at window x+45
                if (Math.Abs(worldX - centre) <= 8f) return true;
            }
            return false;
        }

        /// <summary>
        /// Estimate the outward normal of an opaque pixel from its 8-neighbour alpha mask. Coordinates use
        /// image convention (x right, y down); callers map the normal into room-world space when mirrored.
        /// This gives a one-pixel silhouette lighting mask, not an expanded outline or a light halo.
        /// </summary>
        public static bool SilhouetteNormal(byte[] alpha, int width, int height, int x, int y,
                                            out float nx, out float ny)
        {
            nx = ny = 0f;
            if (alpha == null || width <= 0 || height <= 0 || alpha.Length < width * height ||
                x < 0 || x >= width || y < 0 || y >= height || alpha[y * width + x] == 0)
                return false;
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (ox == 0 && oy == 0) continue;
                    int xx = x + ox, yy = y + oy;
                    bool transparent = xx < 0 || xx >= width || yy < 0 || yy >= height ||
                                       alpha[yy * width + xx] == 0;
                    if (transparent) { nx += ox; ny += oy; }
                }
            float length2 = nx * nx + ny * ny;
            if (length2 <= 0f) { nx = ny = 0f; return false; }
            float inverseLength = 1f / (float)Math.Sqrt(length2);
            nx *= inverseLength;
            ny *= inverseLength;
            return true;
        }

        /// <summary>
        /// Directional edge shine from the actual ceiling emitters. A pixel receives it only when it is on
        /// the alpha silhouette and its outward normal faces an emitter. This is deliberately not camera-rim
        /// Fresnel, not bloom, and not illumination around the character: it is a narrow source-facing edge
        /// response, with the same emitter spectrum and distance falloff as the room.
        /// </summary>
        public static void EdgeIrradianceAt(int worldX, int worldY, float normalX, float normalY,
                                            int blockedSources, out float red, out float green, out float blue)
        {
            red = green = blue = 0f;
            float length2 = normalX * normalX + normalY * normalY;
            if (length2 <= 0f) return;
            float invNormal = 1f / (float)Math.Sqrt(length2);
            normalX *= invNormal; normalY *= invNormal;
            for (int i = 0; i < SourceCount; i++)
            {
                if ((blockedSources & (1 << i)) != 0) continue;
                double dx = Xs[i] - worldX;
                double dy = SourceY - worldY;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= 0.0 || distance >= SourceRadius) continue;
                float facing = normalX * (float)(dx / distance) + normalY * (float)(dy / distance);
                if (facing <= 0f) continue;
                float falloff = 1f - (float)(distance / SourceRadius);
                float power = SourceStrength * falloff * EdgeStrength * facing * facing;
                red += power * Spectra[i, 0];
                green += power * Spectra[i, 1];
                blue += power * Spectra[i, 2];
            }
        }

        /// <summary>
        /// Apply the normal fixed-source shading plus the very local directional edge response. `normalX/Y`
        /// are nonzero only for silhouette pixels identified by <see cref="SilhouetteNormal"/>.
        /// </summary>
        public static int ShadeRgbWithEdge(int packedRgb, int worldX, int worldY, int blockedSources,
                                           float normalX, float normalY)
        {
            float lr, lg, lb, er, eg, eb;
            IrradianceAt(worldX, worldY, blockedSources, out lr, out lg, out lb);
            EdgeIrradianceAt(worldX, worldY, normalX, normalY, blockedSources, out er, out eg, out eb);
            float r = ToLinear((packedRgb >> 16) & 255) * (lr + er);
            float g = ToLinear((packedRgb >> 8) & 255) * (lg + eg);
            float b = ToLinear(packedRgb & 255) * (lb + eb);
            return (ToFiveBit(ToSrgb(r)) << 16) | (ToFiveBit(ToSrgb(g)) << 8) | ToFiveBit(ToSrgb(b));
        }

        /// <summary>
        /// Apply additive coloured irradiance to one sRGB reflectance pixel. Source colours add in linear
        /// light first; the material's channels then absorb what they do not reflect. Output is stepped to
        /// 32 levels per channel for restrained pixel-art shading rather than a smooth URP-style gradient.
        /// </summary>
        public static int ShadeRgb(int packedRgb, int worldX, int worldY, int blockedSources)
        {
            float lr, lg, lb;
            IrradianceAt(worldX, worldY, blockedSources, out lr, out lg, out lb);
            float r = ToLinear((packedRgb >> 16) & 255) * lr;
            float g = ToLinear((packedRgb >> 8) & 255) * lg;
            float b = ToLinear(packedRgb & 255) * lb;
            return (ToFiveBit(ToSrgb(r)) << 16) | (ToFiveBit(ToSrgb(g)) << 8) | ToFiveBit(ToSrgb(b));
        }

        /// <summary>
        /// Sources occluded by the walker at a floor pixel (top-down room coordinates). The ray is tested
        /// where it crosses the actor's mid-body. Bits identify only the blocked emitters; other lights stay
        /// in the sum and give the shadow its honest residual colour.
        /// </summary>
        public static int ShadowMaskAt(int worldX, int worldY, int walkerX, int walkerFeetY)
        {
            if (worldY < walkerFeetY || worldY > walkerFeetY + 8) return 0;
            float actorY = walkerFeetY - WalkerHeight * 0.5f;
            float denominator = worldY - SourceY;
            if (denominator <= 0f) return 0;
            float t = (actorY - SourceY) / denominator;
            if (t <= 0f || t >= 1f) return 0;
            int mask = 0;
            for (int i = 0; i < SourceCount; i++)
            {
                float crossingX = Xs[i] + (worldX - Xs[i]) * t;
                if (crossingX >= walkerX - WalkerHalfWidth && crossingX <= walkerX + WalkerHalfWidth)
                    mask |= 1 << i;
            }
            return mask;
        }

        private static float ToLinear(int channel)
        {
            float c = channel / 255f;
            return c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055f) / 1.055f, 2.4);
        }

        private static float ToSrgb(float linear)
        {
            if (linear < 0f) linear = 0f;
            if (linear > 1f) linear = 1f;
            return linear <= 0.0031308f ? 12.92f * linear : 1.055f * (float)Math.Pow(linear, 1.0 / 2.4) - 0.055f;
        }

        private static int ToFiveBit(float srgb)
        {
            int value = (int)Math.Round(srgb * 31f, MidpointRounding.AwayFromZero);
            if (value < 0) value = 0;
            if (value > 31) value = 31;
            return (value * 255 + 15) / 31;
        }
    }
}
