using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PCExpert
{
    public enum Season
    {
        Winter = 0,
        Spring = 1,
        Summer = 2,
        Autumn = 3
    }

    public enum DayPhase
    {
        Day,
        Sunset,
        Night,
        Sunrise
    }

    /// <summary>Runtime references to everything the world cycle drives (window shader, lights, post-processing, seasonal decor).</summary>
    public class WorldVisuals
    {
        public Material windowMaterial;
        public Light keyLight, lampLight, fillLight, rimLight, frontFillLight;
        public Light ceilingLight, bedLight, mailLight, windowLight;
        public Bloom bloom;
        public ColorAdjustments colorAdjustments;
        public GameObject[] seasonRoots = new GameObject[4];
        public Transform clockHourHand, clockMinuteHand;
    }

    /// <summary>
    /// In-game day/night cycle and real-world seasons.
    /// Every game morning starts at 08:00; one real second advances three in-game minutes (24h = 8 real minutes).
    /// The season is taken from the device's local date (Dec-Feb winter, Mar-May spring, Jun-Aug summer, Sep-Nov autumn)
    /// and is re-checked periodically, so decor and window view switch even while the game stays open.
    /// </summary>
    public class WorldCycle : MonoBehaviour
    {
        public const float StartHour = 8f;
        public const float SecondsPerGameHour = 20f; // 3 in-game minutes per real second

        private const float MorningStart = 5.5f, MorningEnd = 7.0f;
        private const float EveningStart = 17.0f, EveningEnd = 19.5f;

        private struct Mood
        {
            public Color skyTop, skyHorizon, cloud, far, near, roof, glass, lit;
            public float cloudAmount, precip;
        }

        private struct LightMood
        {
            public Color key, window, ambient;
            public float keyI, windowI, ambientI, saturation, bloom;
        }

        private WorldVisuals _v;
        private Material _wallPaintMat, _wallDarkMat, _ceilingMat;
        private float _hours = StartHour;
        private bool _ready;
        private Season _realSeason;
        private Season? _overrideSeason;
        private float _nextSeasonCheck;
        private int _appliedSeason = -1;
        private int _appliedAmbientBucket = -1;
        private float _nightAmount, _warmth;
        private DayPhase _phase = DayPhase.Day;

        // ------------------------------------------------------------ public state
        public float Hours { get { return _hours; } }
        public Season CurrentSeason { get { return _overrideSeason ?? _realSeason; } }
        public bool HasSeasonOverride { get { return _overrideSeason.HasValue; } }
        public float NightAmount { get { return _nightAmount; } }
        public DayPhase Phase { get { return _phase; } }
        public string ClockText { get { return FormatHour(_hours); } }
        public string SeasonName { get { return SeasonRu(CurrentSeason); } }
        public string PhaseName { get { return PhaseRu(_phase); } }
        public string ClockWithPhase { get { return ClockText + " · " + SeasonName + " · " + PhaseName; } }

        public static Season SeasonFromDate(DateTime date)
        {
            switch (date.Month)
            {
                case 12:
                case 1:
                case 2:
                    return Season.Winter;
                case 3:
                case 4:
                case 5:
                    return Season.Spring;
                case 6:
                case 7:
                case 8:
                    return Season.Summer;
                default:
                    return Season.Autumn;
            }
        }

        public static string SeasonRu(Season s)
        {
            switch (s)
            {
                case Season.Winter: return "Зима";
                case Season.Spring: return "Весна";
                case Season.Summer: return "Лето";
                default: return "Осень";
            }
        }

        public static string PhaseRu(DayPhase p)
        {
            switch (p)
            {
                case DayPhase.Sunset: return "Закат";
                case DayPhase.Night: return "Ночь";
                case DayPhase.Sunrise: return "Рассвет";
                default: return "День";
            }
        }

        public static string FormatHour(float hours)
        {
            int total = Mathf.FloorToInt(Mathf.Repeat(hours, 24f) * 60f) % (24 * 60);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // ------------------------------------------------------------ lifecycle
        public void Init(WorkshopContext ctx)
        {
            _v = ctx != null ? ctx.Visuals : null;
            _wallPaintMat = Palette.Get("WallPaint");
            _wallDarkMat = Palette.Get("WallDark");
            _ceilingMat = Palette.Get("Ceiling");
            _realSeason = SeasonFromDate(DateTime.Now);
            _nextSeasonCheck = Time.unscaledTime + 60f;
            _hours = StartHour;
            _appliedSeason = -1;
            _appliedAmbientBucket = -1;
            _ready = _v != null;
            Apply(true);
        }

        private void Update()
        {
            if (!_ready) return;
            _hours += Time.deltaTime / SecondsPerGameHour;
            if (_hours >= 24f) _hours -= 24f;

            if (Time.unscaledTime >= _nextSeasonCheck)
            {
                _nextSeasonCheck = Time.unscaledTime + 60f;
                Season real = SeasonFromDate(DateTime.Now);
                if (real != _realSeason)
                {
                    _realSeason = real;
                    _appliedSeason = -1;
                    _appliedAmbientBucket = -1;
                }
            }
            Apply(false);
        }

        /// <summary>Called when the player sleeps: a new game day begins in the morning.</summary>
        public void ResetToMorning()
        {
            _hours = StartHour;
            if (_ready) Apply(true);
        }

        // ------------------------------------------------------------ preview / test helpers
        public void SetHour(float hour)
        {
            _hours = Mathf.Repeat(hour, 24f);
            if (_ready) Apply(true);
        }

        public void SetSeasonOverride(Season? season)
        {
            _overrideSeason = season;
            _appliedSeason = -1;
            _appliedAmbientBucket = -1;
            if (_ready) Apply(true);
        }

        // ------------------------------------------------------------ evaluation
        private static float Smooth(float t) { return t * t * (3f - 2f * t); }

        private static void Evaluate(float hour, out float night, out float warm, out DayPhase phase)
        {
            float h = Mathf.Repeat(hour, 24f);
            night = 0f;
            warm = 0f;
            if (h >= EveningStart && h < EveningEnd)
            {
                float t = Mathf.InverseLerp(EveningStart, EveningEnd, h);
                night = Smooth(t);
                warm = Mathf.Sin(t * Mathf.PI);
            }
            else if (h >= EveningEnd || h < MorningStart)
            {
                night = 1f;
            }
            else if (h >= MorningStart && h < MorningEnd)
            {
                float t = Mathf.InverseLerp(MorningStart, MorningEnd, h);
                night = 1f - Smooth(t);
                warm = Mathf.Sin(t * Mathf.PI);
            }

            if (warm > 0.18f) phase = h >= 12f ? DayPhase.Sunset : DayPhase.Sunrise;
            else if (night > 0.55f) phase = DayPhase.Night;
            else phase = DayPhase.Day;
        }

        private static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        private static Mood M(Color top, Color horizon, Color cloud, float cloudAmount,
            Color far, Color near, Color roof, Color glass, Color lit, float precip)
        {
            Mood m;
            m.skyTop = top;
            m.skyHorizon = horizon;
            m.cloud = cloud;
            m.cloudAmount = cloudAmount;
            m.far = far;
            m.near = near;
            m.roof = roof;
            m.glass = glass;
            m.lit = lit;
            m.precip = precip;
            return m;
        }

        private static Mood LerpMood(Mood a, Mood b, float t)
        {
            return M(
                Color.Lerp(a.skyTop, b.skyTop, t),
                Color.Lerp(a.skyHorizon, b.skyHorizon, t),
                Color.Lerp(a.cloud, b.cloud, t),
                Mathf.Lerp(a.cloudAmount, b.cloudAmount, t),
                Color.Lerp(a.far, b.far, t),
                Color.Lerp(a.near, b.near, t),
                Color.Lerp(a.roof, b.roof, t),
                Color.Lerp(a.glass, b.glass, t),
                Color.Lerp(a.lit, b.lit, t),
                Mathf.Lerp(a.precip, b.precip, t));
        }

        // ------------------------------------------------------------ window moods
        private static readonly Mood WinterDay = M(C(0.20f, 0.38f, 0.64f), C(0.62f, 0.74f, 0.86f), C(0.74f, 0.82f, 0.90f), 0.55f,
            C(0.25f, 0.37f, 0.52f), C(0.10f, 0.16f, 0.24f), C(0.78f, 0.86f, 0.94f), C(0.14f, 0.22f, 0.32f), C(1.00f, 0.78f, 0.46f), 0.92f);
        private static readonly Mood WinterSunset = M(C(0.16f, 0.22f, 0.46f), C(0.86f, 0.46f, 0.34f), C(0.52f, 0.36f, 0.44f), 0.66f,
            C(0.22f, 0.21f, 0.36f), C(0.075f, 0.075f, 0.15f), C(0.62f, 0.52f, 0.64f), C(0.08f, 0.09f, 0.18f), C(1.00f, 0.68f, 0.34f), 0.86f);
        private static readonly Mood WinterNight = M(C(0.008f, 0.014f, 0.038f), C(0.045f, 0.065f, 0.115f), C(0.035f, 0.05f, 0.085f), 0.34f,
            C(0.025f, 0.04f, 0.07f), C(0.010f, 0.016f, 0.030f), C(0.20f, 0.27f, 0.40f), C(0.018f, 0.028f, 0.045f), C(1.05f, 0.74f, 0.38f), 0.92f);

        private static readonly Mood SpringDay = M(C(0.20f, 0.50f, 0.82f), C(0.70f, 0.86f, 0.94f), C(0.90f, 0.92f, 0.94f), 0.50f,
            C(0.35f, 0.46f, 0.56f), C(0.14f, 0.22f, 0.28f), C(0.26f, 0.44f, 0.28f), C(0.24f, 0.36f, 0.46f), C(1.00f, 0.82f, 0.55f), 0.82f);
        private static readonly Mood SpringSunset = M(C(0.22f, 0.30f, 0.58f), C(0.95f, 0.56f, 0.48f), C(0.82f, 0.58f, 0.60f), 0.60f,
            C(0.32f, 0.27f, 0.42f), C(0.11f, 0.09f, 0.17f), C(0.22f, 0.32f, 0.28f), C(0.10f, 0.10f, 0.20f), C(1.00f, 0.72f, 0.42f), 0.78f);
        private static readonly Mood SpringNight = M(C(0.010f, 0.016f, 0.042f), C(0.055f, 0.065f, 0.13f), C(0.045f, 0.055f, 0.10f), 0.30f,
            C(0.030f, 0.045f, 0.080f), C(0.012f, 0.018f, 0.034f), C(0.07f, 0.14f, 0.12f), C(0.020f, 0.030f, 0.050f), C(1.05f, 0.76f, 0.42f), 0.74f);

        private static readonly Mood SummerDay = M(C(0.12f, 0.40f, 0.82f), C(0.60f, 0.84f, 0.96f), C(0.95f, 0.95f, 0.92f), 0.36f,
            C(0.32f, 0.48f, 0.62f), C(0.11f, 0.21f, 0.29f), C(0.16f, 0.42f, 0.22f), C(0.22f, 0.38f, 0.50f), C(1.00f, 0.84f, 0.50f), 0.55f);
        private static readonly Mood SummerSunset = M(C(0.18f, 0.30f, 0.64f), C(1.00f, 0.52f, 0.24f), C(0.90f, 0.55f, 0.38f), 0.45f,
            C(0.30f, 0.26f, 0.42f), C(0.10f, 0.085f, 0.16f), C(0.16f, 0.30f, 0.22f), C(0.10f, 0.11f, 0.20f), C(1.05f, 0.72f, 0.36f), 0.50f);
        private static readonly Mood SummerNight = M(C(0.008f, 0.016f, 0.048f), C(0.050f, 0.075f, 0.15f), C(0.035f, 0.055f, 0.105f), 0.22f,
            C(0.028f, 0.048f, 0.085f), C(0.012f, 0.018f, 0.036f), C(0.05f, 0.12f, 0.11f), C(0.020f, 0.030f, 0.055f), C(1.05f, 0.76f, 0.42f), 0.62f);

        private static readonly Mood AutumnDay = M(C(0.26f, 0.38f, 0.58f), C(0.78f, 0.66f, 0.46f), C(0.78f, 0.72f, 0.64f), 0.70f,
            C(0.42f, 0.36f, 0.34f), C(0.20f, 0.15f, 0.12f), C(0.66f, 0.32f, 0.10f), C(0.22f, 0.24f, 0.28f), C(1.00f, 0.76f, 0.42f), 0.86f);
        private static readonly Mood AutumnSunset = M(C(0.22f, 0.19f, 0.38f), C(0.94f, 0.48f, 0.18f), C(0.70f, 0.38f, 0.30f), 0.72f,
            C(0.28f, 0.20f, 0.28f), C(0.11f, 0.075f, 0.10f), C(0.55f, 0.24f, 0.08f), C(0.10f, 0.09f, 0.14f), C(1.05f, 0.68f, 0.32f), 0.82f);
        private static readonly Mood AutumnNight = M(C(0.014f, 0.012f, 0.034f), C(0.075f, 0.045f, 0.070f), C(0.045f, 0.035f, 0.060f), 0.55f,
            C(0.035f, 0.030f, 0.050f), C(0.014f, 0.012f, 0.022f), C(0.16f, 0.09f, 0.06f), C(0.022f, 0.022f, 0.035f), C(1.05f, 0.72f, 0.36f), 0.82f);

        private static Mood GetMood(Season season, int phase)
        {
            switch (season)
            {
                case Season.Winter:
                    return phase == 0 ? WinterDay : (phase == 1 ? WinterSunset : WinterNight);
                case Season.Spring:
                    return phase == 0 ? SpringDay : (phase == 1 ? SpringSunset : SpringNight);
                case Season.Summer:
                    return phase == 0 ? SummerDay : (phase == 1 ? SummerSunset : SummerNight);
                default:
                    return phase == 0 ? AutumnDay : (phase == 1 ? AutumnSunset : AutumnNight);
            }
        }

        // ------------------------------------------------------------ interior lighting moods
        private static readonly LightMood WinterLight = L(C(0.82f, 0.90f, 1.00f), 1.05f, C(0.72f, 0.84f, 1.00f), 2.20f, C(0.58f, 0.64f, 0.76f), 0.98f, 3f, 0.36f);
        private static readonly LightMood SpringLight = L(C(1.00f, 0.96f, 0.88f), 1.20f, C(0.86f, 0.93f, 1.00f), 2.35f, C(0.68f, 0.72f, 0.76f), 1.10f, 6f, 0.38f);
        private static readonly LightMood SummerLight = L(C(1.00f, 0.95f, 0.84f), 1.30f, C(1.00f, 0.96f, 0.86f), 2.50f, C(0.72f, 0.73f, 0.72f), 1.18f, 7f, 0.40f);
        private static readonly LightMood AutumnLight = L(C(1.00f, 0.85f, 0.66f), 1.10f, C(1.00f, 0.80f, 0.58f), 2.15f, C(0.70f, 0.62f, 0.54f), 1.05f, 6f, 0.40f);

        private static LightMood L(Color key, float keyI, Color window, float windowI, Color ambient, float ambientI, float saturation, float bloom)
        {
            LightMood m;
            m.key = key; m.keyI = keyI;
            m.window = window; m.windowI = windowI;
            m.ambient = ambient; m.ambientI = ambientI;
            m.saturation = saturation; m.bloom = bloom;
            return m;
        }

        private static LightMood GetLightMood(Season season)
        {
            switch (season)
            {
                case Season.Winter: return WinterLight;
                case Season.Spring: return SpringLight;
                case Season.Summer: return SummerLight;
                default: return AutumnLight;
            }
        }

        private static Color SunDayColor(Season season)
        {
            switch (season)
            {
                case Season.Winter: return C(1.00f, 0.92f, 0.82f);
                case Season.Spring: return C(1.00f, 0.96f, 0.86f);
                case Season.Summer: return C(1.00f, 0.97f, 0.84f);
                default: return C(1.00f, 0.88f, 0.70f);
            }
        }

        private static Color SunSetColor(Season season)
        {
            switch (season)
            {
                case Season.Winter: return C(1.00f, 0.60f, 0.36f);
                case Season.Spring: return C(1.00f, 0.64f, 0.46f);
                case Season.Summer: return C(1.00f, 0.58f, 0.26f);
                default: return C(1.00f, 0.52f, 0.22f);
            }
        }

        private static Color MoonTint(Season season)
        {
            switch (season)
            {
                case Season.Winter: return C(0.68f, 0.82f, 1.00f);
                case Season.Spring: return C(0.72f, 0.84f, 1.00f);
                case Season.Summer: return C(0.78f, 0.86f, 1.00f);
                default: return C(0.94f, 0.82f, 0.64f);
            }
        }

        private static void SetLight(Light light, Color color, float intensity)
        {
            if (light == null) return;
            light.color = color;
            light.intensity = Mathf.Max(0f, intensity);
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat != null && mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        }

        // ------------------------------------------------------------ apply
        private void Apply(bool force)
        {
            if (_v == null) return;

            Season season = CurrentSeason;
            int si = (int)season;
            if (force || _appliedSeason != si)
            {
                _appliedSeason = si;
                if (_v.seasonRoots != null)
                {
                    for (int i = 0; i < _v.seasonRoots.Length; i++)
                    {
                        if (_v.seasonRoots[i] != null) _v.seasonRoots[i].SetActive(i == si);
                    }
                }
            }

            float h = Mathf.Repeat(_hours, 24f);
            Evaluate(h, out _nightAmount, out _warmth, out _phase);
            float night = _nightAmount, warm = _warmth, dayAmt = 1f - night;

            Mood day = GetMood(season, 0);
            Mood sunset = GetMood(season, 1);
            Mood nightMood = GetMood(season, 2);
            Mood m = LerpMood(LerpMood(nightMood, day, dayAmt), sunset, warm);

            ApplyWindow(season, si, m, night, warm, h);
            ApplyLights(season, dayAmt, warm, night);
        }

        private void ApplyWindow(Season season, int si, Mood m, float night, float warm, float h)
        {
            if (_v.windowMaterial == null) return;
            Material wm = _v.windowMaterial;
            wm.SetColor("_SkyTop", m.skyTop);
            wm.SetColor("_SkyHorizon", m.skyHorizon);
            wm.SetColor("_CloudColor", m.cloud);
            wm.SetFloat("_CloudAmount", m.cloudAmount);
            wm.SetFloat("_Night", night);
            wm.SetFloat("_Season", si);
            wm.SetColor("_FarColor", m.far);
            wm.SetColor("_NearColor", m.near);
            wm.SetColor("_RoofColor", m.roof);
            wm.SetColor("_WindowGlass", m.glass);
            wm.SetColor("_WindowLit", m.lit);
            wm.SetFloat("_Precip", m.precip);
            wm.SetFloat("_Rain", season == Season.Autumn ? Mathf.Lerp(0.40f, 0.62f, night) + warm * 0.08f : 0f);
            wm.SetFloat("_RainSpeed", 0.42f);
            wm.SetFloat("_Brightness", Mathf.Lerp(1.06f, 1.22f, night) + warm * 0.05f);
            wm.SetFloat("_Aspect", 1.54f);

            // Sun travels across the sky during the day, sinks behind the skyline at sunset and rises at dawn.
            Vector3 sunPos = new Vector3(0.5f, 0.7f, 0.038f);
            float sunVis = 0f;
            if (h >= 5.4f && h < 6.0f)
            {
                float p = Mathf.InverseLerp(5.4f, 6.0f, h);
                sunPos.x = Mathf.Lerp(0.10f, 0.20f, p);
                sunPos.y = Mathf.Lerp(0.20f, 0.48f, p);
                sunVis = Mathf.SmoothStep(0f, 0.35f, p);
            }
            else if (h >= 6.0f && h < 17.0f)
            {
                float p = Mathf.InverseLerp(6.0f, 17.0f, h);
                sunPos.x = Mathf.Lerp(0.20f, 0.82f, p);
                sunPos.y = 0.48f + 0.36f * Mathf.Sin(p * Mathf.PI);
                sunVis = Mathf.SmoothStep(0f, 0.35f, p);
            }
            else if (h >= 17.0f && h < 19.4f)
            {
                float p = Mathf.InverseLerp(17.0f, 19.4f, h);
                sunPos.x = Mathf.Lerp(0.82f, 0.93f, p);
                sunPos.y = Mathf.Lerp(0.48f, 0.12f, p * p);
                sunVis = 1f - Mathf.SmoothStep(0.55f, 0.98f, p);
            }
            Color sunCol = Color.Lerp(SunDayColor(season), SunSetColor(season), warm);
            wm.SetColor("_SunColor", new Color(sunCol.r, sunCol.g, sunCol.b, sunVis * 0.95f));
            wm.SetVector("_SunPos", new Vector4(sunPos.x, sunPos.y, sunPos.z, 0f));

            float moonVis;
            if (h >= 18.6f) moonVis = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(18.6f, 19.8f, h));
            else if (h < 6.4f) moonVis = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.0f, 6.4f, h));
            else moonVis = 0f;
            Color mc = MoonTint(season);
            wm.SetColor("_MoonColor", new Color(mc.r, mc.g, mc.b, moonVis * 0.95f));
            wm.SetVector("_MoonPos", new Vector4(0.72f, 0.80f, 0.028f, 0f));

            // analog wall clock follows the in-game time
            if (_v.clockHourHand != null)
                _v.clockHourHand.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(h, 12f) / 12f * 360f);
            if (_v.clockMinuteHand != null)
                _v.clockMinuteHand.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(h * 60f, 60f) / 60f * 360f);
        }

        private void ApplyLights(Season season, float dayAmt, float warm, float night)
        {
            LightMood lm = GetLightMood(season);

            Color keyCol = Color.Lerp(new Color(0.58f, 0.70f, 1f), lm.key, dayAmt);
            float keyI = Mathf.Lerp(0.28f, lm.keyI, dayAmt);
            keyCol = Color.Lerp(keyCol, new Color(1f, 0.60f, 0.38f), warm);
            keyI = Mathf.Lerp(keyI, 0.62f, warm);
            SetLight(_v.keyLight, keyCol, keyI);

            Color winCol = Color.Lerp(new Color(0.46f, 0.64f, 1f), lm.window, dayAmt);
            float winI = Mathf.Lerp(0.95f, lm.windowI, dayAmt);
            winCol = Color.Lerp(winCol, new Color(1f, 0.58f, 0.36f), warm);
            winI = Mathf.Lerp(winI, 1.50f, warm);
            SetLight(_v.windowLight, winCol, winI);
            if (_v.windowLight != null) _v.windowLight.range = Mathf.Lerp(3.3f, 3.95f, dayAmt) + warm * 0.25f;

            Color ceilCol = Color.Lerp(new Color(1f, 0.86f, 0.72f), new Color(1f, 0.95f, 0.88f), dayAmt);
            float ceilI = Mathf.Lerp(2.15f, 0.34f, dayAmt);
            ceilCol = Color.Lerp(ceilCol, new Color(1f, 0.76f, 0.56f), warm);
            ceilI = Mathf.Lerp(ceilI, 1.20f, warm);
            SetLight(_v.ceilingLight, ceilCol, ceilI);

            SetLight(_v.bedLight, Color.Lerp(new Color(1f, 0.82f, 0.64f), new Color(1f, 0.92f, 0.82f), dayAmt * 0.4f),
                Mathf.Lerp(1.30f, 0.36f, dayAmt) + warm * 0.26f);
            SetLight(_v.mailLight, new Color(1f, 0.76f, 0.5f), Mathf.Lerp(0.68f, 0.26f, dayAmt) + warm * 0.14f);
            SetLight(_v.lampLight, new Color(1f, 0.74f, 0.48f), Mathf.Lerp(1.08f, 0.42f, dayAmt) + warm * 0.26f);

            Color fillCol = Color.Lerp(new Color(0.72f, 0.78f, 0.92f), new Color(0.84f, 0.90f, 1f), dayAmt);
            SetLight(_v.fillLight, fillCol, Mathf.Lerp(0.88f, lm.keyI * 1.55f, dayAmt));
            Color frontCol = Color.Lerp(new Color(0.90f, 0.92f, 1f), new Color(1f, 0.97f, 0.93f), dayAmt);
            float frontI = Mathf.Lerp(0.86f, 1.30f, dayAmt);
            SetLight(_v.frontFillLight, frontCol, Mathf.Lerp(frontI, 0.68f, warm));
            SetLight(_v.rimLight, new Color(0.56f, 0.79f, 1f), Mathf.Lerp(0.40f, 0.24f, dayAmt));

            float amb = Mathf.Lerp(0.86f, lm.ambientI, dayAmt) + warm * 0.04f;
            int bucket = Mathf.RoundToInt(dayAmt * 4f);
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                RenderSettings.ambientIntensity = amb;
                if (bucket != _appliedAmbientBucket)
                {
                    _appliedAmbientBucket = bucket;
                    DynamicGI.UpdateEnvironment();
                }
            }
            else
            {
                Color ambCol = Color.Lerp(new Color(0.22f, 0.24f, 0.30f), lm.ambient, dayAmt);
                RenderSettings.ambientLight = Color.Lerp(ambCol, new Color(0.55f, 0.36f, 0.28f), warm * 0.6f);
            }
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.84f, 0.92f, dayAmt);

            // Walls catch the daylight: the graphite paint reads lighter and a little cooler/warmer by season.
            Color wallDay, wallDarkDay, ceilDay;
            switch (season)
            {
                case Season.Winter:
                    wallDay = new Color(0.38f, 0.415f, 0.455f);
                    wallDarkDay = new Color(0.23f, 0.25f, 0.285f);
                    ceilDay = new Color(0.16f, 0.175f, 0.20f);
                    break;
                case Season.Spring:
                    wallDay = new Color(0.42f, 0.43f, 0.42f);
                    wallDarkDay = new Color(0.25f, 0.26f, 0.25f);
                    ceilDay = new Color(0.175f, 0.18f, 0.17f);
                    break;
                case Season.Summer:
                    wallDay = new Color(0.44f, 0.44f, 0.415f);
                    wallDarkDay = new Color(0.265f, 0.265f, 0.245f);
                    ceilDay = new Color(0.18f, 0.18f, 0.165f);
                    break;
                default:
                    wallDay = new Color(0.43f, 0.395f, 0.35f);
                    wallDarkDay = new Color(0.26f, 0.235f, 0.20f);
                    ceilDay = new Color(0.18f, 0.165f, 0.14f);
                    break;
            }
            SetMatColor(_wallPaintMat, Color.Lerp(new Color(0.275f, 0.268f, 0.258f), wallDay, dayAmt));
            SetMatColor(_wallDarkMat, Color.Lerp(new Color(0.175f, 0.168f, 0.16f), wallDarkDay, dayAmt));
            SetMatColor(_ceilingMat, Color.Lerp(new Color(0.14f, 0.135f, 0.13f), ceilDay, dayAmt));

            if (_v.colorAdjustments != null)
            {
                _v.colorAdjustments.postExposure.Override(Mathf.Lerp(0.055f, 0.095f, dayAmt) + warm * 0.015f);
                _v.colorAdjustments.saturation.Override(Mathf.Lerp(5f, lm.saturation, dayAmt));
            }
            if (_v.bloom != null)
                _v.bloom.intensity.Override(Mathf.Lerp(0.50f, lm.bloom, dayAmt) + warm * 0.06f);
        }
    }
}
