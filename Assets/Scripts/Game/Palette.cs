using System.Collections.Generic;
using UnityEngine;

namespace PCExpert
{
    /// <summary>Shared runtime material palette. Custom FBX parts reference materials by name.</summary>
    public static class Palette
    {
        private class MatSpec
        {
            public Color color;
            public float metal;
            public float smooth;
            public bool led;
            public float glow; // constant emission (lamp bulb, not tied to PC power)
        }

        private struct LedEntry
        {
            public Material mat;
            public Color color;
        }

        private static readonly Dictionary<string, MatSpec> Specs = new Dictionary<string, MatSpec>();
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static readonly List<LedEntry> Leds = new List<LedEntry>();
        private static Shader _lit;
        private static Shader _rgb;
        private static float _ledPower = 0.05f;
        private static bool _init;

        private static void Add(string name, string hex, float metal, float smooth, bool led = false, float glow = 0f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c)) c = Color.gray;
            Specs[name] = new MatSpec { color = c, metal = metal, smooth = smooth, led = led, glow = glow };
        }

        public static void Init()
        {
            if (_init) return;
            _init = true;
            _lit = Shader.Find("Universal Render Pipeline/Lit");
            if (_lit == null)
            {
                var coreMat = Resources.Load<Material>("Core/URPLit");
                if (coreMat != null) _lit = coreMat.shader;
            }
            if (_lit == null) _lit = Shader.Find("Standard");
            _rgb = Resources.Load<Shader>("Shaders/RGBFlow");

            Add("MetalBlack", "#1b1f28", 0.82f, 0.52f);
            Add("MetalDark", "#2b313b", 0.80f, 0.56f);
            Add("MetalLight", "#aeb4bd", 0.96f, 0.62f);
            Add("MetalWhite", "#e3e6eb", 0.35f, 0.55f);
            Add("Steel", "#9aa1ab", 1.0f, 0.68f);
            Add("PlasticBlack", "#0c0e12", 0.0f, 0.42f);
            Add("PlasticDark", "#181c23", 0.0f, 0.40f);
            Add("PlasticGray", "#3a404b", 0.0f, 0.40f);
            Add("PlasticLight", "#c3c8d1", 0.0f, 0.45f);
            Add("Rubber", "#0b0b0d", 0.0f, 0.22f);
            Add("DeskMat", "#15171c", 0.0f, 0.28f);
            Add("PCBBlack", "#11171d", 0.12f, 0.48f);
            Add("PCBBlue", "#0e2140", 0.12f, 0.48f);
            Add("PCBGreen", "#0d3320", 0.12f, 0.48f);
            Add("Gold", "#d6a73c", 1.0f, 0.72f);
            Add("Copper", "#c0743e", 1.0f, 0.62f);
            Add("FanBlade", "#1b202a", 0.10f, 0.50f);
            Add("FanHub", "#0d1015", 0.20f, 0.50f);
            Add("FinSilver", "#c6ccd4", 1.0f, 0.64f);
            Add("FinDark", "#1d2027", 0.90f, 0.58f);
            Add("AccentRed", "#e04848", 0.15f, 0.50f);
            Add("AccentBlue", "#3b82f6", 0.15f, 0.50f);
            Add("AccentGreen", "#32c973", 0.15f, 0.50f);
            Add("AccentOrange", "#f59e0b", 0.15f, 0.50f);
            Add("AccentTeal", "#2a8a99", 0.15f, 0.50f);
            Add("AccentPurple", "#8b5cf6", 0.15f, 0.50f);
            Add("AccentWhite", "#eef1f5", 0.10f, 0.50f);
            Add("LabelWhite", "#e8ebf0", 0.0f, 0.36f);
            Add("LabelBronze", "#b07a3e", 0.35f, 0.42f);
            Add("LabelGold", "#d9b44a", 0.55f, 0.46f);
            Add("LabelBlack", "#14161a", 0.0f, 0.40f);
            Add("ScreenGlass", "#04070d", 0.25f, 0.94f);
            Add("LampGlow", "#ffd9a0", 0.0f, 0.4f, false, 3.2f);

            Add("LED_Cyan", "#3fc4d9", 0.0f, 0.5f, true);
            Add("LED_White", "#eaf2ff", 0.0f, 0.5f, true);
            Add("LED_Red", "#ff4040", 0.0f, 0.5f, true);
            Add("LED_Green", "#3ee06a", 0.0f, 0.5f, true);
            Add("LED_Blue", "#3b82f6", 0.0f, 0.5f, true);
            Add("LED_Purple", "#a855f7", 0.0f, 0.5f, true);
            Add("LED_Pink", "#f45ca4", 0.0f, 0.5f, true);
            Add("LED_Orange", "#fb923c", 0.0f, 0.5f, true);
        }

        public static Material Get(string rawName)
        {
            Init();
            if (string.IsNullOrEmpty(rawName)) rawName = "Default";
            int idx = rawName.IndexOf(" (");
            if (idx > 0) rawName = rawName.Substring(0, idx);
            rawName = rawName.Trim();

            Material m;
            if (Cache.TryGetValue(rawName, out m)) return m;

            MatSpec spec;
            if (!Specs.TryGetValue(rawName, out spec))
                spec = new MatSpec { color = new Color(0.5f, 0.52f, 0.56f), metal = 0.1f, smooth = 0.4f, led = false };

            if (spec.led && _rgb != null)
            {
                m = new Material(_rgb);
                m.name = rawName;
                m.SetColor("_BaseColor", spec.color);
                m.SetFloat("_Power", _ledPower);
                Leds.Add(new LedEntry { mat = m, color = spec.color });
                Cache[rawName] = m;
                return m;
            }

            m = new Material(_lit);
            m.name = rawName;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", spec.color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", spec.metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", spec.smooth);
            if (spec.led)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_Emission")) m.SetFloat("_Emission", 1f);
                m.SetColor("_EmissionColor", spec.color * _ledPower);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                Leds.Add(new LedEntry { mat = m, color = spec.color });
            }
            else if (spec.glow > 0f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_Emission")) m.SetFloat("_Emission", 1f);
                m.SetColor("_EmissionColor", spec.color * spec.glow);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
            Cache[rawName] = m;
            return m;
        }

        /// <summary>Sets emission brightness for every LED material (0 = off, ~2.5 = powered & glowing).</summary>
        public static void SetLedPower(float intensity)
        {
            _ledPower = intensity;
            for (int i = 0; i < Leds.Count; i++)
            {
                if (Leds[i].mat.HasProperty("_Power"))
                {
                    Leds[i].mat.SetFloat("_Power", intensity);
                    Leds[i].mat.SetColor("_BaseColor", Leds[i].color);
                }
                else if (Leds[i].mat.HasProperty("_EmissionColor"))
                {
                    Leds[i].mat.SetColor("_EmissionColor", Leds[i].color * intensity);
                }
            }
        }

        /// <summary>Replaces all materials on renderers with palette materials keyed by the source material name.</summary>
        public static void ApplyToRenderers(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                var rend = renderers[r];
                if (rend is ParticleSystemRenderer || rend is LineRenderer) continue;
                var src = rend.sharedMaterials;
                if (src == null || src.Length == 0) continue;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                    dst[i] = Get(src[i] != null ? src[i].name : "Default");
                rend.sharedMaterials = dst;
            }
        }

        /// <summary>Creates a plain URP/Lit material (for procedural room / prop surfaces).</summary>
        public static Material CreateLit(string name, Color color, float metallic, float smoothness, float emission = 0f)
        {
            Init();
            var m = new Material(_lit);
            m.name = name;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_Emission")) m.SetFloat("_Emission", 1f);
                m.SetColor("_EmissionColor", color * emission);
            }
            return m;
        }
    }
}
