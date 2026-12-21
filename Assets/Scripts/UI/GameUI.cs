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
        private class CardWidget
        {
            public GameObject root;
            public Image bg;
            public Image accent;
            public Text name, price, specs, status;
            public Button button;
            public PartDef part;
        }

        private class CatWidget
        {
            public Image bg;
            public Text label, check;
            public Image swatch;
            public Button button;
        }

        private class OrderCardWidget
        {
            public GameObject root;
            public Image bg, accent, avatar;
            public Text initials, title, client, payment, difficulty, brief, reqs, status;
            public Button button;
            public int index;
        }

        private class ResultRow
        {
            public GameObject root;
            public RectTransform rt;
            public Text label, value, check;
        }

        private GameController _ctrl;
        private Font _fontReg, _fontMed, _fontBold, _mono, _monoBold;
        private Sprite _rounded, _roundedSmall, _circle, _rect;
        private bool _mobile;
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
        private Text _ordersStats;
        private ScrollRect _ordersScroll;
        private RectTransform _ordersContent, _ordersViewport;
        private Scrollbar _ordersScrollbar;
        private readonly List<OrderCardWidget> _orderCards = new List<OrderCardWidget>();

        private Text _selName, _selStatus, _powerHint, _installLabel, _powerLabel, _removeLabel;
        private Button _installBtn, _removeBtn, _powerBtn;
        private Image _installBg, _removeBg, _powerBg;

        private CanvasGroup _toastGroup;
        private Image _toastBg;
        private Text _toastText;
        private Coroutine _toastRoutine;

        private GameObject _bootRoot;
        private Text _bootText, _bootCaption;
        private RectTransform _bootFill;
        private const float BootBarWidth = 1080f;

        private GameObject _resultRoot;
        private RectTransform _resultPanel;
        private Text _resTitle, _resSubtitle, _resVerdict, _resPayment, _resPrimaryLabel;
        private Button _resPrimaryBtn;
        private readonly List<ResultRow> _resRows = new List<ResultRow>();

        private Text _monHeader, _monMain, _monSub;

        // ---------------------------------------------------------------- color helpers
        public static Color Hex(string hex, float a = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out c)) c = Color.magenta;
            c.a = a;
            return c;
        }

        public static string Fmt(int v)
        {
            return v.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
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
            var raycaster = canvasGo.AddComponent<GraphicRaycaster>();
            UiHit.Raycaster = raycaster;

            var root = (RectTransform)canvasGo.transform;
            BuildTopBar(root);
            BuildCatalog(root);
            BuildBottomBar(root);
            BuildToast(root);
            BuildOrdersOverlay(root);
            BuildBoot(root);
            BuildResult(root);
            BuildMonitorCanvas(ctx);
        }

        private void Update()
        {
            if (_scaler == null) return;
            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                _lastW = Screen.width; _lastH = Screen.height;
                _scaler.matchWidthOrHeight = (Screen.width / (float)Mathf.Max(1, Screen.height) >= 16f / 9f) ? 1f : 0f;
            }
        }

        private void LoadFonts()
        {
            _fontReg = Resources.Load<Font>("Fonts/NotoSans-Regular");
            if (_fontReg == null) _fontReg = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _fontMed = Resources.Load<Font>("Fonts/NotoSans-Medium");
            if (_fontMed == null) _fontMed = _fontReg;
            _fontBold = Resources.Load<Font>("Fonts/NotoSans-Bold");
            if (_fontBold == null) _fontBold = _fontReg;
            _mono = Resources.Load<Font>("Fonts/JetBrainsMono-Regular");
            if (_mono == null) _mono = _fontReg;
            _monoBold = Resources.Load<Font>("Fonts/JetBrainsMono-Bold");
            if (_monoBold == null) _monoBold = _mono;
        }

        private void MakeSprites()
        {
            _rounded = MakeRounded(64, 15f, new Vector4(21, 21, 21, 21));
            _roundedSmall = MakeRounded(32, 7f, new Vector4(11, 11, 11, 11));
            _circle = MakeRounded(64, 30f, Vector4.zero);
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            _rect = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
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
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - 1f - r);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - 1f - r);
                    float ax = Mathf.Max(qx, 0f), ay = Mathf.Max(qy, 0f);
                    float d = Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                    float a = Mathf.Clamp01(0.5f - d);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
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

        private static void Stretch(RectTransform rt, float l, float t, float r, float b)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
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
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        private void SetBtnEnabled(Button b, Image bg, Text label, bool enabled, Color bgEnabled, Color bgDisabled, Color txtEnabled, Color txtDisabled)
        {
            b.interactable = enabled;
            bg.color = enabled ? bgEnabled : bgDisabled;
            label.color = enabled ? txtEnabled : txtDisabled;
        }

        // ---------------------------------------------------------------- top bar
        private void BuildTopBar(RectTransform root)
        {
            var bar = MakeImage(root, "TopBar", _rect, Hex("#0b1019", 0.97f), true);
            var rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, _mobile ? 132f : 92f);
            var line = MakeImage(bar.transform, "Line", _rect, new Color(1f, 1f, 1f, 0.07f));
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1.5f);

            // logo
            float logoSize = _mobile ? 64f : 44f;
            var logo = MakeImage(bar.transform, "Logo", _rounded, Hex("#22d3ee"));
            Place(logo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -(_mobile ? 34f : 24f)), new Vector2(logoSize, logoSize));
            var logoText = MakeText(logo.transform, "LogoText", "PE", _mobile ? 28 : 19, _fontBold, Hex("#051e27"), TextAnchor.MiddleCenter);
            Stretch(logoText.rectTransform, 0f, 0f, 0f, 0f);

            var title = MakeText(bar.transform, "Title", "PC EXPERT", _mobile ? 42 : 28, _fontBold, Color.white, TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(_mobile ? 104f : 82f, _mobile ? -22f : -14f), new Vector2(_mobile ? 380f : 270f, _mobile ? 56f : 38f));
            if (!_mobile)
            {
                var sub = MakeText(bar.transform, "Subtitle", "СИМУЛЯТОР СБОРКИ ПК", 11, _fontMed, Hex("#6f8098"), TextAnchor.MiddleLeft);
                Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(83f, -50f), new Vector2(280f, 16f));
            }

            // order selector (8 customer orders)
            float ox = _mobile ? 452f : 360f;
            if (!_mobile)
            {
                _orderLabel = MakeText(bar.transform, "OrderLabel", "ЗАКАЗ", 11, _fontBold, Hex("#6f8098"), TextAnchor.MiddleLeft);
                Place(_orderLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(362f, -9f), new Vector2(320f, 16f));
            }
            float ctrlY = _mobile ? 24f : 27f;
            float arrowS = _mobile ? 84f : 34f;
            float curW = _mobile ? 300f : 286f;
            float curH = _mobile ? 84f : 36f;
            float gap = _mobile ? 10f : 5f;
            float smallW = _mobile ? 112f : 122f;

            float x0 = ox;
            var prevBg = MakeImage(bar.transform, "OrderPrev", _roundedSmall, Hex("#121a26"), true);
            Place(prevBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x0, -ctrlY), new Vector2(arrowS, arrowS));
            var prevTxt = MakeText(prevBg.transform, "T", "‹", _mobile ? 46 : 24, _fontBold, Hex("#c3cedd"), TextAnchor.MiddleCenter);
            Stretch(prevTxt.rectTransform, 0f, 0f, 0f, 0f);
            MakeButton(prevBg.gameObject, prevBg, () => _ctrl.StepOrder(-1));
            float x1 = x0 + arrowS + gap;

            _orderBtnBg = MakeImage(bar.transform, "OrderCurrent", _roundedSmall, Hex("#16263a"), true);
            Place(_orderBtnBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x1, -ctrlY), new Vector2(curW, curH));
            _orderBtnText = MakeText(_orderBtnBg.transform, "T", "", _mobile ? 28 : 14, _fontBold, Hex("#e8f6ff"), TextAnchor.MiddleCenter);
            Stretch(_orderBtnText.rectTransform, 6f, 0f, 6f, 0f);
            _orderBtnText.horizontalOverflow = HorizontalWrapMode.Overflow;
            MakeButton(_orderBtnBg.gameObject, _orderBtnBg, () => ShowOrdersOverlay(true));
            float x2 = x1 + curW + gap;

            var nextBg = MakeImage(bar.transform, "OrderNext", _roundedSmall, Hex("#121a26"), true);
            Place(nextBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x2, -ctrlY), new Vector2(arrowS, arrowS));
            var nextTxt = MakeText(nextBg.transform, "T", "›", _mobile ? 46 : 24, _fontBold, Hex("#c3cedd"), TextAnchor.MiddleCenter);
            Stretch(nextTxt.rectTransform, 0f, 0f, 0f, 0f);
            MakeButton(nextBg.gameObject, nextBg, () => _ctrl.StepOrder(1));
            float x3 = x2 + arrowS + gap;

            var allBg = MakeImage(bar.transform, "OrdersAll", _roundedSmall, Hex("#121a26"), true);
            Place(allBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x3, -ctrlY), new Vector2(smallW, arrowS));
            var allTxt = MakeText(allBg.transform, "T", _mobile ? "Все" : "Все заказы", _mobile ? 26 : 13, _fontBold, Hex("#9fb0c6"), TextAnchor.MiddleCenter);
            Stretch(allTxt.rectTransform, 0f, 0f, 0f, 0f);
            MakeButton(allBg.gameObject, allBg, () => ShowOrdersOverlay(true));

            _orderBrief = MakeText(bar.transform, "OrderBrief", "", _mobile ? 1 : 14, _fontReg, Hex("#aab8ca"), TextAnchor.MiddleLeft);
            Place(_orderBrief.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(362f, -64f), new Vector2(720f, 20f));
            _orderBrief.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (_mobile) _orderBrief.gameObject.SetActive(false);

            // stats (right aligned)
            if (_mobile)
            {
                BuildStatBlock(bar.transform, -20f, 310f, "СТОИМОСТЬ", Hex("#6f8098"), out _costValue, out _costSub);
                BuildStatBlock(bar.transform, -350f, 240f, "ПОТРЕБЛЕНИЕ", Hex("#6f8098"), out _powerValue, out _powerSub);
                BuildStatBlock(bar.transform, -600f, 220f, "БАЛЛ", Hex("#6f8098"), out _scoreValue, out _scoreSub);
            }
            else
            {
                BuildStatBlock(bar.transform, -22f, 244f, "СТОИМОСТЬ", Hex("#6f8098"), out _costValue, out _costSub);
                BuildStatBlock(bar.transform, -282f, 170f, "ПОТРЕБЛЕНИЕ", Hex("#6f8098"), out _powerValue, out _powerSub);
                BuildStatBlock(bar.transform, -468f, 160f, "БАЛЛ", Hex("#6f8098"), out _scoreValue, out _scoreSub);
            }
        }

        private void BuildStatBlock(Transform parent, float rightOffset, float width, string label, Color labelColor, out Text value, out Text sub)
        {
            value = null; sub = null;
            var lbl = MakeText(parent, "Lbl_" + label, label, _mobile ? 20 : 11, _fontBold, labelColor, TextAnchor.UpperRight);
            Place(lbl.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(rightOffset, _mobile ? -14f : -11f), new Vector2(width, _mobile ? 24f : 16f));
            value = MakeText(parent, "Val_" + label, "—", _mobile ? 40 : 22, _fontBold, Color.white, TextAnchor.UpperRight);
            Place(value.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(rightOffset, _mobile ? -38f : -27f), new Vector2(width, _mobile ? 48f : 30f));
            sub = MakeText(parent, "Sub_" + label, "", _mobile ? 22 : 12, _fontReg, Hex("#8393a8"), TextAnchor.UpperRight);
            Place(sub.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(rightOffset, _mobile ? -88f : -58f), new Vector2(width, _mobile ? 28f : 18f));
        }

        // ---------------------------------------------------------------- catalog
        private void BuildCatalog(RectTransform root)
        {
            var panel = MakeImage(root, "CatalogPanel", _rounded, Hex("#0c121c", 0.95f), true);
            {
                var prt = panel.rectTransform;
                prt.anchorMin = new Vector2(0f, 0f);
                prt.anchorMax = new Vector2(0f, 1f);
                prt.pivot = new Vector2(0f, 0.5f);
                if (_mobile) { prt.offsetMin = new Vector2(16f, 204f); prt.offsetMax = new Vector2(996f, -148f); }
                else { prt.offsetMin = new Vector2(20f, 24f); prt.offsetMax = new Vector2(440f, -108f); }
            }

            if (!_mobile)
            {
                var header = MakeText(panel.transform, "Header", "КАТАЛОГ КОМПЛЕКТУЮЩИХ", 12, _fontBold, Hex("#7e8ea5"), TextAnchor.MiddleLeft);
                Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(380f, 18f));
            }

            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                PartCategory cat = Catalog.Categories[i];
                Vector2 pos, size;
                int fontSize;
                if (_mobile)
                {
                    int col4 = i % 4, row2 = i / 4;
                    pos = new Vector2(12f + col4 * 241f, -12f - row2 * 74f);
                    size = new Vector2(233f, 66f);
                    fontSize = 26;
                }
                else
                {
                    int col = i % 2, row = i / 2;
                    pos = new Vector2(12f + col * 202f, -42f - row * 65f);
                    size = new Vector2(194f, 57f);
                    fontSize = 15;
                }
                var bg = MakeImage(panel.transform, "Cat_" + cat, _roundedSmall, Hex("#131b27"), true);
                Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
                var swatch = MakeImage(bg.transform, "Swatch", _roundedSmall, Hex(Catalog.CategoryAccent[cat]));
                Place(swatch.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 12f : 10f, 0f), new Vector2(_mobile ? 6f : 5f, _mobile ? 36f : 30f));
                var label = MakeText(bg.transform, "Label", _mobile ? MobileCatNames[cat] : Catalog.CategoryNames[cat], fontSize, _fontMed, Hex("#c3cedd"), TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 28f : 24f, 0f), new Vector2(_mobile ? 170f : 140f, _mobile ? 34f : 24f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var check = MakeText(bg.transform, "Check", "", _mobile ? 28 : 16, _fontBold, Hex("#4ade80"), TextAnchor.MiddleCenter);
                Place(check.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(_mobile ? -12f : -8f, 0f), new Vector2(32f, 32f));
                MakeButton(bg.gameObject, bg, () => _ctrl.SelectCategory(cat));
                _catButtons[cat] = new CatWidget { bg = bg, label = label, check = check, swatch = swatch, button = bg.GetComponent<Button>() };
            }

            // ----- scrollable card list -----
            float vpX, vpY, vpW, vpH, cardW, cardH, cardGap, sbX, sbW;
            if (_mobile)
            {
                vpX = 12f; vpY = 156f; vpW = 946f; vpH = 562f;
                cardW = 946f; cardH = 106f; cardGap = 8f; sbX = 962f; sbW = 6f;
            }
            else
            {
                vpX = 12f; vpY = 318f; vpW = 388f; vpH = 612f;
                cardW = 388f; cardH = 112f; cardGap = 9f; sbX = 403f; sbW = 5f;
            }
            _cardSize = new Vector2(cardW, cardH);
            _cardGap = cardGap;
            _cardsVpH = vpH;

            var viewportImg = MakeImage(panel.transform, "CardViewport", _rect, new Color(0f, 0f, 0f, 0f), true);
            _cardsViewport = viewportImg.rectTransform;
            Place(_cardsViewport, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(vpX, -vpY), new Vector2(vpW, vpH));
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
            var sbTrack = MakeImage(panel.transform, "CardScrollbar", _roundedSmall, Hex("#18222f"), true);
            Place(sbTrack.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(sbX, -vpY), new Vector2(sbW, vpH));
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            var handle = MakeImage(sbTrack.transform, "Handle", _roundedSmall, Hex("#3d526b"), true);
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

            for (int i = 0; i < MaxCards; i++)
            {
                var bg = MakeImage(_cardsContent, "Card_" + i, _rounded, Hex("#131b27"), true);
                Place(bg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -i * (cardH + cardGap)), new Vector2(cardW, cardH));
                var accent = MakeImage(bg.transform, "Accent", _roundedSmall, Color.white);
                Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(_mobile ? 12f : 9f, 0f), new Vector2(_mobile ? 6f : 4f, 88f));
                var nameText = MakeText(bg.transform, "Name", "", _mobile ? 34 : 17, _fontBold, Color.white, TextAnchor.UpperLeft);
                if (_mobile) Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -13f), new Vector2(630f, 42f));
                else Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -10f), new Vector2(252f, 44f));
                nameText.lineSpacing = 0.95f;
                nameText.horizontalOverflow = _mobile ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
                var priceText = MakeText(bg.transform, "Price", "", _mobile ? 30 : 17, _fontBold, Hex("#22d3ee"), TextAnchor.UpperRight);
                if (_mobile) Place(priceText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -15f), new Vector2(250f, 40f));
                else Place(priceText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(100f, 24f));
                priceText.horizontalOverflow = HorizontalWrapMode.Overflow;
                var specsText = MakeText(bg.transform, "Specs", "", 13, _fontReg, Hex("#8798ae"), TextAnchor.MiddleLeft);
                Place(specsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -44f), new Vector2(352f, 18f));
                specsText.horizontalOverflow = HorizontalWrapMode.Overflow;
                if (_mobile) specsText.gameObject.SetActive(false);
                var statusText = MakeText(bg.transform, "Status", "", _mobile ? 24 : 13, _fontMed, Hex("#7f8fa6"), TextAnchor.MiddleLeft);
                if (_mobile) Place(statusText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -64f), new Vector2(898f, 34f));
                else Place(statusText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -68f), new Vector2(356f, 20f));
                statusText.horizontalOverflow = HorizontalWrapMode.Overflow;
                var card = new CardWidget { root = bg.gameObject, bg = bg, accent = accent, name = nameText, price = priceText, specs = specsText, status = statusText };
                card.button = MakeButton(bg.gameObject, bg, () => { if (card.part != null) _ctrl.SelectPart(card.part); });
                _cards.Add(card);
            }

            if (!_mobile)
            {
                var hint = MakeText(panel.transform, "Hints", "ЛКМ — выбрать • ПКМ / перетаскивание — камера • Колесо — зум", 11, _fontReg, Hex("#586a80"), TextAnchor.MiddleCenter);
                Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(396f, 16f));
            }
        }

        // ---------------------------------------------------------------- bottom bar
        private void BuildBottomBar(RectTransform root)
        {
            var bar = MakeImage(root, "BottomBar", _rounded, Hex("#0c121c", 0.95f), true);
            _bottomBar = bar.rectTransform;
            {
                var brt = bar.rectTransform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 0f);
                brt.pivot = new Vector2(0.5f, 0f);
                if (_mobile) { brt.offsetMin = new Vector2(16f, 16f); brt.offsetMax = new Vector2(-16f, 16f + 176f); }
                else { brt.offsetMin = new Vector2(452f, 20f); brt.offsetMax = new Vector2(-20f, 20f + 104f); }
            }

            var lbl = MakeText(bar.transform, "SelLabel", "ВЫБРАНО", _mobile ? 20 : 11, _fontBold, Hex("#7e8ea5"), TextAnchor.MiddleLeft);
            if (_mobile) Place(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -12f), new Vector2(240f, 24f));
            else Place(lbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -10f), new Vector2(200f, 16f));
            _selName = MakeText(bar.transform, "SelName", "—", _mobile ? 36 : 20, _fontBold, Color.white, TextAnchor.MiddleLeft);
            if (_mobile) Place(_selName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -38f), new Vector2(1050f, 44f));
            else Place(_selName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -27f), new Vector2(720f, 28f));
            _selName.horizontalOverflow = HorizontalWrapMode.Overflow;
            _selStatus = MakeText(bar.transform, "SelStatus", "", _mobile ? 24 : 14, _fontReg, Hex("#93a4ba"), TextAnchor.UpperLeft);
            if (_mobile) Place(_selStatus.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -92f), new Vector2(1050f, 66f));
            else Place(_selStatus.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -58f), new Vector2(780f, 38f));
            _selStatus.verticalOverflow = VerticalWrapMode.Truncate;

            // remove button
            _removeBg = MakeImage(bar.transform, "RemoveBtn", _roundedSmall, Hex("#141b26"), true);
            if (_mobile) Place(_removeBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-714f, 34f), new Vector2(214f, 100f));
            else Place(_removeBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-500f, 26f), new Vector2(150f, 50f));
            _removeLabel = MakeText(_removeBg.transform, "Text", "Снять деталь", _mobile ? 28 : 15, _fontBold, Hex("#4b586c"), TextAnchor.MiddleCenter);
            Stretch(_removeLabel.rectTransform, 0f, 0f, 0f, 0f);
            _removeBtn = MakeButton(_removeBg.gameObject, _removeBg, () => _ctrl.RemoveCurrentCategory());

            // install button
            _installBg = MakeImage(bar.transform, "InstallBtn", _roundedSmall, Hex("#182230"), true);
            if (_mobile) Place(_installBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-430f, 30f), new Vector2(270f, 108f));
            else Place(_installBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-336f, 25f), new Vector2(150f, 54f));
            _installLabel = MakeText(_installBg.transform, "Text", "Установить", _mobile ? 32 : 16, _fontBold, Hex("#55647a"), TextAnchor.MiddleCenter);
            Stretch(_installLabel.rectTransform, 0f, 0f, 0f, 0f);
            _installBtn = MakeButton(_installBg.gameObject, _installBg, () => _ctrl.InstallSelected());

            // power button
            _powerBg = MakeImage(bar.transform, "PowerBtn", _roundedSmall, Hex("#17212e"), true);
            if (_mobile) Place(_powerBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 24f), new Vector2(392f, 120f));
            else Place(_powerBg.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 19f), new Vector2(264f, 62f));
            _powerLabel = MakeText(_powerBg.transform, "Text", "ВКЛЮЧИТЬ ПК", _mobile ? 36 : 19, _fontBold, Hex("#4f5d72"), TextAnchor.MiddleCenter);
            Stretch(_powerLabel.rectTransform, 0f, 0f, 0f, 0f);
            _powerBtn = MakeButton(_powerBg.gameObject, _powerBg, () => _ctrl.PowerButtonPressed());

            _powerHint = MakeText(bar.transform, "PowerHint", "", _mobile ? 21 : 11, _fontMed, Hex("#7e8ea5"), TextAnchor.MiddleRight);
            if (_mobile) Place(_powerHint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 149f), new Vector2(560f, 24f));
            else Place(_powerHint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-16f, 83f), new Vector2(380f, 16f));
            _powerHint.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        // ---------------------------------------------------------------- toast
        private void BuildToast(RectTransform root)
        {
            _toastBg = MakeImage(root, "Toast", _rounded, Hex("#111c29", 0.98f));
            if (_mobile) Place(_toastBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(498f, -150f), new Vector2(1100f, 66f));
            else Place(_toastBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(760f, 46f));
            _toastText = MakeText(_toastBg.transform, "Text", "", _mobile ? 26 : 15, _fontMed, Color.white, TextAnchor.MiddleCenter);
            Stretch(_toastText.rectTransform, 16f, 0f, 16f, 0f);
            _toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _toastGroup = _toastBg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastGroup.interactable = false;
        }

        public void ShowToast(string msg, int kind = 0) // 0 info, 1 error, 2 success
        {
            if (_toastBg == null) return;
            _toastText.text = msg;
            if (kind == 1) { _toastBg.color = Hex("#3a1418", 0.98f); _toastText.color = Hex("#ffd5d5"); }
            else if (kind == 2) { _toastBg.color = Hex("#0f2a1d", 0.98f); _toastText.color = Hex("#c9f7dc"); }
            else { _toastBg.color = Hex("#111c29", 0.98f); _toastText.color = Hex("#e6edf6"); }
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            _toastGroup.alpha = 1f;
            float t = 0f;
            while (t < 2.4f) { t += Time.unscaledDeltaTime; _toastGroup.alpha = 1f; yield return null; }
            while (t < 2.85f) { t += Time.unscaledDeltaTime; _toastGroup.alpha = Mathf.Clamp01(1f - (t - 2.4f) / 0.45f); yield return null; }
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
            var bg = MakeImage(root, "OrdersOverlay", _rect, Hex("#02050a", 0.86f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _ordersRoot = bg.gameObject;

            var panel = MakeImage(bg.transform, "Panel", _rounded, Hex("#0c131e", 0.995f), true);
            float pw = _mobile ? 1780f : 1260f;
            float ph = _mobile ? 1000f : 810f;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(pw, ph));

            var title = MakeText(panel.transform, "Title", "ЗАКАЗЫ ОТ ПОКУПАТЕЛЕЙ", _mobile ? 34 : 24, _fontBold, Color.white, TextAnchor.MiddleLeft);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(_mobile ? 32f : 26f, _mobile ? -22f : -18f), new Vector2(_mobile ? 1300f : 900f, _mobile ? 46f : 34f));
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            _ordersStats = MakeText(panel.transform, "Stats", "", _mobile ? 24 : 14, _fontReg, Hex("#8ea4bc"), TextAnchor.MiddleLeft);
            Place(_ordersStats.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(_mobile ? 34f : 27f, _mobile ? -68f : -50f), new Vector2(_mobile ? 1500f : 1000f, _mobile ? 30f : 22f));
            _ordersStats.horizontalOverflow = HorizontalWrapMode.Overflow;

            float closeS = _mobile ? 76f : 42f;
            var closeBg = MakeImage(panel.transform, "CloseBtn", _roundedSmall, Hex("#182230"), true);
            Place(closeBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(_mobile ? -22f : -18f, _mobile ? -20f : -16f), new Vector2(closeS, closeS));
            var closeTxt = MakeText(closeBg.transform, "T", "✕", _mobile ? 34 : 20, _fontBold, Hex("#d5dfec"), TextAnchor.MiddleCenter);
            Stretch(closeTxt.rectTransform, 0f, 0f, 0f, 0f);
            MakeButton(closeBg.gameObject, closeBg, () => ShowOrdersOverlay(false));

            if (_mobile)
            {
                float vpX = 24f, vpY = 112f, vpW = 1700f, vpH = 862f;
                var viewportImg = MakeImage(panel.transform, "OrdersViewport", _rect, new Color(0f, 0f, 0f, 0f), true);
                _ordersViewport = viewportImg.rectTransform;
                Place(_ordersViewport, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(vpX, -vpY), new Vector2(vpW, vpH));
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
                var sbTrack = MakeImage(panel.transform, "OrdersScrollbar", _roundedSmall, Hex("#18222f"), true);
                Place(sbTrack.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1732f, -vpY), new Vector2(6f, vpH));
                var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
                var handle = MakeImage(sbTrack.transform, "Handle", _roundedSmall, Hex("#3d526b"), true);
                handle.rectTransform.anchorMin = new Vector2(0f, 0f); handle.rectTransform.anchorMax = new Vector2(1f, 1f);
                handle.rectTransform.offsetMin = Vector2.zero; handle.rectTransform.offsetMax = Vector2.zero;
                sb.handleRect = handle.rectTransform; sb.targetGraphic = handle; sb.direction = Scrollbar.Direction.BottomToTop;
                scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
                _ordersScrollbar = sb;
            }

            for (int i = 0; i < Catalog.Orders.Count; i++)
            {
                int idx = i;
                Transform parentT = _mobile ? _ordersContent : panel.transform;
                var cardBg = MakeImage(parentT, "OrderCard_" + i, _rounded, Hex("#131b27"), true);
                if (_mobile)
                    Place(cardBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -i * 244f), new Vector2(1700f, 232f));
                else
                {
                    int col = i % 2, row = i / 2;
                    Place(cardBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f + col * 620f, -86f - row * 180f), new Vector2(604f, 170f));
                }
                var accent = MakeImage(cardBg.transform, "Accent", _roundedSmall, Color.white);
                if (_mobile) Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(7f, 196f));
                else Place(accent.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(4f, 140f));
                float avS = _mobile ? 92f : 54f;
                var avatar = MakeImage(cardBg.transform, "Avatar", _circle, Color.white);
                Place(avatar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(_mobile ? 36f : 24f, _mobile ? -24f : -16f), new Vector2(avS, avS));
                var initials = MakeText(avatar.transform, "Initials", "", _mobile ? 36 : 20, _fontBold, Hex("#07131c"), TextAnchor.MiddleCenter);
                Stretch(initials.rectTransform, 0f, 0f, 0f, 0f);
                float tx = _mobile ? 152f : 92f;
                var titleT = MakeText(cardBg.transform, "Title", "", _mobile ? 32 : 16, _fontBold, Color.white, TextAnchor.UpperLeft);
                if (_mobile) Place(titleT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -18f), new Vector2(1120f, 42f));
                else Place(titleT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -12f), new Vector2(292f, 24f));
                titleT.horizontalOverflow = HorizontalWrapMode.Overflow;
                var clientT = MakeText(cardBg.transform, "Client", "", _mobile ? 24 : 13, _fontReg, Hex("#9fb0c6"), TextAnchor.UpperLeft);
                if (_mobile) Place(clientT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -62f), new Vector2(900f, 30f));
                else Place(clientT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -38f), new Vector2(350f, 20f));
                clientT.horizontalOverflow = HorizontalWrapMode.Overflow;
                var payT = MakeText(cardBg.transform, "Payment", "", _mobile ? 28 : 14, _fontBold, Hex("#4ade80"), TextAnchor.UpperRight);
                if (_mobile) Place(payT.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(360f, 36f));
                else Place(payT.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -12f), new Vector2(200f, 22f));
                payT.horizontalOverflow = HorizontalWrapMode.Overflow;
                var diffT = MakeText(cardBg.transform, "Difficulty", "", _mobile ? 22 : 12, _fontMed, Hex("#7e8ea5"), TextAnchor.UpperRight);
                if (_mobile) Place(diffT.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -56f), new Vector2(360f, 28f));
                else Place(diffT.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -36f), new Vector2(200f, 18f));
                var briefT = MakeText(cardBg.transform, "Brief", "", _mobile ? 24 : 13, _fontReg, Hex("#93a4ba"), TextAnchor.UpperLeft);
                if (_mobile) Place(briefT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -98f), new Vector2(1500f, 66f));
                else Place(briefT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -62f), new Vector2(492f, 38f));
                briefT.verticalOverflow = VerticalWrapMode.Truncate;
                var reqsT = MakeText(cardBg.transform, "Reqs", "", _mobile ? 22 : 12, _fontMed, Hex("#e2c069"), TextAnchor.UpperLeft);
                if (_mobile) Place(reqsT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -172f), new Vector2(1500f, 52f));
                else Place(reqsT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(tx, -108f), new Vector2(492f, 34f));
                reqsT.verticalOverflow = VerticalWrapMode.Truncate;
                var statusT = MakeText(cardBg.transform, "Status", "", _mobile ? 24 : 13, _fontBold, Hex("#7e8ea5"), TextAnchor.LowerRight);
                if (_mobile) Place(statusT.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(360f, 30f));
                else Place(statusT.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 12f), new Vector2(230f, 20f));
                var w = new OrderCardWidget { root = cardBg.gameObject, bg = cardBg, accent = accent, avatar = avatar, initials = initials, title = titleT, client = clientT, payment = payT, difficulty = diffT, brief = briefT, reqs = reqsT, status = statusT, index = idx };
                w.button = MakeButton(cardBg.gameObject, cardBg, () => { _ctrl.SelectOrder(w.index); ShowOrdersOverlay(false); });
                _orderCards.Add(w);
            }

            _ordersRoot.SetActive(false);
        }

        public void ShowOrdersOverlay(bool show)
        {
            if (_ordersRoot == null) return;
            _ordersRoot.SetActive(show);
            if (!show) return;
            UpdateOrdersOverlay();
            if (_ordersScroll != null)
            {
                _ordersScroll.StopMovement();
                _ordersScroll.verticalNormalizedPosition = 1f;
            }
        }

        private void UpdateOrdersOverlay()
        {
            if (_ordersRoot == null || !_ordersRoot.activeSelf) return;
            _ordersStats.text = "Выполнено заказов: " + _ctrl.CompletedCount + " из " + Catalog.Orders.Count + "   •   Заработано: " + Fmt(_ctrl.Earned) + " ₽";
            for (int i = 0; i < _orderCards.Count; i++)
            {
                var w = _orderCards[i];
                var o = Catalog.Orders[w.index];
                Color acc = Hex(o.Accent);
                w.accent.color = acc;
                w.avatar.color = Color.Lerp(acc, Color.white, 0.52f);
                w.initials.text = Initials(o.Client);
                w.title.text = o.Title;
                w.client.text = o.Client + "  •  " + o.City;
                w.payment.text = "Оплата: " + Fmt(o.Payment) + " ₽";
                w.difficulty.text = "Сложность: " + o.Difficulty;
                w.brief.text = o.Details;
                string req = "Бюджет ≤ " + Fmt(o.Budget) + " ₽  •  Балл ≥ " + o.MinScore;
                if (o.Reqs != null)
                    for (int r = 0; r < o.Reqs.Count; r++) req += "  •  " + o.Reqs[r].Label;
                w.reqs.text = "Условия: " + req;
                bool active = w.index == _ctrl.OrderIndex;
                bool done = _ctrl.IsCompleted(w.index);
                w.bg.color = active ? Hex("#1d3148") : Hex("#131b27");
                w.status.text = done ? "✓ ВЫПОЛНЕН" : (active ? "● ТЕКУЩИЙ ЗАКАЗ" : "● ДОСТУПЕН");
                w.status.color = done ? Hex("#4ade80") : (active ? Color.Lerp(acc, Color.white, 0.35f) : Hex("#6d7f96"));
            }
        }

        // ---------------------------------------------------------------- boot overlay
        private void BuildBoot(RectTransform root)
        {
            var bg = MakeImage(root, "BootOverlay", _rect, Hex("#02050a", 0.97f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _bootRoot = bg.gameObject;

            var panel = MakeImage(bg.transform, "Terminal", _rounded, Hex("#08101a", 1f));
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(1160f, 690f));
            if (_mobile) panel.rectTransform.localScale = Vector3.one * 1.40f;

            var accent = MakeImage(panel.transform, "Glow", _rect, Hex("#22d3ee", 0.9f));
            accent.rectTransform.anchorMin = new Vector2(0f, 1f);
            accent.rectTransform.anchorMax = new Vector2(1f, 1f);
            accent.rectTransform.pivot = new Vector2(0.5f, 1f);
            accent.rectTransform.anchoredPosition = Vector2.zero;
            accent.rectTransform.sizeDelta = new Vector2(0f, 3f);

            var head = MakeText(panel.transform, "Head", "PC EXPERT BIOS • POST", 16, _monoBold, Hex("#22d3ee"), TextAnchor.MiddleLeft);
            Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -24f), new Vector2(600f, 24f));
            var ver = MakeText(panel.transform, "Ver", "UEFI v2.6", 14, _mono, Hex("#3f5f76"), TextAnchor.MiddleRight);
            Place(ver.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -24f), new Vector2(240f, 24f));

            _bootText = MakeText(panel.transform, "BootText", "", 19, _mono, Hex("#c9f5dd"), TextAnchor.UpperLeft);
            Stretch(_bootText.rectTransform, 40f, 78f, 40f, 88f);
            _bootText.supportRichText = true;
            _bootText.lineSpacing = 1.08f;

            var track = MakeImage(panel.transform, "BarTrack", _roundedSmall, Hex("#13212e"));
            Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 54f), new Vector2(BootBarWidth, 8f));
            var fill = MakeImage(track.transform, "BarFill", _roundedSmall, Hex("#22d3ee"));
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.rectTransform.sizeDelta = new Vector2(0f, 8f);
            _bootFill = fill.rectTransform;

            _bootCaption = MakeText(panel.transform, "Caption", "Инициализация…", 14, _mono, Hex("#5e7c94"), TextAnchor.MiddleLeft);
            Place(_bootCaption.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 24f), new Vector2(700f, 20f));

            _bootRoot.SetActive(false);
        }

        public void BeginBoot()
        {
            _bootRoot.SetActive(true);
            _bootText.text = "";
            SetBootProgress(0f);
            _bootCaption.text = "Инициализация оборудования…";
        }

        public void SetBootText(string text) { _bootText.text = text; }
        public void SetBootCaption(string text) { _bootCaption.text = text; }
        public void SetBootProgress(float p)
        {
            p = Mathf.Clamp01(p);
            _bootFill.sizeDelta = new Vector2(BootBarWidth * p, 8f);
        }
        public void HideBoot() { _bootRoot.SetActive(false); }

        // ---------------------------------------------------------------- result modal
        private void BuildResult(RectTransform root)
        {
            var bg = MakeImage(root, "ResultOverlay", _rect, Hex("#01040a", 0.72f), true);
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            _resultRoot = bg.gameObject;

            var panelImg = MakeImage(bg.transform, "Panel", _rounded, Hex("#0d1521", 0.99f));
            _resultPanel = panelImg.rectTransform;
            Place(_resultPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(840f, 690f));
            Transform panel = _resultPanel;

            var ribbon = MakeImage(panel, "Ribbon", _rect, Hex("#22d3ee", 0.9f));
            ribbon.rectTransform.anchorMin = new Vector2(0f, 1f);
            ribbon.rectTransform.anchorMax = new Vector2(1f, 1f);
            ribbon.rectTransform.pivot = new Vector2(0.5f, 1f);
            ribbon.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            ribbon.rectTransform.sizeDelta = new Vector2(0f, 4f);

            _resTitle = MakeText(panel, "Title", "", 34, _fontBold, Color.white, TextAnchor.MiddleCenter);
            Place(_resTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(790f, 44f));
            _resSubtitle = MakeText(panel, "Subtitle", "", 16, _fontReg, Hex("#8b9db4"), TextAnchor.MiddleCenter);
            Place(_resSubtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(790f, 24f));
            _resSubtitle.horizontalOverflow = HorizontalWrapMode.Overflow;

            _resRows.Clear();
            for (int i = 0; i < 9; i++)
            {
                var row = MakeImage(panel, "Row_" + i, _roundedSmall, Hex("#121c2a", 0.9f));
                Place(row.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f - i * 58f), new Vector2(760f, 50f));
                var label = MakeText(row.transform, "Label", "", 15, _fontMed, Hex("#93a4ba"), TextAnchor.MiddleLeft);
                Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(330f, 26f));
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var value = MakeText(row.transform, "Value", "", 15, _fontBold, Color.white, TextAnchor.MiddleRight);
                Place(value.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-64f, 0f), new Vector2(346f, 26f));
                value.horizontalOverflow = HorizontalWrapMode.Overflow;
                var check = MakeText(row.transform, "Check", "", 22, _fontBold, Hex("#4ade80"), TextAnchor.MiddleCenter);
                Place(check.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(34f, 30f));
                _resRows.Add(new ResultRow { root = row.gameObject, rt = row.rectTransform, label = label, value = value, check = check });
            }

            _resVerdict = MakeText(panel, "Verdict", "", 18, _fontMed, Hex("#a9b8cc"), TextAnchor.MiddleCenter);
            Place(_resVerdict.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -344f), new Vector2(770f, 84f));
            _resPayment = MakeText(panel, "Payment", "", 18, _fontBold, Hex("#4ade80"), TextAnchor.MiddleCenter);
            Place(_resPayment.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(770f, 28f));
            _resPayment.horizontalOverflow = HorizontalWrapMode.Overflow;

            // buttons
            var restartBg = MakeImage(panel, "RestartBtn", _roundedSmall, Hex("#1a2434"), true);
            Place(restartBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-146f, 40f), new Vector2(262f, 56f));
            var restartTxt = MakeText(restartBg.transform, "Text", "Собрать заново", 17, _fontBold, Hex("#d5dfec"), TextAnchor.MiddleCenter);
            Stretch(restartTxt.rectTransform, 0f, 0f, 0f, 0f);
            MakeButton(restartBg.gameObject, restartBg, () => _ctrl.RestartBuild());

            var contBg = MakeImage(panel, "ContinueBtn", _roundedSmall, Hex("#22d3ee"), true);
            Place(contBg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(146f, 40f), new Vector2(262f, 56f));
            _resPrimaryLabel = MakeText(contBg.transform, "Text", "Продолжить", 17, _fontBold, Hex("#04202b"), TextAnchor.MiddleCenter);
            Stretch(_resPrimaryLabel.rectTransform, 0f, 0f, 0f, 0f);
            _resPrimaryBtn = MakeButton(contBg.gameObject, contBg, () => _ctrl.ResultPrimaryAction());

            _resultRoot.SetActive(false);
        }

        public void ShowResult(OrderDef order, BuildState state, bool budgetOk, bool scoreOk, bool paidNow, bool alreadyDone, bool hasNextOrder)
        {
            _resultRoot.SetActive(true);
            var labels = new List<string>();
            var values = new List<string>();
            var checks = new List<bool>();

            labels.Add("Стоимость сборки");
            values.Add(Fmt(state.TotalPrice) + " ₽  /  бюджет " + Fmt(order.Budget) + " ₽");
            checks.Add(budgetOk);
            labels.Add("Балл производительности");
            values.Add(state.TotalPerf + "  /  нужно ≥ " + order.MinScore);
            checks.Add(scoreOk);
            labels.Add("Энергопотребление");
            values.Add(state.TotalPower + " Вт  /  БП " + state.PsuWatts + " Вт");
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
                row.rt.anchoredPosition = new Vector2(0f, -132f - i * 58f);
                row.label.text = labels[i];
                row.value.text = values[i];
                row.check.text = checks[i] ? "✓" : "✗";
                row.check.color = checks[i] ? Hex("#4ade80") : Hex("#f87171");
                row.value.color = checks[i] ? Color.white : Hex("#f0a0a0");
            }

            float verdictY = -(132f + (labels.Count - 1) * 58f + 50f + 24f);
            _resVerdict.rectTransform.anchoredPosition = new Vector2(0f, verdictY);
            _resPayment.rectTransform.anchoredPosition = new Vector2(0f, verdictY - 88f);
            float panelH = 690f + Mathf.Max(0, labels.Count - 3) * 58f;
            _resultPanel.sizeDelta = new Vector2(840f, panelH);
            float scale = _mobile ? Mathf.Min(1.40f, 1010f / panelH) : 1f;
            _resultPanel.localScale = Vector3.one * scale;

            _resTitle.text = allOk ? "ЗАКАЗ ВЫПОЛНЕН" : "ЗАКАЗ НЕ ВЫПОЛНЕН";
            _resTitle.color = allOk ? Hex("#4ade80") : Hex("#fbbf24");
            _resSubtitle.text = order.Title + "  •  " + order.Client + ", " + order.City;

            if (allOk)
            {
                _resVerdict.text = "Отличная работа! Заказчик доволен сборкой.";
                _resVerdict.color = Hex("#8be3ac");
            }
            else
            {
                var reasons = new List<string>();
                if (!budgetOk) reasons.Add("бюджет превышен");
                if (!scoreOk) reasons.Add("не хватает производительности");
                if (!reqsOk) reasons.Add("не выполнено: " + string.Join(", ", failed.ToArray()));
                _resVerdict.text = "Заказчик не принял работу — " + string.Join("; ", reasons.ToArray()) + ".";
                _resVerdict.color = Hex("#f6b3b3");
            }

            if (allOk && paidNow)
            {
                _resPayment.text = "Оплата заказа: +" + Fmt(order.Payment) + " ₽   •   всего заработано: " + Fmt(_ctrl.Earned) + " ₽";
                _resPayment.color = Hex("#4ade80");
            }
            else if (allOk && alreadyDone)
            {
                _resPayment.text = "Заказ уже был выполнен ранее — оплата не начисляется";
                _resPayment.color = Hex("#8ea4bc");
            }
            else
            {
                _resPayment.text = "Оплата не начислена";
                _resPayment.color = Hex("#f6b3b3");
            }
            _resPrimaryLabel.text = hasNextOrder ? "Следующий заказ" : "Продолжить";
        }

        public void HideResult() { _resultRoot.SetActive(false); }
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

            var bg = MakeImage(rt, "Bg", _rect, Hex("#071120"));
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            var top = MakeImage(rt, "TopStrip", _rect, Hex("#0d1e30"));
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.anchoredPosition = Vector2.zero;
            top.rectTransform.sizeDelta = new Vector2(0f, 34f);
            _monHeader = MakeText(top.transform, "Header", "PC EXPERT OS", 14, _monoBold, Hex("#22d3ee"), TextAnchor.MiddleLeft);
            Place(_monHeader.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(400f, 24f));
            var dot = MakeText(top.transform, "Status", "SYSTEM READY", 12, _mono, Hex("#5d7f99"), TextAnchor.MiddleRight);
            Place(dot.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(200f, 24f));

            _monMain = MakeText(rt, "Main", "0 / 8", 42, _fontBold, Color.white, TextAnchor.MiddleCenter);
            Place(_monMain.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 16f), new Vector2(560f, 70f));
            _monMain.horizontalOverflow = HorizontalWrapMode.Overflow;
            _monSub = MakeText(rt, "Sub", "Установлено деталей", 18, _fontReg, Hex("#8ea4bc"), TextAnchor.MiddleCenter);
            Place(_monSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(560f, 30f));
            _monSub.horizontalOverflow = HorizontalWrapMode.Overflow;

            var dotLine = MakeImage(rt, "BottomLine", _rect, Hex("#22d3ee", 0.5f));
            dotLine.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            dotLine.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dotLine.rectTransform.pivot = new Vector2(0.5f, 0f);
            dotLine.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            dotLine.rectTransform.sizeDelta = new Vector2(120f, 3f);
        }

        public void SetMonitor(string main, string sub, Color mainColor, string header = null)
        {
            if (_monMain == null) return;
            _monMain.text = main;
            _monMain.color = mainColor;
            _monSub.text = sub;
            if (header != null) _monHeader.text = header;
        }

        // ---------------------------------------------------------------- refresh
        public void Refresh()
        {
            if (_ctrl == null) return;
            var state = _ctrl.State;
            var order = _ctrl.Order;

            if (_bottomBar != null)
            {
                float textW = Mathf.Max(300f, _bottomBar.rect.width - (_mobile ? 976f : 672f));
                _selName.rectTransform.sizeDelta = new Vector2(textW, _mobile ? 44f : 28f);
                _selStatus.rectTransform.sizeDelta = new Vector2(textW, _mobile ? 66f : 38f);
            }

            // stats
            bool budgetOk = state.TotalPrice <= order.Budget;
            _costValue.text = Fmt(state.TotalPrice) + " ₽";
            _costValue.color = budgetOk ? Color.white : Hex("#f87171");
            _costSub.text = "бюджет " + Fmt(order.Budget) + " ₽";
            _costSub.color = budgetOk ? Hex("#8393a8") : Hex("#f87171");

            _powerValue.text = state.TotalPower > 0 ? state.TotalPower + " Вт" : "—";
            bool psuOk = state.PsuOk;
            if (state.Has(PartCategory.Psu))
            {
                _powerSub.text = "БП " + state.PsuWatts + " Вт";
                _powerSub.color = psuOk ? Hex("#8393a8") : Hex("#f87171");
            }
            else
            {
                _powerSub.text = "БП не выбран";
                _powerSub.color = Hex("#8393a8");
            }

            _scoreValue.text = state.TotalPerf.ToString();
            _scoreValue.color = state.TotalPerf >= order.MinScore ? Hex("#4ade80") : Color.white;
            _scoreSub.text = "цель ≥ " + order.MinScore;
            _scoreSub.color = Hex("#8393a8");

            int orderNo = _ctrl.OrderIndex + 1, orderTotal = Catalog.Orders.Count;
            if (_orderLabel != null)
                _orderLabel.text = "ЗАКАЗ " + orderNo + " ИЗ " + orderTotal + "  •  ВЫПОЛНЕНО: " + _ctrl.CompletedCount;
            if (_orderBtnText != null)
                _orderBtnText.text = _mobile
                    ? (orderNo + "/" + orderTotal + " • " + order.ShortTitle)
                    : (order.ShortTitle + " • " + order.Client);
            if (_orderBtnBg != null)
                _orderBtnBg.color = Color.Lerp(Hex("#16263a"), Hex(order.Accent), 0.24f);
            _orderBrief.text = order.Brief;

            // category buttons
            foreach (var kv in _catButtons)
            {
                bool sel = kv.Key == _ctrl.Category;
                kv.Value.bg.color = sel ? Hex("#1b3147") : Hex("#131b27");
                kv.Value.label.color = sel ? Color.white : Hex("#c3cedd");
                kv.Value.check.text = state.Has(kv.Key) ? "✓" : "";
            }

            // cards (scrollable list)
            bool categoryChanged = !_hasShownCategory || _shownCategory != _ctrl.Category;
            _shownCategory = _ctrl.Category;
            _hasShownCategory = true;
            var list = Catalog.ByCategory(_ctrl.Category);
            float cardH = _cardSize.y, cardGap = _cardGap;
            float contentH = list.Count > 0 ? list.Count * cardH + (list.Count - 1) * cardGap + 6f : 0f;
            if (_cardsContent != null)
                _cardsContent.sizeDelta = new Vector2(0f, Mathf.Max(contentH, _cardsVpH));
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (i >= list.Count) { card.root.SetActive(false); card.part = null; continue; }
                card.root.SetActive(true);
                var crt = card.bg.rectTransform;
                crt.anchoredPosition = new Vector2(0f, -i * (cardH + cardGap));
                crt.sizeDelta = new Vector2(_cardSize.x, cardH);
                var p = list[i];
                card.part = p;
                Color accent = Hex(p.Accent);
                card.accent.color = accent;
                card.name.text = p.Name;
                card.price.text = Fmt(p.Price) + " ₽";
                card.price.color = Color.Lerp(accent, Color.white, 0.30f);
                card.specs.text = p.Specs;
                bool installed = state.Get(p.Category) == p;
                string reason;
                if (installed)
                {
                    card.status.text = "✓ Установлено в сборку";
                    card.status.color = Hex("#4ade80");
                }
                else if (state.CheckCompatibility(p, out reason))
                {
                    card.status.text = state.Has(p.Category) ? "✓ Совместимо • заменит текущую" : "✓ Совместимо";
                    card.status.color = Hex("#7bd8a4");
                }
                else
                {
                    card.status.text = "✕ " + reason;
                    card.status.color = Hex("#f87171");
                }
                bool sel = p == _ctrl.SelectedPart;
                card.bg.color = sel ? Hex("#1d3148") : Hex("#131b27");
                card.accent.color = new Color(accent.r, accent.g, accent.b, sel ? 1f : 0.55f);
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

            if (selPart == null)
            {
                _selName.text = "Деталь не выбрана";
                _selStatus.text = "Выберите деталь в каталоге слева";
                _selStatus.color = Hex("#93a4ba");
            }
            else
            {
                _selName.text = selPart.Name;
                string reason;
                bool compat = state.CheckCompatibility(selPart, out reason);
                if (installedHere)
                {
                    _selStatus.text = "Деталь уже установлена в сборку • " + selPart.Specs;
                    _selStatus.color = Hex("#7bd8a4");
                }
                else if (compat)
                {
                    _selStatus.text = (hasInstalled ? "Совместимо — заменит установленную деталь • " : "Совместимо с текущей сборкой • ") + selPart.Specs;
                    _selStatus.color = Hex("#9fb0c6");
                }
                else
                {
                    _selStatus.text = "Несовместимо: " + reason;
                    _selStatus.color = Hex("#f87171");
                }
            }

            bool lockUi = _ctrl.IsBooting;
            bool canInstall = !lockUi && selPart != null && !installedHere && state.CheckCompatibility(selPart, out _);
            string installText = installedHere ? "Установлено" : (hasInstalled ? "Заменить" : "Установить");
            _installLabel.text = installText;
            SetBtnEnabled(_installBtn, _installBg, _installLabel, canInstall, Hex("#22d3ee"), Hex("#182230"), Hex("#04202b"), Hex("#55647a"));

            bool canRemove = !lockUi && hasInstalled;
            SetBtnEnabled(_removeBtn, _removeBg, _removeLabel, canRemove, Hex("#2a1c22"), Hex("#141b26"), Hex("#ff9b9b"), Hex("#4b586c"));

            // power button
            bool complete = state.IsComplete && state.PsuOk;
            if (_ctrl.Powered)
            {
                _powerLabel.text = "ВЫКЛЮЧИТЬ ПК";
                SetBtnEnabled(_powerBtn, _powerBg, _powerLabel, !lockUi, Hex("#f59e0b"), Hex("#17212e"), Hex("#2a1a02"), Hex("#4f5d72"));
                _powerHint.text = "ПК работает";
                _powerHint.color = Hex("#fbbf24");
            }
            else
            {
                _powerLabel.text = "ВКЛЮЧИТЬ ПК";
                SetBtnEnabled(_powerBtn, _powerBg, _powerLabel, !lockUi && complete, Hex("#22c55e"), Hex("#17212e"), Hex("#04210f"), Hex("#4f5d72"));
                if (lockUi) { _powerHint.text = ""; }
                else if (!state.IsComplete)
                {
                    _powerHint.text = _mobile
                        ? "Осталось деталей: " + state.MissingCategories().Count
                        : "Осталось: " + state.MissingText();
                    _powerHint.color = Hex("#7e8ea5");
                }
                else if (!state.PsuOk)
                {
                    _powerHint.text = "БП не потянет: нужно ≥ " + state.TotalPower + " Вт";
                    _powerHint.color = Hex("#f87171");
                }
                else
                {
                    _powerHint.text = "Всё готово к запуску!";
                    _powerHint.color = Hex("#4ade80");
                }
            }

            UpdateOrdersOverlay();
        }
    }
}
