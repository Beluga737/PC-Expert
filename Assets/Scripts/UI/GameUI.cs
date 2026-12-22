using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PCExpert
{
    /// <summary>Runtime-built uGUI: catalog, top/bottom bars, boot terminal, result modal and monitor screen.</summary>
    public class GameUI : MonoBehaviour
    {
        private enum IconKind { Check, Cross, ChevronLeft, ChevronRight, Close, Bars, Pulse, List, Minimize, Grid, Shield }

        private const int OsAppCount = 5;
        private const int TmRows = 6;
        private static readonly string[] OsAppNames = { "Мощность", "Стабильность", "Заказ", "Диспетчер задач", "Сборка" };
        private static readonly IconKind[] OsAppIcons = { IconKind.Bars, IconKind.Pulse, IconKind.List, IconKind.Grid, IconKind.Shield };

        private class CardWidget
        {
            public GameObject root;
            public Image bg, ring, rail, statusIcon, hover;
            public Text name, price, specs, status;
            public Button button;
            public UiButtonFx fx;
            public PartDef part;
        }

        private class CatWidget
        {
            public Image bg, ring, rail, checkIcon, hover;
            public Text label;
            public Button button;
            public UiButtonFx fx;
        }

        private class OrderCardWidget
        {
            public GameObject root;
            public Image bg, ring, avatar, statusDot, hover;
            public Text initials, title, client, payment, difficulty, brief, reqs, status;
            public Button button;
            public UiButtonFx fx;
            public int index;
        }

        private class ResultRow
        {
            public GameObject root;
            public RectTransform rt;
            public Text label, value;
            public Image checkIcon;
        }

        private class OsAppWidget
        {
            public Image bg, ring, rail, hover, icon, check;
            public Text label;
            public Button button;
            public UiButtonFx fx;
        }

        private class OsDesktopIcon
        {
            public Image bg, ring, tile, tileRing, icon, check, hover;
            public Text label;
            public Button button;
            public UiButtonFx fx;
        }

        private class ShopCardWidget
        {
            public GameObject root;
            public Image bg, ring, orderBg, orderRing;
            public UiButtonFx orderFx;
            public Button orderBtn;
            public Text name, specs, price, delivery, orderLabel;
            public PartDef part;
        }

        private class AptPcRowWidget
        {
            public GameObject root;
            public Text title, sub, btnLabel;
            public Image btnBg, btnRing;
            public UiButtonFx btnFx;
            public Button btn;
            public int orderUid;
            public bool built;
        }

        // ------------------------------------------------------------------ palette + tokens
        public static readonly Color ColInk = Hex("#0c0d10");
        public static readonly Color ColBar = Hex("#101115");
        public static readonly Color ColPanel = Hex("#131418");
        public static readonly Color ColCard = Hex("#1a1c21");
        public static readonly Color ColRaised = Hex("#24272e");
        public static readonly Color ColText = Hex("#eef0f2");
        public static readonly Color ColTextSecondary = Hex("#a6acb6");
        public static readonly Color ColTextMuted = Hex("#8a919c");
        public static readonly Color ColAccent = Hex("#56cbdf");
        public static readonly Color ColAccentInk = Hex("#06181d");
        public static readonly Color ColPositive = Hex("#5cc894");
        public static readonly Color ColNegative = Hex("#e57376");
        public static readonly Color ColWarning = Hex("#d8aa58");
        public static readonly Color ColHairline = Hex("#eef0f2", 0.08f);
        public static readonly Color ColHairlineStrong = Hex("#eef0f2", 0.16f);
        private static readonly Color ColDisabledText = Hex("#646b76");
        private static readonly Color ColClear = new Color(0f, 0f, 0f, 0f);

        private GameController _ctrl;
        private Font _fontReg, _fontMed, _mono;
        private Sprite _panel, _card, _control, _small, _pill, _circle, _rect;
        private Sprite _ringPanel, _ringCard, _ringControl, _ringSmall;
        private readonly Dictionary<IconKind, Sprite> _icons = new Dictionary<IconKind, Sprite>();
        private bool _mobile;
        private float _canvasW = 1920f;
        private CanvasScaler _scaler;
        private int _lastW, _lastH;
        private RectTransform _bottomBar;

        private static readonly Dictionary<PartCategory, string> MobileCatNames = new Dictionary<PartCategory, string>
        {
            { PartCategory.Case, "Корпус" },
            { PartCategory.Motherboard, "Плата" },
            { PartCategory.Cpu, "ЦП" },
            { PartCategory.Cooler, "Кулер" },
            { PartCategory.Ram, "ОЗУ" },
            { PartCategory.Gpu, "Видео" },
            { PartCategory.Storage, "SSD" },
            { PartCategory.Psu, "БП" },
        };

        private readonly Dictionary<PartCategory, CatWidget> _catButtons = new Dictionary<PartCategory, CatWidget>();
        private readonly List<CardWidget> _cards = new List<CardWidget>();
        private const int MaxCards = 12;
        private RectTransform _cardsViewport, _cardsContent;
        private ScrollRect _cardsScroll;
        private Scrollbar _cardsScrollbar;
        private Vector2 _cardSize;
        private float _cardGap, _cardsVpH;
        private PartCategory _shownCategory = PartCategory.Case;
        private bool _hasShownCategory;

        private Text _costValue, _costSub, _powerValue, _powerSub, _scoreValue, _scoreSub, _orderBrief, _orderLabel, _orderBtnText;
        private Image _orderBtnBg;

        private GameObject _ordersRoot;
        private CanvasGroup _ordersGroup;
        private RectTransform _ordersPanel;
        private Text _ordersStats;
        private ScrollRect _ordersScroll;
        private RectTransform _ordersContent, _ordersViewport;
        private Scrollbar _ordersScrollbar;
        private readonly List<OrderCardWidget> _orderCards = new List<OrderCardWidget>();
        private Coroutine _ordersAnim;

        private Text _selName, _selStatus, _powerHint, _installLabel, _removeLabel, _powerLabel;
        private Button _installBtn, _removeBtn, _powerBtn;
        private Image _installBg, _removeBg, _powerBg, _installRing, _removeRing, _powerRing;
        private UiButtonFx _installFx, _removeFx, _powerFx;

        private CanvasGroup _toastGroup;
        private Image _toastBg, _toastDot, _toastRing;
        private Text _toastText;
        private Coroutine _toastRoutine;

        private GameObject _bootRoot;
        private CanvasGroup _bootGroup;
        private RectTransform _bootPanel;
        private Text _bootText, _bootCaption;
        private RectTransform _bootFill;
        private Coroutine _bootAnim;
        private const float BootBarWidth = 1080f;

        private GameObject _resultRoot;
        private CanvasGroup _resultGroup;
        private RectTransform _resultPanel;
        private Image _resDot, _resPrimaryBg, _resPrimaryRing;
        private UiButtonFx _resPrimaryFx;
        private Text _resTitle, _resSubtitle, _resVerdict, _resPayment, _resPrimaryLabel;
        private Button _resPrimaryBtn;
        private readonly List<ResultRow> _resRows = new List<ResultRow>();
        private Coroutine _resultAnim;

        private Text _monHeader, _monStatus, _monMain, _monSub, _monOsPerfStatus, _monOsStabStatus, _monOsOrderStatus;
        private GameObject _monRail, _monOsRoot;

        // PC Expert OS overlay: desktop icons, windows, Start menu, taskbar and Task Manager
        private GameObject _osRoot;
        private CanvasGroup _osGroup;
        private RectTransform _osPanel, _osWinRoot, _osStartRoot, _osTaskbar, _osStartBlocker;
        private Coroutine _osAnim, _osRoutine;
        private int _osToken, _osApp, _osRunning = -1;
        private bool _osBusy, _perfDone, _stabDone, _windowVisible = true, _startOpen;
        private readonly bool[] _osOpened = new bool[OsAppCount];
        private float _osUiNext, _worldUiNext;
        private PerfMetrics _perfMetrics;
        private StabilityMetrics _stabMetrics;
        private readonly OsDesktopIcon[] _osDeskIcons = new OsDesktopIcon[OsAppCount];
        private readonly OsAppWidget[] _osStartRows = new OsAppWidget[OsAppCount];
        private readonly OsAppWidget[] _osTaskBtns = new OsAppWidget[OsAppCount];
        private readonly GameObject[] _osAppRoots = new GameObject[OsAppCount];
        private Text _osPowerLine, _osDeskOrder, _osClock, _startOrderTitle, _startOrderClient, _osWmSeason;
        private Image _osWall;
        private Image _startBtnBg, _startBtnRing;
        private Button _startBtn;
        private UiButtonFx _startBtnFx;
        private Text _osTitle, _osSubtitle, _osStateText;
        private Image _winIcon;
        private Button _winMinBtn, _winCloseBtn;
        private Image _winMinBg, _winMinRing, _winCloseBg, _winCloseRing;
        private UiButtonFx _winMinFx, _winCloseFx;
        private float _osProgressW;
        private Text _perfBig, _perfTarget, _perfVerdict, _perfCpuVal, _perfCpuSub, _perfGpuVal, _perfGpuSub, _perfFpsVal, _perfFpsSub, _perfProgressLabel;
        private Image _perfProgressFill;
        private Button _perfRunBtn;
        private Image _perfRunBg, _perfRunRing;
        private Text _perfRunLabel;
        private UiButtonFx _perfRunFx;
        private Text _stabBig, _stabTarget, _stabVerdict, _stabTempVal, _stabTempSub, _stabLoadVal, _stabLoadSub, _stabCoolVal, _stabCoolSub, _stabProgressLabel;
        private Text _stabChartNote;
        private UiLineGraphic _stabChart;
        private readonly List<float> _stabChartData = new List<float>();
        private float _stabChartNextSample;
        private Image _stabProgressFill;
        private Button _stabRunBtn;
        private Image _stabRunBg, _stabRunRing;
        private Text _stabRunLabel;
        private UiButtonFx _stabRunFx;
        private Text _osOrderTitle, _osOrderClient, _osOrderDetails, _osOrderReqs;
        private Text _osCheckPerfStatus, _osCheckStabStatus, _osCheckBudget, _osCheckScore, _osCheckPower;
        private Button _orderSubmitBtn;
        private Image _orderSubmitBg, _orderSubmitRing;
        private Text _orderSubmitLabel;
        private UiButtonFx _orderSubmitFx;
        private Text _tmCpuVal, _tmCpuSub, _tmGpuVal, _tmGpuSub, _tmRamVal, _tmRamSub, _tmPsuVal, _tmPsuSub;
        private readonly Text[] _tmRowName = new Text[TmRows];
        private readonly Text[] _tmRowCpu = new Text[TmRows];
        private readonly Text[] _tmRowGpu = new Text[TmRows];
        private readonly Text[] _tmRowMem = new Text[TmRows];
        private readonly Image[] _tmRowDot = new Image[TmRows];

        // Build Doctor app (8 categories)
        private static readonly string[] BdCategoryNames = { "Корпус", "Мат. плата", "Процессор", "Кулер", "ОЗУ", "Видеокарта", "Накопитель", "БП" };
        private readonly Text[] _bdName = new Text[8];
        private readonly Text[] _bdSpec = new Text[8];
        private readonly Text[] _bdStatus = new Text[8];
        private readonly Image[] _bdDot = new Image[8];
        private Text _bdSummary, _bdSummaryHint;

        // business UI: view toggle, walk HUD, shop, apartment, mail, catalog
        private RectTransform _topBarRt, _catalogPanelRt, _bottomBarRt, _viewToggleRoot;
        private Text _viewInfoText, _viewToggleLabel, _catalogHeader, _catalogEmpty, _orderEmpty;
        private GameObject _walkHudRoot, _walkPromptObj, _walkActionObj, _walkJoystickObj;
        private Text _walkInfoText, _walkPromptText, _walkActionLabel, _walkHintText;
        private Image _walkPromptBg, _walkActionBg, _walkActionRing;
        private Button _walkActionBtn;
        private UiButtonFx _walkActionFx;
        private RectTransform _walkJoyKnob;
        private Text _costLabel, _powerLabel2, _scoreLabel;

        private GameObject _shopRoot;
        private CanvasGroup _shopGroup;
        private RectTransform _shopPanel, _shopViewport, _shopContent;
        private ScrollRect _shopScroll;
        private Text _shopTitle, _shopStats, _shopPending, _shopEmpty;
        private readonly Dictionary<PartCategory, OsAppWidget> _shopTabs = new Dictionary<PartCategory, OsAppWidget>();
        private PartCategory _shopCategory = PartCategory.Case;
        private readonly List<ShopCardWidget> _shopCards = new List<ShopCardWidget>();
        private Coroutine _shopAnim;

        private GameObject _aptRoot;
        private CanvasGroup _aptGroup;
        private RectTransform _aptPanel;
        private Text _aptTierName, _aptDesc, _aptPerk, _aptStats, _aptMoney, _aptNextTitle, _aptNextDesc, _aptUpgradeLabel, _aptSleepLabel;
        private Image _aptUpgradeBg, _aptUpgradeRing, _aptSleepBg, _aptSleepRing;
        private Button _aptUpgradeBtn, _aptSleepBtn;
        private UiButtonFx _aptUpgradeFx, _aptSleepFx;
        private readonly List<AptPcRowWidget> _aptRows = new List<AptPcRowWidget>();
        private Coroutine _aptAnim;

        private Image _resSecondaryBg, _resSecondaryRing;
        private Text _resSecondaryLabel, _resReview;
        private Button _resSecondaryBtn;
        private UiButtonFx _resSecondaryFx;
        private bool _installUsesSmart;
        private Text _mailEmpty;

        // ---------------------------------------------------------------- color helpers
        public static Color Hex(string hex, float a = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c)) c = Color.magenta;
            c.a = a;
            return c;
        }

        public static Color WithA(Color c, float a)
        {
            c.a = a;
            return c;
        }

        public static string Fmt(int v)
        {
            return v.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
        }

        private static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        // ---------------------------------------------------------------- build
        public void Build(GameController ctrl, WorkshopContext ctx)
        {
            _ctrl = ctrl;
            _mobile = Application.isMobilePlatform;
            LoadFonts();
            MakeSprites();
            EnsureEventSystem();

            var canvasGo = new GameObject("MainCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            _scaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            // Never shrink the 1920x1080 design area: match height on wide screens, width on narrow ones.
            _lastW = Screen.width; _lastH = Screen.height;
            scaler.matchWidthOrHeight = (Screen.width / (float)Mathf.Max(1, Screen.height) >= 16f / 9f) ? 1f : 0f;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            _canvasW = aspect >= 16f / 9f ? 1080f * aspect : 1920f;
            var raycaster = canvasGo.AddComponent<GraphicRaycaster>();
            UiHit.Raycaster = raycaster;

            var root = (RectTransform)canvasGo.transform;
            BuildTopBar(root);
            BuildCatalog(root);
            BuildBottomBar(root);
            BuildViewControls(root);
            BuildWalkHud(root);
            BuildToast(root);
            BuildOrdersOverlay(root);
            BuildOsOverlay(root);
            BuildShopOverlay(root);
            BuildApartmentOverlay(root);
            BuildBoot(root);
            BuildResult(root);
            BuildMonitorCanvas(ctx);
        }

        private void Update()
        {
            if (_scaler != null && (Screen.width != _lastW || Screen.height != _lastH))
            {
                _lastW = Screen.width; _lastH = Screen.height;
                _scaler.matchWidthOrHeight = (Screen.width / (float)Mathf.Max(1, Screen.height) >= 16f / 9f) ? 1f : 0f;
            }
            if (_ctrl != null && _ctrl.World != null && Time.unscaledTime >= _worldUiNext)
            {
                _worldUiNext = Time.unscaledTime + 0.25f;
                UpdateViewLabels();
            }
            if (_osRoot != null && _osRoot.activeSelf)
            {
                float now = Time.unscaledTime;
                if (now >= _osUiNext)
                {
                    _osUiNext = now + 0.25f;
                    UpdateOsClock();
                    if (_osApp == 3 && _windowVisible) UpdateOsTaskManager();
                }
            }
            if (_walkJoyKnob != null && _ctrl != null && _ctrl.WalkMode)
            {
                Vector2 mv = _ctrl.WalkMoveInput;
                float rad = _mobile ? 56f : 0f;
                _walkJoyKnob.anchoredPosition = new Vector2(mv.x, mv.y) * rad;
            }
        }

        private void LoadFonts()
        {
            _fontReg = Resources.Load<Font>("Fonts/NotoSans-Regular");
            if (_fontReg == null) _fontReg = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _fontMed = Resources.Load<Font>("Fonts/NotoSans-Medium");
            if (_fontMed == null) _fontMed = _fontReg;
            _mono = Resources.Load<Font>("Fonts/JetBrainsMono-Regular");
            if (_mono == null) _mono = _fontReg;
        }

        private void MakeSprites()
        {
            _panel = MakeRounded(64, 16f, new Vector4(20, 20, 20, 20));
            _card = MakeRounded(64, 12f, new Vector4(16, 16, 16, 16));
            _control = MakeRounded(48, 10f, new Vector4(14, 14, 14, 14));
            _small = MakeRounded(32, 6f, new Vector4(10, 10, 10, 10));
            _pill = MakeRounded(24, 12f, new Vector4(12, 12, 12, 12));
            _circle = MakeRounded(64, 31f, Vector4.zero);

            _ringPanel = MakeRing(64, 16f, 1.3f, new Vector4(20, 20, 20, 20));
            _ringCard = MakeRing(64, 12f, 1.3f, new Vector4(16, 16, 16, 16));
            _ringControl = MakeRing(48, 10f, 1.3f, new Vector4(14, 14, 14, 14));
            _ringSmall = MakeRing(32, 6f, 1.3f, new Vector4(10, 10, 10, 10));

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _rect = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);

            _icons.Clear();
            foreach (IconKind kind in System.Enum.GetValues(typeof(IconKind)))
                _icons[kind] = BuildIcon(kind);
        }

        private static Sprite MakeRounded(int size, float radius, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = Mathf.Clamp01(0.5f - RoundBoxSdf(x + 0.5f, y + 0.5f, half, half, r));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static Sprite MakeRing(int size, float radius, float thickness, Vector4 border)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 0.5f);
            float innerHalf = half - thickness;
            float innerR = Mathf.Max(0f, r - thickness);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float outerA = Mathf.Clamp01(0.5f - RoundBoxSdf(x + 0.5f, y + 0.5f, half, half, r));
                    float innerA = Mathf.Clamp01(0.5f - RoundBoxSdf(x + 0.5f, y + 0.5f, innerHalf, innerHalf, innerR));
                    float a = Mathf.Clamp01(outerA - innerA);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        private static float RoundBoxSdf(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px - halfW) - (halfW - 1f - radius);
            float qy = Mathf.Abs(py - halfH) - (halfH - 1f - radius);
            float ax = Mathf.Max(qx, 0f), ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static Sprite BuildIcon(IconKind kind)
        {
            const int size = 64;
            const float stroke = 5.5f;
            var segments = new List<Vector2[]>();
            switch (kind)
            {
                case IconKind.Check:
                    segments.Add(new[] { new Vector2(17f, 34f), new Vector2(27f, 24f) });
                    segments.Add(new[] { new Vector2(27f, 24f), new Vector2(48f, 46f) });
                    break;
                case IconKind.Cross:
                case IconKind.Close:
                    segments.Add(new[] { new Vector2(21f, 21f), new Vector2(43f, 43f) });
                    segments.Add(new[] { new Vector2(43f, 21f), new Vector2(21f, 43f) });
                    break;
                case IconKind.ChevronLeft:
                    segments.Add(new[] { new Vector2(39f, 48f), new Vector2(23f, 32f) });
                    segments.Add(new[] { new Vector2(23f, 32f), new Vector2(39f, 16f) });
                    break;
                case IconKind.ChevronRight:
                    segments.Add(new[] { new Vector2(25f, 48f), new Vector2(41f, 32f) });
                    segments.Add(new[] { new Vector2(41f, 32f), new Vector2(25f, 16f) });
                    break;
                case IconKind.Bars:
                    segments.Add(new[] { new Vector2(14f, 16f), new Vector2(50f, 16f) });
                    segments.Add(new[] { new Vector2(20f, 16f), new Vector2(20f, 30f) });
                    segments.Add(new[] { new Vector2(32f, 16f), new Vector2(32f, 42f) });
                    segments.Add(new[] { new Vector2(44f, 16f), new Vector2(44f, 52f) });
                    break;
                case IconKind.Pulse:
                    segments.Add(new[] { new Vector2(12f, 32f), new Vector2(21f, 32f) });
                    segments.Add(new[] { new Vector2(21f, 32f), new Vector2(28f, 45f) });
                    segments.Add(new[] { new Vector2(28f, 45f), new Vector2(36f, 19f) });
                    segments.Add(new[] { new Vector2(36f, 19f), new Vector2(43f, 32f) });
                    segments.Add(new[] { new Vector2(43f, 32f), new Vector2(52f, 32f) });
                    break;
                case IconKind.List:
                    segments.Add(new[] { new Vector2(24f, 44f), new Vector2(48f, 44f) });
                    segments.Add(new[] { new Vector2(24f, 32f), new Vector2(48f, 32f) });
                    segments.Add(new[] { new Vector2(24f, 20f), new Vector2(48f, 20f) });
                    segments.Add(new[] { new Vector2(16f, 44f), new Vector2(17f, 44f) });
                    segments.Add(new[] { new Vector2(16f, 32f), new Vector2(17f, 32f) });
                    segments.Add(new[] { new Vector2(16f, 20f), new Vector2(17f, 20f) });
                    break;
                case IconKind.Minimize:
                    segments.Add(new[] { new Vector2(18f, 32f), new Vector2(46f, 32f) });
                    break;
                case IconKind.Grid:
                    segments.Add(new[] { new Vector2(16f, 16f), new Vector2(48f, 16f) });
                    segments.Add(new[] { new Vector2(48f, 16f), new Vector2(48f, 48f) });
                    segments.Add(new[] { new Vector2(48f, 48f), new Vector2(16f, 48f) });
                    segments.Add(new[] { new Vector2(16f, 48f), new Vector2(16f, 16f) });
                    segments.Add(new[] { new Vector2(32f, 16f), new Vector2(32f, 48f) });
                    segments.Add(new[] { new Vector2(16f, 32f), new Vector2(48f, 32f) });
                    break;
                case IconKind.Shield:
                    segments.Add(new[] { new Vector2(32f, 11f), new Vector2(13f, 18f) });
                    segments.Add(new[] { new Vector2(13f, 18f), new Vector2(13f, 33f) });
                    segments.Add(new[] { new Vector2(13f, 33f), new Vector2(32f, 53f) });
                    segments.Add(new[] { new Vector2(32f, 53f), new Vector2(51f, 33f) });
                    segments.Add(new[] { new Vector2(51f, 33f), new Vector2(51f, 18f) });
                    segments.Add(new[] { new Vector2(51f, 18f), new Vector2(32f, 11f) });
                    segments.Add(new[] { new Vector2(23f, 31f), new Vector2(29f, 37f) });
                    segments.Add(new[] { new Vector2(29f, 37f), new Vector2(41f, 25f) });
                    break;
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float best = 999f;
                    for (int i = 0; i < segments.Count; i++)
                        best = Mathf.Min(best, DistToSegment(p, segments[i][0], segments[i][1]));
                    float a = Mathf.Clamp01(stroke * 0.5f + 0.5f - best);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Vector2.Dot(ab, ab));
            return Vector2.Distance(p, a + ab * t);
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            var module = es.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        // ---------------------------------------------------------------- primitives
        private RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void PlaceTopLeft(RectTransform rt, float x, float top, float w, float h)
        {
            Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -top), new Vector2(w, h));
        }

        private static void PlaceTopRight(RectTransform rt, float right, float top, float w, float h)
        {
            Place(rt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-right, -top), new Vector2(w, h));
        }

        private static void PlaceBottomRight(RectTransform rt, float right, float bottom, float w, float h)
        {
            Place(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-right, bottom), new Vector2(w, h));
        }

        private static void Stretch(RectTransform rt, float l, float t, float r, float b)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        private static void CenterPivot(RectTransform rt)
        {
            Vector2 size = rt.sizeDelta;
            Vector2 delta = new Vector2((0.5f - rt.pivot.x) * size.x, (0.5f - rt.pivot.y) * size.y);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += delta;
        }

        private Image MakeImage(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = NewRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border.sqrMagnitude > 0f) img.type = Image.Type.Sliced;
            return img;
        }

        private Text MakeText(Transform parent, string name, string text, int size, Font font, Color color, TextAnchor align)
        {
            var rt = NewRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.0f;
            return t;
        }

        private Button MakeButton(GameObject go, Image target, System.Action onClick)
        {
            var b = go.AddComponent<Button>();
            b.targetGraphic = target;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) b.onClick.AddListener(() => { AudioDirector.Play(Sfx.Click, 0.4f); onClick(); });
            return b;
        }

        private Image AddRing(Transform parent, Sprite ring, Color color)
        {
            var img = MakeImage(parent, "Ring", ring, color);
            Stretch(img.rectTransform, 0f, 0f, 0f, 0f);
            return img;
        }

        private Image AddHover(Transform parent, Sprite sprite, Color color)
        {
            var img = MakeImage(parent, "Hover", sprite, WithA(color, 0f));
            Stretch(img.rectTransform, 0f, 0f, 0f, 0f);
            return img;
        }

        private Image MakeIcon(Transform parent, string name, IconKind kind, Color color, float size, Vector2 anchor, Vector2 pivot, Vector2 pos)
        {
            var img = MakeImage(parent, name, _icons[kind], color);
            Place(img.rectTransform, anchor, pivot, pos, new Vector2(size, size));
            return img;
        }

        private Sprite RingFor(Sprite fill)
        {
            if (fill == _panel) return _ringPanel;
            if (fill == _card) return _ringCard;
            if (fill == _small) return _ringSmall;
            return _ringControl;
        }

        private Button MakeLabelButton(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
            string text, int fontSize, System.Action onClick, out Image bg, out Image ring, out Text label, out UiButtonFx fx)
        {
            bg = MakeImage(parent, name, sprite, ColCard, true);
            Place(bg.rectTransform, anchor, pivot, pos, size);
            label = MakeText(bg.transform, "Text", text, fontSize, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform, 12f, 0f, 12f, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            ring = AddRing(bg.transform, RingFor(sprite), ColHairline);
            var ov = AddHover(bg.transform, sprite, Color.white);
            fx = bg.gameObject.AddComponent<UiButtonFx>();
            fx.overlay = ov;
            fx.overlayColor = Color.white;
            var b = MakeButton(bg.gameObject, bg, onClick);
            CenterPivot(bg.rectTransform);
            return b;
        }

        // ---------------------------------------------------------------- top bar
        private void BuildTopBar(RectTransform root)
        {
            float barH = _mobile ? 132f : 104f;
            var bar = MakeImage(root, "TopBar", _rect, Hex("#101115", 0.97f), true);
            var rt = bar.rectTransform;
            _topBarRt = rt;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, barH);
            var line = MakeImage(bar.transform, "Line", _rect, ColHairline);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);

            // brand
            float logoSize = _mobile ? 56f : 40f;
            var logo = MakeImage(bar.transform, "Logo", _control, ColAccent);
            PlaceTopLeft(logo.rectTransform, 24f, _mobile ? 38f : 32f, logoSize, logoSize);
            var logoText = MakeText(logo.transform, "LogoText", "PE", _mobile ? 24 : 17, _fontMed, ColAccentInk, TextAnchor.MiddleCenter);
            Stretch(logoText.rectTransform, 0f, 0f, 0f, 0f);
            bool dev = _ctrl != null && _ctrl.IsDevBuild;
            var title = MakeText(bar.transform, "Title", dev ? "PC Expert · dev" : "PC Expert", _mobile ? 38 : 22, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(title.rectTransform, _mobile ? 92f : 76f, _mobile ? 40f : 24f, _mobile ? 360f : 270f, _mobile ? 52f : 30f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!_mobile)
            {
                var sub = MakeText(bar.transform, "Subtitle", dev ? "Dev-сборка · симулятор сборки ПК" : "Симулятор сборки ПК", 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
                PlaceTopLeft(sub.rectTransform, 76f, 54f, 300f, 18f);
                sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // current order + switcher
            float ox = _mobile ? 360f : 300f;
            if (!_mobile)
            {
                _orderLabel = MakeText(bar.transform, "OrderLabel", "Заказ 1 из 8", 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
                PlaceTopLeft(_orderLabel.rectTransform, ox, 12f, 420f, 16f);
                _orderLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            float ctrlTop = _mobile ? 26f : 34f;
            float ctrlH = _mobile ? 80f : 36f;
            float arrow = _mobile ? 80f : 36f;
            float curW = _mobile ? 304f : 300f;
            float gap = 8f;
            float mailW = _mobile ? 132f : 104f;
            float shopW = _mobile ? 152f : 112f;
            float aptW = _mobile ? 164f : 120f;
            float iconSize = _mobile ? 28f : 18f;

            var prevBg = MakeImage(bar.transform, "OrderPrev", _control, ColCard, true);
            PlaceTopLeft(prevBg.rectTransform, ox, ctrlTop, arrow, ctrlH);
            CenterPivot(prevBg.rectTransform);
            MakeIcon(prevBg.transform, "Icon", IconKind.ChevronLeft, ColTextSecondary, iconSize,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            AddRing(prevBg.transform, _ringControl, ColHairline);
            var prevHover = AddHover(prevBg.transform, _control, Color.white);
            var prevFx = prevBg.gameObject.AddComponent<UiButtonFx>();
            prevFx.overlay = prevHover;
            MakeButton(prevBg.gameObject, prevBg, () => _ctrl.StepOrder(-1));

            float x1 = ox + arrow + gap;
            _orderBtnBg = MakeImage(bar.transform, "OrderCurrent", _control, ColRaised, true);
            PlaceTopLeft(_orderBtnBg.rectTransform, x1, ctrlTop, curW, ctrlH);
            CenterPivot(_orderBtnBg.rectTransform);
            var led = MakeImage(_orderBtnBg.transform, "Led", _circle, ColAccent);
            float ledS = _mobile ? 8f : 6f;
            Place(led.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(_mobile ? 24f : 14f, 0f), new Vector2(ledS, ledS));
            _orderBtnText = MakeText(_orderBtnBg.transform, "T", "", _mobile ? 26 : 14, _fontMed, ColText, TextAnchor.MiddleLeft);
            Place(_orderBtnText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(_mobile ? 46f : 28f, 0f), new Vector2(curW - (_mobile ? 62f : 42f), _mobile ? 40f : 24f));
            _orderBtnText.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddRing(_orderBtnBg.transform, _ringControl, ColHairlineStrong);
            var curHover = AddHover(_orderBtnBg.transform, _control, Color.white);
            var curFx = _orderBtnBg.gameObject.AddComponent<UiButtonFx>();
            curFx.overlay = curHover;
            MakeButton(_orderBtnBg.gameObject, _orderBtnBg, () => ShowOrdersOverlay(true));

            float x2 = x1 + curW + gap;
            var nextBg = MakeImage(bar.transform, "OrderNext", _control, ColCard, true);
            PlaceTopLeft(nextBg.rectTransform, x2, ctrlTop, arrow, ctrlH);
            CenterPivot(nextBg.rectTransform);
            MakeIcon(nextBg.transform, "Icon", IconKind.ChevronRight, ColTextSecondary, iconSize,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            AddRing(nextBg.transform, _ringControl, ColHairline);
            var nextHover = AddHover(nextBg.transform, _control, Color.white);
            var nextFx = nextBg.gameObject.AddComponent<UiButtonFx>();
            nextFx.overlay = nextHover;
            MakeButton(nextBg.gameObject, nextBg, () => _ctrl.StepOrder(1));

            float x3 = x2 + arrow + gap;
            MakeTopAction(bar.transform, "MailBtn", "Почта", x3, ctrlTop, mailW, ctrlH, _mobile ? 22 : 13, () => ShowMailOverlay());
            MakeTopAction(bar.transform, "ShopBtn", "Закупки", x3 + mailW + gap, ctrlTop, shopW, ctrlH, _mobile ? 22 : 13, () => ShowShopOverlay());
            MakeTopAction(bar.transform, "AptBtn", "Квартира", x3 + mailW + gap + shopW + gap, ctrlTop, aptW, ctrlH, _mobile ? 22 : 13, () => ShowApartmentOverlay());

            _orderBrief = MakeText(bar.transform, "OrderBrief", "", 14, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_orderBrief.rectTransform, ox, 74f, 760f, 18f);
            _orderBrief.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (_mobile) _orderBrief.gameObject.SetActive(false);

            // stats (right aligned)
            if (_mobile)
            {
                BuildStatBlock(bar.transform, -24f, 320f, "Стоимость", out _costValue, out _costSub);
                BuildStatBlock(bar.transform, -368f, 248f, "Потребление", out _powerValue, out _powerSub);
                BuildStatBlock(bar.transform, -640f, 224f, "Балл", out _scoreValue, out _scoreSub);
            }
            else
            {
                BuildStatBlock(bar.transform, -24f, 224f, "Стоимость", out _costValue, out _costSub);
                BuildStatBlock(bar.transform, -280f, 176f, "Потребление", out _powerValue, out _powerSub);
                BuildStatBlock(bar.transform, -488f, 152f, "Балл", out _scoreValue, out _scoreSub);
            }
        }

        private Button MakeTopAction(Transform parent, string name, string text, float x, float top, float w, float h, int fontSize, System.Action onClick)
        {
            var bg = MakeImage(parent, name, _control, ColCard, true);
            PlaceTopLeft(bg.rectTransform, x, top, w, h);
            CenterPivot(bg.rectTransform);
            var txt = MakeText(bg.transform, "T", text, fontSize, _fontMed, ColTextSecondary, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform, 8f, 0f, 8f, 0f);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddRing(bg.transform, _ringControl, ColHairline);
            var hover = AddHover(bg.transform, _control, Color.white);
            var fx = bg.gameObject.AddComponent<UiButtonFx>();
            fx.overlay = hover;
            return MakeButton(bg.gameObject, bg, onClick);
        }

        private void BuildStatBlock(Transform parent, float rightOffset, float width, string label, out Text value, out Text sub)
        {
            value = null; sub = null;
            var lbl = MakeText(parent, "Lbl_" + label, label, _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.UpperRight);
            Place(lbl.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(rightOffset, -(_mobile ? 10f : 12f)), new Vector2(width, _mobile ? 26f : 16f));
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            value = MakeText(parent, "Val_" + label, "—", _mobile ? 36 : 24, _mono, ColText, TextAnchor.UpperRight);
            Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(rightOffset, -(_mobile ? 32f : 28f)), new Vector2(width, _mobile ? 50f : 34f));
            value.horizontalOverflow = HorizontalWrapMode.Overflow;
            sub = MakeText(parent, "Sub_" + label, "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.UpperRight);
            Place(sub.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(rightOffset, -(_mobile ? 84f : 64f)), new Vector2(width, _mobile ? 28f : 18f));
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ---------------------------------------------------------------- catalog
        private void BuildCatalog(RectTransform root)
        {
            var panel = MakeImage(root, "CatalogPanel", _panel, Hex("#131418", 0.94f), true);
            _catalogPanelRt = panel.rectTransform;
            {
                var prt = panel.rectTransform;
                prt.anchorMin = new Vector2(0f, 0f);
                prt.anchorMax = new Vector2(0f, 1f);
                prt.pivot = new Vector2(0f, 0.5f);
                if (_mobile) { prt.offsetMin = new Vector2(16f, 204f); prt.offsetMax = new Vector2(996f, -148f); }
                else { prt.offsetMin = new Vector2(24f, 24f); prt.offsetMax = new Vector2(440f, -120f); }
            }
            if (!_mobile)
            {
                _catalogHeader = MakeText(panel.transform, "Header", "Детали заказа", 13, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(_catalogHeader.rectTransform, 16f, 16f, 300f, 20f);
                _catalogHeader.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                PartCategory cat = Catalog.Categories[i];
                int cols = _mobile ? 4 : 2;
                float gridX = _mobile ? 12f : 16f;
                float gridTop = _mobile ? 12f : 44f;
                float catW = _mobile ? 233f : 188f;
                float catH = _mobile ? 64f : 56f;
                float colStep = _mobile ? 241f : 196f;
                float rowStep = _mobile ? 72f : 64f;
                int fontSize = _mobile ? 24 : 15;
                float x = gridX + (i % cols) * colStep;
                float top = gridTop + (i / cols) * rowStep;

                var bg = MakeImage(panel.transform, "Cat_" + cat, _control, ColCard, true);
                PlaceTopLeft(bg.rectTransform, x, top, catW, catH);
                CenterPivot(bg.rectTransform);

                var rail = MakeImage(bg.transform, "Rail", _small, WithA(ColAccent, 0f));
                Place(rail.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(4f, _mobile ? 28f : 24f));
                var label = MakeText(bg.transform, "Label", _mobile ? MobileCatNames[cat] : Catalog.CategoryNames[cat], fontSize, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(_mobile ? 168f : 128f, _mobile ? 36f : 24f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                float checkS = _mobile ? 22f : 16f;
                var check = MakeIcon(bg.transform, "Check", IconKind.Check, ColPositive, checkS,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f));
                check.gameObject.SetActive(false);
                var ring = AddRing(bg.transform, _ringControl, ColHairline);
                var hover = AddHover(bg.transform, _control, Color.white);
                var fx = bg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                var btn = MakeButton(bg.gameObject, bg, () => _ctrl.SelectCategory(cat));
                _catButtons[cat] = new CatWidget { bg = bg, label = label, checkIcon = check, rail = rail, ring = ring, hover = hover, fx = fx, button = btn };
            }

            // ----- scrollable card list -----
            float vpX, vpY, vpW, vpH, cardW, cardH, cardGap, sbX, sbW;
            if (_mobile)
            {
                vpX = 12f; vpY = 156f; vpW = 944f; vpH = 556f;
                cardW = 944f; cardH = 104f; cardGap = 8f; sbX = 964f; sbW = 4f;
            }
            else
            {
                vpX = 16f; vpY = 308f; vpW = 384f; vpH = 588f;
                cardW = 384f; cardH = 108f; cardGap = 8f; sbX = 396f; sbW = 4f;
            }
            _cardSize = new Vector2(cardW, cardH);
            _cardGap = cardGap;
            _cardsVpH = vpH;

            var viewportImg = MakeImage(panel.transform, "CardViewport", _rect, new Color(0f, 0f, 0f, 0f), true);
            _cardsViewport = viewportImg.rectTransform;
            PlaceTopLeft(_cardsViewport, vpX, vpY, vpW, vpH);
            _cardsViewport.gameObject.AddComponent<RectMask2D>();

            _cardsContent = NewRect("CardContent", _cardsViewport);
            _cardsContent.anchorMin = new Vector2(0f, 1f);
            _cardsContent.anchorMax = new Vector2(1f, 1f);
            _cardsContent.pivot = new Vector2(0f, 1f);
            _cardsContent.anchoredPosition = Vector2.zero;
            _cardsContent.sizeDelta = new Vector2(0f, vpH);

            var scroll = _cardsViewport.gameObject.AddComponent<ScrollRect>();
            _cardsScroll = scroll;
            scroll.viewport = _cardsViewport;
            scroll.content = _cardsContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = _mobile ? 55f : 32f;

            // slim scrollbar on the right edge of the panel
            var sbTrack = MakeImage(panel.transform, "CardScrollbar", _rect, Hex("#eef0f2", 0.07f), true);
            PlaceTopLeft(sbTrack.rectTransform, sbX, vpY, sbW, vpH);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            var handle = MakeImage(sbTrack.transform, "Handle", _rect, Hex("#eef0f2", 0.24f), true);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(1f, 1f);
            handle.rectTransform.offsetMin = Vector2.zero;
            handle.rectTransform.offsetMax = Vector2.zero;
            sb.handleRect = handle.rectTransform;
            sb.targetGraphic = handle;
            sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalScrollbarSpacing = 0f;
            _cardsScrollbar = sb;

            _catalogEmpty = MakeText(panel.transform, "CatalogEmpty", "", _mobile ? 24 : 13, _fontReg, ColTextMuted, TextAnchor.UpperCenter);
            PlaceTopLeft(_catalogEmpty.rectTransform, vpX, vpY + (_mobile ? 24f : 20f), vpW, _mobile ? 180f : 120f);
            _catalogEmpty.lineSpacing = 1.1f;
            _catalogEmpty.gameObject.SetActive(false);

            for (int i = 0; i < MaxCards; i++)
            {
                var bg = MakeImage(_cardsContent, "Card_" + i, _card, ColCard, true);
                Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(cardW * 0.5f, -i * (cardH + cardGap) - cardH * 0.5f), new Vector2(cardW, cardH));

                var rail = MakeImage(bg.transform, "Rail", _small, WithA(ColAccent, 0f));
                Place(rail.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(4f, _mobile ? 32f : 24f));

                var nameText = MakeText(bg.transform, "Name", "", _mobile ? 28 : 16, _fontMed, ColText, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(nameText.rectTransform, 32f, 10f, 620f, 40f);
                else PlaceTopLeft(nameText.rectTransform, 24f, 12f, 232f, 24f);
                nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

                var priceText = MakeText(bg.transform, "Price", "", _mobile ? 26 : 15, _mono, ColText, TextAnchor.MiddleRight);
                if (_mobile) PlaceTopRight(priceText.rectTransform, 20f, 12f, 240f, 38f);
                else PlaceTopRight(priceText.rectTransform, 16f, 12f, 96f, 24f);
                priceText.horizontalOverflow = HorizontalWrapMode.Overflow;

                var specsText = MakeText(bg.transform, "Specs", "", 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(specsText.rectTransform, 24f, 42f, 340f, 18f);
                specsText.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (_mobile) specsText.gameObject.SetActive(false);

                float stIconS = _mobile ? 22f : 14f;
                float stX = _mobile ? 32f : 24f;
                float stIconTop = _mobile ? 59f : 71f;
                var statusIcon = MakeIcon(bg.transform, "StatusIcon", IconKind.Check, ColPositive, stIconS,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(stX, -stIconTop));
                var statusText = MakeText(bg.transform, "Status", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(statusText.rectTransform, 64f, 54f, 860f, 34f);
                else PlaceTopLeft(statusText.rectTransform, 44f, 68f, 324f, 20f);
                statusText.horizontalOverflow = HorizontalWrapMode.Overflow;

                var ring = AddRing(bg.transform, _ringCard, ColHairline);
                var hover = AddHover(bg.transform, _card, Color.white);
                var fx = bg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.04f;
                fx.pressAlpha = 0.07f;
                var card = new CardWidget
                {
                    root = bg.gameObject, bg = bg, ring = ring, rail = rail, name = nameText, price = priceText,
                    specs = specsText, status = statusText, statusIcon = statusIcon, hover = hover, fx = fx
                };
                card.button = MakeButton(bg.gameObject, bg, () => { if (card.part != null) _ctrl.SelectPart(card.part); });
                _cards.Add(card);
            }

            if (!_mobile)
            {
                var hint = MakeText(panel.transform, "Hints", "ЛКМ — выбрать · ПКМ — камера · колесо — зум", 12, _fontReg, ColTextMuted, TextAnchor.MiddleCenter);
                Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(384f, 16f));
                hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            AddRing(panel.transform, _ringPanel, ColHairline);
        }

        // ---------------------------------------------------------------- bottom bar
        private void BuildBottomBar(RectTransform root)
        {
            var bar = MakeImage(root, "BottomBar", _panel, Hex("#121317", 0.95f), true);
            _bottomBar = bar.rectTransform;
            {
                var brt = bar.rectTransform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                if (_mobile) { brt.offsetMin = new Vector2(16f, 16f); brt.offsetMax = new Vector2(-16f, 192f); }
                else { brt.offsetMin = new Vector2(456f, 24f); brt.offsetMax = new Vector2(-24f, 136f); }
            }

            var lbl = MakeText(bar.transform, "SelLabel", "Выбрано", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(lbl.rectTransform, 24f, 32f, 240f, 26f);
            else PlaceTopLeft(lbl.rectTransform, 24f, 20f, 200f, 16f);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;

            _selName = MakeText(bar.transform, "SelName", "—", _mobile ? 34 : 20, _fontMed, ColText, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_selName.rectTransform, 24f, 60f, 1380f, 42f);
            else PlaceTopLeft(_selName.rectTransform, 24f, 40f, 800f, 28f);
            _selName.horizontalOverflow = HorizontalWrapMode.Overflow;

            _selStatus = MakeText(bar.transform, "SelStatus", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_selStatus.rectTransform, 24f, 104f, 1380f, 30f);
            else PlaceTopLeft(_selStatus.rectTransform, 24f, 72f, 800f, 20f);
            _selStatus.horizontalOverflow = HorizontalWrapMode.Overflow;

            // remove / install / power, one row, equal heights
            _removeBtn = MakeLabelButton(bar.transform, "RemoveBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(_mobile ? -684f : -432f, _mobile ? 40f : 32f), new Vector2(_mobile ? 216f : 144f, _mobile ? 96f : 48f),
                "Снять деталь", _mobile ? 26 : 14, () => _ctrl.RemoveCurrentCategory(),
                out _removeBg, out _removeRing, out _removeLabel, out _removeFx);

            _installBtn = MakeLabelButton(bar.transform, "InstallBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(_mobile ? -404f : -272f, _mobile ? 40f : 32f), new Vector2(_mobile ? 264f : 152f, _mobile ? 96f : 48f),
                "Установить", _mobile ? 28 : 15, () => OnInstallOrSmartClicked(),
                out _installBg, out _installRing, out _installLabel, out _installFx);

            _powerBtn = MakeLabelButton(bar.transform, "PowerBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(_mobile ? -20f : -24f, _mobile ? 40f : 32f), new Vector2(_mobile ? 368f : 240f, _mobile ? 96f : 48f),
                "Включить ПК", _mobile ? 28 : 15, () => _ctrl.PowerButtonPressed(),
                out _powerBg, out _powerRing, out _powerLabel, out _powerFx);

            _powerHint = MakeText(bar.transform, "PowerHint", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            if (_mobile) PlaceTopRight(_powerHint.rectTransform, 20f, 8f, 800f, 28f);
            else PlaceTopRight(_powerHint.rectTransform, 24f, 20f, 420f, 16f);
            _powerHint.horizontalOverflow = HorizontalWrapMode.Overflow;

            AddRing(bar.transform, _ringPanel, ColHairline);
        }

        private void ApplyButtonStyle(Button b, UiButtonFx fx, Image bg, Image ring, Text label, bool enabled,
            Color bgColor, Color textColor, Color ringColor, Color overlayColor)
        {
            b.interactable = enabled;
            fx.SetInteractable(enabled);
            fx.overlayColor = overlayColor;
            bool primary = overlayColor != Color.white;
            fx.hoverAlpha = primary ? 0.06f : 0.05f;
            fx.pressAlpha = primary ? 0.10f : 0.08f;
            bg.color = enabled ? bgColor : ColCard;
            label.color = enabled ? textColor : ColDisabledText;
            ring.color = enabled ? ringColor : ColHairline;
        }

        private void OnInstallOrSmartClicked()
        {
            if (_ctrl == null) return;
            if (_installUsesSmart) _ctrl.ExecuteSmartAction();
            else _ctrl.InstallSelected();
        }

        // ---------------------------------------------------------------- toast
        private void BuildToast(RectTransform root)
        {
            _toastBg = MakeImage(root, "Toast", _card, WithA(ColRaised, 0.98f));
            float topOff = (_mobile ? 132f : 104f) + 16f;
            if (_mobile)
            {
                // Keep the toast over the workshop view, clear of the catalog column.
                float toastW = Mathf.Clamp(_canvasW - 996f - 32f, 640f, 1348f);
                Place(_toastBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -topOff), new Vector2(toastW, 72f));
            }
            else Place(_toastBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -topOff), new Vector2(720f, 44f));
            float dotS = _mobile ? 8f : 6f;
            _toastDot = MakeImage(_toastBg.transform, "Dot", _circle, ColAccent);
            Place(_toastDot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(_mobile ? 24f : 18f, 0f), new Vector2(dotS, dotS));
            _toastText = MakeText(_toastBg.transform, "Text", "", _mobile ? 22 : 14, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(_toastText.rectTransform, _mobile ? 44f : 32f, 4f, _mobile ? 20f : 24f, 4f);
            if (!_mobile) _toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _toastRing = AddRing(_toastBg.transform, _ringCard, ColHairlineStrong);
            _toastGroup = _toastBg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;
        }

        public void ShowToast(string msg, int kind = 0) // 0 info, 1 error, 2 success
        {
            if (_toastBg == null) return;
            _toastText.text = msg;
            _toastDot.color = kind == 1 ? ColNegative : (kind == 2 ? ColPositive : ColAccent);
            if (kind == 1) AudioDirector.Play(Sfx.Error, 0.6f);
            else if (kind == 2) AudioDirector.Play(Sfx.Confirm, 0.6f);
            else AudioDirector.Play(Sfx.Bong, 0.42f);
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            float t = 0f;
            while (t < 1f) { t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.16f); _toastGroup.alpha = EaseOut(t); yield return null; }
            t = 0f;
            while (t < 2.2f) { t += Time.unscaledDeltaTime; yield return null; }
            t = 0f;
            while (t < 1f) { t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.30f); _toastGroup.alpha = 1f - EaseOut(t); yield return null; }
            _toastGroup.alpha = 0f;
        }

        // ---------------------------------------------------------------- orders overlay
        private static string Initials(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            var parts = name.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            string s = parts[0].Substring(0, 1);
            if (parts.Length > 1) s += parts[1].Substring(0, 1);
            return s.ToUpperInvariant();
        }

        private void BuildOrdersOverlay(RectTransform root)
        {
            var bg = MakeImage(root, "OrdersOverlay", _rect, Hex("#050608", 0.80f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _ordersRoot = bg.gameObject;
            _ordersGroup = bg.gameObject.AddComponent<CanvasGroup>();

            _ordersPanel = MakeImage(bg.transform, "Panel", _panel, Hex("#131418", 0.995f), true).rectTransform;
            float pw = _mobile ? 1780f : 1264f;
            float ph = _mobile ? 1000f : 824f;
            Place(_ordersPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(pw, ph));

            var title = MakeText(_ordersPanel, "Title", "Почта", _mobile ? 32 : 24, _fontMed, ColText, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(title.rectTransform, 32f, 24f, 1200f, 44f);
            else PlaceTopLeft(title.rectTransform, 28f, 20f, 900f, 34f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _ordersStats = MakeText(_ordersPanel, "Stats", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_ordersStats.rectTransform, 32f, 68f, 1500f, 30f);
            else PlaceTopLeft(_ordersStats.rectTransform, 28f, 58f, 1000f, 20f);
            _ordersStats.horizontalOverflow = HorizontalWrapMode.Overflow;

            float closeS = _mobile ? 72f : 40f;
            var closeBg = MakeImage(_ordersPanel, "CloseBtn", _control, ColCard, true);
            if (_mobile) PlaceTopRight(closeBg.rectTransform, 24f, 24f, closeS, closeS);
            else PlaceTopRight(closeBg.rectTransform, 20f, 20f, closeS, closeS);
            CenterPivot(closeBg.rectTransform);
            MakeIcon(closeBg.transform, "Icon", IconKind.Close, ColTextSecondary, _mobile ? 30f : 18f,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            AddRing(closeBg.transform, _ringControl, ColHairline);
            var closeHover = AddHover(closeBg.transform, _control, Color.white);
            var closeFx = closeBg.gameObject.AddComponent<UiButtonFx>();
            closeFx.overlay = closeHover;
            MakeButton(closeBg.gameObject, closeBg, () => ShowOrdersOverlay(false));

            if (_mobile)
            {
                float vpX = 24f, vpY = 112f, vpW = 1700f, vpH = 864f;
                var viewportImg = MakeImage(_ordersPanel, "OrdersViewport", _rect, new Color(0f, 0f, 0f, 0f), true);
                _ordersViewport = viewportImg.rectTransform;
                PlaceTopLeft(_ordersViewport, vpX, vpY, vpW, vpH);
                _ordersViewport.gameObject.AddComponent<RectMask2D>();
                _ordersContent = NewRect("OrdersContent", _ordersViewport);
                _ordersContent.anchorMin = new Vector2(0f, 1f);
                _ordersContent.anchorMax = new Vector2(1f, 1f);
                _ordersContent.pivot = new Vector2(0f, 1f);
                _ordersContent.anchoredPosition = Vector2.zero;
                _ordersContent.sizeDelta = new Vector2(0f, Catalog.Orders.Count * 244f);
                var scroll = _ordersViewport.gameObject.AddComponent<ScrollRect>();
                _ordersScroll = scroll;
                scroll.viewport = _ordersViewport;
                scroll.content = _ordersContent;
                scroll.horizontal = false; scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.inertia = true; scroll.decelerationRate = 0.12f; scroll.scrollSensitivity = 55f;
                var sbTrack = MakeImage(_ordersPanel, "OrdersScrollbar", _rect, Hex("#eef0f2", 0.07f), true);
                PlaceTopLeft(sbTrack.rectTransform, 1732f, vpY, 4f, vpH);
                var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
                var handle = MakeImage(sbTrack.transform, "Handle", _rect, Hex("#eef0f2", 0.24f), true);
                handle.rectTransform.anchorMin = new Vector2(0f, 0f); handle.rectTransform.anchorMax = new Vector2(1f, 1f);
                handle.rectTransform.offsetMin = Vector2.zero; handle.rectTransform.offsetMax = Vector2.zero;
                sb.handleRect = handle.rectTransform; sb.targetGraphic = handle; sb.direction = Scrollbar.Direction.BottomToTop;
                scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                _ordersScrollbar = sb;
            }

            for (int i = 0; i < Catalog.Orders.Count; i++)
            {
                int idx = i;
                Transform parentT = _mobile ? _ordersContent : _ordersPanel;
                var cardBg = MakeImage(parentT, "OrderCard_" + i, _card, ColCard, true);
                if (_mobile)
                {
                    Place(cardBg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(850f, -i * 244f - 116f), new Vector2(1700f, 232f));
                }
                else
                {
                    int col = i % 2, row = i / 2;
                    Place(cardBg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(324f + col * 616f, -180f - row * 180f), new Vector2(600f, 172f));
                }

                float avS = _mobile ? 84f : 48f;
                var avatar = MakeImage(cardBg.transform, "Avatar", _circle, ColRaised);
                PlaceTopLeft(avatar.rectTransform, _mobile ? 28f : 20f, _mobile ? 24f : 16f, avS, avS);
                var initials = MakeText(avatar.transform, "Initials", "", _mobile ? 30 : 16, _fontMed, ColTextSecondary, TextAnchor.MiddleCenter);
                Stretch(initials.rectTransform, 0f, 0f, 0f, 0f);

                float tx = _mobile ? 132f : 84f;
                var titleT = MakeText(cardBg.transform, "Title", "", _mobile ? 30 : 16, _fontMed, ColText, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(titleT.rectTransform, tx, 18f, 900f, 44f);
                else PlaceTopLeft(titleT.rectTransform, tx, 12f, 326f, 24f);
                titleT.horizontalOverflow = HorizontalWrapMode.Overflow;

                var clientT = MakeText(cardBg.transform, "Client", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(clientT.rectTransform, tx, 60f, 900f, 30f);
                else PlaceTopLeft(clientT.rectTransform, tx, 38f, 340f, 20f);
                clientT.horizontalOverflow = HorizontalWrapMode.Overflow;

                var payT = MakeText(cardBg.transform, "Payment", "", _mobile ? 24 : 14, _fontMed, ColText, TextAnchor.MiddleRight);
                if (_mobile) PlaceTopRight(payT.rectTransform, 28f, 18f, 420f, 34f);
                else PlaceTopRight(payT.rectTransform, 20f, 12f, 220f, 22f);
                payT.horizontalOverflow = HorizontalWrapMode.Overflow;

                var diffT = MakeText(cardBg.transform, "Difficulty", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
                if (_mobile) PlaceTopRight(diffT.rectTransform, 28f, 54f, 420f, 28f);
                else PlaceTopRight(diffT.rectTransform, 20f, 34f, 220f, 18f);
                diffT.horizontalOverflow = HorizontalWrapMode.Overflow;

                var briefT = MakeText(cardBg.transform, "Brief", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
                if (_mobile) PlaceTopLeft(briefT.rectTransform, tx, 92f, 1500f, 60f);
                else PlaceTopLeft(briefT.rectTransform, tx, 60f, 496f, 36f);
                briefT.verticalOverflow = VerticalWrapMode.Truncate;

                var reqsT = MakeText(cardBg.transform, "Reqs", "", _mobile ? 20 : 12, _fontMed, ColWarning, TextAnchor.UpperLeft);
                if (_mobile) PlaceTopLeft(reqsT.rectTransform, tx, 156f, 1080f, 56f);
                else PlaceTopLeft(reqsT.rectTransform, tx, 100f, 496f, 34f);
                reqsT.verticalOverflow = VerticalWrapMode.Truncate;

                var statusT = MakeText(cardBg.transform, "Status", "", _mobile ? 22 : 12, _fontMed, ColTextMuted, TextAnchor.MiddleRight);
                if (_mobile) PlaceBottomRight(statusT.rectTransform, 50f, 18f, 380f, 30f);
                else PlaceBottomRight(statusT.rectTransform, 36f, 12f, 190f, 20f);
                statusT.horizontalOverflow = HorizontalWrapMode.Overflow;
                float dotS = _mobile ? 8f : 6f;
                var statusDot = MakeImage(cardBg.transform, "StatusDot", _circle, ColTextMuted);
                if (_mobile) Place(statusDot.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 29f), new Vector2(dotS, dotS));
                else Place(statusDot.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 19f), new Vector2(dotS, dotS));

                var ring = AddRing(cardBg.transform, _ringCard, ColHairline);
                var hover = AddHover(cardBg.transform, _card, Color.white);
                var fx = cardBg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.04f;
                fx.pressAlpha = 0.07f;
                var w = new OrderCardWidget
                {
                    root = cardBg.gameObject, bg = cardBg, ring = ring, avatar = avatar, statusDot = statusDot, hover = hover,
                    initials = initials, title = titleT, client = clientT, payment = payT, difficulty = diffT, brief = briefT,
                    reqs = reqsT, status = statusT, fx = fx, index = idx
                };
                w.button = MakeButton(cardBg.gameObject, cardBg, () => { if (_ctrl.AcceptEmail(w.index)) ShowOrdersOverlay(false); });
                _orderCards.Add(w);
            }

            _mailEmpty = MakeText(_ordersPanel, "MailEmpty", "", _mobile ? 28 : 15, _fontReg, ColTextSecondary, TextAnchor.MiddleCenter);
            if (_mobile) PlaceTopLeft(_mailEmpty.rectTransform, 40f, 360f, pw - 80f, 220f);
            else PlaceTopLeft(_mailEmpty.rectTransform, 40f, 300f, pw - 80f, 160f);
            _mailEmpty.lineSpacing = 1.2f;
            _mailEmpty.gameObject.SetActive(false);

            AddRing(_ordersPanel, _ringPanel, ColHairline);
            _ordersRoot.SetActive(false);
        }

        public void ShowMailOverlay() { ShowOrdersOverlay(true); }

        public void ShowOrdersOverlay(bool show)
        {
            if (_ordersRoot == null) return;
            if (_ordersAnim != null) { StopCoroutine(_ordersAnim); _ordersAnim = null; }
            if (!show) { _ordersRoot.SetActive(false); return; }
            AudioDirector.Play(Sfx.Open, 0.42f);
            _ordersRoot.SetActive(true);
            UpdateOrdersOverlay();
            if (_ordersScroll != null)
            {
                _ordersScroll.StopMovement();
                _ordersScroll.verticalNormalizedPosition = 1f;
            }
            _ordersGroup.alpha = 0f;
            _ordersPanel.anchoredPosition = new Vector2(0f, _mobile ? -12f : -8f);
            _ordersAnim = StartCoroutine(OverlayEnterRoutine(_ordersGroup, _ordersPanel, Vector2.zero, 0.20f));
        }

        private IEnumerator OverlayEnterRoutine(CanvasGroup group, RectTransform panel, Vector2 shownPos, float dur)
        {
            Vector2 from = panel.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / dur);
                float e = EaseOut(t);
                group.alpha = e;
                panel.anchoredPosition = Vector2.LerpUnclamped(from, shownPos, e);
                yield return null;
            }
            group.alpha = 1f;
            panel.anchoredPosition = shownPos;
        }

        private void UpdateOrdersOverlay()
        {
            if (_ordersRoot == null || !_ordersRoot.activeSelf) return;
            string ratingText = _ctrl.ReviewsCount > 0
                ? "рейтинг " + _ctrl.Rating.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " · отзывов " + _ctrl.ReviewsCount
                : "отзывов пока нет";
            _ordersStats.text = "День " + _ctrl.Day + " · заказов в работе " + _ctrl.ActiveOrders.Count + " из " + _ctrl.Apartment.OrderCapacity
                + " · выполнено " + _ctrl.CompletedCount + " · заработано " + Fmt(_ctrl.Earned) + " ₽ · " + ratingText;
            int shown = 0;
            var emails = _ctrl.Emails;
            for (int i = 0; i < _orderCards.Count; i++)
            {
                var w = _orderCards[i];
                EmailOffer email = null;
                while (shown < emails.Count)
                {
                    var cand = emails[shown++];
                    if (!cand.Accepted) { email = cand; break; }
                }
                if (email == null) { w.root.SetActive(false); continue; }
                w.root.SetActive(true);
                var o = email.Def;
                w.index = email.Uid;
                w.initials.text = Initials(o.Client);
                w.title.text = o.Title;
                w.client.text = o.Client + " · " + o.City;
                w.payment.text = "Оплата " + Fmt(o.Payment) + " ₽";
                int left = email.ExpiresDay - _ctrl.Day;
                w.difficulty.text = left <= 0 ? "Последний день" : "Действует ещё " + GameController.DaysWord(left);
                w.difficulty.color = left <= 1 ? ColWarning : ColTextMuted;
                w.brief.text = o.Details;
                string req = "Условия: Бюджет ≤ " + Fmt(o.Budget) + " ₽ · Балл ≥ " + o.MinScore;
                if (o.Reqs != null)
                    for (int r = 0; r < o.Reqs.Count; r++) req += " · " + o.Reqs[r].Label;
                w.reqs.text = req;
                w.bg.color = ColCard;
                w.ring.color = ColHairline;
                w.avatar.color = ColRaised;
                Color statusCol = left <= 1 ? ColWarning : ColAccent;
                w.status.text = "Принять заказ";
                w.status.color = statusCol;
                w.statusDot.color = statusCol;
            }
            if (_mailEmpty != null)
            {
                bool empty = shown == 0 || _ctrl.UnacceptedEmailCount() == 0;
                _mailEmpty.gameObject.SetActive(empty);
                if (empty) _mailEmpty.text = "Новых писем нет.\nПоспите в кровати — утром придут новые заказы.";
            }
        }

        // ---------------------------------------------------------------- PC Expert OS overlay
        private void AddHairline(Transform parent, float top, float sidePad)
        {
            var img = MakeImage(parent, "Hairline", _rect, ColHairline);
            img.rectTransform.anchorMin = new Vector2(0f, 1f);
            img.rectTransform.anchorMax = new Vector2(1f, 1f);
            img.rectTransform.pivot = new Vector2(0.5f, 1f);
            img.rectTransform.anchoredPosition = new Vector2(0f, -top);
            img.rectTransform.sizeDelta = new Vector2(-2f * sidePad, 1f);
        }

        private Text BuildOsStat(Transform parent, string name, string label, float x, float width, out Text sub)
        {
            int pad = _mobile ? 24 : 20;
            var lbl = MakeText(parent, "Lbl_" + name, label, _mobile ? 20 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(lbl.rectTransform, x + pad, _mobile ? 16f : 18f, width - pad * 2f, _mobile ? 28f : 20f);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            var val = MakeText(parent, "Val_" + name, "—", _mobile ? 44 : 34, _mono, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(val.rectTransform, x + pad, _mobile ? 44f : 46f, width - pad * 2f, _mobile ? 62f : 50f);
            val.horizontalOverflow = HorizontalWrapMode.Overflow;
            sub = MakeText(parent, "Sub_" + name, "", _mobile ? 20 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(sub.rectTransform, x + pad, _mobile ? 110f : 108f, width - pad * 2f, _mobile ? 28f : 20f);
            sub.horizontalOverflow = HorizontalWrapMode.Overflow;
            return val;
        }

        private Button MakeWindowControl(Transform parent, string name, IconKind icon, float size, float iconSize, float right, float top,
            System.Action onClick, out Image bg, out Image ring, out UiButtonFx fx)
        {
            bg = MakeImage(parent, name, _control, ColCard, true);
            PlaceTopRight(bg.rectTransform, right, top, size, size);
            CenterPivot(bg.rectTransform);
            MakeIcon(bg.transform, "Icon", icon, ColTextSecondary, iconSize, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            ring = AddRing(bg.transform, _ringControl, ColHairline);
            var hover = AddHover(bg.transform, _control, Color.white);
            fx = bg.gameObject.AddComponent<UiButtonFx>();
            fx.overlay = hover;
            fx.hoverAlpha = 0.05f;
            fx.pressAlpha = 0.08f;
            return MakeButton(bg.gameObject, bg, onClick);
        }

        private void BuildOsOverlay(RectTransform root)
        {
            var bg = MakeImage(root, "OsOverlay", _rect, Hex("#050608", 0.78f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _osRoot = bg.gameObject;
            _osGroup = bg.gameObject.AddComponent<CanvasGroup>();

            float ow = _mobile ? 2184f : 1520f;
            float oh = _mobile ? 1000f : 880f;
            float taskH = _mobile ? 84f : 56f;
            float deskH = oh - taskH;
            float cellW = _mobile ? 164f : 116f;
            float cellH = _mobile ? 140f : 120f;
            int iconCols = _mobile ? 1 : 2;
            float iconX = _mobile ? 14f : 20f;
            float iconY = _mobile ? 18f : 20f;
            float iconGap = 8f;
            float iconsW = iconCols * cellW + (iconCols - 1) * iconGap;
            float mainX = iconX + iconsW + (_mobile ? 12f : 20f);
            float mainTop = 20f;
            float mainW = ow - mainX - 20f;
            float mainH = deskH - 40f;
            float padX = _mobile ? 28f : 24f;
            float innerW = mainW - 2f * padX;
            float winDivY = _mobile ? 114f : 86f;
            float contentTop = winDivY + (_mobile ? 24f : 20f);
            float actionH = _mobile ? 76f : 48f;
            float actionW = _mobile ? 380f : 232f;
            float footerY = _mobile ? 28f : 24f;
            float progBottom = footerY + actionH + (_mobile ? 44f : 34f);
            _osProgressW = innerW;

            _osPanel = MakeImage(bg.transform, "Panel", _panel, Hex("#131418", 0.995f), true).rectTransform;
            Place(_osPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ow, oh));

            // ---- desktop wallpaper (quiet technical grid)
            var wall = MakeImage(_osPanel, "Wallpaper", _rect, Hex("#0e1014"));
            _osWall = wall;
            wall.rectTransform.anchorMin = new Vector2(0f, 1f);
            wall.rectTransform.anchorMax = new Vector2(1f, 1f);
            wall.rectTransform.pivot = new Vector2(0.5f, 1f);
            wall.rectTransform.anchoredPosition = Vector2.zero;
            wall.rectTransform.sizeDelta = new Vector2(0f, deskH);
            float gridStep = _mobile ? 64f : 48f;
            Color gridCol = Hex("#eef0f2", 0.028f);
            for (float gx = gridStep; gx < ow; gx += gridStep)
            {
                var gv = MakeImage(wall.transform, "GridV", _rect, gridCol);
                PlaceTopLeft(gv.rectTransform, gx, 0f, 1f, deskH);
            }
            for (float gy = gridStep; gy < deskH; gy += gridStep)
            {
                var gh = MakeImage(wall.transform, "GridH", _rect, gridCol);
                PlaceTopLeft(gh.rectTransform, 0f, gy, ow, 1f);
            }
            var wmBrand = MakeText(wall.transform, "WmBrand", "PC Expert OS 2.0", _mobile ? 22 : 13, _fontMed, ColTextMuted, TextAnchor.UpperRight);
            PlaceTopRight(wmBrand.rectTransform, _mobile ? 28f : 24f, _mobile ? 24f : 20f, _mobile ? 620f : 460f, _mobile ? 32f : 20f);
            wmBrand.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osWmSeason = MakeText(wall.transform, "WmSeason", "", _mobile ? 20 : 12, _mono, ColTextMuted, TextAnchor.UpperRight);
            PlaceTopRight(_osWmSeason.rectTransform, _mobile ? 28f : 24f, _mobile ? 58f : 38f, _mobile ? 620f : 460f, _mobile ? 30f : 18f);
            _osWmSeason.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osDeskOrder = MakeText(wall.transform, "WmOrder", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.UpperRight);
            PlaceTopRight(_osDeskOrder.rectTransform, _mobile ? 28f : 24f, _mobile ? 92f : 56f, _mobile ? 720f : 500f, _mobile ? 30f : 18f);
            _osDeskOrder.horizontalOverflow = HorizontalWrapMode.Overflow;

            // ---- desktop app icons
            float tileS = _mobile ? 64f : 52f;
            float tileIconS = _mobile ? 32f : 24f;
            float deskLabelTop = _mobile ? 86f : 72f;
            float deskLabelH = _mobile ? 50f : 36f;
            int deskLabelFont = _mobile ? 17 : 12;
            for (int i = 0; i < OsAppCount; i++)
            {
                var dbg = MakeImage(_osPanel, "DeskIcon_" + i, _control, WithA(ColCard, 0f), true);
                float cx = iconX + (i % iconCols) * (cellW + iconGap);
                float cy = iconY + (i / iconCols) * (cellH + iconGap);
                PlaceTopLeft(dbg.rectTransform, cx, cy, cellW, cellH);
                var tile = MakeImage(dbg.transform, "Tile", _control, ColRaised);
                PlaceTopLeft(tile.rectTransform, (cellW - tileS) * 0.5f, _mobile ? 12f : 14f, tileS, tileS);
                var tileRing = AddRing(tile.transform, _ringControl, ColHairline);
                var icon = MakeIcon(tile.transform, "Icon", OsAppIcons[i], ColTextSecondary, tileIconS,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
                var check = MakeIcon(tile.transform, "Check", IconKind.Check, ColPositive, _mobile ? 22f : 16f,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(_mobile ? -8f : -6f, _mobile ? -8f : -6f));
                check.gameObject.SetActive(false);
                var label = MakeText(dbg.transform, "Label", OsAppNames[i], deskLabelFont, _fontMed, ColText, TextAnchor.UpperCenter);
                PlaceTopLeft(label.rectTransform, 2f, deskLabelTop, cellW - 4f, deskLabelH);
                label.verticalOverflow = VerticalWrapMode.Truncate;
                var ring = AddRing(dbg.transform, _ringControl, ColClear);
                var hover = AddHover(dbg.transform, _control, Color.white);
                var fx = dbg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.05f;
                fx.pressAlpha = 0.08f;
                int appIdx = i;
                var btn = MakeButton(dbg.gameObject, dbg, () => OpenOsApp(appIdx));
                _osDeskIcons[i] = new OsDesktopIcon { bg = dbg, ring = ring, tile = tile, tileRing = tileRing, icon = icon, check = check, hover = hover, label = label, button = btn, fx = fx };
            }

            // ---- application window
            var win = MakeImage(_osPanel, "Window", _card, ColCard, true);
            _osWinRoot = win.rectTransform;
            PlaceTopLeft(_osWinRoot, mainX, mainTop, mainW, mainH);
            Transform wt = win.transform;

            _winIcon = MakeIcon(wt, "WinIcon", OsAppIcons[0], ColTextSecondary, _mobile ? 28f : 18f,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(padX, _mobile ? -29f : -23f));
            float titleX = padX + (_mobile ? 44f : 30f);
            _osTitle = MakeText(wt, "Title", "Мощность", _mobile ? 34 : 22, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_osTitle.rectTransform, titleX, _mobile ? 18f : 16f, mainW * 0.5f, _mobile ? 50f : 32f);
            _osTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osSubtitle = MakeText(wt, "Subtitle", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_osSubtitle.rectTransform, titleX, _mobile ? 68f : 52f, mainW * 0.55f, _mobile ? 32f : 20f);
            _osSubtitle.horizontalOverflow = HorizontalWrapMode.Overflow;

            float wcS = _mobile ? 48f : 32f;
            float wcGap = _mobile ? 8f : 4f;
            float wcRight = _mobile ? 20f : 16f;
            float wcTop = (winDivY - wcS) * 0.5f;
            _winCloseBtn = MakeWindowControl(wt, "WinClose", IconKind.Close, wcS, _mobile ? 24f : 16f, wcRight, wcTop, () => CloseOsWindow(),
                out _winCloseBg, out _winCloseRing, out _winCloseFx);
            _winMinBtn = MakeWindowControl(wt, "WinMin", IconKind.Minimize, wcS, _mobile ? 24f : 16f, wcRight + wcS + wcGap, wcTop, () => MinimizeOsWindow(),
                out _winMinBg, out _winMinRing, out _winMinFx);

            _osStateText = MakeText(wt, "State", "", _mobile ? 22 : 13, _fontMed, ColTextSecondary, TextAnchor.MiddleRight);
            float stateRight = wcRight + 2f * wcS + wcGap + (_mobile ? 20f : 16f);
            float stateTop = (winDivY - (_mobile ? 34f : 22f)) * 0.5f;
            PlaceTopRight(_osStateText.rectTransform, stateRight, stateTop, _mobile ? 430f : 300f, _mobile ? 34f : 22f);
            _osStateText.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddHairline(wt, winDivY, padX);

            // shared app content metrics
            float stripTop = contentTop + (_mobile ? 264f : 232f);
            float stripH = _mobile ? 156f : 160f;
            float colW = innerW / 3f;

            // ===== APP 0: performance test
            var perfRoot = NewRect("PerfApp", wt);
            Stretch(perfRoot, 0f, 0f, 0f, 0f);
            _osAppRoots[0] = perfRoot.gameObject;
            var perfBigLabel = MakeText(perfRoot, "BigLabel", "Индекс мощности", _mobile ? 22 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(perfBigLabel.rectTransform, padX, contentTop + (_mobile ? 4f : 8f), innerW, _mobile ? 30f : 18f);
            perfBigLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _perfBig = MakeText(perfRoot, "Big", "—", _mobile ? 104 : 64, _mono, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(_perfBig.rectTransform, padX, contentTop + (_mobile ? 30f : 26f), _mobile ? 360f : 260f, _mobile ? 130f : 86f);
            _perfBig.horizontalOverflow = HorizontalWrapMode.Overflow;
            _perfTarget = MakeText(perfRoot, "Target", "", _mobile ? 26 : 15, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_perfTarget.rectTransform, padX + (_mobile ? 300f : 220f), contentTop + (_mobile ? 98f : 78f), innerW - (_mobile ? 300f : 220f), _mobile ? 40f : 24f);
            _perfTarget.horizontalOverflow = HorizontalWrapMode.Overflow;
            _perfVerdict = MakeText(perfRoot, "Verdict", "", _mobile ? 26 : 16, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_perfVerdict.rectTransform, padX, contentTop + (_mobile ? 176f : 140f), innerW, _mobile ? 72f : 48f);
            _perfVerdict.horizontalOverflow = HorizontalWrapMode.Overflow;

            var perfStrip = MakeImage(perfRoot, "PerfStats", _card, ColBar);
            PlaceTopLeft(perfStrip.rectTransform, padX, stripTop, innerW, stripH);
            AddRing(perfStrip.transform, _ringCard, ColHairline);
            _perfCpuVal = BuildOsStat(perfStrip.transform, "Cpu", "Процессор", 0f, colW, out _perfCpuSub);
            _perfGpuVal = BuildOsStat(perfStrip.transform, "Gpu", "Видеокарта", colW, colW, out _perfGpuSub);
            _perfFpsVal = BuildOsStat(perfStrip.transform, "Fps", "Оценка 1440p", colW * 2f, colW, out _perfFpsSub);
            for (int i = 1; i < 3; i++)
            {
                var d = MakeImage(perfStrip.transform, "Div_" + i, _rect, ColHairline);
                PlaceTopLeft(d.rectTransform, colW * i, _mobile ? 22f : 24f, 1f, stripH - (_mobile ? 44f : 48f));
            }
            var perfNote = MakeText(perfRoot, "Note", "Индекс складывается из мощности процессора, видеокарты, памяти и накопителя.", _mobile ? 24 : 14, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(perfNote.rectTransform, padX, stripTop + stripH + (_mobile ? 20f : 16f), innerW, _mobile ? 48f : 44f);
            perfNote.horizontalOverflow = HorizontalWrapMode.Overflow;

            var perfTrack = MakeImage(perfRoot, "PerfProgressTrack", _pill, ColRaised);
            Place(perfTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(padX, progBottom), new Vector2(innerW, 6f));
            _perfProgressFill = MakeImage(perfTrack.transform, "Fill", _pill, ColAccent);
            _perfProgressFill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _perfProgressFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _perfProgressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _perfProgressFill.rectTransform.anchoredPosition = Vector2.zero;
            _perfProgressFill.rectTransform.sizeDelta = new Vector2(0f, 6f);
            _perfProgressLabel = MakeText(perfRoot, "PerfProgressLabel", "", _mobile ? 22 : 12, _mono, ColTextMuted, TextAnchor.MiddleLeft);
            Place(_perfProgressLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(padX, progBottom + 12f), new Vector2(innerW, _mobile ? 30f : 20f));
            _perfProgressLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _perfRunBtn = MakeLabelButton(perfRoot, "PerfRunBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-padX, footerY), new Vector2(actionW, actionH), "Запустить тест", _mobile ? 28 : 15,
                () => { if (!_osBusy) StartPerfTest(); },
                out _perfRunBg, out _perfRunRing, out _perfRunLabel, out _perfRunFx);

            // ===== APP 1: stability stress test
            var stabRoot = NewRect("StabilityApp", wt);
            Stretch(stabRoot, 0f, 0f, 0f, 0f);
            _osAppRoots[1] = stabRoot.gameObject;
            var stabBigLabel = MakeText(stabRoot, "BigLabel", "Стабильность под нагрузкой", _mobile ? 22 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(stabBigLabel.rectTransform, padX, contentTop + (_mobile ? 4f : 8f), innerW, _mobile ? 30f : 18f);
            stabBigLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            float stabLeftW = innerW * 0.46f;
            _stabBig = MakeText(stabRoot, "Big", "—", _mobile ? 104 : 64, _mono, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(_stabBig.rectTransform, padX, contentTop + (_mobile ? 30f : 26f), _mobile ? 500f : 340f, _mobile ? 130f : 86f);
            _stabBig.horizontalOverflow = HorizontalWrapMode.Overflow;
            _stabTarget = MakeText(stabRoot, "Target", "норма ≥ 88%", _mobile ? 26 : 15, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_stabTarget.rectTransform, padX + (_mobile ? 380f : 280f), contentTop + (_mobile ? 98f : 78f), stabLeftW - (_mobile ? 380f : 280f), _mobile ? 40f : 24f);
            _stabTarget.horizontalOverflow = HorizontalWrapMode.Overflow;
            _stabVerdict = MakeText(stabRoot, "Verdict", "", _mobile ? 26 : 16, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_stabVerdict.rectTransform, padX, contentTop + (_mobile ? 176f : 140f), stabLeftW, _mobile ? 72f : 52f);
            _stabVerdict.horizontalOverflow = HorizontalWrapMode.Wrap;

            // live temperature chart: one accent line on a muted grid (no fill, no glow)
            float chartX = padX + stabLeftW + (_mobile ? 24f : 20f);
            float chartW = padX + innerW - chartX;
            float chartH = _mobile ? 244f : 204f;
            var chartPanel = MakeImage(stabRoot, "StabChart", _card, ColBar);
            PlaceTopLeft(chartPanel.rectTransform, chartX, contentTop + 2f, chartW, chartH);
            AddRing(chartPanel.transform, _ringCard, ColHairline);
            var chartCap = MakeText(chartPanel.transform, "Caption", "Температура CPU под нагрузкой", _mobile ? 20 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(chartCap.rectTransform, _mobile ? 20f : 16f, _mobile ? 14f : 12f, chartW * 0.62f, _mobile ? 30f : 20f);
            chartCap.horizontalOverflow = HorizontalWrapMode.Overflow;
            _stabChartNote = MakeText(chartPanel.transform, "Note", "ожидает теста", _mobile ? 18 : 12, _mono, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(_stabChartNote.rectTransform, _mobile ? 20f : 16f, _mobile ? 14f : 12f, chartW * 0.32f, _mobile ? 28f : 20f);
            _stabChartNote.horizontalOverflow = HorizontalWrapMode.Overflow;
            var chartPlot = NewRect("Plot", chartPanel.transform);
            chartPlot.anchorMin = Vector2.zero;
            chartPlot.anchorMax = Vector2.one;
            chartPlot.offsetMin = new Vector2(_mobile ? 22f : 16f, _mobile ? 20f : 14f);
            chartPlot.offsetMax = new Vector2(-(_mobile ? 22f : 16f), -(_mobile ? 56f : 42f));
            for (int gi = 1; gi < 4; gi++)
            {
                float gf = gi * 0.25f;
                var gl = MakeImage(chartPlot.transform, "Grid_" + gi, _rect, ColHairline);
                gl.rectTransform.anchorMin = new Vector2(0f, gf);
                gl.rectTransform.anchorMax = new Vector2(1f, gf);
                gl.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                gl.rectTransform.anchoredPosition = Vector2.zero;
                gl.rectTransform.sizeDelta = new Vector2(0f, 1f);
            }
            float thresholdNorm = Mathf.InverseLerp(32f, 95f, 84f);
            var th = MakeImage(chartPlot.transform, "Threshold", _rect, WithA(ColWarning, 0.42f));
            th.rectTransform.anchorMin = new Vector2(0f, thresholdNorm);
            th.rectTransform.anchorMax = new Vector2(1f, thresholdNorm);
            th.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            th.rectTransform.anchoredPosition = Vector2.zero;
            th.rectTransform.sizeDelta = new Vector2(0f, 1f);
            var thLbl = MakeText(chartPanel.transform, "ThresholdLabel", "84 °C", _mobile ? 17 : 11, _mono, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(thLbl.rectTransform, _mobile ? 20f : 16f, _mobile ? 40f : 28f, _mobile ? 100f : 70f, _mobile ? 24f : 16f);
            thLbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            var graphGo = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer));
            graphGo.transform.SetParent(chartPlot, false);
            var grt = (RectTransform)graphGo.transform;
            grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
            grt.offsetMin = Vector2.zero; grt.offsetMax = Vector2.zero;
            _stabChart = graphGo.AddComponent<UiLineGraphic>();
            _stabChart.raycastTarget = false;
            _stabChart.thickness = _mobile ? 3.2f : 2.6f;
            _stabChart.headRadius = _mobile ? 4.2f : 3.2f;
            _stabChart.color = ColTextMuted;
            _stabChart.SetFlat(Mathf.InverseLerp(32f, 95f, 38f));
            _stabChartData.Clear();

            var stabStrip = MakeImage(stabRoot, "StabStats", _card, ColBar);
            PlaceTopLeft(stabStrip.rectTransform, padX, stripTop, innerW, stripH);
            AddRing(stabStrip.transform, _ringCard, ColHairline);
            _stabTempVal = BuildOsStat(stabStrip.transform, "Temp", "Температура CPU", 0f, colW, out _stabTempSub);
            _stabLoadVal = BuildOsStat(stabStrip.transform, "Load", "Загрузка БП", colW, colW, out _stabLoadSub);
            _stabCoolVal = BuildOsStat(stabStrip.transform, "Cooler", "Запас кулера", colW * 2f, colW, out _stabCoolSub);
            for (int i = 1; i < 3; i++)
            {
                var d = MakeImage(stabStrip.transform, "Div_" + i, _rect, ColHairline);
                PlaceTopLeft(d.rectTransform, colW * i, _mobile ? 22f : 24f, 1f, stripH - (_mobile ? 44f : 48f));
            }
            var stabNote = MakeText(stabRoot, "Note", "Стресс-тест проверяет нагрев процессора и запас блока питания под нагрузкой.", _mobile ? 24 : 14, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(stabNote.rectTransform, padX, stripTop + stripH + (_mobile ? 20f : 16f), innerW, _mobile ? 48f : 44f);
            stabNote.horizontalOverflow = HorizontalWrapMode.Overflow;

            var stabTrack = MakeImage(stabRoot, "StabProgressTrack", _pill, ColRaised);
            Place(stabTrack.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(padX, progBottom), new Vector2(innerW, 6f));
            _stabProgressFill = MakeImage(stabTrack.transform, "Fill", _pill, ColAccent);
            _stabProgressFill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            _stabProgressFill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            _stabProgressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _stabProgressFill.rectTransform.anchoredPosition = Vector2.zero;
            _stabProgressFill.rectTransform.sizeDelta = new Vector2(0f, 6f);
            _stabProgressLabel = MakeText(stabRoot, "StabProgressLabel", "", _mobile ? 22 : 12, _mono, ColTextMuted, TextAnchor.MiddleLeft);
            Place(_stabProgressLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(padX, progBottom + 12f), new Vector2(innerW, _mobile ? 30f : 20f));
            _stabProgressLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _stabRunBtn = MakeLabelButton(stabRoot, "StabRunBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-padX, footerY), new Vector2(actionW, actionH), "Запустить стресс-тест", _mobile ? 28 : 15,
                () => { if (!_osBusy) StartStabilityTest(); },
                out _stabRunBg, out _stabRunRing, out _stabRunLabel, out _stabRunFx);

            // ===== APP 2: customer order
            var orderRoot = NewRect("OrderApp", wt);
            Stretch(orderRoot, 0f, 0f, 0f, 0f);
            _osAppRoots[2] = orderRoot.gameObject;
            float colGap = _mobile ? 28f : 24f;
            float checkW = _mobile ? 668f : 440f;
            float leftW = innerW - colGap - checkW;
            float oTop = contentTop;
            float yTitle = oTop + (_mobile ? 0f : 2f);
            float yClient = oTop + (_mobile ? 48f : 32f);
            float yDetails = oTop + (_mobile ? 88f : 58f);
            float yReqLabel = oTop + (_mobile ? 218f : 150f);
            float yReqs = oTop + (_mobile ? 250f : 172f);
            _osOrderTitle = MakeText(orderRoot, "OrderTitle", "", _mobile ? 32 : 20, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_osOrderTitle.rectTransform, padX, yTitle, leftW, _mobile ? 48f : 30f);
            _osOrderTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osOrderClient = MakeText(orderRoot, "OrderClient", "", _mobile ? 24 : 14, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_osOrderClient.rectTransform, padX, yClient, leftW, _mobile ? 34f : 22f);
            _osOrderClient.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osOrderDetails = MakeText(orderRoot, "OrderDetails", "", _mobile ? 24 : 14, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(_osOrderDetails.rectTransform, padX, yDetails, leftW, _mobile ? 124f : 84f);
            _osOrderDetails.verticalOverflow = VerticalWrapMode.Truncate;
            var reqLabel = MakeText(orderRoot, "ReqLabel", "Условия заказа", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(reqLabel.rectTransform, padX, yReqLabel, leftW, _mobile ? 28f : 18f);
            reqLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osOrderReqs = MakeText(orderRoot, "OrderReqs", "", _mobile ? 24 : 14, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(_osOrderReqs.rectTransform, padX, yReqs, leftW, _mobile ? 300f : 340f);
            _osOrderReqs.verticalOverflow = VerticalWrapMode.Truncate;
            _osOrderReqs.lineSpacing = 1.12f;

            float cPad = _mobile ? 24f : 20f;
            float cX = padX + leftW + colGap;
            float cTop = oTop + (_mobile ? 0f : 2f);
            float cH = _mobile ? 376f : 264f;
            var ocard = MakeImage(orderRoot, "OrderChecks", _card, ColPanel);
            PlaceTopLeft(ocard.rectTransform, cX, cTop, checkW, cH);
            AddRing(ocard.transform, _ringCard, ColHairline);
            var cTitle = MakeText(ocard.transform, "Label", "Проверки перед сдачей", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(cTitle.rectTransform, cPad, _mobile ? 20f : 16f, checkW - 2f * cPad, _mobile ? 28f : 18f);
            cTitle.horizontalOverflow = HorizontalWrapMode.Overflow;

            float row1Top = _mobile ? 66f : 44f;
            float row2Top = _mobile ? 132f : 90f;
            float rowH = _mobile ? 44f : 28f;
            float iconS = _mobile ? 28f : 18f;
            float rowTextX = cPad + iconS + (_mobile ? 14f : 12f);
            MakeIcon(ocard.transform, "PerfIcon", IconKind.Bars, ColTextSecondary, iconS, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cPad, -row1Top - (_mobile ? 5f : 4f)));
            var rn1 = MakeText(ocard.transform, "PerfName", "Мощность", _mobile ? 26 : 15, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(rn1.rectTransform, rowTextX, row1Top, _mobile ? 200f : 140f, rowH);
            rn1.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osCheckPerfStatus = MakeText(ocard.transform, "PerfStatus", "", _mobile ? 22 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(_osCheckPerfStatus.rectTransform, cPad, row1Top, checkW - cPad - rowTextX, rowH);
            _osCheckPerfStatus.horizontalOverflow = HorizontalWrapMode.Overflow;
            MakeIcon(ocard.transform, "StabIcon", IconKind.Pulse, ColTextSecondary, iconS, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cPad, -row2Top - (_mobile ? 5f : 4f)));
            var rn2 = MakeText(ocard.transform, "StabName", "Стабильность", _mobile ? 26 : 15, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(rn2.rectTransform, rowTextX, row2Top, _mobile ? 240f : 170f, rowH);
            rn2.horizontalOverflow = HorizontalWrapMode.Overflow;
            _osCheckStabStatus = MakeText(ocard.transform, "StabStatus", "", _mobile ? 22 : 13, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(_osCheckStabStatus.rectTransform, cPad, row2Top, checkW - cPad - rowTextX, rowH);
            _osCheckStabStatus.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddHairline(ocard.transform, _mobile ? 120f : 80f, cPad);
            AddHairline(ocard.transform, _mobile ? 192f : 128f, cPad);

            float sTop = _mobile ? 212f : 144f;
            float sStep = _mobile ? 46f : 30f;
            int sFont = _mobile ? 22 : 13;
            float sH = _mobile ? 34f : 22f;
            string[] sNames = { "Стоимость", "Балл", "Питание" };
            Text[] sVals = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float top = sTop + i * sStep;
                var sl = MakeText(ocard.transform, "SumL_" + i, sNames[i], sFont, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(sl.rectTransform, cPad, top, _mobile ? 160f : 120f, sH);
                sl.horizontalOverflow = HorizontalWrapMode.Overflow;
                sVals[i] = MakeText(ocard.transform, "SumV_" + i, "", sFont, _mono, ColText, TextAnchor.MiddleRight);
                PlaceTopRight(sVals[i].rectTransform, cPad, top, checkW - 2f * cPad - (_mobile ? 170f : 130f), sH);
                sVals[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            _osCheckBudget = sVals[0];
            _osCheckScore = sVals[1];
            _osCheckPower = sVals[2];

            _orderSubmitBtn = MakeLabelButton(orderRoot, "OrderSubmitBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-padX, footerY), new Vector2(actionW, actionH), "Показать заказчику", _mobile ? 28 : 15,
                () => { if (!_osBusy) _ctrl.SubmitOrderForReview(); },
                out _orderSubmitBg, out _orderSubmitRing, out _orderSubmitLabel, out _orderSubmitFx);

            // ===== APP 3: Task Manager
            var tmRoot = NewRect("TaskManagerApp", wt);
            Stretch(tmRoot, 0f, 0f, 0f, 0f);
            _osAppRoots[3] = tmRoot.gameObject;
            float tmPad = _mobile ? 24f : 16f;
            float tmHeadH = _mobile ? 56f : 38f;
            float tmRowH = _mobile ? 62f : 48f;
            float tmStripH = _mobile ? 156f : 160f;
            var tmStrip = MakeImage(tmRoot, "TmStats", _card, ColBar);
            PlaceTopLeft(tmStrip.rectTransform, padX, contentTop, innerW, tmStripH);
            AddRing(tmStrip.transform, _ringCard, ColHairline);
            float tmColW = innerW / 4f;
            _tmCpuVal = BuildOsStat(tmStrip.transform, "Cpu", "ЦП", tmColW * 0f, tmColW, out _tmCpuSub);
            _tmGpuVal = BuildOsStat(tmStrip.transform, "Gpu", "ГП", tmColW * 1f, tmColW, out _tmGpuSub);
            _tmRamVal = BuildOsStat(tmStrip.transform, "Ram", "ОЗУ", tmColW * 2f, tmColW, out _tmRamSub);
            _tmPsuVal = BuildOsStat(tmStrip.transform, "Psu", "БП", tmColW * 3f, tmColW, out _tmPsuSub);
            for (int i = 1; i < 4; i++)
            {
                var d = MakeImage(tmStrip.transform, "Div_" + i, _rect, ColHairline);
                PlaceTopLeft(d.rectTransform, tmColW * i, _mobile ? 22f : 24f, 1f, tmStripH - (_mobile ? 44f : 48f));
            }
            float tmTableTop = contentTop + tmStripH + 20f;
            float tmTableH = tmHeadH + TmRows * tmRowH;
            var tmTable = MakeImage(tmRoot, "TmTable", _card, ColBar);
            PlaceTopLeft(tmTable.rectTransform, padX, tmTableTop, innerW, tmTableH);
            AddRing(tmTable.transform, _ringCard, ColHairline);
            float colMem = _mobile ? 170f : 116f;
            float colGpu = _mobile ? 120f : 80f;
            float colCpu = _mobile ? 120f : 80f;
            float processX = tmPad + (_mobile ? 24f : 18f);
            int tmHeadFont = _mobile ? 20 : 12;
            float procW = innerW - processX - colMem - colGpu - colCpu - tmPad - 12f;
            var hProc = MakeText(tmTable.transform, "HProc", "Процесс", tmHeadFont, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(hProc.rectTransform, processX, 0f, procW, tmHeadH);
            hProc.horizontalOverflow = HorizontalWrapMode.Overflow;
            var hCpu = MakeText(tmTable.transform, "HCpu", "ЦП", tmHeadFont, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(hCpu.rectTransform, tmPad + colMem + colGpu, 0f, colCpu, tmHeadH);
            var hGpu = MakeText(tmTable.transform, "HGpu", "ГП", tmHeadFont, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(hGpu.rectTransform, tmPad + colMem, 0f, colGpu, tmHeadH);
            var hMem = MakeText(tmTable.transform, "HMem", "Память", tmHeadFont, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(hMem.rectTransform, tmPad, 0f, colMem, tmHeadH);
            for (int i = 1; i <= TmRows; i++)
            {
                var line = MakeImage(tmTable.transform, "RowLine_" + i, _rect, ColHairline);
                PlaceTopLeft(line.rectTransform, tmPad, tmHeadH + (i - 1) * tmRowH, innerW - 2f * tmPad, 1f);
            }
            for (int i = 0; i < TmRows; i++)
            {
                float top = tmHeadH + i * tmRowH;
                float dotS = _mobile ? 8f : 6f;
                var dot = MakeImage(tmTable.transform, "Dot_" + i, _circle, WithA(ColTextMuted, 0.3f));
                Place(dot.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(tmPad + dotS * 0.5f, -(top + tmRowH * 0.5f)), new Vector2(dotS, dotS));
                var nm = MakeText(tmTable.transform, "Name_" + i, "", _mobile ? 24 : 14, _fontMed, ColTextMuted, TextAnchor.MiddleLeft);
                PlaceTopLeft(nm.rectTransform, processX, top, procW, tmRowH);
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                var c = MakeText(tmTable.transform, "Cpu_" + i, "", _mobile ? 22 : 13, _mono, ColTextSecondary, TextAnchor.MiddleRight);
                PlaceTopRight(c.rectTransform, tmPad + colMem + colGpu, top, colCpu, tmRowH);
                c.horizontalOverflow = HorizontalWrapMode.Overflow;
                var g = MakeText(tmTable.transform, "Gpu_" + i, "", _mobile ? 22 : 13, _mono, ColTextSecondary, TextAnchor.MiddleRight);
                PlaceTopRight(g.rectTransform, tmPad + colMem, top, colGpu, tmRowH);
                g.horizontalOverflow = HorizontalWrapMode.Overflow;
                var m = MakeText(tmTable.transform, "Mem_" + i, "", _mobile ? 22 : 13, _mono, ColTextSecondary, TextAnchor.MiddleRight);
                PlaceTopRight(m.rectTransform, tmPad, top, colMem, tmRowH);
                m.horizontalOverflow = HorizontalWrapMode.Overflow;
                _tmRowDot[i] = dot;
                _tmRowName[i] = nm;
                _tmRowCpu[i] = c;
                _tmRowGpu[i] = g;
                _tmRowMem[i] = m;
            }
            var tmNote = MakeText(tmRoot, "Note", "Нагрузка обновляется во время тестов", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(tmNote.rectTransform, padX, tmTableTop + tmTableH + (_mobile ? 18f : 16f), innerW, _mobile ? 30f : 20f);
            tmNote.horizontalOverflow = HorizontalWrapMode.Overflow;

            // ===== APP 4: Build Doctor (8 installed parts + compatibility hints)
            var bdRoot = NewRect("BuildDoctorApp", wt);
            Stretch(bdRoot, 0f, 0f, 0f, 0f);
            _osAppRoots[4] = bdRoot.gameObject;
            float bdTop = contentTop;
            _bdSummary = MakeText(bdRoot, "Summary", "Установлено 0 из 8", _mobile ? 46 : 30, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_bdSummary.rectTransform, padX, bdTop - (_mobile ? 4f : 0f), innerW * 0.62f, _mobile ? 64f : 40f);
            _bdSummary.horizontalOverflow = HorizontalWrapMode.Overflow;
            _bdSummaryHint = MakeText(bdRoot, "SummaryHint", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_bdSummaryHint.rectTransform, padX, bdTop + (_mobile ? 64f : 42f), innerW, _mobile ? 32f : 22f);
            _bdSummaryHint.horizontalOverflow = HorizontalWrapMode.Overflow;
            float bdGridTop = bdTop + (_mobile ? 112f : 76f);
            float bdColGap = _mobile ? 20f : 16f;
            float bdRowH = _mobile ? 118f : 100f;
            float bdColW = (innerW - bdColGap) * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                int col = i % 2, row = i / 2;
                float x = padX + col * (bdColW + bdColGap);
                float top = bdGridTop + row * (bdRowH + 10f);
                var bc = MakeImage(bdRoot, "BdRow_" + i, _card, ColBar);
                PlaceTopLeft(bc.rectTransform, x, top, bdColW, bdRowH);
                AddRing(bc.transform, _ringCard, ColHairline);
                var cat = MakeText(bc.transform, "Cat", BdCategoryNames[i], _mobile ? 18 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
                PlaceTopLeft(cat.rectTransform, _mobile ? 22f : 16f, _mobile ? 12f : 10f, bdColW * 0.55f, _mobile ? 26f : 18f);
                cat.horizontalOverflow = HorizontalWrapMode.Overflow;
                var dot = MakeImage(bc.transform, "Dot", _circle, WithA(ColTextMuted, 0.28f));
                PlaceTopRight(dot.rectTransform, _mobile ? 22f : 16f, _mobile ? 19f : 15f, _mobile ? 10f : 7f, _mobile ? 10f : 7f);
                _bdDot[i] = dot;
                var st = MakeText(bc.transform, "Status", "", _mobile ? 18 : 12, _mono, ColTextMuted, TextAnchor.MiddleRight);
                PlaceTopRight(st.rectTransform, _mobile ? 42f : 32f, _mobile ? 12f : 10f, bdColW * 0.42f, _mobile ? 26f : 18f);
                st.horizontalOverflow = HorizontalWrapMode.Overflow;
                _bdStatus[i] = st;
                var nm = MakeText(bc.transform, "Name", "Не установлена", _mobile ? 28 : 18, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(nm.rectTransform, _mobile ? 22f : 16f, _mobile ? 40f : 32f, bdColW - (_mobile ? 44f : 32f), _mobile ? 38f : 26f);
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                _bdName[i] = nm;
                var bdSpecT = MakeText(bc.transform, "Specs", "", _mobile ? 21 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(bdSpecT.rectTransform, _mobile ? 22f : 16f, _mobile ? 78f : 60f, bdColW - (_mobile ? 44f : 32f), _mobile ? 30f : 22f);
                bdSpecT.horizontalOverflow = HorizontalWrapMode.Overflow;
                _bdSpec[i] = bdSpecT;
            }

            for (int i = 0; i < OsAppCount; i++) _osAppRoots[i].SetActive(i == 0);
            AddRing(win.transform, _ringCard, ColHairline);

            // ---- Start menu (above the window, below the taskbar)
            float menuW = _mobile ? 560f : 420f;
            float menuH = _mobile ? 800f : 532f;
            float sp = _mobile ? 24f : 16f;
            float menuX = _mobile ? 16f : 14f;
            var blockerImg = MakeImage(_osPanel, "StartBlocker", _rect, new Color(0f, 0f, 0f, 0f), true);
            Stretch(blockerImg.rectTransform, 0f, 0f, 0f, taskH);
            _osStartBlocker = blockerImg.rectTransform;
            MakeButton(blockerImg.gameObject, blockerImg, () => CloseStartMenu());
            _osStartBlocker.gameObject.SetActive(false);

            _osStartRoot = MakeImage(_osPanel, "StartMenu", _card, ColCard, true).rectTransform;
            Place(_osStartRoot, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(menuX, taskH + 10f), new Vector2(menuW, menuH));
            Transform sm = _osStartRoot;
            var smBrand = MakeText(sm, "Brand", "PC Expert OS", _mobile ? 20 : 12, _fontMed, ColAccent, TextAnchor.MiddleLeft);
            PlaceTopLeft(smBrand.rectTransform, sp, _mobile ? 24f : 16f, menuW - 2f * sp, _mobile ? 28f : 18f);
            smBrand.horizontalOverflow = HorizontalWrapMode.Overflow;
            _startOrderTitle = MakeText(sm, "OrderTitle", "", _mobile ? 28 : 15, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_startOrderTitle.rectTransform, sp, _mobile ? 58f : 38f, menuW - 2f * sp, _mobile ? 40f : 24f);
            _startOrderTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _startOrderClient = MakeText(sm, "OrderClient", "", _mobile ? 22 : 12, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            PlaceTopLeft(_startOrderClient.rectTransform, sp, _mobile ? 102f : 64f, menuW - 2f * sp, _mobile ? 32f : 18f);
            _startOrderClient.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddHairline(sm, _mobile ? 152f : 92f, sp);
            var smApps = MakeText(sm, "AppsLabel", "Приложения", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(smApps.rectTransform, sp, _mobile ? 170f : 104f, menuW - 2f * sp, _mobile ? 28f : 18f);
            smApps.horizontalOverflow = HorizontalWrapMode.Overflow;
            float rowTop0 = _mobile ? 206f : 130f;
            float smRowH = _mobile ? 84f : 56f;
            float smRowGap = _mobile ? 6f : 6f;
            float smRowW = menuW - 2f * sp;
            for (int i = 0; i < OsAppCount; i++)
            {
                var rbg = MakeImage(sm, "StartRow_" + i, _control, ColPanel, true);
                PlaceTopLeft(rbg.rectTransform, sp, rowTop0 + i * (smRowH + smRowGap), smRowW, smRowH);
                var rail = MakeImage(rbg.transform, "Rail", _small, WithA(ColAccent, 0f));
                Place(rail.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(4f, _mobile ? 32f : 24f));
                var icon = MakeIcon(rbg.transform, "Icon", OsAppIcons[i], ColTextSecondary, _mobile ? 28f : 18f,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 22f : 16f, 0f));
                var label = MakeText(rbg.transform, "Label", OsAppNames[i], _mobile ? 26 : 15, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 62f : 44f, 0f), new Vector2(smRowW - (_mobile ? 118f : 82f), _mobile ? 38f : 24f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var check = MakeIcon(rbg.transform, "Check", IconKind.Check, ColPositive, _mobile ? 24f : 16f,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(_mobile ? -18f : -14f, 0f));
                check.gameObject.SetActive(false);
                var ring = AddRing(rbg.transform, _ringControl, ColHairline);
                var hover = AddHover(rbg.transform, _control, Color.white);
                var fx = rbg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.04f;
                fx.pressAlpha = 0.07f;
                int appIdx = i;
                var btn = MakeButton(rbg.gameObject, rbg, () => OpenOsApp(appIdx));
                _osStartRows[i] = new OsAppWidget { bg = rbg, ring = ring, rail = rail, hover = hover, icon = icon, check = check, label = label, button = btn, fx = fx };
            }
            float lastRowBottom = rowTop0 + OsAppCount * (smRowH + smRowGap) - smRowGap;
            float smDiv2 = lastRowBottom + (_mobile ? 18f : 16f);
            AddHairline(sm, smDiv2, sp);
            float powerH = _mobile ? 72f : 44f;
            Image spbg, spring;
            Text splabel;
            UiButtonFx spfx;
            MakeLabelButton(sm, "StartPowerBtn", _control, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(sp, sp), new Vector2(smRowW, powerH),
                "Выключить ПК", _mobile ? 26 : 14, () => { CloseStartMenu(); _ctrl.PowerButtonPressed(); },
                out spbg, out spring, out splabel, out spfx);
            spbg.color = ColPanel;
            spring.color = ColHairlineStrong;
            splabel.color = ColNegative;
            AddRing(_osStartRoot, _ringCard, ColHairlineStrong);
            _osStartRoot.gameObject.SetActive(false);

            // ---- taskbar
            var tb = MakeImage(_osPanel, "Taskbar", _rect, Hex("#0f1013", 0.98f), true);
            _osTaskbar = tb.rectTransform;
            _osTaskbar.anchorMin = new Vector2(0f, 0f);
            _osTaskbar.anchorMax = new Vector2(1f, 0f);
            _osTaskbar.pivot = new Vector2(0.5f, 0f);
            _osTaskbar.anchoredPosition = Vector2.zero;
            _osTaskbar.sizeDelta = new Vector2(0f, taskH);
            var tbLine = MakeImage(tb.transform, "TopLine", _rect, ColHairline);
            tbLine.rectTransform.anchorMin = new Vector2(0f, 1f);
            tbLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            tbLine.rectTransform.pivot = new Vector2(0.5f, 1f);
            tbLine.rectTransform.anchoredPosition = Vector2.zero;
            tbLine.rectTransform.sizeDelta = new Vector2(0f, 1f);

            float startW = _mobile ? 156f : 100f;
            float startH = _mobile ? 56f : 36f;
            float startLeft = _mobile ? 12f : 10f;
            _startBtnBg = MakeImage(tb.transform, "StartBtn", _control, ColCard, true);
            Place(_startBtnBg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(startLeft + startW * 0.5f, 0f), new Vector2(startW, startH));
            float sq = _mobile ? 10f : 7f;
            float sqGap = _mobile ? 3f : 2.5f;
            float sqLeft = _mobile ? 16f : 14f;
            for (int k = 0; k < 4; k++)
            {
                int col = k % 2, row = k / 2;
                var pane = MakeImage(_startBtnBg.transform, "Pane_" + k, _rect, ColAccent);
                Place(pane.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(sqLeft + col * (sq + sqGap), (row == 0 ? 1f : -1f) * (sqGap * 0.5f + sq * 0.5f)), new Vector2(sq, sq));
            }
            var startTxt = MakeText(_startBtnBg.transform, "Text", "Пуск", _mobile ? 24 : 14, _fontMed, ColText, TextAnchor.MiddleLeft);
            Place(startTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 52f : 38f, 0f), new Vector2(_mobile ? 96f : 56f, _mobile ? 36f : 24f));
            startTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            _startBtnRing = AddRing(_startBtnBg.transform, _ringControl, ColHairline);
            var startHover = AddHover(_startBtnBg.transform, _control, Color.white);
            _startBtnFx = _startBtnBg.gameObject.AddComponent<UiButtonFx>();
            _startBtnFx.overlay = startHover;
            _startBtnFx.hoverAlpha = 0.05f;
            _startBtnFx.pressAlpha = 0.08f;
            _startBtn = MakeButton(_startBtnBg.gameObject, _startBtnBg, () => ToggleStartMenu());

            float tbW = _mobile ? 240f : 156f;
            float tbH = _mobile ? 54f : 36f;
            for (int i = 0; i < OsAppCount; i++)
            {
                var tbg = MakeImage(tb.transform, "TaskBtn_" + i, _control, ColCard, true);
                Place(tbg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-2000f, 0f), new Vector2(tbW, tbH));
                var rail = MakeImage(tbg.transform, "Rail", _small, WithA(ColAccent, 0f));
                Place(rail.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(_mobile ? 36f : 22f, 3f));
                var icon = MakeIcon(tbg.transform, "Icon", OsAppIcons[i], ColTextSecondary, _mobile ? 24f : 16f,
                    new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(_mobile ? 24f : 16f, 0f));
                var label = MakeText(tbg.transform, "Label", OsAppNames[i], _mobile ? 22 : 13, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 48f : 34f, 0f), new Vector2(tbW - (_mobile ? 58f : 42f), _mobile ? 32f : 20f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var ring = AddRing(tbg.transform, _ringControl, ColHairline);
                var hover = AddHover(tbg.transform, _control, Color.white);
                var fx = tbg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.05f;
                fx.pressAlpha = 0.08f;
                int appIdx = i;
                var btn = MakeButton(tbg.gameObject, tbg, () => OnTaskButtonClicked(appIdx));
                _osTaskBtns[i] = new OsAppWidget { bg = tbg, ring = ring, rail = rail, hover = hover, icon = icon, check = null, label = label, button = btn, fx = fx };
                tbg.gameObject.SetActive(false);
            }

            // tray: clock, power, minimize OS back to the workshop
            float trayMinW = _mobile ? 148f : 104f;
            float trayMinH = _mobile ? 52f : 36f;
            float trayRight = _mobile ? 14f : 10f;
            var trayMinBg = MakeImage(tb.transform, "OsMinBtn", _control, ColCard, true);
            Place(trayMinBg.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-(trayRight + trayMinW * 0.5f), 0f), new Vector2(trayMinW, trayMinH));
            MakeIcon(trayMinBg.transform, "Icon", IconKind.Minimize, ColTextSecondary, _mobile ? 24f : 16f,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 16f : 12f, 0f));
            var trayMinTxt = MakeText(trayMinBg.transform, "Text", "Свернуть", _mobile ? 20 : 13, _fontMed, ColTextSecondary, TextAnchor.MiddleLeft);
            Place(trayMinTxt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 48f : 34f, 0f), new Vector2(_mobile ? 96f : 64f, _mobile ? 30f : 20f));
            trayMinTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddRing(trayMinBg.transform, _ringControl, ColHairline);
            var trayMinHover = AddHover(trayMinBg.transform, _control, Color.white);
            var trayMinFx = trayMinBg.gameObject.AddComponent<UiButtonFx>();
            trayMinFx.overlay = trayMinHover;
            MakeButton(trayMinBg.gameObject, trayMinBg, () => { AudioDirector.Play(Sfx.Minimize, 0.5f); HideOS(); });

            float clockW = _mobile ? 92f : 60f;
            float clockRight = trayRight + trayMinW + (_mobile ? 18f : 14f);
            _osClock = MakeText(tb.transform, "Clock", "00:00", _mobile ? 22 : 13, _mono, ColText, TextAnchor.MiddleRight);
            Place(_osClock.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-clockRight, 0f), new Vector2(clockW, _mobile ? 32f : 20f));
            _osClock.horizontalOverflow = HorizontalWrapMode.Overflow;

            float powerW = _mobile ? 250f : 180f;
            float powerRight = clockRight + clockW + (_mobile ? 18f : 16f);
            _osPowerLine = MakeText(tb.transform, "PowerLine", "", _mobile ? 20 : 12, _mono, ColTextMuted, TextAnchor.MiddleRight);
            Place(_osPowerLine.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-powerRight, 0f), new Vector2(powerW, _mobile ? 28f : 18f));
            _osPowerLine.horizontalOverflow = HorizontalWrapMode.Overflow;

            AddRing(_osPanel, _ringPanel, ColHairline);
            _osRoot.SetActive(false);
        }

        private void UpdateOsClock()
        {
            if (_osClock == null) return;
            _osClock.text = _ctrl != null ? _ctrl.ClockText : System.DateTime.Now.ToString("HH:mm");
            if (_osWmSeason != null && _ctrl != null)
                _osWmSeason.text = string.IsNullOrEmpty(_ctrl.SeasonName) ? "" : _ctrl.SeasonName + " · " + _ctrl.ClockText;
        }

        private void UpdateOsStatic()
        {
            if (_ctrl == null || _osPanel == null) return;
            var order = _ctrl.Order;
            var state = _ctrl.State;
            if (_osDeskOrder != null) _osDeskOrder.text = order.Title;
            if (_osWall != null)
            {
                Season s = _ctrl.World != null ? _ctrl.World.CurrentSeason : Season.Winter;
                // barely-tinted graphite surfaces: the season is read from the world/monitor, not painted over the UI
                switch (s)
                {
                    case Season.Winter: _osWall.color = Hex("#0e1116"); break;
                    case Season.Spring: _osWall.color = Hex("#0e1211"); break;
                    case Season.Summer: _osWall.color = Hex("#11120f"); break;
                    default: _osWall.color = Hex("#12100e"); break;
                }
            }
            if (_startOrderTitle != null)
            {
                _startOrderTitle.text = order.Title;
                _startOrderClient.text = order.Client + " · " + order.City;
            }
            if (_osPowerLine != null) _osPowerLine.text = "Питание " + state.TotalPower + " Вт";
            UpdateOsClock();
            UpdateOsBuildDoctor();
        }

        private void UpdateOsBuildDoctor()
        {
            if (_ctrl == null || _bdSummary == null) return;
            var st = _ctrl.State;
            _bdSummary.text = "Установлено " + st.InstalledCount + " из 8";
            _bdSummary.color = ColText;
            if (st.IsComplete && st.PsuOk)
            {
                _bdSummaryHint.text = "Сборка готова · можно запускать";
                _bdSummaryHint.color = ColPositive;
            }
            else if (st.IsComplete && !st.PsuOk)
            {
                _bdSummaryHint.text = "Блок питания не тянет: нужно ≥ " + st.TotalPower + " Вт";
                _bdSummaryHint.color = ColNegative;
            }
            else
            {
                string missing = st.MissingText();
                _bdSummaryHint.text = "Цена " + Fmt(st.TotalPrice) + " ₽ · " + st.TotalPower + " Вт"
                    + (string.IsNullOrEmpty(missing) ? "" : " · осталось: " + missing);
                _bdSummaryHint.color = ColTextSecondary;
            }
            for (int i = 0; i < Catalog.Categories.Length && i < _bdName.Length; i++)
            {
                var cat = Catalog.Categories[i];
                var p = st.Get(cat);
                bool psuBad = cat == PartCategory.Psu && p != null && !st.PsuOk;
                if (p == null)
                {
                    _bdName[i].text = "Не установлена";
                    _bdName[i].color = ColTextMuted;
                    _bdSpec[i].text = "Ожидает деталь";
                    _bdSpec[i].color = ColTextMuted;
                    _bdStatus[i].text = "—";
                    _bdStatus[i].color = ColTextMuted;
                    _bdDot[i].color = WithA(ColTextMuted, 0.28f);
                }
                else
                {
                    _bdName[i].text = p.Name;
                    _bdName[i].color = ColText;
                    _bdSpec[i].text = p.Specs + (psuBad ? " · не хватает " + Mathf.Max(0, st.TotalPower - p.PsuWatts) + " Вт" : "");
                    _bdSpec[i].color = psuBad ? ColNegative : ColTextSecondary;
                    _bdStatus[i].text = psuBad ? "мало" : "установлено";
                    _bdStatus[i].color = psuBad ? ColNegative : ColTextMuted;
                    _bdDot[i].color = psuBad ? ColWarning : ColPositive;
                }
            }
        }

        private void ToggleStartMenu() { SetStartMenu(!_startOpen); }
        private void CloseStartMenu() { if (_startOpen) SetStartMenu(false); }

        private void SetStartMenu(bool open)
        {
            if (_startOpen == open && _osStartRoot != null && _osStartRoot.gameObject.activeSelf == open) return;
            bool changed = _startOpen != open;
            _startOpen = open;
            if (changed) AudioDirector.Play(open ? Sfx.Open : Sfx.Close, open ? 0.5f : 0.38f);
            if (_osStartRoot != null) _osStartRoot.gameObject.SetActive(open);
            if (_osStartBlocker != null) _osStartBlocker.gameObject.SetActive(open);
            UpdateOsStartButtonStyle();
        }

        private void UpdateOsStartButtonStyle()
        {
            if (_startBtnBg == null) return;
            _startBtnBg.color = _startOpen ? ColRaised : ColCard;
            if (_startBtnRing != null) _startBtnRing.color = _startOpen ? ColHairlineStrong : ColHairline;
        }

        private void UpdateOsAppSelection()
        {
            for (int i = 0; i < OsAppCount; i++)
            {
                bool sel = i == _osApp;
                bool buildReady = _ctrl != null && _ctrl.State.IsComplete && _ctrl.State.PsuOk;
                bool done = (i == 0 && _perfDone) || (i == 1 && _stabDone) || (i == 4 && buildReady);

                var sr = _osStartRows[i];
                if (sr != null)
                {
                    sr.bg.color = sel ? ColRaised : ColPanel;
                    sr.label.color = sel ? ColText : ColTextSecondary;
                    sr.icon.color = sel ? ColText : ColTextSecondary;
                    sr.rail.color = WithA(ColAccent, sel ? 1f : 0f);
                    sr.ring.color = sel ? ColHairlineStrong : ColHairline;
                    sr.check.gameObject.SetActive(done);
                    if (done) sr.check.color = ColPositive;
                }

                var di = _osDeskIcons[i];
                if (di != null)
                {
                    bool activeDesk = sel && _windowVisible;
                    di.bg.color = activeDesk ? WithA(ColCard, 0.72f) : WithA(ColCard, 0f);
                    di.ring.color = activeDesk ? ColHairline : ColClear;
                    di.tile.color = activeDesk ? Color.Lerp(ColRaised, ColAccent, 0.14f) : ColRaised;
                    di.tileRing.color = activeDesk ? ColHairlineStrong : ColHairline;
                    di.icon.color = activeDesk ? ColText : ColTextSecondary;
                    di.check.gameObject.SetActive(done);
                    if (done) di.check.color = ColPositive;
                }

                var tb = _osTaskBtns[i];
                if (tb != null)
                {
                    bool opened = _osOpened[i];
                    tb.bg.gameObject.SetActive(opened);
                    if (opened)
                    {
                        bool active = sel && _windowVisible;
                        tb.bg.color = active ? ColRaised : ColCard;
                        tb.label.color = active ? ColText : ColTextSecondary;
                        tb.icon.color = active ? ColText : ColTextSecondary;
                        tb.rail.color = WithA(ColAccent, active ? 1f : 0f);
                        tb.ring.color = active ? ColHairlineStrong : ColHairline;
                    }
                }

                if (_osAppRoots[i] != null) _osAppRoots[i].SetActive(sel);
            }
            if (_osWinRoot != null) _osWinRoot.gameObject.SetActive(_windowVisible);

            // pack opened-window buttons in the taskbar
            float curX = (_mobile ? 12f : 10f) + (_mobile ? 156f : 100f) + (_mobile ? 12f : 10f);
            float tbW = _mobile ? 240f : 156f;
            float tbGap = _mobile ? 8f : 6f;
            for (int i = 0; i < OsAppCount; i++)
            {
                if (!_osOpened[i] || _osTaskBtns[i] == null) continue;
                _osTaskBtns[i].bg.rectTransform.anchoredPosition = new Vector2(curX + tbW * 0.5f, 0f);
                curX += tbW + tbGap;
            }
            UpdateOsStartButtonStyle();
            UpdateOsTaskManager();
        }

        private void OpenOsApp(int idx)
        {
            if (idx < 0 || idx >= OsAppCount) return;
            bool restore = !_windowVisible;
            bool switched = _osApp != idx;
            _osApp = idx;
            _osOpened[idx] = true;
            _windowVisible = true;
            CloseStartMenu();
            if (restore) AudioDirector.Play(Sfx.Maximize, 0.48f);
            else if (switched) AudioDirector.Play(Sfx.Toggle, 0.5f);
            UpdateOsAppSelection();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsOrderChecks();
            UpdateOsMonitor();
        }

        private void OnTaskButtonClicked(int idx)
        {
            if (_osApp == idx && _windowVisible) { MinimizeOsWindow(); return; }
            OpenOsApp(idx);
        }

        private void MinimizeOsWindow()
        {
            if (!_windowVisible) return;
            AudioDirector.Play(Sfx.Minimize, 0.5f);
            _windowVisible = false;
            CloseStartMenu();
            UpdateOsAppSelection();
            UpdateOsMonitor();
        }

        private void CloseOsWindow()
        {
            if (!_windowVisible) return;
            AudioDirector.Play(Sfx.Close, 0.5f);
            _osOpened[_osApp] = false;
            _windowVisible = false;
            CloseStartMenu();
            UpdateOsAppSelection();
            UpdateOsMonitor();
        }

        private void UpdateOsHeader()
        {
            if (_osTitle == null) return;
            string title, sub, stateText;
            Color sc;
            switch (_osApp)
            {
                case 0:
                    title = "Мощность";
                    sub = "Проверка производительности сборки";
                    if (_osRunning == 0) { stateText = "Выполняется…"; sc = ColAccent; }
                    else if (_perfDone) { stateText = "Проверено"; sc = ColPositive; }
                    else { stateText = "Не проверялось"; sc = ColTextMuted; }
                    break;
                case 1:
                    title = "Стабильность";
                    sub = "Стресс-тест под нагрузкой";
                    if (_osRunning == 1) { stateText = "Выполняется…"; sc = ColAccent; }
                    else if (_stabDone) { stateText = "Проверено"; sc = ColPositive; }
                    else { stateText = "Не проверялось"; sc = ColTextMuted; }
                    break;
                case 2:
                    title = "Заказ";
                    sub = "Условия и проверки перед сдачей";
                    if (_perfDone && _stabDone) { stateText = "Проверки готовы"; sc = ColPositive; }
                    else { stateText = "Можно сдавать"; sc = ColTextSecondary; }
                    break;
                case 4:
                    title = "Сборка";
                    sub = "Комплектующие и совместимость";
                    {
                        var st = _ctrl != null ? _ctrl.State : null;
                        if (st != null && st.IsComplete && st.PsuOk) { stateText = "Готова к запуску"; sc = ColPositive; }
                        else if (st != null && st.IsComplete && !st.PsuOk) { stateText = "БП не тянет"; sc = ColWarning; }
                        else { stateText = st != null ? ("Собрано " + st.InstalledCount + " из 8") : "Нет данных"; sc = ColTextSecondary; }
                    }
                    break;
                case 3:
                default:
                    title = "Диспетчер задач";
                    sub = "Процессы и нагрузка на железо";
                    if (_osRunning >= 0) { stateText = "Идёт тест"; sc = ColAccent; }
                    else { stateText = "Система работает"; sc = ColPositive; }
                    break;
            }
            _osTitle.text = title;
            _osSubtitle.text = sub;
            _osStateText.text = stateText;
            _osStateText.color = sc;
            if (_winIcon != null)
            {
                _winIcon.sprite = _icons[OsAppIcons[_osApp]];
                _winIcon.color = ColTextSecondary;
            }
        }

        private void StyleOsAction(Button b, UiButtonFx fx, Image bg, Image ring, Text label, bool enabled, bool primary)
        {
            if (!enabled)
            {
                ApplyButtonStyle(b, fx, bg, ring, label, false, ColCard, ColDisabledText, ColHairline, Color.white);
                return;
            }
            ApplyButtonStyle(b, fx, bg, ring, label, true,
                primary ? ColText : ColRaised,
                primary ? ColInk : ColText,
                primary ? ColClear : ColHairlineStrong,
                primary ? ColInk : Color.white);
        }

        private void UpdateOsActionButtons()
        {
            if (_perfRunLabel != null)
            {
                if (_osRunning == 0) { _perfRunLabel.text = "Идёт проверка…"; StyleOsAction(_perfRunBtn, _perfRunFx, _perfRunBg, _perfRunRing, _perfRunLabel, false, false); }
                else if (_perfDone) { _perfRunLabel.text = "Повторить тест"; StyleOsAction(_perfRunBtn, _perfRunFx, _perfRunBg, _perfRunRing, _perfRunLabel, !_osBusy, false); }
                else { _perfRunLabel.text = "Запустить тест"; StyleOsAction(_perfRunBtn, _perfRunFx, _perfRunBg, _perfRunRing, _perfRunLabel, !_osBusy, true); }
            }
            if (_stabRunLabel != null)
            {
                if (_osRunning == 1) { _stabRunLabel.text = "Идёт стресс-тест…"; StyleOsAction(_stabRunBtn, _stabRunFx, _stabRunBg, _stabRunRing, _stabRunLabel, false, false); }
                else if (_stabDone) { _stabRunLabel.text = "Повторить тест"; StyleOsAction(_stabRunBtn, _stabRunFx, _stabRunBg, _stabRunRing, _stabRunLabel, !_osBusy, false); }
                else { _stabRunLabel.text = "Запустить стресс-тест"; StyleOsAction(_stabRunBtn, _stabRunFx, _stabRunBg, _stabRunRing, _stabRunLabel, !_osBusy, true); }
            }
            if (_orderSubmitLabel != null)
            {
                _orderSubmitLabel.text = "Показать заказчику";
                StyleOsAction(_orderSubmitBtn, _orderSubmitFx, _orderSubmitBg, _orderSubmitRing, _orderSubmitLabel, !_osBusy, true);
            }
        }

        private void UpdateOsOrderChecks()
        {
            if (_ctrl == null || _osOrderTitle == null) return;
            var order = _ctrl.Order;
            var state = _ctrl.State;
            _osOrderTitle.text = order.Title;
            _osOrderClient.text = order.Client + " · " + order.City;
            _osOrderDetails.text = order.Details;
            string reqs = "Бюджет ≤ " + Fmt(order.Budget) + " ₽\nБалл ≥ " + order.MinScore;
            if (order.Reqs != null)
                for (int i = 0; i < order.Reqs.Count; i++) reqs += "\n" + order.Reqs[i].Label;
            _osOrderReqs.text = reqs;

            _osCheckBudget.text = Fmt(state.TotalPrice) + " ₽ из " + Fmt(order.Budget) + " ₽";
            _osCheckBudget.color = state.TotalPrice <= order.Budget ? ColText : ColNegative;
            _osCheckScore.text = state.TotalPerf + " из ≥ " + order.MinScore;
            _osCheckScore.color = state.TotalPerf >= order.MinScore ? ColText : ColNegative;
            _osCheckPower.text = state.TotalPower + " Вт · БП " + state.PsuWatts + " Вт";
            _osCheckPower.color = state.PsuOk ? ColText : ColNegative;

            if (_perfDone && _perfMetrics != null)
            {
                _osCheckPerfStatus.text = _perfMetrics.Score + (_perfMetrics.TargetMet ? " · цель выполнена" : " · ниже цели");
                _osCheckPerfStatus.color = _perfMetrics.TargetMet ? ColPositive : ColNegative;
            }
            else
            {
                _osCheckPerfStatus.text = "не проверялось";
                _osCheckPerfStatus.color = ColTextMuted;
            }
            if (_stabDone && _stabMetrics != null)
            {
                _osCheckStabStatus.text = _stabMetrics.Stability + "% · " + _stabMetrics.Verdict.ToLowerInvariant();
                _osCheckStabStatus.color = _stabMetrics.Ok ? ColPositive : ColWarning;
            }
            else
            {
                _osCheckStabStatus.text = "не проверялось";
                _osCheckStabStatus.color = ColTextMuted;
            }
            UpdateOsBuildDoctor();
        }

        private static string FmtGb(float gb)
        {
            if (gb <= 0.001f) return "—";
            return gb.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " ГБ";
        }

        private static float ChartTempNorm(float temp)
        {
            return Mathf.InverseLerp(32f, 95f, temp);
        }

        private void UpdateOsTaskManager()
        {
            if (_ctrl == null || _tmCpuVal == null) return;
            var s = _ctrl.State;
            var cpu = s.Get(PartCategory.Cpu);
            var gpu = s.Get(PartCategory.Gpu);
            var ram = s.Get(PartCategory.Ram);

            int[] rowCpu = new int[TmRows];
            int[] rowGpu = new int[TmRows];
            float[] rowMem = new float[TmRows];
            string[] names = { "PC Expert OS", "Рабочий стол", "Мощность — тест", "Стабильность — стресс-тест", "Заказ — оформление", "Диспетчер задач" };
            rowCpu[0] = 1; rowGpu[0] = 0; rowMem[0] = 0.7f;
            rowCpu[1] = 1; rowGpu[1] = 0; rowMem[1] = 0.5f;
            rowCpu[2] = _osRunning == 0 ? 62 : (_osOpened[0] ? 1 : 0); rowGpu[2] = _osRunning == 0 ? 93 : 0; rowMem[2] = _osOpened[0] ? 0.4f : 0f;
            rowCpu[3] = _osRunning == 1 ? 100 : (_osOpened[1] ? 1 : 0); rowGpu[3] = _osRunning == 1 ? 21 : 0; rowMem[3] = _osOpened[1] ? 0.3f : 0f;
            rowCpu[4] = _osOpened[2] ? 1 : 0; rowGpu[4] = 0; rowMem[4] = _osOpened[2] ? 0.3f : 0f;
            rowCpu[5] = _osOpened[3] ? 1 : 0; rowGpu[5] = 0; rowMem[5] = _osOpened[3] ? 0.2f : 0f;

            int sumCpu = 0, sumGpu = 0;
            float sumMem = 0f;
            for (int i = 0; i < TmRows; i++)
            {
                sumCpu += rowCpu[i];
                sumGpu += rowGpu[i];
                sumMem += rowMem[i];
                if (_tmRowName[i] == null) continue;
                _tmRowName[i].text = names[i];
                _tmRowName[i].color = rowMem[i] > 0f ? ColText : ColTextMuted;
                _tmRowCpu[i].text = rowCpu[i] > 0 ? rowCpu[i] + "%" : "—";
                _tmRowGpu[i].text = rowGpu[i] > 0 ? rowGpu[i] + "%" : "—";
                _tmRowMem[i].text = FmtGb(rowMem[i]);
                bool hot = (i == 2 && _osRunning == 0) || (i == 3 && _osRunning == 1);
                if (_tmRowDot[i] != null) _tmRowDot[i].color = hot ? ColAccent : WithA(ColTextMuted, 0.3f);
            }

            int cpuLoad = Mathf.Clamp(sumCpu, 0, 100);
            int gpuLoad = Mathf.Clamp(sumGpu, 0, 100);
            int ramTotal = ram != null ? ram.RamGb : 0;
            int ramPct = ramTotal > 0 ? Mathf.RoundToInt(sumMem / ramTotal * 100f) : 0;
            int psuLoad = s.PsuWatts > 0 ? Mathf.RoundToInt(100f * s.TotalPower / s.PsuWatts) : 0;

            _tmCpuVal.text = cpuLoad + "%";
            _tmCpuSub.text = cpu != null ? cpu.Name : "—";
            _tmGpuVal.text = gpuLoad + "%";
            _tmGpuSub.text = gpu != null ? gpu.Name : "—";
            _tmRamVal.text = FmtGb(sumMem);
            _tmRamSub.text = "из " + ramTotal + " ГБ · " + ramPct + "%";
            _tmPsuVal.text = psuLoad + "%";
            _tmPsuSub.text = s.TotalPower + " Вт из " + s.PsuWatts + " Вт";
        }

        private void SetOsProgress(Image fill, float t)
        {
            if (fill == null) return;
            fill.rectTransform.sizeDelta = new Vector2(_osProgressW * Mathf.Clamp01(t), 6f);
        }

        private void RefreshOsTestViews()
        {
            if (_ctrl == null || _perfBig == null) return;
            var order = _ctrl.Order;

            // power test
            _perfTarget.text = "цель заказа ≥ " + order.MinScore;
            if (_perfDone && _perfMetrics != null)
            {
                var m = _perfMetrics;
                _perfBig.text = m.Score.ToString();
                _perfBig.color = m.TargetMet ? ColText : ColNegative;
                _perfVerdict.text = m.TargetMet
                    ? "Цель заказа выполнена"
                    : "Не хватает " + Mathf.Max(0, m.Target - m.Score) + " баллов до цели";
                _perfVerdict.color = m.TargetMet ? ColPositive : ColNegative;
                _perfCpuVal.text = m.CpuPerf.ToString();
                _perfCpuSub.text = m.CpuName;
                _perfGpuVal.text = m.GpuPerf.ToString();
                _perfGpuSub.text = m.GpuName;
                _perfFpsVal.text = "~" + m.Fps + " к/с";
                _perfFpsSub.text = "средний FPS в 1440p";
                _perfProgressLabel.text = "Готово · 100%";
                SetOsProgress(_perfProgressFill, 1f);
            }
            else
            {
                _perfBig.text = "—";
                _perfBig.color = ColTextMuted;
                _perfVerdict.text = "Запустите тест, чтобы измерить производительность сборки";
                _perfVerdict.color = ColTextSecondary;
                _perfCpuVal.text = "—";
                _perfCpuSub.text = "процессор";
                _perfGpuVal.text = "—";
                _perfGpuSub.text = "видеокарта";
                _perfFpsVal.text = "—";
                _perfFpsSub.text = "средний FPS в 1440p";
                _perfProgressLabel.text = "";
                SetOsProgress(_perfProgressFill, 0f);
            }

            // stability test
            if (_stabBig == null) return;
            _stabTarget.text = "норма ≥ 88%";
            if (_stabDone && _stabMetrics != null)
            {
                var m = _stabMetrics;
                _stabBig.text = m.Stability + "%";
                _stabBig.color = m.Ok ? ColText : ColWarning;
                _stabVerdict.text = m.Verdict + " — " + m.Summary;
                _stabVerdict.color = m.Ok ? ColPositive : ColWarning;
                _stabTempVal.text = m.CpuTemp + " °C";
                _stabTempSub.text = m.CoolerName;
                _stabLoadVal.text = m.PsuLoadPct + " %";
                _stabLoadSub.text = m.TotalPower + " Вт из " + m.PsuWatts + " Вт";
                _stabCoolVal.text = "+" + m.CoolerHeadroomW + " Вт";
                _stabCoolSub.text = "к TDP процессора";
                _stabProgressLabel.text = "Готово · 100%";
                SetOsProgress(_stabProgressFill, 1f);
                if (_stabChart != null)
                {
                    _stabChart.color = ColAccent;
                    if (_stabChartData.Count < 2)
                    {
                        _stabChartData.Clear();
                        _stabChartData.Add(ChartTempNorm(38f));
                        _stabChartData.Add(ChartTempNorm(m.CpuTemp));
                    }
                    _stabChart.SetValues(_stabChartData);
                }
                if (_stabChartNote != null)
                {
                    _stabChartNote.text = m.CpuTemp + " °C";
                    _stabChartNote.color = ColTextSecondary;
                }
            }
            else
            {
                _stabBig.text = "—";
                _stabBig.color = ColTextMuted;
                _stabVerdict.text = "Запустите стресс-тест, чтобы проверить нагрев и питание";
                _stabVerdict.color = ColTextSecondary;
                _stabTempVal.text = "—";
                _stabTempSub.text = "под нагрузкой";
                _stabLoadVal.text = "—";
                _stabLoadSub.text = "нагрузка на БП";
                _stabCoolVal.text = "—";
                _stabCoolSub.text = "к TDP процессора";
                _stabProgressLabel.text = "";
                SetOsProgress(_stabProgressFill, 0f);
                if (_stabChart != null)
                {
                    _stabChart.color = ColTextMuted;
                    _stabChart.SetFlat(ChartTempNorm(38f));
                }
                if (_stabChartNote != null)
                {
                    _stabChartNote.text = _osRunning == 1 ? "замер…" : "ожидает теста";
                    _stabChartNote.color = ColTextMuted;
                }
            }
        }

        private void UpdateOsMonitor()
        {
            if (_monOsRoot == null || _ctrl == null) return;
            if (!_ctrl.Powered || _ctrl.IsBooting) return;
            if (_resultRoot != null && _resultRoot.activeSelf) return;
            SetMonitorOsMode(true);
            if (_perfDone && _perfMetrics != null)
            {
                _monOsPerfStatus.text = _perfMetrics.Score.ToString();
                _monOsPerfStatus.color = _perfMetrics.TargetMet ? ColPositive : ColNegative;
            }
            else { _monOsPerfStatus.text = "—"; _monOsPerfStatus.color = ColTextMuted; }
            if (_stabDone && _stabMetrics != null)
            {
                _monOsStabStatus.text = _stabMetrics.Stability + "%";
                _monOsStabStatus.color = _stabMetrics.Ok ? ColPositive : ColWarning;
            }
            else { _monOsStabStatus.text = "—"; _monOsStabStatus.color = ColTextMuted; }
            if (_monOsOrderStatus != null)
            {
                _monOsOrderStatus.text = _ctrl.Order.ShortTitle;
                _monOsOrderStatus.color = ColTextSecondary;
            }
        }

        private void StopOsRoutine()
        {
            if (_osRoutine != null) { StopCoroutine(_osRoutine); _osRoutine = null; }
            _osToken++;
            _osBusy = false;
            _osRunning = -1;
            _stabChartData.Clear();
            AudioDirector.StopTestLoop();
        }

        public void ResetOsSession()
        {
            StopOsRoutine();
            _perfDone = false;
            _stabDone = false;
            _osApp = 0;
            _windowVisible = true;
            for (int i = 0; i < OsAppCount; i++) _osOpened[i] = false;
            _osOpened[0] = true;
            _perfMetrics = null;
            _stabMetrics = null;
            if (_osRoot == null) return;
            SetStartMenu(false);
            _stabChartData.Clear();
            RefreshOsTestViews();
            UpdateOsOrderChecks();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsAppSelection();
            UpdateOsBuildDoctor();
        }

        public void ShowOS(bool newSession = false)
        {
            if (_osRoot == null) return;
            if (newSession) ResetOsSession();
            if (_osAnim != null) { StopCoroutine(_osAnim); _osAnim = null; }
            bool wasActive = _osRoot.activeSelf;
            _osRoot.SetActive(true);
            if (!wasActive && !newSession) AudioDirector.Play(Sfx.Maximize, 0.5f);
            UpdateOsStatic();
            UpdateOsOrderChecks();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsAppSelection();
            if (wasActive)
            {
                _osGroup.alpha = 1f;
                _osPanel.anchoredPosition = Vector2.zero;
            }
            else
            {
                _osGroup.alpha = 0f;
                _osPanel.anchoredPosition = new Vector2(0f, _mobile ? -12f : -8f);
                _osAnim = StartCoroutine(OverlayEnterRoutine(_osGroup, _osPanel, Vector2.zero, 0.20f));
            }
            UpdateOsMonitor();
        }

        public void HideOS()
        {
            if (_osRoot == null) return;
            if (_osAnim != null) { StopCoroutine(_osAnim); _osAnim = null; }
            CloseStartMenu();
            if (_osRoot.activeSelf)
            {
                bool wasRunning = _osRoutine != null;
                StopOsRoutine();
                _osRoot.SetActive(false);
                if (wasRunning)
                {
                    RefreshOsTestViews();
                    UpdateOsHeader();
                    UpdateOsActionButtons();
                    UpdateOsOrderChecks();
                    UpdateOsAppSelection();
                }
            }
            UpdateOsMonitor();
        }

        public void ResumeOS()
        {
            if (_osRoot == null) return;
            if (!_osRoot.activeSelf) { ShowOS(false); return; }
            UpdateOsStatic();
            UpdateOsOrderChecks();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsAppSelection();
            UpdateOsBuildDoctor();
            UpdateOsMonitor();
        }

        private void StartPerfTest()
        {
            if (_osBusy) return;
            if (_osRoutine != null) StopCoroutine(_osRoutine);
            AudioDirector.Play(Sfx.TestStart, 0.55f, 1f);
            AudioDirector.StartTestLoop();
            _osRoutine = StartCoroutine(RunPerfRoutine(++_osToken));
        }

        private void StartStabilityTest()
        {
            if (_osBusy) return;
            if (_osRoutine != null) StopCoroutine(_osRoutine);
            AudioDirector.Play(Sfx.TestStart, 0.55f, 0.9f);
            AudioDirector.StartTestLoop();
            _osRoutine = StartCoroutine(RunStabilityRoutine(++_osToken));
        }

        private IEnumerator RunPerfRoutine(int token)
        {
            _osBusy = true;
            _osRunning = 0;
            _perfMetrics = PcDiagnostics.MeasurePerf(_ctrl.State, _ctrl.Order);
            _perfBig.text = "0";
            _perfBig.color = ColText;
            _perfTarget.text = "цель заказа ≥ " + _perfMetrics.Target;
            _perfVerdict.text = "Прогрев · загрузка процессора…";
            _perfVerdict.color = ColTextSecondary;
            _perfCpuVal.text = "—";
            _perfCpuSub.text = _perfMetrics.CpuName;
            _perfGpuVal.text = "—";
            _perfGpuSub.text = _perfMetrics.GpuName;
            _perfFpsVal.text = "—";
            _perfFpsSub.text = "средний FPS в 1440p";
            _perfProgressLabel.text = "Нагрузка · 0%";
            SetOsProgress(_perfProgressFill, 0f);
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsTaskManager();

            float dur = 2.6f, t = 0f;
            while (t < 1f)
            {
                if (token != _osToken) yield break;
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / dur);
                float e = EaseOut(t);
                SetOsProgress(_perfProgressFill, t);
                _perfBig.text = Mathf.RoundToInt(Mathf.Lerp(0f, _perfMetrics.Score, e)).ToString();
                _perfProgressLabel.text = "Нагрузка · " + Mathf.RoundToInt(t * 100f) + "%";
                _perfVerdict.text = t < 0.34f ? "Прогрев · загрузка процессора…" : (t < 0.68f ? "Тест видеокарты и памяти…" : "Расчёт индекса мощности…");
                yield return null;
            }
            if (token != _osToken) yield break;
            _perfDone = true;
            _osBusy = false;
            _osRunning = -1;
            _osRoutine = null;
            AudioDirector.StopTestLoop();
            AudioDirector.Play(Sfx.Tick, 0.5f, 1.1f);
            if (_perfMetrics.TargetMet) AudioDirector.Play(Sfx.Confirm, 0.75f);
            else AudioDirector.Play(Sfx.Error, 0.65f);
            RefreshOsTestViews();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsOrderChecks();
            UpdateOsAppSelection();
            UpdateOsMonitor();
        }

        private IEnumerator RunStabilityRoutine(int token)
        {
            _osBusy = true;
            _osRunning = 1;
            _stabMetrics = PcDiagnostics.MeasureStability(_ctrl.State);
            _stabChartData.Clear();
            _stabChartNextSample = 0f;
            if (_stabChart != null)
            {
                _stabChart.color = ColAccent;
                _stabChart.SetFlat(ChartTempNorm(38f));
            }
            if (_stabChartNote != null)
            {
                _stabChartNote.text = "38 °C";
                _stabChartNote.color = ColTextSecondary;
            }
            _stabBig.text = "100%";
            _stabBig.color = ColText;
            _stabTarget.text = "норма ≥ 88%";
            _stabVerdict.text = "Стресс-тест · проверяем нагрев и питание…";
            _stabVerdict.color = ColTextSecondary;
            _stabTempSub.text = _stabMetrics.CoolerName;
            _stabLoadSub.text = _stabMetrics.TotalPower + " Вт из " + _stabMetrics.PsuWatts + " Вт";
            _stabCoolSub.text = "к TDP процессора";
            _stabProgressLabel.text = "Нагрузка 100% · CPU 38 °C · БП 18%";
            SetOsProgress(_stabProgressFill, 0f);
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsTaskManager();

            float dur = 3.2f, t = 0f;
            while (t < 1f)
            {
                if (token != _osToken) yield break;
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / dur);
                float e = EaseOut(t);
                SetOsProgress(_stabProgressFill, t);
                int liveTemp = Mathf.RoundToInt(Mathf.Lerp(38f, _stabMetrics.CpuTemp, e));
                int liveLoad = Mathf.RoundToInt(Mathf.Lerp(18f, _stabMetrics.PsuLoadPct, e));
                int liveStab = Mathf.RoundToInt(Mathf.Lerp(100f, _stabMetrics.Stability, t));
                _stabBig.text = liveStab + "%";
                _stabTempVal.text = liveTemp + " °C";
                _stabLoadVal.text = liveLoad + " %";
                _stabCoolVal.text = "+" + _stabMetrics.CoolerHeadroomW + " Вт";
                _stabProgressLabel.text = "Нагрузка 100% · CPU " + liveTemp + " °C · БП " + liveLoad + "%";
                if (t >= _stabChartNextSample || t >= 1f)
                {
                    _stabChartNextSample = t + 0.035f;
                    _stabChartData.Add(ChartTempNorm(liveTemp));
                    if (_stabChartData.Count > 140) _stabChartData.RemoveAt(0);
                    if (_stabChart != null) _stabChart.SetValues(_stabChartData);
                    if (_stabChartNote != null) _stabChartNote.text = liveTemp + " °C";
                }
                yield return null;
            }
            if (token != _osToken) yield break;
            _stabDone = true;
            _osBusy = false;
            _osRunning = -1;
            _osRoutine = null;
            AudioDirector.StopTestLoop();
            AudioDirector.Play(Sfx.Tick, 0.5f, _stabMetrics.Ok ? 1.12f : 0.85f);
            if (_stabMetrics.Ok) AudioDirector.Play(Sfx.ConfirmSoft, 0.8f);
            else AudioDirector.Play(Sfx.Error, 0.65f);
            RefreshOsTestViews();
            UpdateOsHeader();
            UpdateOsActionButtons();
            UpdateOsOrderChecks();
            UpdateOsAppSelection();
            UpdateOsMonitor();
        }

        // ---------------------------------------------------------------- boot overlay
        private void BuildBoot(RectTransform root)
        {
            var bg = MakeImage(root, "BootOverlay", _rect, Hex("#07080a", 0.97f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _bootRoot = bg.gameObject;
            _bootGroup = bg.gameObject.AddComponent<CanvasGroup>();

            var panel = MakeImage(bg.transform, "Terminal", _panel, Hex("#131418", 1f));
            _bootPanel = panel.rectTransform;
            Place(_bootPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1160f, 688f));
            if (_mobile) _bootPanel.localScale = Vector3.one * 1.40f;

            var head = MakeText(panel.transform, "Head", "PC Expert BIOS · POST", 15, _mono, ColAccent, TextAnchor.MiddleLeft);
            PlaceTopLeft(head.rectTransform, 40f, 24f, 600f, 24f);
            head.horizontalOverflow = HorizontalWrapMode.Overflow;
            var ver = MakeText(panel.transform, "Ver", "UEFI 2.6", 13, _mono, ColTextMuted, TextAnchor.MiddleRight);
            PlaceTopRight(ver.rectTransform, 40f, 24f, 240f, 24f);
            ver.horizontalOverflow = HorizontalWrapMode.Overflow;
            var div = MakeImage(panel.transform, "Divider", _rect, ColHairline);
            div.rectTransform.anchorMin = new Vector2(0f, 1f);
            div.rectTransform.anchorMax = new Vector2(1f, 1f);
            div.rectTransform.pivot = new Vector2(0.5f, 1f);
            div.rectTransform.anchoredPosition = new Vector2(0f, -56f);
            div.rectTransform.sizeDelta = new Vector2(-80f, 1f);

            _bootText = MakeText(panel.transform, "BootText", "", 18, _mono, Hex("#d7dbe2"), TextAnchor.UpperLeft);
            Stretch(_bootText.rectTransform, 40f, 76f, 40f, 84f);
            _bootText.supportRichText = true;
            _bootText.lineSpacing = 1.08f;

            var track = MakeImage(panel.transform, "BarTrack", _pill, ColRaised);
            Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 52f), new Vector2(BootBarWidth, 6f));
            var fill = MakeImage(track.transform, "BarFill", _pill, ColAccent);
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.rectTransform.sizeDelta = new Vector2(0f, 6f);
            _bootFill = fill.rectTransform;

            _bootCaption = MakeText(panel.transform, "Caption", "Инициализация…", 13, _mono, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(_bootCaption.rectTransform, 40f, 636f, 700f, 20f);
            _bootCaption.horizontalOverflow = HorizontalWrapMode.Overflow;

            AddRing(panel.transform, _ringPanel, ColHairline);
            _bootRoot.SetActive(false);
        }

        public void BeginBoot()
        {
            if (_bootAnim != null) { StopCoroutine(_bootAnim); _bootAnim = null; }
            _bootRoot.SetActive(true);
            _bootText.text = "";
            SetBootProgress(0f);
            _bootCaption.text = "Инициализация оборудования…";
            _bootGroup.alpha = 0f;
            _bootPanel.anchoredPosition = new Vector2(0f, -8f);
            _bootAnim = StartCoroutine(OverlayEnterRoutine(_bootGroup, _bootPanel, Vector2.zero, 0.18f));
        }

        public void SetBootText(string text) { _bootText.text = text; }
        public void SetBootCaption(string text) { _bootCaption.text = text; }
        public void SetBootProgress(float p)
        {
            p = Mathf.Clamp01(p);
            _bootFill.sizeDelta = new Vector2(BootBarWidth * p, 6f);
        }
        public void HideBoot()
        {
            if (_bootAnim != null) { StopCoroutine(_bootAnim); _bootAnim = null; }
            _bootRoot.SetActive(false);
        }

        // ---------------------------------------------------------------- result modal
        private void BuildResult(RectTransform root)
        {
            var bg = MakeImage(root, "ResultOverlay", _rect, Hex("#050608", 0.78f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _resultRoot = bg.gameObject;
            _resultGroup = bg.gameObject.AddComponent<CanvasGroup>();

            var panelImg = MakeImage(bg.transform, "Panel", _panel, Hex("#131418", 0.995f), true);
            _resultPanel = panelImg.rectTransform;
            Place(_resultPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(808f, 526f));
            Transform panel = _resultPanel;

            _resDot = MakeImage(panel, "StatusDot", _circle, ColPositive);
            Place(_resDot.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -36f), new Vector2(8f, 8f));

            _resTitle = MakeText(panel, "Title", "", 28, _fontMed, ColText, TextAnchor.MiddleCenter);
            Place(_resTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(744f, 36f));
            _resTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resSubtitle = MakeText(panel, "Subtitle", "", 14, _fontReg, ColTextSecondary, TextAnchor.MiddleCenter);
            Place(_resSubtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(744f, 22f));
            _resSubtitle.horizontalOverflow = HorizontalWrapMode.Overflow;

            _resRows.Clear();
            for (int i = 0; i < 9; i++)
            {
                var row = MakeImage(panel, "Row_" + i, _control, ColCard);
                Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f - i * 56f), new Vector2(744f, 48f));
                var label = MakeText(row.transform, "Label", "", 14, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(300f, 24f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var value = MakeText(row.transform, "Value", "", 14, _mono, ColText, TextAnchor.MiddleRight);
                Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(360f, 24f));
                value.horizontalOverflow = HorizontalWrapMode.Overflow;
                var check = MakeIcon(row.transform, "Check", IconKind.Check, ColPositive, 18f,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f));
                AddRing(row.transform, _ringControl, ColHairline);
                _resRows.Add(new ResultRow { root = row.gameObject, rt = row.rectTransform, label = label, value = value, checkIcon = check });
            }

            _resVerdict = MakeText(panel, "Verdict", "", 16, _fontReg, ColTextSecondary, TextAnchor.MiddleCenter);
            Place(_resVerdict.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -326f), new Vector2(744f, 56f));
            _resVerdict.verticalOverflow = VerticalWrapMode.Overflow;
            _resPayment = MakeText(panel, "Payment", "", 16, _fontMed, ColPositive, TextAnchor.MiddleCenter);
            Place(_resPayment.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(744f, 24f));
            _resPayment.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resReview = MakeText(panel, "Review", "", 14, _fontReg, ColTextSecondary, TextAnchor.MiddleCenter);
            Place(_resReview.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(680f, 56f));
            _resReview.lineSpacing = 1.12f;
            _resReview.gameObject.SetActive(false);

            // secondary + primary actions
            _resSecondaryBg = MakeImage(panel, "RestartBtn", _control, ColRaised, true);
            Place(_resSecondaryBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-126f, 32f), new Vector2(240f, 48f));
            CenterPivot(_resSecondaryBg.rectTransform);
            _resSecondaryLabel = MakeText(_resSecondaryBg.transform, "Text", "Собрать заново", 15, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(_resSecondaryLabel.rectTransform, 12f, 0f, 12f, 0f);
            _resSecondaryLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resSecondaryRing = AddRing(_resSecondaryBg.transform, _ringControl, ColHairlineStrong);
            var restartHover = AddHover(_resSecondaryBg.transform, _control, Color.white);
            _resSecondaryFx = _resSecondaryBg.gameObject.AddComponent<UiButtonFx>();
            _resSecondaryFx.overlay = restartHover;
            _resSecondaryBtn = MakeButton(_resSecondaryBg.gameObject, _resSecondaryBg, () => _ctrl.ResultSecondaryAction());

            var contBg = MakeImage(panel, "ContinueBtn", _control, ColText, true);
            _resPrimaryBg = contBg;
            Place(contBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(126f, 32f), new Vector2(240f, 48f));
            CenterPivot(contBg.rectTransform);
            _resPrimaryLabel = MakeText(contBg.transform, "Text", "Продолжить", 15, _fontMed, ColInk, TextAnchor.MiddleCenter);
            Stretch(_resPrimaryLabel.rectTransform, 12f, 0f, 12f, 0f);
            _resPrimaryLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            _resPrimaryRing = AddRing(contBg.transform, _ringControl, ColClear);
            var contHover = AddHover(contBg.transform, _control, Color.white);
            _resPrimaryFx = contBg.gameObject.AddComponent<UiButtonFx>();
            _resPrimaryFx.overlay = contHover;
            _resPrimaryFx.overlayColor = ColInk;
            _resPrimaryFx.hoverAlpha = 0.06f;
            _resPrimaryFx.pressAlpha = 0.10f;
            _resPrimaryBtn = MakeButton(contBg.gameObject, contBg, () => _ctrl.ResultPrimaryAction());

            AddRing(_resultPanel, _ringPanel, ColHairline);
            _resultRoot.SetActive(false);
        }

        public void ShowResult(OrderDef order, BuildState state, bool budgetOk, bool scoreOk, bool paidNow, bool alreadyDone, bool hasNextOrder, int reviewStars, string reviewText)
        {
            if (_resultAnim != null) { StopCoroutine(_resultAnim); _resultAnim = null; }
            _resultRoot.SetActive(true);
            AudioDirector.Play(Sfx.Maximize, 0.45f);
            var labels = new List<string>();
            var values = new List<string>();
            var checks = new List<bool>();

            labels.Add("Стоимость сборки");
            values.Add(Fmt(state.TotalPrice) + " ₽ / бюджет " + Fmt(order.Budget) + " ₽");
            checks.Add(budgetOk);
            labels.Add("Балл производительности");
            values.Add(state.TotalPerf + " / нужно ≥ " + order.MinScore);
            checks.Add(scoreOk);
            labels.Add("Энергопотребление");
            values.Add(state.TotalPower + " Вт / БП " + state.PsuWatts + " Вт");
            checks.Add(true);

            bool reqsOk = true;
            var failed = new List<string>();
            if (order.Reqs != null)
            {
                for (int i = 0; i < order.Reqs.Count; i++)
                {
                    var req = order.Reqs[i];
                    string actual;
                    bool ok = OrderRules.IsSatisfied(order, state, req, out actual);
                    labels.Add(req.Label);
                    values.Add(ok ? actual : actual + " — не подходит");
                    checks.Add(ok);
                    if (!ok) { reqsOk = false; failed.Add(req.Label); }
                }
            }
            bool allOk = budgetOk && scoreOk && reqsOk;

            for (int i = 0; i < _resRows.Count; i++)
            {
                var row = _resRows[i];
                if (i >= labels.Count) { row.root.SetActive(false); continue; }
                row.root.SetActive(true);
                row.rt.anchoredPosition = new Vector2(0f, -142f - i * 56f);
                row.label.text = labels[i];
                row.value.text = values[i];
                row.checkIcon.sprite = _icons[checks[i] ? IconKind.Check : IconKind.Cross];
                row.checkIcon.color = checks[i] ? ColPositive : ColNegative;
                row.value.color = checks[i] ? ColText : ColNegative;
            }

            float verdictY = -(158f + 56f * labels.Count);
            _resVerdict.rectTransform.anchoredPosition = new Vector2(0f, verdictY);
            _resPayment.rectTransform.anchoredPosition = new Vector2(0f, verdictY - 64f);
            bool hasReview = allOk && !string.IsNullOrEmpty(reviewText);
            if (_resReview != null)
            {
                _resReview.gameObject.SetActive(hasReview);
                if (hasReview)
                {
                    _resReview.rectTransform.anchoredPosition = new Vector2(0f, verdictY - 110f);
                    _resReview.text = "Оценка заказчика: " + reviewStars + " из 5\n«" + reviewText + "»";
                    _resReview.color = ColTextSecondary;
                }
            }
            float panelH = 358f + 56f * labels.Count + (hasReview ? 82f : 0f);
            _resultPanel.sizeDelta = new Vector2(808f, panelH);
            float targetScale = _mobile ? Mathf.Min(1.50f, 1010f / panelH) : 1f;
            _resultPanel.localScale = Vector3.one * (targetScale * 0.985f);
            _resultPanel.anchoredPosition = new Vector2(0f, -8f * Mathf.Min(targetScale, 1.2f));
            _resultGroup.alpha = 0f;
            _resultAnim = StartCoroutine(ResultEnterRoutine(targetScale));

            _resTitle.text = allOk ? "Заказ выполнен" : "Заказ не выполнен";
            _resTitle.color = ColText;
            _resDot.color = allOk ? ColPositive : ColWarning;
            _resSubtitle.text = order.Title + " · " + order.Client + ", " + order.City;

            if (allOk)
            {
                _resVerdict.text = "Заказчик доволен сборкой";
                _resVerdict.color = ColTextSecondary;
            }
            else
            {
                var reasons = new List<string>();
                if (!budgetOk) reasons.Add("превышен бюджет");
                if (!scoreOk) reasons.Add("не хватает производительности");
                if (!reqsOk) reasons.Add("не выполнено: " + string.Join(", ", failed.ToArray()));
                _resVerdict.text = "Заказчик не принял работу — " + string.Join("; ", reasons.ToArray());
                _resVerdict.color = ColNegative;
            }

            if (allOk && paidNow)
            {
                _resPayment.text = "Оплата заказа +" + Fmt(order.Payment) + " ₽ · всего заработано " + Fmt(_ctrl.Earned) + " ₽";
                _resPayment.color = ColPositive;
            }
            else if (allOk && alreadyDone)
            {
                _resPayment.text = "Заказ уже выполнен ранее — оплата не начисляется";
                _resPayment.color = ColTextSecondary;
            }
            else
            {
                _resPayment.text = "Оплата не начислена";
                _resPayment.color = ColTextSecondary;
            }
            _resPrimaryLabel.text = "Продолжить";
            if (_resSecondaryBg != null) _resSecondaryBg.gameObject.SetActive(!allOk);
            if (_resSecondaryLabel != null) _resSecondaryLabel.text = "Собрать заново";
            if (_resPrimaryBg != null) _resPrimaryBg.rectTransform.anchoredPosition = new Vector2(allOk ? 0f : 126f, 56f);
            if (allOk) AudioDirector.Play(Sfx.Fanfare, 0.7f);
            else AudioDirector.Play(Sfx.ErrorLong, 0.65f);
        }

        private IEnumerator ResultEnterRoutine(float targetScale)
        {
            Vector3 target = Vector3.one * targetScale;
            Vector3 fromScale = Vector3.one * (targetScale * 0.985f);
            Vector2 fromPos = _resultPanel.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.22f);
                float e = EaseOut(t);
                _resultGroup.alpha = e;
                _resultPanel.localScale = Vector3.LerpUnclamped(fromScale, target, e);
                _resultPanel.anchoredPosition = Vector2.LerpUnclamped(fromPos, Vector2.zero, e);
                yield return null;
            }
            _resultGroup.alpha = 1f;
            _resultPanel.localScale = target;
            _resultPanel.anchoredPosition = Vector2.zero;
        }

        public void HideResult()
        {
            if (_resultAnim != null) { StopCoroutine(_resultAnim); _resultAnim = null; }
            _resultRoot.SetActive(false);
        }
        public bool IsResultOpen { get { return _resultRoot != null && _resultRoot.activeSelf; } }

        // ---------------------------------------------------------------- monitor world canvas
        private void BuildMonitorCanvas(WorkshopContext ctx)
        {
            var go = new GameObject("MonitorScreenCanvas", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(ctx.MonitorAnchor, false);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.001f;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(590f, 335f);
            rt.localPosition = ctx.MonitorScreenLocal;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            var bg = MakeImage(rt, "Bg", _rect, Hex("#0b0d10"));
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            var top = MakeImage(rt, "TopStrip", _rect, Hex("#171a1f"));
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.anchoredPosition = Vector2.zero;
            top.rectTransform.sizeDelta = new Vector2(0f, 32f);
            _monHeader = MakeText(top.transform, "Header", "PC Expert OS", 13, _mono, ColAccent, TextAnchor.MiddleLeft);
            Place(_monHeader.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(300f, 24f));
            _monHeader.horizontalOverflow = HorizontalWrapMode.Overflow;
            _monStatus = MakeText(top.transform, "Status", "System ready", 12, _mono, ColTextMuted, TextAnchor.MiddleRight);
            Place(_monStatus.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(260f, 24f));
            _monStatus.horizontalOverflow = HorizontalWrapMode.Overflow;

            _monMain = MakeText(rt, "Main", "0 / 8", 42, _fontMed, ColText, TextAnchor.MiddleCenter);
            Place(_monMain.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(560f, 64f));
            _monMain.horizontalOverflow = HorizontalWrapMode.Overflow;
            _monSub = MakeText(rt, "Sub", "Установлено деталей", 17, _fontReg, ColTextSecondary, TextAnchor.MiddleCenter);
            Place(_monSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(560f, 28f));
            _monSub.horizontalOverflow = HorizontalWrapMode.Overflow;

            var rail = MakeImage(rt, "BottomRail", _small, ColAccent);
            rail.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            rail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            rail.rectTransform.pivot = new Vector2(0.5f, 0f);
            rail.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            rail.rectTransform.sizeDelta = new Vector2(32f, 3f);
            _monRail = rail.gameObject;

            // Mini OS desktop shown on the physical monitor once the PC is powered on.
            var osRt = NewRect("OsDesktop", rt);
            Stretch(osRt, 0f, 0f, 0f, 0f);
            _monOsRoot = osRt.gameObject;
            string[] names = { "Мощность", "Стабильность", "Заказ" };
            IconKind[] kinds = { IconKind.Bars, IconKind.Pulse, IconKind.List };
            float[] xs = { -168f, 0f, 168f };
            for (int i = 0; i < 3; i++)
            {
                var tile = MakeImage(osRt, "Tile_" + i, _control, ColCard);
                Place(tile.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(xs[i], 24f), new Vector2(156f, 84f));
                AddRing(tile.transform, _ringControl, ColHairline);
                var label = MakeText(tile.transform, "Label", names[i], 14, _fontMed, ColText, TextAnchor.MiddleLeft);
                PlaceTopLeft(label.rectTransform, 12f, 10f, 108f, 22f);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                MakeIcon(tile.transform, "Icon", kinds[i], ColTextSecondary, 18f,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -12f));
                var st = MakeText(tile.transform, "Status", "—", 15, _mono, ColTextMuted, TextAnchor.MiddleLeft);
                PlaceTopLeft(st.rectTransform, 12f, 44f, 132f, 26f);
                st.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (i == 0) _monOsPerfStatus = st;
                else if (i == 1) _monOsStabStatus = st;
                else _monOsOrderStatus = st;
            }
            var hint = MakeText(osRt, "Hint", "Нажмите на экран, чтобы открыть ОС", 12, _fontReg, ColTextMuted, TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(560f, 18f));
            hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            _monOsRoot.SetActive(false);

            // subtle CRT scanlines + glass sheen overlay
            var glassGo = new GameObject("GlassOverlay", typeof(RectTransform));
            var glassRt = (RectTransform)glassGo.transform;
            glassRt.SetParent(rt, false);
            Stretch(glassRt, 0f, 0f, 0f, 0f);
            var glassImg = glassGo.AddComponent<Image>();
            glassImg.sprite = _rect;
            glassImg.color = Color.white;
            glassImg.raycastTarget = false;
            var overlayShader = Resources.Load<Shader>("Shaders/MonitorOverlay");
            if (overlayShader != null)
            {
                var glassMat = new Material(overlayShader);
                glassMat.SetFloat("_ScanlineCount", 176f);
                glassMat.SetFloat("_ScanlineIntensity", 0.07f);
                glassMat.SetFloat("_Sheen", 0.045f);
                glassMat.SetFloat("_Vignette", 0.28f);
                glassImg.material = glassMat;
            }
            else glassGo.SetActive(false);
        }

        private void SetMonitorOsMode(bool on)
        {
            if (_monOsRoot == null) return;
            _monMain.gameObject.SetActive(!on);
            _monSub.gameObject.SetActive(!on);
            if (_monRail != null) _monRail.SetActive(!on);
            _monOsRoot.SetActive(on);
            if (on)
            {
                _monHeader.text = "PC Expert OS";
                if (_monStatus != null) { _monStatus.text = "Система работает"; _monStatus.color = ColPositive; }
            }
        }

        public void SetMonitor(string main, string sub, Color mainColor, string header = null)
        {
            if (_monMain == null) return;
            SetMonitorOsMode(false);
            _monMain.text = main;
            _monMain.color = mainColor;
            _monSub.text = sub;
            if (header != null) _monHeader.text = header;
            if (_monStatus != null) { _monStatus.text = "System ready"; _monStatus.color = ColTextMuted; }
        }

        // ---------------------------------------------------------------- refresh
        public void Refresh()
        {
            if (_ctrl == null) return;
            var state = _ctrl.State;
            bool hasOrder = _ctrl.HasOrder;
            bool hasPc = _ctrl.HasDeskPc;
            var order = _ctrl.Order;
            var ao = _ctrl.CurrentOrder;

            if (_bottomBar != null)
            {
                float barW = _bottomBar.rect.width > 1f ? _bottomBar.rect.width : (_mobile ? 2344f : 1440f);
                float textW = Mathf.Max(260f, barW - (_mobile ? 948f : 616f));
                _selName.rectTransform.sizeDelta = new Vector2(textW, _mobile ? 42f : 28f);
                _selStatus.rectTransform.sizeDelta = new Vector2(textW, _mobile ? 30f : 20f);
            }

            // stats
            if (hasOrder)
            {
                bool budgetOk = state.TotalPrice <= order.Budget;
                _costValue.text = Fmt(state.TotalPrice) + " ₽";
                _costValue.color = budgetOk ? ColText : ColNegative;
                _costSub.text = "бюджет " + Fmt(order.Budget) + " ₽";
                _costSub.color = budgetOk ? ColTextMuted : ColNegative;
                _powerValue.text = state.TotalPower > 0 ? state.TotalPower + " Вт" : "—";
                _powerValue.color = ColText;
                bool psuOk = state.PsuOk;
                if (state.Has(PartCategory.Psu))
                {
                    _powerSub.text = "БП " + state.PsuWatts + " Вт";
                    _powerSub.color = psuOk ? ColTextMuted : ColNegative;
                }
                else { _powerSub.text = "БП не выбран"; _powerSub.color = ColTextMuted; }
                _scoreValue.text = state.TotalPerf.ToString();
                _scoreValue.color = state.TotalPerf >= order.MinScore ? ColPositive : ColText;
                _scoreSub.text = "цель ≥ " + order.MinScore;
                _scoreSub.color = ColTextMuted;
            }
            else
            {
                _costValue.text = "—"; _costValue.color = ColTextMuted;
                _costSub.text = "нет активного заказа"; _costSub.color = ColTextMuted;
                _powerValue.text = "—"; _powerValue.color = ColTextMuted;
                _powerSub.text = "—"; _powerSub.color = ColTextMuted;
                _scoreValue.text = "—"; _scoreValue.color = ColTextMuted;
                _scoreSub.text = "—"; _scoreSub.color = ColTextMuted;
            }

            int activeCount = _ctrl.ActiveOrders.Count;
            int orderIndex = _ctrl.OrderIndex;
            if (hasOrder)
            {
                if (_orderLabel != null) _orderLabel.text = "День " + _ctrl.Day + " · заказ " + (orderIndex + 1) + " из " + activeCount;
                if (_orderBtnText != null)
                {
                    _orderBtnText.text = _mobile
                        ? ((orderIndex + 1) + "/" + activeCount + " · " + order.ShortTitle)
                        : (order.ShortTitle + " · " + order.Client);
                    _orderBtnText.color = ColText;
                }
                _orderBrief.text = order.Brief;
            }
            else
            {
                if (_orderLabel != null) _orderLabel.text = "День " + _ctrl.Day + " · нет активных заказов";
                if (_orderBtnText != null) { _orderBtnText.text = "Нет заказа"; _orderBtnText.color = ColTextMuted; }
                _orderBrief.text = "Примите заказ в «Почте» — новые письма приходят после сна";
            }
            if (_orderBtnBg != null) _orderBtnBg.color = hasOrder ? ColRaised : ColCard;

            // category tabs
            foreach (var kv in _catButtons)
            {
                bool sel = kv.Key == _ctrl.Category;
                kv.Value.bg.color = sel ? ColRaised : ColCard;
                kv.Value.label.color = sel ? ColText : ColTextSecondary;
                kv.Value.rail.color = WithA(ColAccent, sel ? 1f : 0f);
                kv.Value.ring.color = sel ? ColHairlineStrong : ColHairline;
                bool has = state.Has(kv.Key);
                kv.Value.checkIcon.gameObject.SetActive(has);
                if (has) kv.Value.checkIcon.color = ColPositive;
            }

            // catalog cards: delivered parts of the current order only
            bool categoryChanged = !_hasShownCategory || _shownCategory != _ctrl.Category;
            _shownCategory = _ctrl.Category;
            _hasShownCategory = true;
            var list = ao != null ? _ctrl.DeliveredParts(ao, _ctrl.Category) : new List<PartDef>();
            float cardH = _cardSize.y, cardGap = _cardGap, cardW = _cardSize.x;
            float contentH = list.Count > 0 ? list.Count * cardH + (list.Count - 1) * cardGap + 8f : 0f;
            if (_cardsContent != null)
                _cardsContent.sizeDelta = new Vector2(0f, Mathf.Max(contentH, _cardsVpH));
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (i >= list.Count) { card.root.SetActive(false); card.part = null; continue; }
                card.root.SetActive(true);
                var crt = card.bg.rectTransform;
                crt.anchoredPosition = new Vector2(cardW * 0.5f, -i * (cardH + cardGap) - cardH * 0.5f);
                crt.sizeDelta = new Vector2(cardW, cardH);
                var p = list[i];
                card.part = p;
                card.name.text = p.Name;
                card.price.text = Fmt(p.Price) + " ₽";
                card.price.color = ColText;
                card.specs.text = p.Specs;
                bool installed = state.Get(p.Category) == p;
                string reason;
                if (installed)
                {
                    card.status.text = "Установлено в сборку";
                    card.status.color = ColPositive;
                    card.statusIcon.sprite = _icons[IconKind.Check];
                    card.statusIcon.color = ColPositive;
                }
                else if (state.CheckCompatibility(p, out reason))
                {
                    card.status.text = state.Has(p.Category) ? "В наличии · заменит текущую" : "В наличии · можно вставить";
                    card.status.color = ColTextSecondary;
                    card.statusIcon.sprite = _icons[IconKind.Check];
                    card.statusIcon.color = ColTextSecondary;
                }
                else
                {
                    card.status.text = "Несовместимо: " + reason;
                    card.status.color = ColNegative;
                    card.statusIcon.sprite = _icons[IconKind.Cross];
                    card.statusIcon.color = ColNegative;
                }
                bool sel = p == _ctrl.SelectedPart;
                card.bg.color = sel ? ColRaised : ColCard;
                card.ring.color = sel ? ColHairlineStrong : ColHairline;
                card.rail.color = WithA(ColAccent, sel ? 1f : 0f);
            }
            if (_catalogHeader != null) _catalogHeader.text = hasOrder ? "Детали заказа · " + order.ShortTitle : "Детали заказа";
            if (_catalogEmpty != null)
            {
                bool emptyList = list.Count == 0;
                _catalogEmpty.gameObject.SetActive(emptyList);
                if (emptyList)
                {
                    _catalogEmpty.text = ao == null
                        ? "Нет активного заказа.\nПримите заказ в «Почте», затем закажите детали в «Закупках»."
                        : "В этой категории пока нет деталей.\nЗакажите их в «Закупках» — доставка занимает 2–3 дня.";
                }
            }
            if (categoryChanged && _cardsScroll != null)
            {
                _cardsScroll.StopMovement();
                _cardsScroll.verticalNormalizedPosition = 1f;
            }

            // selected part block
            var selPart = _ctrl.SelectedPart;
            var cat = _ctrl.Category;
            bool hasInstalled = state.Has(cat);
            bool installedHere = selPart != null && state.Get(cat) == selPart;
            bool lockUi = _ctrl.IsBooting;
            var smart = _ctrl.GetSmartAction();
            bool smartAvail = !lockUi && smart.Kind != SmartActionKind.None;
            bool smartIsInstall = smart.Kind == SmartActionKind.InstallPart || smart.Kind == SmartActionKind.ReplacePsu;

            if (ao == null)
            {
                if (smartAvail)
                {
                    _selName.text = "Следующий шаг";
                    _selStatus.text = smart.Detail;
                    _selStatus.color = ColTextSecondary;
                }
                else
                {
                    _selName.text = hasPc ? "Нет деталей" : "Стол пуст";
                    _selStatus.text = hasPc ? "Закажите комплектующие в «Закупках»" : "Поставьте ПК на стол или примите заказ в «Почте»";
                    _selStatus.color = ColTextSecondary;
                }
            }
            else if (selPart == null)
            {
                if (smartAvail)
                {
                    _selName.text = "Следующий шаг";
                    _selStatus.text = smart.Detail;
                    _selStatus.color = ColTextSecondary;
                }
                else
                {
                    _selName.text = "Деталь не выбрана";
                    _selStatus.text = hasInstalled ? "В категории установлена деталь" : "В этой категории нет деталей на складе";
                    _selStatus.color = ColTextSecondary;
                }
            }
            else
            {
                _selName.text = selPart.Name;
                string reason;
                bool compat = state.CheckCompatibility(selPart, out reason);
                if (installedHere)
                {
                    _selStatus.text = "Установлена в сборку · " + selPart.Specs;
                    _selStatus.color = ColPositive;
                }
                else if (compat)
                {
                    _selStatus.text = (hasInstalled ? "В наличии · заменит установленную деталь · " : "В наличии · можно вставить в ПК · ") + selPart.Specs;
                    _selStatus.color = ColTextSecondary;
                }
                else
                {
                    _selStatus.text = "Несовместимо: " + reason;
                    _selStatus.color = ColNegative;
                }
            }

            bool complete = state.IsComplete && state.PsuOk;
            string compatReason;
            bool selCompatible = selPart != null && state.CheckCompatibility(selPart, out compatReason);
            bool canInstall = !lockUi && hasOrder && selPart != null && !installedHere && selCompatible;
            bool useSmart = !canInstall && smartAvail;
            _installUsesSmart = useSmart;
            if (canInstall)
            {
                _installLabel.text = hasInstalled ? "Заменить" : "Вставить в ПК";
                bool installPrimary = !complete;
                ApplyButtonStyle(_installBtn, _installFx, _installBg, _installRing, _installLabel, true,
                    installPrimary ? ColText : ColRaised,
                    installPrimary ? ColInk : ColText,
                    installPrimary ? ColClear : ColHairlineStrong,
                    installPrimary ? ColInk : Color.white);
            }
            else if (useSmart)
            {
                _installLabel.text = smart.Label;
                bool smartPrimary = smartIsInstall || smart.Kind == SmartActionKind.OpenMail || smart.Kind == SmartActionKind.OpenShop || smart.Kind == SmartActionKind.BringPcToDesk;
                ApplyButtonStyle(_installBtn, _installFx, _installBg, _installRing, _installLabel, true,
                    smartPrimary ? ColText : ColRaised,
                    smartPrimary ? ColInk : ColText,
                    smartPrimary ? ColClear : ColHairlineStrong,
                    smartPrimary ? ColInk : Color.white);
            }
            else
            {
                _installLabel.text = installedHere ? "Установлено" : (hasInstalled ? "Заменить" : "Вставить в ПК");
                ApplyButtonStyle(_installBtn, _installFx, _installBg, _installRing, _installLabel, false,
                    ColCard, ColDisabledText, ColHairline, Color.white);
            }

            bool canRemove = !lockUi && hasOrder && hasInstalled;
            ApplyButtonStyle(_removeBtn, _removeFx, _removeBg, _removeRing, _removeLabel, canRemove,
                ColRaised, ColNegative, ColHairlineStrong, Color.white);

            // power button
            if (!hasPc)
            {
                _powerLabel.text = "Включить ПК";
                ApplyButtonStyle(_powerBtn, _powerFx, _powerBg, _powerRing, _powerLabel, false, ColCard, ColDisabledText, ColHairline, Color.white);
                _powerHint.text = hasOrder ? "Поставьте ПК на стол" : "Нет активного заказа";
                _powerHint.color = ColTextMuted;
            }
            else if (_ctrl.Powered)
            {
                _powerLabel.text = "Выключить ПК";
                ApplyButtonStyle(_powerBtn, _powerFx, _powerBg, _powerRing, _powerLabel, !lockUi,
                    ColRaised, ColText, ColHairlineStrong, Color.white);
                _powerHint.text = "ПК работает";
                _powerHint.color = ColPositive;
            }
            else
            {
                _powerLabel.text = "Включить ПК";
                bool canPower = !lockUi && complete;
                ApplyButtonStyle(_powerBtn, _powerFx, _powerBg, _powerRing, _powerLabel, canPower,
                    ColText, ColInk, ColClear, ColInk);
                if (lockUi) { _powerHint.text = ""; }
                else if (!state.IsComplete)
                {
                    _powerHint.text = "Осталось деталей: " + state.MissingCategories().Count;
                    _powerHint.color = ColTextMuted;
                }
                else if (!state.PsuOk)
                {
                    _powerHint.text = "БП не потянет: нужно ≥ " + state.TotalPower + " Вт";
                    _powerHint.color = ColNegative;
                }
                else
                {
                    _powerHint.text = "Всё готово к запуску";
                    _powerHint.color = ColPositive;
                }
            }

            UpdateOrdersOverlay();
            if (_shopRoot != null && _shopRoot.activeSelf) UpdateShopView();
            if (_aptRoot != null && _aptRoot.activeSelf) UpdateApartmentView();
            UpdateViewLabels();
        }

        private void UpdateViewLabels()
        {
            if (_ctrl == null) return;
            string money = Fmt(_ctrl.Cash) + " ₽";
            string world = "День " + _ctrl.Day + " · " + _ctrl.ClockText + " · " + _ctrl.SeasonName;
            if (_viewInfoText != null) _viewInfoText.text = world + " · " + money;
            if (_walkInfoText != null)
                _walkInfoText.text = world + " · " + money + " · " + _ctrl.Apartment.Name
                    + " · заказов " + _ctrl.ActiveOrders.Count + "/" + _ctrl.Apartment.OrderCapacity
                    + " · ПК " + _ctrl.PcUnits.Count + "/" + _ctrl.Apartment.PcCapacity;
            if (_walkHintText != null)
                _walkHintText.text = _mobile
                    ? "Слева — движение, справа — обзор, «Действие» — взаимодействие"
                    : "WASD — идти · зажать мышь — смотреть · Shift — быстрее · E — действие";
        }

        // ---------------------------------------------------------------- view toggle + walk HUD
        private void BuildViewControls(RectTransform root)
        {
            var vt = NewRect("ViewControls", root);
            _viewToggleRoot = vt;
            vt.anchorMin = new Vector2(0f, 1f);
            vt.anchorMax = new Vector2(0f, 1f);
            vt.pivot = new Vector2(0f, 1f);
            vt.anchoredPosition = new Vector2(_mobile ? 1012f : 456f, _mobile ? -232f : -176f);
            vt.sizeDelta = new Vector2(760f, _mobile ? 60f : 36f);

            var walkBg = MakeImage(vt, "WalkBtn", _control, WithA(ColPanel, 0.94f), true);
            float bw = _mobile ? 190f : 164f, bh = _mobile ? 60f : 36f;
            PlaceTopLeft(walkBg.rectTransform, 0f, 0f, bw, bh);
            CenterPivot(walkBg.rectTransform);
            var walkTxt = MakeText(walkBg.transform, "T", _mobile ? "Ходить" : "Ходить по комнате", _mobile ? 22 : 13, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(walkTxt.rectTransform, 8f, 0f, 8f, 0f);
            walkTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddRing(walkBg.transform, _ringControl, ColHairlineStrong);
            var walkHover = AddHover(walkBg.transform, _control, Color.white);
            var walkFx = walkBg.gameObject.AddComponent<UiButtonFx>();
            walkFx.overlay = walkHover;
            MakeButton(walkBg.gameObject, walkBg, () => _ctrl.SetWalkMode(true));

            float infoX = bw + (_mobile ? 12f : 10f);
            var infoBg = MakeImage(vt, "InfoBg", _control, WithA(ColPanel, 0.78f));
            PlaceTopLeft(infoBg.rectTransform, infoX, 0f, _mobile ? 560f : 330f, bh);
            AddRing(infoBg.transform, _ringControl, ColHairline);
            _viewInfoText = MakeText(infoBg.transform, "T", "", _mobile ? 22 : 13, _mono, ColTextSecondary, TextAnchor.MiddleCenter);
            Stretch(_viewInfoText.rectTransform, 12f, 0f, 12f, 0f);
            _viewInfoText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildWalkHud(RectTransform root)
        {
            var hud = NewRect("WalkHud", root);
            Stretch(hud, 0f, 0f, 0f, 0f);
            _walkHudRoot = hud.gameObject;

            float topH = _mobile ? 84f : 64f;
            var top = MakeImage(hud, "Top", _rect, Hex("#101115", 0.94f), true);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.anchoredPosition = Vector2.zero;
            top.rectTransform.sizeDelta = new Vector2(0f, topH);
            var line = MakeImage(top.transform, "Line", _rect, ColHairline);
            line.rectTransform.anchorMin = new Vector2(0f, 0f); line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f); line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);

            _walkInfoText = MakeText(top.transform, "Info", "", _mobile ? 22 : 13, _mono, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_walkInfoText.rectTransform, _mobile ? 24f : 24f, (topH - (_mobile ? 34f : 22f)) * 0.5f, _mobile ? 1120f : 680f, _mobile ? 34f : 22f);
            _walkInfoText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // right-side buttons: К столу, Квартира, Закупки, Почта
            float bh = _mobile ? 56f : 36f;
            float y = (topH - bh) * 0.5f;
            float gap = _mobile ? 8f : 8f;
            float right = _mobile ? 20f : 24f;
            float wExit = _mobile ? 176f : 108f, wApt = _mobile ? 172f : 112f, wShop = _mobile ? 156f : 104f, wMail = _mobile ? 136f : 92f;
            int fs = _mobile ? 22 : 13;
            AddHudTopButton(top.transform, "ExitWalkBtn", "К столу", right, y, wExit, bh, fs, () => _ctrl.SetWalkMode(false));
            right += wExit + gap;
            AddHudTopButton(top.transform, "HudAptBtn", "Квартира", right, y, wApt, bh, fs, () => ShowApartmentOverlay());
            right += wApt + gap;
            AddHudTopButton(top.transform, "HudShopBtn", "Закупки", right, y, wShop, bh, fs, () => ShowShopOverlay());
            right += wShop + gap;
            AddHudTopButton(top.transform, "HudMailBtn", "Почта", right, y, wMail, bh, fs, () => ShowMailOverlay());

            // interaction prompt
            float pw = _mobile ? 980f : 640f;
            float ph = _mobile ? 76f : 48f;
            var promptBg = MakeImage(hud, "WalkPrompt", _control, WithA(ColPanel, 0.94f));
            _walkPromptBg = promptBg;
            Place(promptBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, _mobile ? 168f : 48f), new Vector2(pw, ph));
            AddRing(promptBg.transform, _ringControl, ColHairlineStrong);
            _walkPromptText = MakeText(promptBg.transform, "T", "", _mobile ? 26 : 15, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(_walkPromptText.rectTransform, 16f, 0f, 16f, 0f);
            _walkPromptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _walkPromptObj = promptBg.gameObject;
            _walkPromptObj.SetActive(false);

            // persistent controls hint
            _walkHintText = MakeText(hud, "Hint", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleCenter);
            _walkHintText.gameObject.SetActive(!_mobile);
            Place(_walkHintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1100f, 22f));
            _walkHintText.horizontalOverflow = HorizontalWrapMode.Overflow;

            if (_mobile)
            {
                var joyBase = MakeImage(hud, "Joystick", _circle, WithA(ColPanel, 0.55f));
                Place(joyBase.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 44f), new Vector2(240f, 240f));
                _walkJoystickObj = joyBase.gameObject;
                var knob = MakeImage(joyBase.transform, "Knob", _circle, WithA(ColRaised, 0.95f));
                Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96f, 96f));
                _walkJoyKnob = knob.rectTransform;

                _walkActionBtn = MakeLabelButton(hud, "WalkActionBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-44f, 48f), new Vector2(300f, 108f), "Действие", 28, () => _ctrl.WalkInteract(),
                    out _walkActionBg, out _walkActionRing, out _walkActionLabel, out _walkActionFx);
                _walkActionObj = _walkActionBg.gameObject;
            }

            _walkHudRoot.SetActive(false);
        }

        private Button AddHudTopButton(Transform parent, string name, string text, float right, float top, float w, float h, int fontSize, System.Action onClick)
        {
            var bg = MakeImage(parent, name, _control, ColCard, true);
            PlaceTopRight(bg.rectTransform, right, top, w, h);
            CenterPivot(bg.rectTransform);
            var txt = MakeText(bg.transform, "T", text, fontSize, _fontMed, ColText, TextAnchor.MiddleCenter);
            Stretch(txt.rectTransform, 8f, 0f, 8f, 0f);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            AddRing(bg.transform, _ringControl, ColHairline);
            var hover = AddHover(bg.transform, _control, Color.white);
            var fx = bg.gameObject.AddComponent<UiButtonFx>();
            fx.overlay = hover;
            return MakeButton(bg.gameObject, bg, onClick);
        }

        public void SetWalkMode(bool on)
        {
            if (_topBarRt != null) _topBarRt.gameObject.SetActive(!on);
            if (_catalogPanelRt != null) _catalogPanelRt.gameObject.SetActive(!on);
            if (_bottomBar != null) _bottomBar.gameObject.SetActive(!on);
            if (_viewToggleRoot != null) _viewToggleRoot.gameObject.SetActive(!on);
            if (_walkHudRoot != null) _walkHudRoot.SetActive(on);
            if (on && _walkJoyKnob != null) _walkJoyKnob.anchoredPosition = Vector2.zero;
            SetWalkPrompt(null, false);
            UpdateViewLabels();
        }

        public void SetWalkPrompt(string text, bool hasTarget)
        {
            if (_walkPromptText == null) return;
            bool show = !string.IsNullOrEmpty(text) && _walkHudRoot != null && _walkHudRoot.activeSelf;
            if (_walkPromptObj != null) _walkPromptObj.SetActive(show);
            if (show) _walkPromptText.text = text;
            if (_walkActionLabel != null)
            {
                ApplyButtonStyle(_walkActionBtn, _walkActionFx, _walkActionBg, _walkActionRing, _walkActionLabel, hasTarget,
                    ColText, ColInk, ColClear, ColInk);
            }
        }

        public bool IsOSOpen() { return _osRoot != null && _osRoot.activeSelf; }

        public bool IsAnyOverlayOpen
        {
            get
            {
                return (_ordersRoot != null && _ordersRoot.activeSelf)
                    || (_osRoot != null && _osRoot.activeSelf)
                    || (_shopRoot != null && _shopRoot.activeSelf)
                    || (_aptRoot != null && _aptRoot.activeSelf)
                    || (_bootRoot != null && _bootRoot.activeSelf)
                    || (_resultRoot != null && _resultRoot.activeSelf);
            }
        }

        public void CloseAllOverlaysForSleep()
        {
            if (_shopRoot != null) _shopRoot.SetActive(false);
            if (_aptRoot != null) _aptRoot.SetActive(false);
            if (_ordersRoot != null) _ordersRoot.SetActive(false);
        }

        // ---------------------------------------------------------------- shop overlay
        private void BuildShopOverlay(RectTransform root)
        {
            var bg = MakeImage(root, "ShopOverlay", _rect, Hex("#050608", 0.80f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _shopRoot = bg.gameObject;
            _shopGroup = bg.gameObject.AddComponent<CanvasGroup>();

            float pw = _mobile ? 2140f : 1280f;
            float ph = _mobile ? 1000f : 820f;
            _shopPanel = MakeImage(bg.transform, "Panel", _panel, Hex("#131418", 0.995f), true).rectTransform;
            Place(_shopPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(pw, ph));
            float pad = _mobile ? 24f : 28f;

            _shopTitle = MakeText(_shopPanel, "Title", "Закупки", _mobile ? 32 : 24, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_shopTitle.rectTransform, pad, _mobile ? 24f : 20f, 600f, _mobile ? 44f : 34f);
            _shopTitle.horizontalOverflow = HorizontalWrapMode.Overflow;

            float closeS = _mobile ? 72f : 40f;
            var closeBg = MakeImage(_shopPanel, "CloseBtn", _control, ColCard, true);
            if (_mobile) PlaceTopRight(closeBg.rectTransform, 24f, 24f, closeS, closeS);
            else PlaceTopRight(closeBg.rectTransform, 20f, 20f, closeS, closeS);
            CenterPivot(closeBg.rectTransform);
            MakeIcon(closeBg.transform, "Icon", IconKind.Close, ColTextSecondary, _mobile ? 30f : 18f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            AddRing(closeBg.transform, _ringControl, ColHairline);
            var closeHover = AddHover(closeBg.transform, _control, Color.white);
            var closeFx = closeBg.gameObject.AddComponent<UiButtonFx>();
            closeFx.overlay = closeHover;
            MakeButton(closeBg.gameObject, closeBg, () => HideShopOverlay());

            _shopStats = MakeText(_shopPanel, "Stats", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_shopStats.rectTransform, pad, 70f, pw - pad * 2f, 32f);
            else PlaceTopLeft(_shopStats.rectTransform, pad, 58f, pw - pad * 2f, 20f);
            _shopStats.horizontalOverflow = HorizontalWrapMode.Overflow;
            _shopPending = MakeText(_shopPanel, "Pending", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_shopPending.rectTransform, pad, 104f, pw - pad * 2f, 28f);
            else PlaceTopLeft(_shopPending.rectTransform, pad, 82f, pw - pad * 2f, 18f);
            _shopPending.horizontalOverflow = HorizontalWrapMode.Overflow;

            // category tabs
            float tabsTop = _mobile ? 146f : 114f;
            int tabCols = _mobile ? 4 : 8;
            float tabGap = 8f;
            float tabW = (pw - 2f * pad - (tabCols - 1) * tabGap) / tabCols;
            float tabH = _mobile ? 56f : 40f;
            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                var cat = Catalog.Categories[i];
                int col = i % tabCols, row = i / tabCols;
                var tbg = MakeImage(_shopPanel, "ShopTab_" + cat, _control, ColCard, true);
                PlaceTopLeft(tbg.rectTransform, pad + col * (tabW + tabGap), tabsTop + row * (tabH + tabGap), tabW, tabH);
                CenterPivot(tbg.rectTransform);
                var rail = MakeImage(tbg.transform, "Rail", _small, WithA(ColAccent, 0f));
                Place(rail.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(4f, _mobile ? 26f : 20f));
                var lbl = MakeText(tbg.transform, "Label", _mobile ? MobileCatNames[cat] : Catalog.CategoryNames[cat], _mobile ? 22 : 13, _fontMed, ColTextSecondary, TextAnchor.MiddleCenter);
                Stretch(lbl.rectTransform, _mobile ? 12f : 10f, 0f, 4f, 0f);
                lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
                var ring = AddRing(tbg.transform, _ringControl, ColHairline);
                var hover = AddHover(tbg.transform, _control, Color.white);
                var fx = tbg.gameObject.AddComponent<UiButtonFx>();
                fx.overlay = hover;
                fx.hoverAlpha = 0.04f;
                fx.pressAlpha = 0.07f;
                var btn = MakeButton(tbg.gameObject, tbg, () => SelectShopCategory(cat));
                _shopTabs[cat] = new OsAppWidget { bg = tbg, ring = ring, rail = rail, hover = hover, label = lbl, button = btn, fx = fx };
            }

            float vpX = pad;
            float vpY = tabsTop + (tabCols * tabH + (tabCols / (tabCols == 8 ? 8 : 4) - 1) * tabGap) + 14f;
            // explicit safe values for 1 row desktop / 2 rows mobile
            if (_mobile) vpY = tabsTop + 2f * tabH + tabGap + 14f;
            else vpY = tabsTop + tabH + 14f;
            float sbW = 4f;
            float vpW = pw - 2f * pad - sbW - 10f;
            float vpH = ph - vpY - 24f;
            float cardW = vpW;
            float cardH = _mobile ? 132f : 84f;
            float cardGap = _mobile ? 10f : 8f;
            float sbX = pw - pad - sbW;

            var viewportImg = MakeImage(_shopPanel, "ShopViewport", _rect, new Color(0f, 0f, 0f, 0f), true);
            _shopViewport = viewportImg.rectTransform;
            PlaceTopLeft(_shopViewport, vpX, vpY, vpW, vpH);
            _shopViewport.gameObject.AddComponent<RectMask2D>();
            _shopContent = NewRect("ShopContent", _shopViewport);
            _shopContent.anchorMin = new Vector2(0f, 1f);
            _shopContent.anchorMax = new Vector2(1f, 1f);
            _shopContent.pivot = new Vector2(0f, 1f);
            _shopContent.anchoredPosition = Vector2.zero;
            _shopContent.sizeDelta = new Vector2(0f, vpH);
            var scroll = _shopViewport.gameObject.AddComponent<ScrollRect>();
            _shopScroll = scroll;
            scroll.viewport = _shopViewport;
            scroll.content = _shopContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = _mobile ? 55f : 32f;
            var sbTrack = MakeImage(_shopPanel, "ShopScrollbar", _rect, Hex("#eef0f2", 0.07f), true);
            PlaceTopLeft(sbTrack.rectTransform, sbX, vpY, sbW, vpH);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            var handle = MakeImage(sbTrack.transform, "Handle", _rect, Hex("#eef0f2", 0.24f), true);
            handle.rectTransform.anchorMin = Vector2.zero; handle.rectTransform.anchorMax = Vector2.one;
            handle.rectTransform.offsetMin = Vector2.zero; handle.rectTransform.offsetMax = Vector2.zero;
            sb.handleRect = handle.rectTransform; sb.targetGraphic = handle; sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            for (int i = 0; i < MaxCards; i++)
            {
                var cbg = MakeImage(_shopContent, "ShopCard_" + i, _card, ColCard, true);
                Place(cbg.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                    new Vector2(cardW * 0.5f, -i * (cardH + cardGap) - cardH * 0.5f), new Vector2(cardW, cardH));
                var card = new ShopCardWidget { root = cbg.gameObject, bg = cbg };
                float leftX = _mobile ? 24f : 20f;
                card.name = MakeText(cbg.transform, "Name", "", _mobile ? 28 : 16, _fontMed, ColText, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(card.name.rectTransform, leftX, 14f, cardW - 600f, 40f);
                else PlaceTopLeft(card.name.rectTransform, leftX, 12f, cardW - 500f, 24f);
                card.name.horizontalOverflow = HorizontalWrapMode.Overflow;
                card.specs = MakeText(cbg.transform, "Specs", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                if (_mobile) PlaceTopLeft(card.specs.rectTransform, leftX, 56f, cardW - 560f, 32f);
                else PlaceTopLeft(card.specs.rectTransform, leftX, 42f, cardW - 440f, 20f);
                card.specs.horizontalOverflow = HorizontalWrapMode.Overflow;
                float btnW = _mobile ? 220f : 132f;
                float btnH = _mobile ? 76f : 40f;
                float btnRight = _mobile ? 24f : 12f;
                float priceW = _mobile ? 250f : 140f;
                float priceRight = btnRight + btnW + (_mobile ? 24f : 16f);
                card.price = MakeText(cbg.transform, "Price", "", _mobile ? 26 : 16, _mono, ColText, TextAnchor.MiddleRight);
                if (_mobile) PlaceTopRight(card.price.rectTransform, priceRight, 20f, priceW, 38f);
                else PlaceTopRight(card.price.rectTransform, priceRight, 14f, priceW, 24f);
                card.price.horizontalOverflow = HorizontalWrapMode.Overflow;
                card.delivery = MakeText(cbg.transform, "Delivery", "", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleRight);
                if (_mobile) PlaceTopRight(card.delivery.rectTransform, priceRight, 64f, priceW, 30f);
                else PlaceTopRight(card.delivery.rectTransform, priceRight, 42f, priceW, 18f);
                card.delivery.horizontalOverflow = HorizontalWrapMode.Overflow;
                card.orderBtn = MakeLabelButton(cbg.transform, "OrderBtn", _control, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-btnRight, 0f), new Vector2(btnW, btnH), "Заказать", _mobile ? 26 : 14,
                    () => { if (card.part != null) _ctrl.OrderPart(card.part); },
                    out card.orderBg, out card.orderRing, out card.orderLabel, out card.orderFx);
                card.ring = AddRing(cbg.transform, _ringCard, ColHairline);
                _shopCards.Add(card);
            }

            _shopEmpty = MakeText(_shopContent, "ShopEmpty", "", _mobile ? 26 : 15, _fontReg, ColTextMuted, TextAnchor.MiddleCenter);
            PlaceTopLeft(_shopEmpty.rectTransform, 0f, 80f, cardW, 180f);
            _shopEmpty.lineSpacing = 1.2f;
            _shopEmpty.gameObject.SetActive(false);

            AddRing(_shopPanel, _ringPanel, ColHairline);
            _shopRoot.SetActive(false);
        }

        public void ShowShopOverlay()
        {
            if (_shopRoot == null) return;
            if (_shopAnim != null) { StopCoroutine(_shopAnim); _shopAnim = null; }
            _shopRoot.SetActive(true);
            UpdateShopView();
            AudioDirector.Play(Sfx.Open, 0.42f);
            _shopGroup.alpha = 0f;
            _shopPanel.anchoredPosition = new Vector2(0f, _mobile ? -12f : -8f);
            _shopAnim = StartCoroutine(OverlayEnterRoutine(_shopGroup, _shopPanel, Vector2.zero, 0.20f));
        }

        public void HideShopOverlay()
        {
            if (_shopRoot == null) return;
            if (_shopAnim != null) { StopCoroutine(_shopAnim); _shopAnim = null; }
            _shopRoot.SetActive(false);
        }

        private void SelectShopCategory(PartCategory cat)
        {
            if (_shopCategory == cat) return;
            _shopCategory = cat;
            AudioDirector.Play(Sfx.Select, 0.4f);
            if (_shopScroll != null) { _shopScroll.StopMovement(); _shopScroll.verticalNormalizedPosition = 1f; }
            UpdateShopView();
        }

        private void UpdateShopView()
        {
            if (_shopRoot == null || !_shopRoot.activeSelf || _ctrl == null) return;
            var ao = _ctrl.CurrentOrder;
            if (ao == null)
            {
                _shopStats.text = "Нет активного заказа · примите заказ в «Почте»";
                _shopPending.text = "Доставка комплектующих занимает 2–3 дня";
            }
            else
            {
                int remaining = Mathf.Max(0, ao.Def.Budget - ao.Spent);
                _shopStats.text = "Заказ: " + ao.Def.ShortTitle + " · бюджет " + Fmt(ao.Def.Budget) + " ₽ · заказано " + Fmt(ao.Spent) + " ₽ · осталось " + Fmt(remaining) + " ₽";
                int pending = 0, nearest = int.MaxValue;
                for (int i = 0; i < ao.Parts.Count; i++)
                {
                    var op = ao.Parts[i];
                    if (op.Delivered) continue;
                    pending++;
                    if (op.ArriveDay < nearest) nearest = op.ArriveDay;
                }
                if (pending > 0)
                    _shopPending.text = "В пути: " + pending + " · ближайшая доставка: день " + nearest + " (" + GameController.DaysWord(Mathf.Max(0, nearest - _ctrl.Day)) + ")";
                else if (ao.Parts.Count == 0)
                    _shopPending.text = "Доставка занимает 2–3 дня · заказывайте детали в рамках бюджета заказа";
                else
                    _shopPending.text = "Все заказанные детали доставлены — заберите их из каталога «Детали заказа»";
            }

            foreach (var kv in _shopTabs)
            {
                bool sel = kv.Key == _shopCategory;
                kv.Value.bg.color = sel ? ColRaised : ColCard;
                kv.Value.label.color = sel ? ColText : ColTextSecondary;
                kv.Value.rail.color = WithA(ColAccent, sel ? 1f : 0f);
                kv.Value.ring.color = sel ? ColHairlineStrong : ColHairline;
            }

            var list = Catalog.ByCategory(_shopCategory);
            float cardH = _mobile ? 132f : 84f;
            float cardGap = _mobile ? 10f : 8f;
            float cardW = _shopCards.Count > 0 ? _shopCards[0].bg.rectTransform.sizeDelta.x : 1000f;
            float contentH = list.Count * cardH + Mathf.Max(0, list.Count - 1) * cardGap + 8f;
            if (_shopContent != null) _shopContent.sizeDelta = new Vector2(0f, contentH);
            int remainingBudget = ao != null ? ao.Def.Budget - ao.Spent : 0;
            for (int i = 0; i < _shopCards.Count; i++)
            {
                var card = _shopCards[i];
                if (i >= list.Count) { card.root.SetActive(false); card.part = null; continue; }
                card.root.SetActive(true);
                card.bg.rectTransform.anchoredPosition = new Vector2(cardW * 0.5f, -i * (cardH + cardGap) - cardH * 0.5f);
                var p = list[i];
                card.part = p;
                card.name.text = p.Name;
                card.specs.text = p.Specs;
                card.price.text = Fmt(p.Price) + " ₽";
                card.price.color = ColText;
                bool ordered = _ctrl.OrderHasPart(ao, p);
                OrderedPart op = null;
                if (ordered)
                {
                    for (int j = 0; j < ao.Parts.Count; j++) if (ao.Parts[j].Part == p) { op = ao.Parts[j]; break; }
                }
                bool canOrder = false;
                string bLabel = "Заказать";
                if (ao == null) { bLabel = "Нет заказа"; card.delivery.text = "Сначала примите заказ"; card.delivery.color = ColTextMuted; }
                else if (ordered)
                {
                    if (op != null && op.Delivered) { bLabel = "На складе"; card.delivery.text = "Доставлено"; card.delivery.color = ColPositive; }
                    else { bLabel = "Заказано"; card.delivery.text = "Прибудет день " + (op != null ? op.ArriveDay : 0); card.delivery.color = ColAccent; }
                }
                else if (p.Price > remainingBudget)
                {
                    bLabel = "Нет бюджета";
                    card.delivery.text = "Не хватает " + Fmt(p.Price - remainingBudget) + " ₽";
                    card.delivery.color = ColNegative;
                }
                else
                {
                    canOrder = true;
                    int days = _ctrl.DeliveryDays(p);
                    card.delivery.text = "Доставка " + GameController.DaysWord(days) + " · день " + (_ctrl.Day + days);
                    card.delivery.color = ColTextMuted;
                }
                card.orderLabel.text = bLabel;
                ApplyButtonStyle(card.orderBtn, card.orderFx, card.orderBg, card.orderRing, card.orderLabel, canOrder,
                    ColRaised, ColText, ColHairlineStrong, Color.white);
            }
            if (_shopEmpty != null)
            {
                _shopEmpty.gameObject.SetActive(list.Count == 0);
                if (list.Count == 0) _shopEmpty.text = "В этой категории нет комплектующих";
            }
        }

        // ---------------------------------------------------------------- apartment overlay
        private void BuildApartmentOverlay(RectTransform root)
        {
            var bg = MakeImage(root, "ApartmentOverlay", _rect, Hex("#050608", 0.80f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _aptRoot = bg.gameObject;
            _aptGroup = bg.gameObject.AddComponent<CanvasGroup>();

            float pw = _mobile ? 2020f : 1040f;
            float ph = _mobile ? 1000f : 760f;
            _aptPanel = MakeImage(bg.transform, "Panel", _panel, Hex("#131418", 0.995f), true).rectTransform;
            Place(_aptPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(pw, ph));
            float pad = _mobile ? 28f : 24f;
            Transform pt = _aptPanel;

            var title = MakeText(pt, "Title", "Квартира", _mobile ? 34 : 24, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(title.rectTransform, pad, _mobile ? 24f : 20f, 500f, _mobile ? 48f : 34f);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;

            float closeS = _mobile ? 72f : 40f;
            var closeBg = MakeImage(pt, "CloseBtn", _control, ColCard, true);
            if (_mobile) PlaceTopRight(closeBg.rectTransform, 24f, 24f, closeS, closeS);
            else PlaceTopRight(closeBg.rectTransform, 20f, 20f, closeS, closeS);
            CenterPivot(closeBg.rectTransform);
            MakeIcon(closeBg.transform, "Icon", IconKind.Close, ColTextSecondary, _mobile ? 30f : 18f, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            AddRing(closeBg.transform, _ringControl, ColHairline);
            var closeHover = AddHover(closeBg.transform, _control, Color.white);
            var closeFx = closeBg.gameObject.AddComponent<UiButtonFx>();
            closeFx.overlay = closeHover;
            MakeButton(closeBg.gameObject, closeBg, () => HideApartmentOverlay());

            _aptStats = MakeText(pt, "Stats", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(_aptStats.rectTransform, pad, 74f, pw - 720f, 32f);
            else PlaceTopLeft(_aptStats.rectTransform, pad, 58f, pw - 420f, 20f);
            _aptStats.horizontalOverflow = HorizontalWrapMode.Overflow;

            _aptMoney = MakeText(pt, "Money", "", _mobile ? 22 : 13, _mono, ColPositive, TextAnchor.MiddleRight);
            if (_mobile) PlaceTopRight(_aptMoney.rectTransform, 24f + closeS + 20f, 74f, 520f, 32f);
            else PlaceTopRight(_aptMoney.rectTransform, 20f + closeS + 16f, 58f, 300f, 20f);
            _aptMoney.horizontalOverflow = HorizontalWrapMode.Overflow;

            float top = _mobile ? 118f : 94f;
            _aptTierName = MakeText(pt, "Tier", "", _mobile ? 34 : 22, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_aptTierName.rectTransform, pad, top, pw - 2f * pad, _mobile ? 48f : 32f);
            _aptTierName.horizontalOverflow = HorizontalWrapMode.Overflow;
            _aptPerk = MakeText(pt, "Perk", "", _mobile ? 24 : 14, _fontMed, ColAccent, TextAnchor.MiddleLeft);
            PlaceTopLeft(_aptPerk.rectTransform, pad, top + (_mobile ? 48f : 34f), pw - 2f * pad, _mobile ? 34f : 22f);
            _aptPerk.horizontalOverflow = HorizontalWrapMode.Overflow;
            _aptDesc = MakeText(pt, "Desc", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(_aptDesc.rectTransform, pad, top + (_mobile ? 88f : 60f), pw - 2f * pad, _mobile ? 68f : 40f);
            _aptDesc.verticalOverflow = VerticalWrapMode.Truncate;

            // upgrade card
            float ucTop = _mobile ? 280f : 208f;
            float ucH = _mobile ? 236f : 96f;
            float ucW = pw - 2f * pad;
            var ucard = MakeImage(pt, "UpgradeCard", _card, ColBar);
            PlaceTopLeft(ucard.rectTransform, pad, ucTop, ucW, ucH);
            AddRing(ucard.transform, _ringCard, ColHairline);
            float ucPad = _mobile ? 24f : 18f;
            _aptNextTitle = MakeText(ucard.transform, "NextTitle", "", _mobile ? 26 : 16, _fontMed, ColText, TextAnchor.MiddleLeft);
            PlaceTopLeft(_aptNextTitle.rectTransform, ucPad, _mobile ? 20f : 14f, ucW - (_mobile ? 48f : 320f), _mobile ? 36f : 24f);
            _aptNextTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _aptNextDesc = MakeText(ucard.transform, "NextDesc", "", _mobile ? 22 : 13, _fontReg, ColTextSecondary, TextAnchor.UpperLeft);
            PlaceTopLeft(_aptNextDesc.rectTransform, ucPad, _mobile ? 60f : 40f, ucW - (_mobile ? 420f : 330f), _mobile ? 150f : 44f);
            _aptNextDesc.verticalOverflow = VerticalWrapMode.Truncate;
            float upW = _mobile ? 380f : 260f;
            float upH = _mobile ? 72f : 48f;
            _aptUpgradeBtn = MakeLabelButton(ucard.transform, "UpgradeBtn", _control, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-ucPad, _mobile ? 20f : 24f), new Vector2(upW, upH), "Улучшить", _mobile ? 26 : 14,
                () => _ctrl.UpgradeApartment(), out _aptUpgradeBg, out _aptUpgradeRing, out _aptUpgradeLabel, out _aptUpgradeFx);

            // sleep row
            float sleepTop = _mobile ? 534f : 320f;
            float sleepW = _mobile ? 760f : 380f;
            float sleepH = _mobile ? 76f : 48f;
            _aptSleepBtn = MakeLabelButton(pt, "SleepBtn", _control, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(pad, -sleepTop), new Vector2(sleepW, sleepH), "Поспать до утра", _mobile ? 26 : 14,
                () => _ctrl.SleepUntilMorning(), out _aptSleepBg, out _aptSleepRing, out _aptSleepLabel, out _aptSleepFx);
            ApplyButtonStyle(_aptSleepBtn, _aptSleepFx, _aptSleepBg, _aptSleepRing, _aptSleepLabel, true, ColRaised, ColText, ColHairlineStrong, Color.white);
            var sleepHint = MakeText(pt, "SleepHint", "Сон открывает новый день: приходят доставки и письма, идут сроки заказов", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            if (_mobile) PlaceTopLeft(sleepHint.rectTransform, pad + sleepW + 24f, sleepTop + 20f, pw - 2f * pad - sleepW - 24f, 60f);
            else PlaceTopLeft(sleepHint.rectTransform, pad + sleepW + 20f, sleepTop + 13f, pw - 2f * pad - sleepW - 20f, 22f);
            sleepHint.horizontalOverflow = _mobile ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;

            // PCs section
            float pcLabelTop = _mobile ? 632f : 388f;
            var pcLabel = MakeText(pt, "PcLabel", "Компьютеры", _mobile ? 20 : 12, _fontReg, ColTextMuted, TextAnchor.MiddleLeft);
            PlaceTopLeft(pcLabel.rectTransform, pad, pcLabelTop, 400f, _mobile ? 28f : 18f);
            pcLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            float rowTop = _mobile ? 668f : 412f;
            float rowH = _mobile ? 64f : 66f;
            float rowGap = 6f;
            for (int i = 0; i < 4; i++)
            {
                var rbg = MakeImage(pt, "PcRow_" + i, _card, ColCard);
                PlaceTopLeft(rbg.rectTransform, pad, rowTop + i * (rowH + rowGap), ucW, rowH);
                AddRing(rbg.transform, _ringCard, ColHairline);
                var rtitle = MakeText(rbg.transform, "Title", "", _mobile ? 22 : 15, _fontMed, ColText, TextAnchor.MiddleLeft);
                PlaceTopLeft(rtitle.rectTransform, _mobile ? 22f : 16f, _mobile ? 3f : 8f, ucW - (_mobile ? 320f : 260f), _mobile ? 32f : 22f);
                rtitle.horizontalOverflow = HorizontalWrapMode.Overflow;
                var rsub = MakeText(rbg.transform, "Sub", "", _mobile ? 18 : 12, _fontReg, ColTextSecondary, TextAnchor.MiddleLeft);
                PlaceTopLeft(rsub.rectTransform, _mobile ? 22f : 16f, _mobile ? 34f : 32f, ucW - (_mobile ? 320f : 260f), _mobile ? 24f : 20f);
                rsub.horizontalOverflow = HorizontalWrapMode.Overflow;
                Image bbg, bring;
                Text blabel;
                UiButtonFx bfx;
                var row = new AptPcRowWidget();
                row.btn = MakeLabelButton(rbg.transform, "RowBtn", _control, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-(_mobile ? 14f : 12f), 0f), new Vector2(_mobile ? 250f : 190f, _mobile ? 52f : 42f), "", _mobile ? 22 : 13,
                    () => { if (row.orderUid > 0) { if (row.built) _ctrl.BringOrderToDesk(row.orderUid); } },
                    out bbg, out bring, out blabel, out bfx);
                row.root = rbg.gameObject;
                row.title = rtitle;
                row.sub = rsub;
                row.btnBg = bbg; row.btnRing = bring; row.btnLabel = blabel; row.btnFx = bfx;
                _aptRows.Add(row);
            }

            AddRing(_aptPanel, _ringPanel, ColHairline);
            _aptRoot.SetActive(false);
        }

        public void ShowApartmentOverlay()
        {
            if (_aptRoot == null) return;
            if (_aptAnim != null) { StopCoroutine(_aptAnim); _aptAnim = null; }
            _aptRoot.SetActive(true);
            UpdateApartmentView();
            AudioDirector.Play(Sfx.Open, 0.42f);
            _aptGroup.alpha = 0f;
            _aptPanel.anchoredPosition = new Vector2(0f, _mobile ? -12f : -8f);
            _aptAnim = StartCoroutine(OverlayEnterRoutine(_aptGroup, _aptPanel, Vector2.zero, 0.20f));
        }

        public void HideApartmentOverlay()
        {
            if (_aptRoot == null) return;
            if (_aptAnim != null) { StopCoroutine(_aptAnim); _aptAnim = null; }
            _aptRoot.SetActive(false);
        }

        private void UpdateApartmentView()
        {
            if (_aptRoot == null || !_aptRoot.activeSelf || _ctrl == null) return;
            var tier = _ctrl.Apartment;
            _aptStats.text = "День " + _ctrl.Day + " · ПК " + _ctrl.PcUnits.Count + " из " + tier.PcCapacity + " · заказов " + _ctrl.ActiveOrders.Count + " из " + tier.OrderCapacity;
            _aptMoney.text = "В кассе: " + Fmt(_ctrl.Cash) + " ₽";
            _aptTierName.text = "Уровень " + (_ctrl.ApartmentLevel + 1) + " · " + tier.Name;
            _aptPerk.text = tier.Perk;
            _aptDesc.text = tier.Description;

            bool max = _ctrl.ApartmentLevel >= Apartments.Tiers.Length - 1;
            if (max)
            {
                _aptNextTitle.text = "Максимальный уровень";
                _aptNextDesc.text = "Квартира полностью улучшена: больше мест для ПК и заказов уже не появится.";
                _aptUpgradeLabel.text = "Максимум";
                ApplyButtonStyle(_aptUpgradeBtn, _aptUpgradeFx, _aptUpgradeBg, _aptUpgradeRing, _aptUpgradeLabel, false, ColCard, ColDisabledText, ColHairline, Color.white);
            }
            else
            {
                var next = Apartments.Tiers[_ctrl.ApartmentLevel + 1];
                _aptNextTitle.text = "Улучшить до «" + next.Name + "»";
                _aptNextDesc.text = next.Perk + " · " + next.Description;
                bool afford = _ctrl.Cash >= tier.UpgradeCost;
                _aptUpgradeLabel.text = "Улучшить · " + Fmt(tier.UpgradeCost) + " ₽";
                bool lockUi = _ctrl.IsBooting;
                ApplyButtonStyle(_aptUpgradeBtn, _aptUpgradeFx, _aptUpgradeBg, _aptUpgradeRing, _aptUpgradeLabel, afford && !lockUi,
                    ColText, ColInk, ColClear, ColInk);
            }

            _aptSleepLabel.text = "Поспать до утра · День " + _ctrl.Day + " → " + (_ctrl.Day + 1);
            bool canSleep = !_ctrl.IsBooting;
            ApplyButtonStyle(_aptSleepBtn, _aptSleepFx, _aptSleepBg, _aptSleepRing, _aptSleepLabel, canSleep, ColRaised, ColText, ColHairlineStrong, Color.white);

            for (int i = 0; i < _aptRows.Count; i++)
            {
                var row = _aptRows[i];
                var ao = i < _ctrl.ActiveOrders.Count ? _ctrl.ActiveOrders[i] : null;
                if (ao == null)
                {
                    row.root.SetActive(false);
                    row.built = false;
                    row.orderUid = 0;
                    continue;
                }
                row.root.SetActive(true);
                row.built = true;
                row.orderUid = ao.Uid;
                var pc = _ctrl.PcForOrder(ao);
                bool onDesk = pc != null && pc.Slot == 0;
                var st = pc != null ? pc.State : _ctrl.State;
                int pending = _ctrl.PendingCount(ao);
                string daysLeft = ao.DeadlineDay - _ctrl.Day <= 0 ? "последний день" : "срок " + GameController.DaysWord(Mathf.Max(0, ao.DeadlineDay - _ctrl.Day));
                row.title.text = "ПК " + (pc != null ? pc.Id : i + 1) + " · " + ao.Def.ShortTitle;
                row.sub.text = (onDesk ? "на столе · редактирование" : "на полу · место " + (pc != null ? pc.Slot : 0)) + " · " + st.InstalledCount + "/8 деталей · " + daysLeft
                    + (pending > 0 ? " · в пути " + pending : "");
                row.btnLabel.text = onDesk ? "Убрать на пол" : "Поставить на стол";
                bool lockUi = _ctrl.IsBooting;
                ApplyButtonStyle(row.btn, row.btnFx, row.btnBg, row.btnRing, row.btnLabel, !lockUi,
                    ColRaised, ColText, ColHairlineStrong, Color.white);
                row.btn.onClick.RemoveAllListeners();
                bool deskRow = onDesk;
                int uid = ao.Uid;
                row.btn.onClick.AddListener(() =>
                {
                    AudioDirector.Play(Sfx.Click, 0.4f);
                    if (deskRow) _ctrl.MoveDeskPcToFloor();
                    else _ctrl.BringOrderToDesk(uid);
                    UpdateApartmentView();
                });
            }
        }
    }
}
