using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace PCExpert
{
    public enum SmartActionKind { None, OpenMail, OpenShop, InstallPart, ReplacePsu, OpenOS, BringPcToDesk }

    public struct SmartAction
    {
        public SmartActionKind Kind;
        public PartCategory Category;
        public PartDef Part;
        public string Label;
        public string Detail;
    }

    /// <summary>Gameplay loop: apartment, email orders, parts procurement and delivery, sleep/day cycle,
    /// movable PCs on the desk and floor, boot sequence and PC Expert OS.</summary>
    public class GameController : MonoBehaviour
    {
        // ------------------------------------------------------------ public state
        public int Day { get; private set; }
        public int Cash { get; private set; }
        public int Earned { get; private set; }
        public int CompletedCount { get; private set; }
        public int ApartmentLevel { get; private set; }
        public bool IsBooting { get; private set; }
        public bool Powered { get; private set; }
        public PartCategory Category { get; private set; }
        public PartDef SelectedPart { get; private set; }
        public bool WalkMode { get { return _walkMode; } }
        public string WalkPrompt { get; private set; }
        public bool HasWalkTarget { get { return _walkTargetKind != 0; } }
        public WorldCycle World { get { return _cycle; } }
        public string ClockText { get { return _cycle != null ? _cycle.ClockText : "--:--"; } }
        public string SeasonName { get { return _cycle != null ? _cycle.SeasonName : ""; } }
        public string DayPhaseName { get { return _cycle != null ? _cycle.PhaseName : ""; } }

        public int ReviewsCount { get; private set; }
        public int StarsTotal { get; private set; }
        public float Rating { get { return ReviewsCount > 0 ? (float)StarsTotal / ReviewsCount : 0f; } }
        public bool IsDevBuild { get { return DevBuild.Enabled; } }
        public ApartmentTier Apartment { get { return Apartments.Tiers[Mathf.Clamp(ApartmentLevel, 0, Apartments.Tiers.Length - 1)]; } }
        public List<EmailOffer> Emails { get { return _emails; } }
        public List<ActiveOrder> ActiveOrders { get { return _active; } }
        public List<PcUnit> PcUnits { get { return _pcs; } }
        public BuildState State { get { return _deskPc != null ? _deskPc.State : _emptyState; } }
        public ActiveOrder CurrentOrder { get { return _deskPc != null ? OrderForPc(_deskPc) : null; } }
        public OrderDef Order { get { return CurrentOrder != null ? CurrentOrder.Def : Catalog.Orders[0]; } }
        public PcUnit CurrentPc { get { return _deskPc; } }
        public bool HasDeskPc { get { return _deskPc != null; } }
        public bool HasOrder { get { return CurrentOrder != null; } }
        public int OrderIndex { get { var o = CurrentOrder; return o != null ? _active.IndexOf(o) : -1; } }
        public bool InputBlocked { get { return IsBooting || (_ui != null && _ui.IsAnyOverlayOpen); } }
        public Vector2 WalkMoveInput { get { return _walker != null ? _walker.MoveInput : Vector2.zero; } }

        // ------------------------------------------------------------ private state
        private WorkshopContext _ctx;
        private WorldCycle _cycle;
        private GameUI _ui;
        private RoomWalker _walker;
        private OrbitCamera _orbit;
        private Coroutine _bootRoutine;
        private readonly bool[] _completed = new bool[Catalog.Orders.Count];
        private readonly List<EmailOffer> _emails = new List<EmailOffer>();
        private readonly List<ActiveOrder> _active = new List<ActiveOrder>();
        private readonly List<PcUnit> _pcs = new List<PcUnit>();
        private readonly BuildState _emptyState = new BuildState();
        private PcUnit _deskPc;
        private int _nextEmailUid = 1, _nextOrderUid = 1, _nextPcId = 1, _nextTemplate;
        private bool _walkMode;
        private int _walkTargetKind, _walkTargetPcId;
        private string _lastWalkPrompt;
        private Transform _stockBoxesRoot;
        private readonly List<GameObject> _stockBoxes = new List<GameObject>();
        private Material[] _boxMats;
        private Font _pcLabelFont;
        private Transform _roomRoot;

        private RigView DeskRig { get { return _deskPc != null ? _deskPc.Rig : null; } }

        // ------------------------------------------------------------ lifecycle
        private void Start()
        {
            AudioDirector.Ensure();
            Palette.Init();
            Palette.SetLedPower(0.05f);
            Day = 1;
            Cash = DevBuild.Enabled ? DevBuild.StartCash : 0;
            Earned = DevBuild.Enabled ? DevBuild.StartCash : 0;
            CompletedCount = 0;
            ReviewsCount = 0;
            StarsTotal = 0;
            ApartmentLevel = 0;
            Category = PartCategory.Case;

            _ctx = WorkshopBuilder.Build();
            _cycle = gameObject.AddComponent<WorldCycle>();
            _cycle.Init(_ctx);
            _roomRoot = GameObject.Find("Workshop") != null ? GameObject.Find("Workshop").transform : null;
            _stockBoxesRoot = _ctx.StockAnchor;
            _boxMats = new[]
            {
                Palette.CreateLit("PackageA", new Color(0.46f, 0.34f, 0.23f), 0f, 0.3f),
                Palette.CreateLit("PackageB", new Color(0.37f, 0.29f, 0.21f), 0f, 0.3f),
                Palette.CreateLit("PackageC", new Color(0.30f, 0.36f, 0.40f), 0f, 0.32f)
            };
            _pcLabelFont = Resources.Load<Font>("Fonts/NotoSans-Medium");
            if (_pcLabelFont == null) _pcLabelFont = Resources.Load<Font>("Fonts/NotoSans-Regular");

            _ui = new GameObject("GameUI").AddComponent<GameUI>();
            _ui.Build(this, _ctx);

            _orbit = _ctx.Cam.GetComponent<OrbitCamera>();
            if (_orbit != null) _orbit.OnTap += OnScreenTap;
            _walker = _ctx.Cam.gameObject.AddComponent<RoomWalker>();
            _walker.Init(this);

            SpawnEmail(_nextTemplate++);
            SpawnEmail(_nextTemplate++);
            RefreshAll();
            if (DevBuild.Enabled)
                _ui.ShowToast("Dev-сборка · стартовый капитал " + GameUI.Fmt(DevBuild.StartCash) + " ₽", 2);
        }

        private void OnScreenTap(Vector2 pos)
        {
            if (WalkMode) return;
            if (IsBooting || _ui.IsResultOpen) return;
            if (UiHit.IsOverUI(pos)) return;
            if (TryMonitorClick(pos)) return;
            if (_deskPc != null && _deskPc.Rig != null) _deskPc.Rig.TryClickAt(pos);
        }

        /// <summary>While the PC is on, clicking the monitor opens PC Expert OS on top of the workshop.</summary>
        private bool TryMonitorClick(Vector2 pos)
        {
            if (WalkMode) return false;
            if (!Powered || IsBooting || _ui == null || _ui.IsResultOpen) return false;
            if (_ctx == null || _ctx.MonitorAnchor == null || _ctx.Cam == null) return false;
            Ray ray = _ctx.Cam.ScreenPointToRay(pos);
            Vector3 o = _ctx.MonitorAnchor.InverseTransformPoint(ray.origin);
            Vector3 d = _ctx.MonitorAnchor.InverseTransformDirection(ray.direction);
            if (Mathf.Abs(d.z) < 0.0001f) return false;
            float t = (_ctx.MonitorScreenLocal.z - o.z) / d.z;
            if (t <= 0f) return false;
            Vector3 p = o + d * t;
            if (Mathf.Abs(p.x - _ctx.MonitorScreenLocal.x) > 0.30f) return false;
            if (Mathf.Abs(p.y - _ctx.MonitorScreenLocal.y) > 0.172f) return false;
            _ui.ShowOS(false);
            return true;
        }

        // ------------------------------------------------------------ lookups
        public EmailOffer EmailByUid(int uid)
        {
            for (int i = 0; i < _emails.Count; i++) if (_emails[i].Uid == uid) return _emails[i];
            return null;
        }

        public ActiveOrder ActiveOrderByUid(int uid)
        {
            for (int i = 0; i < _active.Count; i++) if (_active[i].Uid == uid) return _active[i];
            return null;
        }

        public ActiveOrder OrderForPc(PcUnit pc)
        {
            if (pc == null) return null;
            for (int i = 0; i < _active.Count; i++) if (_active[i].Uid == pc.OrderUid) return _active[i];
            return null;
        }

        public PcUnit PcForOrder(ActiveOrder order)
        {
            if (order == null) return null;
            for (int i = 0; i < _pcs.Count; i++) if (_pcs[i].OrderUid == order.Uid) return _pcs[i];
            return null;
        }

        public PcUnit PcById(int id)
        {
            for (int i = 0; i < _pcs.Count; i++) if (_pcs[i].Id == id) return _pcs[i];
            return null;
        }

        public bool IsCompleted(int templateIndex)
        {
            return templateIndex >= 0 && templateIndex < _completed.Length && _completed[templateIndex];
        }

        public int UnacceptedEmailCount()
        {
            int n = 0;
            for (int i = 0; i < _emails.Count; i++) if (!_emails[i].Accepted) n++;
            return n;
        }

        private int TemplateIndex(OrderDef def)
        {
            for (int i = 0; i < Catalog.Orders.Count; i++) if (Catalog.Orders[i] == def) return i;
            return -1;
        }

        // ------------------------------------------------------------ email / orders
        private EmailOffer SpawnEmail(int templateIndex)
        {
            int idx = ((templateIndex % Catalog.Orders.Count) + Catalog.Orders.Count) % Catalog.Orders.Count;
            var def = Catalog.Orders[idx];
            var e = new EmailOffer
            {
                Uid = _nextEmailUid++,
                Def = def,
                CreatedDay = Day,
                ExpiresDay = Day + 3,
                Accepted = false
            };
            _emails.Add(e);
            return e;
        }

        public bool AcceptEmail(int emailUid)
        {
            if (IsBooting || (_ui != null && _ui.IsResultOpen)) return false;
            var email = EmailByUid(emailUid);
            if (email == null || email.Accepted) return false;
            if (email.ExpiresDay < Day)
            {
                _emails.Remove(email);
                _ui.ShowToast("Письмо уже просрочено", 1);
                RefreshAll();
                return false;
            }
            if (_active.Count >= Apartment.OrderCapacity)
            {
                _ui.ShowToast("Все места для заказов заняты — улучшите квартиру", 1);
                return false;
            }
            int slot = _deskPc == null ? 0 : FindFreeFloorSlot();
            if (slot < 0)
            {
                _ui.ShowToast("Нет свободного места для ПК — улучшите квартиру", 1);
                return false;
            }

            email.Accepted = true;
            var ao = new ActiveOrder
            {
                Uid = _nextOrderUid++,
                EmailUid = email.Uid,
                Def = email.Def,
                AcceptedDay = Day,
                DeadlineDay = Day + 4,
                PcId = 0
            };
            _active.Add(ao);
            var pc = CreatePcUnit(ao, slot);
            if (slot == 0)
            {
                _deskPc = pc;
                Category = PartCategory.Case;
                SelectedPart = null;
            }
            _ui.ShowToast("Заказ принят: " + email.Def.Title + " · срок " + DaysWord(ao.DeadlineDay - Day), 2);
            RefreshAll();
            return true;
        }

        public static string DaysWord(int days)
        {
            int n = Mathf.Abs(days) % 100;
            int n1 = n % 10;
            if (n > 10 && n < 20) return days + " дн.";
            if (n1 == 1) return days + " день";
            if (n1 >= 2 && n1 <= 4) return days + " дня";
            return days + " дн.";
        }

        // ------------------------------------------------------------ PC units
        private Vector3 SlotPosition(int slot)
        {
            if (slot <= 0) return WorkshopBuilder.RigPosition;
            int idx = Mathf.Clamp(slot - 1, 0, _ctx.FloorPcSlots.Length - 1);
            return _ctx.FloorPcSlots[idx];
        }

        private int FindFreeFloorSlot()
        {
            int maxSlot = Mathf.Min(Apartment.PcCapacity, _ctx.FloorPcSlots.Length);
            for (int s = 1; s <= maxSlot; s++)
            {
                bool used = false;
                for (int i = 0; i < _pcs.Count; i++) if (_pcs[i].Slot == s) { used = true; break; }
                if (!used) return s;
            }
            return -1;
        }

        private PcUnit CreatePcUnit(ActiveOrder ao, int slot)
        {
            var root = new GameObject("PcUnit_" + _nextPcId);
            root.transform.position = SlotPosition(slot);
            root.transform.rotation = Quaternion.identity;
            var pc = new PcUnit { Id = _nextPcId++, OrderUid = ao.Uid, Slot = slot, Root = root.transform };

            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var padCol = pad.GetComponent<Collider>();
            if (padCol != null) Destroy(padCol);
            pad.name = "PcPad";
            pad.transform.SetParent(root.transform, false);
            pad.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            pad.transform.localScale = new Vector3(0.46f, 0.015f, 0.34f);
            pad.GetComponent<Renderer>().sharedMaterial = Palette.CreateLit("PcPadMat", new Color(0.07f, 0.08f, 0.10f), 0.3f, 0.35f, 0.25f);

            var rig = root.AddComponent<RigView>();
            rig.Init(root.transform);
            rig.Interactive = slot == 0;
            rig.AllowSlotClicks = slot == 0;
            rig.OnSlotClicked = slot == 0 ? (System.Action<PartCategory>)OnSlotClicked3D : null;
            rig.BeforeClick = slot == 0 ? (System.Func<Vector2, bool>)TryMonitorClick : null;
            pc.Rig = rig;
            CreatePcLabel(pc);
            _pcs.Add(pc);
            ao.PcId = pc.Id;
            PlacePcAtSlot(pc, slot);
            return pc;
        }

        private void CreatePcLabel(PcUnit pc)
        {
            var go = new GameObject("PcLabel", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pc.Root, false);
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * 0.001f;
            rt.localPosition = new Vector3(0f, 0.66f, 0f);
            rt.sizeDelta = new Vector2(300f, 76f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            pc.LabelCanvas = canvas;

            var bgGo = new GameObject("Bg", typeof(RectTransform));
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.SetParent(rt, false);
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var bg = bgGo.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.045f, 0.055f, 0.84f);
            bg.raycastTarget = false;

            var titleGo = new GameObject("Title", typeof(RectTransform));
            var titleRt = (RectTransform)titleGo.transform;
            titleRt.SetParent(rt, false);
            titleRt.anchorMin = new Vector2(0f, 0.45f); titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(10f, 0f); titleRt.offsetMax = new Vector2(-10f, -4f);
            var tt = titleGo.AddComponent<Text>();
            tt.font = _pcLabelFont; tt.fontSize = 26; tt.alignment = TextAnchor.MiddleCenter; tt.color = new Color(0.93f, 0.94f, 0.95f);
            tt.raycastTarget = false; tt.supportRichText = false; tt.horizontalOverflow = HorizontalWrapMode.Overflow;
            pc.LabelTitle = tt;

            var subGo = new GameObject("Sub", typeof(RectTransform));
            var subRt = (RectTransform)subGo.transform;
            subRt.SetParent(rt, false);
            subRt.anchorMin = new Vector2(0f, 0f); subRt.anchorMax = new Vector2(1f, 0.45f);
            subRt.offsetMin = new Vector2(10f, 4f); subRt.offsetMax = new Vector2(-10f, 0f);
            var st = subGo.AddComponent<Text>();
            st.font = _pcLabelFont; st.fontSize = 19; st.alignment = TextAnchor.MiddleCenter; st.color = new Color(0.62f, 0.66f, 0.72f);
            st.raycastTarget = false; st.supportRichText = false; st.horizontalOverflow = HorizontalWrapMode.Overflow;
            pc.LabelSub = st;
        }

        private void UpdatePcLabel(PcUnit pc)
        {
            if (pc == null || pc.LabelTitle == null) return;
            var ao = OrderForPc(pc);
            pc.LabelTitle.text = "ПК " + pc.Id + " · " + (ao != null ? ao.Def.ShortTitle : "—");
            string place = pc.Slot == 0 ? "на столе · редактирование" : "на полу · место " + pc.Slot;
            pc.LabelSub.text = place + " · " + pc.State.InstalledCount + "/8";
            if (pc.LabelCanvas != null) pc.LabelCanvas.transform.localPosition = new Vector3(0f, pc.Slot == 0 ? 0.66f : 0.68f, 0f);
        }

        private void PlacePcAtSlot(PcUnit pc, int slot)
        {
            if (pc == null) return;
            pc.Slot = slot;
            if (pc.Root != null)
            {
                pc.Root.position = SlotPosition(slot);
                pc.Root.rotation = Quaternion.identity;
            }
            if (pc.Rig != null)
            {
                pc.Rig.Interactive = slot == 0;
                pc.Rig.AllowSlotClicks = slot == 0;
                pc.Rig.OnSlotClicked = slot == 0 ? (System.Action<PartCategory>)OnSlotClicked3D : null;
                pc.Rig.BeforeClick = slot == 0 ? (System.Func<Vector2, bool>)TryMonitorClick : null;
            }
            UpdatePcLabel(pc);
        }

        private void RemovePcUnit(PcUnit pc)
        {
            if (pc == null) return;
            if (_deskPc == pc) _deskPc = null;
            _pcs.Remove(pc);
            if (pc.Rig != null) pc.Rig.ClearAll();
            if (pc.Root != null) Destroy(pc.Root.gameObject);
        }

        public bool BringOrderToDesk(int orderUid, bool playSound = true)
        {
            var ao = ActiveOrderByUid(orderUid);
            return ao != null && BringOrderToDesk(ao, playSound);
        }

        public bool BringOrderToDesk(ActiveOrder ao, bool playSound = true)
        {
            if (ao == null) return false;
            var pc = PcForOrder(ao);
            if (pc == null) return false;
            if (pc == _deskPc)
            {
                RefreshAll();
                return true;
            }
            if (IsBooting || Powered) PowerOffInternal();
            var old = _deskPc;
            if (old != null)
            {
                int oldDeskPcSlot = pc.Slot;
                _deskPc = pc;
                PlacePcAtSlot(pc, 0);
                PlacePcAtSlot(old, oldDeskPcSlot);
            }
            else
            {
                _deskPc = pc;
                PlacePcAtSlot(pc, 0);
            }
            if (playSound) AudioDirector.Play(Sfx.Drop, 0.55f);
            Category = PartCategory.Case;
            SelectedPart = null;
            SelectCategory(Category, false);
            RefreshAll();
            return true;
        }

        public bool MoveDeskPcToFloor()
        {
            if (IsBooting || (_ui != null && _ui.IsResultOpen)) return false;
            if (_deskPc == null)
            {
                _ui.ShowToast("На столе нет компьютера", 0);
                return false;
            }
            int slot = FindFreeFloorSlot();
            if (slot < 0)
            {
                _ui.ShowToast("На полу нет свободного места — улучшите квартиру", 1);
                return false;
            }
            if (Powered) PowerOffInternal();
            var old = _deskPc;
            _deskPc = null;
            PlacePcAtSlot(old, slot);
            AudioDirector.Play(Sfx.Drop, 0.55f, 0.86f);
            _ui.ShowToast("ПК убран на пол · место " + slot, 0);
            Category = PartCategory.Case;
            SelectedPart = null;
            RefreshAll();
            return true;
        }

        // ------------------------------------------------------------ shop / parts
        public int DeliveryDays(PartDef p)
        {
            return p.Price >= 40000 ? 3 : 2;
        }

        public bool OrderHasPart(ActiveOrder ao, PartDef p)
        {
            if (ao == null || p == null) return false;
            for (int i = 0; i < ao.Parts.Count; i++) if (ao.Parts[i].Part == p) return true;
            return false;
        }

        public bool IsDelivered(ActiveOrder ao, PartDef p)
        {
            if (ao == null || p == null) return false;
            for (int i = 0; i < ao.Parts.Count; i++) if (ao.Parts[i].Part == p && ao.Parts[i].Delivered) return true;
            return false;
        }

        public List<PartDef> DeliveredParts(ActiveOrder ao, PartCategory cat)
        {
            var list = new List<PartDef>();
            if (ao == null) return list;
            for (int i = 0; i < ao.Parts.Count; i++)
            {
                var op = ao.Parts[i];
                if (op.Delivered && op.Part.Category == cat) list.Add(op.Part);
            }
            return list;
        }

        public int PendingCount(ActiveOrder ao)
        {
            if (ao == null) return 0;
            int n = 0;
            for (int i = 0; i < ao.Parts.Count; i++) if (!ao.Parts[i].Delivered) n++;
            return n;
        }

        public bool OrderPart(PartDef p)
        {
            if (p == null) return false;
            var ao = CurrentOrder;
            if (ao == null)
            {
                _ui.ShowToast("Сначала примите заказ во вкладке «Почта»", 1);
                return false;
            }
            if (OrderHasPart(ao, p))
            {
                _ui.ShowToast("Эта деталь уже заказана для заказа", 1);
                return false;
            }
            int remaining = ao.Def.Budget - ao.Spent;
            if (p.Price > remaining)
            {
                _ui.ShowToast("Не хватает бюджета заказа: осталось " + GameUI.Fmt(Mathf.Max(0, remaining)) + " ₽", 1);
                return false;
            }
            int days = DeliveryDays(p);
            ao.Parts.Add(new OrderedPart { Part = p, ArriveDay = Day + days, Delivered = false });
            AudioDirector.Play(Sfx.Drop, 0.4f, 1.08f);
            _ui.ShowToast("Заказано: " + p.Name + " · доставка " + DaysWord(days) + ", день " + (Day + days), 0);
            RefreshAll();
            return true;
        }

        // ------------------------------------------------------------ selection
        public void SelectCategory(PartCategory cat, bool playSound = true)
        {
            if (playSound)
            {
                AudioDirector.Play(Sfx.Select, 0.42f);
                if (_orbit != null && !WalkMode && !IsBooting) _orbit.FocusCategory(cat);
            }
            Category = cat;
            SelectedPart = null;
            var ao = CurrentOrder;
            if (ao != null)
            {
                var list = DeliveredParts(ao, cat);
                if (list.Count > 0)
                {
                    var installed = State.Get(cat);
                    if (installed != null && list.Contains(installed)) SelectedPart = installed;
                    else
                    {
                        SelectedPart = list[0];
                        for (int i = 0; i < list.Count; i++)
                        {
                            string r;
                            if (State.CheckCompatibility(list[i], out r)) { SelectedPart = list[i]; break; }
                        }
                    }
                }
            }
            RefreshAll();
        }

        public void SelectPart(PartDef p)
        {
            if (p == null) return;
            var ao = CurrentOrder;
            if (ao == null || !IsDelivered(ao, p)) return;
            AudioDirector.Play(Sfx.Toggle, 0.5f);
            SelectedPart = p;
            _ui.Refresh();
        }

        public void SelectOrder(int index)
        {
            if (index < 0 || index >= _active.Count) return;
            AudioDirector.Play(Sfx.Nav, 0.45f);
            BringOrderToDesk(_active[index], false);
        }

        public void StepOrder(int delta)
        {
            if (IsBooting || (_ui != null && _ui.IsResultOpen)) return;
            if (_active.Count == 0)
            {
                _ui.ShowToast("Нет активных заказов — примите заказ в «Почте»", 0);
                return;
            }
            int cur = OrderIndex;
            int n = _active.Count;
            int next = cur < 0 ? 0 : ((cur + delta) % n + n) % n;
            AudioDirector.Play(Sfx.Toggle, 0.5f, delta > 0 ? 1.08f : 0.92f);
            BringOrderToDesk(_active[next], false);
        }

        private void OnSlotClicked3D(PartCategory cat)
        {
            if (IsBooting || _ui.IsResultOpen || WalkMode) return;
            SelectCategory(cat);
        }

        // ------------------------------------------------------------ install / remove
        public void InstallSelected()
        {
            if (IsBooting || SelectedPart == null) return;
            var ao = CurrentOrder;
            if (ao == null || _deskPc == null)
            {
                _ui.ShowToast("На столе нет активного ПК", 0);
                return;
            }
            if (!IsDelivered(ao, SelectedPart))
            {
                _ui.ShowToast("Деталь ещё не доставлена", 1);
                return;
            }
            if (Powered) PowerOffInternal();

            var part = SelectedPart;
            var cat = part.Category;
            var oldPart = _deskPc.State.Get(cat);
            bool wasInstalled = oldPart != null;
            string oldName = oldPart != null ? oldPart.Name : null;

            string err;
            List<string> removed;
            if (_deskPc.State.TryInstall(part, out err, out removed))
            {
                AudioDirector.Play(Sfx.Drop, 0.65f);
                AudioDirector.Play(Sfx.Impact, 0.28f, 1.08f);
                SyncRig(_deskPc, true);
                var cascade = new List<string>();
                for (int i = 0; i < removed.Count; i++) if (removed[i] != oldName) cascade.Add(removed[i]);
                string msg = wasInstalled ? "Вставлено: " + part.Name : "Установлено: " + part.Name;
                if (cascade.Count > 0) msg += " · также снято: " + string.Join(", ", cascade.ToArray());
                _ui.ShowToast(msg, 2);

                if (!wasInstalled && !_deskPc.State.IsComplete)
                {
                    int start = System.Array.IndexOf(Catalog.Categories, cat);
                    for (int k = 1; k <= Catalog.Categories.Length; k++)
                    {
                        var c = Catalog.Categories[(start + k) % Catalog.Categories.Length];
                        if (!_deskPc.State.Has(c)) { SelectCategory(c, false); return; }
                    }
                }
                RefreshAll();
            }
            else
            {
                _ui.ShowToast(err ?? "Не удалось установить деталь", 1);
            }
        }

        public void RemoveCurrentCategory()
        {
            if (IsBooting) return;
            if (_deskPc == null) { _ui.ShowToast("На столе нет активного ПК", 0); return; }
            if (Powered) PowerOffInternal();
            List<string> removed;
            if (_deskPc.State.Remove(Category, out removed))
            {
                AudioDirector.Play(Sfx.Drop, 0.6f, 0.84f);
                SyncRig(_deskPc, true);
                _ui.ShowToast(removed.Count > 1 ? "Снято: " + string.Join(", ", removed.ToArray()) : "Снято: " + removed[0], 0);
                RefreshAll();
            }
            else
            {
                _ui.ShowToast("В этой категории ничего не установлено", 0);
            }
        }

        private void SyncRig(PcUnit pc, bool animate)
        {
            if (pc == null || pc.Rig == null) return;
            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                var cat = Catalog.Categories[i];
                var desired = pc.State.Get(cat);
                var shown = pc.Rig.ShownPart(cat);
                if (shown != null && shown != desired) pc.Rig.RemovePart(cat, animate);
            }
            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                var cat = Catalog.Categories[i];
                var desired = pc.State.Get(cat);
                var shown = pc.Rig.ShownPart(cat);
                if (desired != null && shown != desired) pc.Rig.ShowPart(desired, animate);
            }
            UpdatePcLabel(pc);
        }

        // ------------------------------------------------------------ power
        public void PowerButtonPressed()
        {
            if (IsBooting || (_ui != null && _ui.IsResultOpen)) return;
            if (_deskPc == null)
            {
                _ui.ShowToast("На столе нет компьютера — поставьте ПК на стол", 0);
                return;
            }
            if (Powered)
            {
                PowerOffInternal();
                RefreshAll();
                return;
            }
            if (!State.IsComplete)
            {
                _ui.ShowToast("Сборка не завершена: " + State.MissingText(), 1);
                return;
            }
            if (!State.PsuOk)
            {
                _ui.ShowToast("БП не справится: нужно ≥ " + State.TotalPower + " Вт, установлен " + State.PsuWatts + " Вт", 1);
                return;
            }
            _bootRoutine = StartCoroutine(BootRoutine());
        }

        private void PowerOffInternal()
        {
            bool wasOn = Powered || IsBooting;
            if (_bootRoutine != null) { StopCoroutine(_bootRoutine); _bootRoutine = null; }
            IsBooting = false;
            Powered = false;
            if (wasOn)
            {
                AudioDirector.StopTestLoop();
                AudioDirector.StopFan();
                AudioDirector.Play(Sfx.PowerOff, 0.55f);
            }
            if (_deskPc != null && _deskPc.Rig != null)
            {
                _deskPc.Rig.SetBooted(false);
                _deskPc.Rig.AllowSlotClicks = true;
            }
            _ui.HideBoot();
            _ui.HideResult();
            _ui.HideOS();
            _ui.ResetOsSession();
            RefreshIdleMonitor();
        }

        public void ResultPrimaryAction() { ContinueAfterResult(); }

        public void ContinueAfterResult()
        {
            if (!_ui.IsResultOpen) return;
            _ui.HideResult();
            var ao = CurrentOrder;
            if (ao != null && ao.Completed)
            {
                FinishCompletedOrder(ao);
                return;
            }
            if (_deskPc != null && _deskPc.Rig != null) _deskPc.Rig.AllowSlotClicks = true;
            if (Powered)
            {
                _ui.ResumeOS();
                _ui.Refresh();
            }
            else RefreshAll();
        }

        private void FinishCompletedOrder(ActiveOrder ao)
        {
            PowerOffInternal();
            var pc = PcForOrder(ao);
            if (pc != null) RemovePcUnit(pc);
            _active.Remove(ao);
            if (_deskPc == null && _active.Count > 0)
            {
                var nextPc = PcForOrder(_active[0]);
                if (nextPc != null)
                {
                    _deskPc = nextPc;
                    PlacePcAtSlot(nextPc, 0);
                }
            }
            Category = PartCategory.Case;
            SelectedPart = null;
            if (_deskPc != null) SelectCategory(Category, false);
            RefreshAll();
        }

        /// <summary>Result modal: on a failed order, take all installed parts back to stock to try again.</summary>
        public void ResultSecondaryAction()
        {
            if (!_ui.IsResultOpen) return;
            var ao = CurrentOrder;
            if (ao != null && ao.Completed) { ContinueAfterResult(); return; }
            _ui.HideResult();
            if (Powered || IsBooting) PowerOffInternal();
            if (_deskPc != null)
            {
                _deskPc.State.Clear();
                if (_deskPc.Rig != null) { _deskPc.Rig.ClearAll(); _deskPc.Rig.SetBooted(false); }
                UpdatePcLabel(_deskPc);
            }
            AudioDirector.Play(Sfx.Back, 0.5f);
            _ui.ShowToast("Детали возвращены на склад — можно пересобрать ПК", 0);
            RefreshAll();
        }

        public void RestartBuild()
        {
            if (_ui != null && _ui.IsResultOpen) { ResultSecondaryAction(); return; }
            if (_deskPc == null) return;
            if (Powered || IsBooting) PowerOffInternal();
            _deskPc.State.Clear();
            if (_deskPc.Rig != null) { _deskPc.Rig.ClearAll(); _deskPc.Rig.SetBooted(false); }
            if (_deskPc.Rig != null) _deskPc.Rig.SetBooted(false);
            UpdatePcLabel(_deskPc);
            RefreshAll();
        }

        // ------------------------------------------------------------ day cycle
        public void SleepUntilMorning()
        {
            if (IsBooting || (_ui != null && _ui.IsResultOpen)) return;
            if (_ui != null) _ui.CloseAllOverlaysForSleep();
            if (Powered || IsBooting) PowerOffInternal();
            Day++;
            if (_cycle != null) _cycle.ResetToMorning();

            int delivered = 0, expiredOrders = 0, expiredEmails = 0, newEmails = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                var ao = _active[i];
                for (int j = 0; j < ao.Parts.Count; j++)
                {
                    var op = ao.Parts[j];
                    if (!op.Delivered && op.ArriveDay <= Day) { op.Delivered = true; delivered++; }
                }
            }
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (Day > _active[i].DeadlineDay)
                {
                    var ao = _active[i];
                    var pc = PcForOrder(ao);
                    if (pc != null) RemovePcUnit(pc);
                    _active.RemoveAt(i);
                    expiredOrders++;
                }
            }
            for (int i = _emails.Count - 1; i >= 0; i--)
            {
                var e = _emails[i];
                if (!e.Accepted && Day > e.ExpiresDay)
                {
                    _emails.RemoveAt(i);
                    expiredEmails++;
                }
            }
            if (UnacceptedEmailCount() < 4)
            {
                SpawnEmail(_nextTemplate++);
                newEmails = 1;
            }
            if (_deskPc == null && _active.Count > 0)
            {
                var nextPc = PcForOrder(_active[0]);
                if (nextPc != null)
                {
                    _deskPc = nextPc;
                    PlacePcAtSlot(nextPc, 0);
                    Category = PartCategory.Case;
                    SelectedPart = null;
                    SelectCategory(Category, false);
                }
            }

            string msg = "День " + Day;
            if (delivered > 0) msg += " · доставлено деталей: " + delivered;
            if (newEmails > 0) msg += " · новых писем: " + newEmails;
            if (expiredOrders > 0) msg += " · просрочено заказов: " + expiredOrders;
            if (expiredEmails > 0) msg += " · писем истекло: " + expiredEmails;
            if (delivered == 0 && newEmails == 0 && expiredOrders == 0 && expiredEmails == 0) msg += " · спокойное утро";
            _ui.ShowToast(msg, expiredOrders > 0 ? 1 : (delivered > 0 || newEmails > 0 ? 2 : 0));
            AudioDirector.Play(Sfx.BootReady, 0.32f);
            RefreshAll();
        }

        public bool UpgradeApartment()
        {
            int lvl = ApartmentLevel;
            if (lvl >= Apartments.Tiers.Length - 1)
            {
                _ui.ShowToast("Квартира уже максимального уровня", 0);
                return false;
            }
            int cost = Apartments.Tiers[lvl].UpgradeCost;
            if (Cash < cost)
            {
                _ui.ShowToast("Не хватает " + GameUI.Fmt(cost - Cash) + " ₽ на улучшение", 1);
                return false;
            }
            Cash -= cost;
            ApartmentLevel++;
            WorkshopBuilder.SetApartmentLevel(_ctx, ApartmentLevel);
            _ui.ShowToast("Квартира улучшена: " + Apartment.Name + " · " + Apartment.Perk, 2);
            RefreshAll();
            return true;
        }

        public void SubmitOrderForReview()
        {
            var ao = CurrentOrder;
            if (ao == null || _deskPc == null) { _ui.ShowToast("Нет активного заказа на столе", 1); return; }
            if (IsBooting || !Powered || _ui == null || _ui.IsResultOpen) return;

            bool budgetOk, scoreOk;
            _deskPc.State.CheckOrder(ao.Def, out budgetOk, out scoreOk);
            List<string> failedReqs;
            bool reqsOk = OrderRules.AllSatisfied(ao.Def, _deskPc.State, out failedReqs);
            bool allOk = budgetOk && scoreOk && reqsOk;

            bool paidNow = false;
            if (allOk && !ao.Paid)
            {
                ao.Paid = true;
                ao.Completed = true;
                Earned += ao.Def.Payment;
                Cash += ao.Def.Payment;
                CompletedCount++;
                int tpl = TemplateIndex(ao.Def);
                if (tpl >= 0) _completed[tpl] = true;
                var email = EmailByUid(ao.EmailUid);
                if (email != null) email.Completed = true;
                paidNow = true;
            }

            int reviewStars = 0;
            string reviewText = null;
            if (allOk)
            {
                var st = _deskPc.State;
                bool tightPsu = st.PsuWatts > 0 && st.PsuWatts * 0.85f < st.TotalPower;
                reviewStars = tightPsu ? 4 : 5;
                reviewText = ReviewLineFor(ao.Def.Id, tightPsu);
                if (paidNow)
                {
                    ReviewsCount++;
                    StarsTotal += reviewStars;
                }
            }

            _ui.ShowResult(ao.Def, _deskPc.State, budgetOk, scoreOk, paidNow, false, _active.Count > 1, reviewStars, reviewText);
            _ui.SetMonitor(allOk ? "Заказ выполнен" : "Есть замечания",
                "Балл: " + _deskPc.State.TotalPerf + " · " + GameUI.Fmt(_deskPc.State.TotalPrice) + " ₽",
                allOk ? GameUI.ColPositive : GameUI.ColWarning, "PC Expert OS");
            _ui.Refresh();
        }

        // ------------------------------------------------------------ walk mode
        public void ToggleWalkMode() { SetWalkMode(!_walkMode); }

        public void SetWalkMode(bool on)
        {
            if (on == _walkMode) return;
            if (on && (IsBooting || (_ui != null && (_ui.IsResultOpen || _ui.IsOSOpen())))) return;
            _walkMode = on;
            _walkTargetKind = 0;
            _walkTargetPcId = -1;
            WalkPrompt = null;
            _lastWalkPrompt = null;
            if (on)
            {
                _walker.Enter();
                _ui.SetWalkMode(true);
                _ui.SetWalkPrompt(null, false);
                AudioDirector.Play(Sfx.Click, 0.4f);
            }
            else
            {
                _walker.Exit();
                _ui.SetWalkMode(false);
                _ui.SetWalkPrompt(null, false);
                RefreshAll();
            }
        }

        public void UpdateWalkTarget(Vector3 feet, Vector3 fwd)
        {
            if (!_walkMode) return;
            if (InputBlocked) return;
            float best = -1f;
            int kind = 0, pcId = -1;
            string prompt = null;
            Vector3 f = new Vector3(fwd.x, 0f, fwd.z);
            if (f.sqrMagnitude < 0.0001f) f = Vector3.forward;
            f.Normalize();

            // bed → sleep
            ConsiderTarget(feet, f, 1, -1, new Vector3(1.42f, 0f, -1.15f), 1.62f,
                "Поспать до утра · День " + Day + " → " + (Day + 1), ref best, ref kind, ref pcId, ref prompt);
            // mail terminal
            ConsiderTarget(feet, f, 2, -1, new Vector3(-1.42f, 0f, -1.10f), 1.48f,
                "Открыть почту", ref best, ref kind, ref pcId, ref prompt);
            // stock / shop corner
            ConsiderTarget(feet, f, 3, -1, new Vector3(-1.40f, 0f, -1.88f), 1.48f,
                "Закупки и склад", ref best, ref kind, ref pcId, ref prompt);
            // PCs
            for (int i = 0; i < _pcs.Count; i++)
            {
                var pc = _pcs[i];
                if (pc.Root == null) continue;
                var ao = OrderForPc(pc);
                string shortTitle = ao != null ? ao.Def.ShortTitle : "ПК";
                if (pc.Slot > 0)
                {
                    ConsiderTarget(feet, f, 4, pc.Id, new Vector3(pc.Root.position.x, 0f, pc.Root.position.z), 1.45f,
                        "Поставить ПК «" + shortTitle + "» на стол" + (_deskPc != null ? " · замена" : ""), ref best, ref kind, ref pcId, ref prompt);
                }
                else
                {
                    ConsiderTarget(feet, f, 5, pc.Id, new Vector3(WorkshopBuilder.RigPosition.x, 0f, WorkshopBuilder.RigPosition.z - 0.25f), 1.60f,
                        "Убрать ПК «" + shortTitle + "» на пол", ref best, ref kind, ref pcId, ref prompt);
                }
            }

            _walkTargetKind = kind;
            _walkTargetPcId = pcId;
            WalkPrompt = prompt;
            if (prompt != _lastWalkPrompt)
            {
                _lastWalkPrompt = prompt;
                _ui.SetWalkPrompt(prompt, kind != 0);
            }
        }

        private static void ConsiderTarget(Vector3 feet, Vector3 fwd, int kind, int pcId, Vector3 target, float maxDist, string prompt,
            ref float best, ref int bestKind, ref int bestPcId, ref string bestPrompt)
        {
            Vector3 to = new Vector3(target.x - feet.x, 0f, target.z - feet.z);
            float dist = to.magnitude;
            if (dist > maxDist || dist < 0.05f) return;
            float dot = Vector3.Dot(to / dist, fwd);
            if (dot < 0.12f) return;
            float score = dot * 1.5f + (1f - dist / maxDist);
            if (score <= best) return;
            best = score;
            bestKind = kind;
            bestPcId = pcId;
            bestPrompt = prompt;
        }

        public void WalkInteract()
        {
            if (!_walkMode || _walkTargetKind == 0) return;
            int kind = _walkTargetKind;
            int pcId = _walkTargetPcId;
            if (kind == 1) SleepUntilMorning();
            else if (kind == 2) _ui.ShowMailOverlay();
            else if (kind == 3) _ui.ShowShopOverlay();
            else if (kind == 4)
            {
                var pc = PcById(pcId);
                if (pc != null && pc.Slot > 0)
                {
                    var ao = OrderForPc(pc);
                    if (ao != null) BringOrderToDesk(ao);
                }
            }
            else if (kind == 5) MoveDeskPcToFloor();
        }

        // ------------------------------------------------------------ smart next step
        private static string ShortCategoryName(PartCategory c)
        {
            switch (c)
            {
                case PartCategory.Case: return "Корпус";
                case PartCategory.Motherboard: return "Плата";
                case PartCategory.Cpu: return "ЦП";
                case PartCategory.Cooler: return "Кулер";
                case PartCategory.Ram: return "ОЗУ";
                case PartCategory.Gpu: return "Видео";
                case PartCategory.Storage: return "SSD";
                default: return "БП";
            }
        }

        private static string ReviewLineFor(string orderId, bool tightPsu)
        {
            switch (orderId)
            {
                case "office":
                    return tightPsu ? "Работает, но блоку питания нужен запас — лучше заменить." : "Тихий и аккуратный ПК, 1С и браузер работают быстро. Спасибо.";
                case "student":
                    return tightPsu ? "Для учёбы хватает, но блоку питания тесновато." : "Учёба и игры идут отлично, накопитель быстрый. Спасибо.";
                case "streamer":
                    return tightPsu ? "Стримить можно, но блоку питания нужен запас побольше." : "Стрим в 1440p без просадок, кулер почти не слышно. Отличная работа.";
                case "designer":
                    return tightPsu ? "Сборка тихая и аккуратная, но БП лучше взять с запасом." : "Белый корпус выглядит именно так, как я хотела, и работает тихо. Спасибо.";
                case "htpc":
                    return tightPsu ? "Компактно и удобно, но блоку питания не хватает запаса." : "Компактный, тихий и быстрый — идеально для гостиной. Спасибо.";
                case "video":
                    return tightPsu ? "4K монтируется, но блоку питания нужен запас." : "4K-монтаж идёт плавно, копирование с M.2 очень быстрое. Спасибо.";
                case "render":
                    return tightPsu ? "Рендер идёт, но БП работает близко к пределу." : "Рендер и нейросети идут стабильно, температура в норме. Спасибо.";
                case "hardcore":
                    return tightPsu ? "Игры летают, но блоку питания нужен запас побольше." : "4K на максимальных настройках без просадок. Очень доволен сборкой.";
                default:
                    return tightPsu ? "Работает хорошо, но блоку питания нужен запас." : "Всё работает как нужно. Спасибо.";
            }
        }

        /// <summary>One recommended next action for the current state (used by the smart button in the bottom bar).</summary>
        public SmartAction GetSmartAction()
        {
            var step = new SmartAction { Kind = SmartActionKind.None, Detail = "" };
            if (IsBooting) return step;
            if (_active.Count == 0)
            {
                step.Kind = SmartActionKind.OpenMail;
                step.Label = "Открыть почту";
                step.Detail = "Примите заказ от клиента в «Почте»";
                return step;
            }
            if (_deskPc == null)
            {
                ActiveOrder pick = null;
                for (int i = 0; i < _active.Count; i++)
                    if (PcForOrder(_active[i]) != null) { pick = _active[i]; break; }
                if (pick != null)
                {
                    step.Kind = SmartActionKind.BringPcToDesk;
                    step.Label = "Вернуть на стол";
                    step.Detail = "Заказ «" + pick.Def.ShortTitle + "» ждёт на полу · нажмите, чтобы вернуть на стол";
                    return step;
                }
                return step;
            }
            var ao = CurrentOrder;
            var st = _deskPc.State;
            if (Powered)
            {
                step.Kind = SmartActionKind.OpenOS;
                step.Label = "Открыть ОС";
                step.Detail = "ПК работает · тесты и сдача заказа — в PC Expert OS на мониторе";
                return step;
            }
            if (ao == null) return step;

            if (st.IsComplete)
            {
                if (st.PsuOk) return step;
                PartDef currentPsu = st.Get(PartCategory.Psu);
                PartDef best = null;
                for (int i = 0; i < ao.Parts.Count; i++)
                {
                    var op = ao.Parts[i];
                    if (!op.Delivered || op.Part.Category != PartCategory.Psu) continue;
                    if (op.Part == currentPsu) continue;
                    if (best == null || op.Part.PsuWatts > best.PsuWatts) best = op.Part;
                }
                if (best != null && best.PsuWatts >= st.TotalPower)
                {
                    step.Kind = SmartActionKind.ReplacePsu;
                    step.Category = PartCategory.Psu;
                    step.Part = best;
                    step.Label = "Заменить: БП";
                    step.Detail = "Поставить " + best.Name + " (" + best.PsuWatts + " Вт) вместо " + (currentPsu != null ? currentPsu.Name : "текущего БП");
                    return step;
                }
                step.Kind = SmartActionKind.OpenShop;
                step.Label = "Открыть закупки";
                step.Detail = "БП не тянет: нужно ≥ " + st.TotalPower + " Вт · подберите блок питания в «Закупках»";
                return step;
            }

            // first missing category that has a delivered compatible part waiting on the stock
            for (int c = 0; c < Catalog.Categories.Length; c++)
            {
                var cat = Catalog.Categories[c];
                if (st.Has(cat)) continue;
                for (int i = 0; i < ao.Parts.Count; i++)
                {
                    var op = ao.Parts[i];
                    if (!op.Delivered || op.Part.Category != cat) continue;
                    string reason;
                    if (!st.CheckCompatibility(op.Part, out reason)) continue;
                    step.Kind = SmartActionKind.InstallPart;
                    step.Category = cat;
                    step.Part = op.Part;
                    step.Label = "Вставить: " + ShortCategoryName(cat);
                    step.Detail = "Установить «" + op.Part.Name + "» · " + op.Part.Specs;
                    return step;
                }
            }
            step.Kind = SmartActionKind.OpenShop;
            step.Label = "Открыть закупки";
            step.Detail = "Для сборки не хватает совместимых деталей · закажите их в «Закупках»";
            return step;
        }

        public void ExecuteSmartAction()
        {
            if (IsBooting) return;
            var step = GetSmartAction();
            switch (step.Kind)
            {
                case SmartActionKind.OpenMail:
                    _ui.ShowMailOverlay();
                    break;
                case SmartActionKind.OpenShop:
                    _ui.ShowShopOverlay();
                    break;
                case SmartActionKind.OpenOS:
                    _ui.ShowOS(false);
                    break;
                case SmartActionKind.BringPcToDesk:
                    for (int i = 0; i < _active.Count; i++)
                    {
                        if (PcForOrder(_active[i]) != null) { BringOrderToDesk(_active[i]); break; }
                    }
                    break;
                case SmartActionKind.InstallPart:
                case SmartActionKind.ReplacePsu:
                    if (step.Part != null && _deskPc != null)
                    {
                        Category = step.Part.Category;
                        SelectedPart = step.Part;
                        InstallSelected();
                    }
                    break;
            }
        }

        // ------------------------------------------------------------ monitor / refresh
        private void RefreshAll()
        {
            RefreshIdleMonitor();
            UpdateStockVisual();
            for (int i = 0; i < _pcs.Count; i++) UpdatePcLabel(_pcs[i]);
            if (_ui != null) _ui.Refresh();
        }

        private void RefreshIdleMonitor()
        {
            if (IsBooting || Powered) return;
            var ao = CurrentOrder;
            if (ao == null)
                _ui.SetMonitor("Нет заказа", "Примите заказ в почте", GameUI.ColTextMuted, "PC Expert OS");
            else if (_deskPc.State.IsComplete)
                _ui.SetMonitor("Готов к старту", "Нажмите «Включить ПК»", GameUI.ColPositive, "PC Expert OS");
            else
                _ui.SetMonitor(_deskPc.State.InstalledCount + " / 8", "Установлено деталей · " + ao.Def.ShortTitle, GameUI.ColText, "PC Expert OS");
        }

        private void UpdateStockVisual()
        {
            if (_stockBoxesRoot == null) return;
            int count = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                var ao = _active[i];
                var pc = PcForOrder(ao);
                for (int j = 0; j < ao.Parts.Count; j++)
                {
                    var op = ao.Parts[j];
                    if (!op.Delivered) continue;
                    bool installed = pc != null && pc.State.Get(op.Part.Category) == op.Part;
                    if (!installed) count++;
                }
            }
            count = Mathf.Min(count, 8);
            while (_stockBoxes.Count < count)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var col = box.GetComponent<Collider>();
                if (col != null) Destroy(col);
                box.name = "DeliveredPackage_" + _stockBoxes.Count;
                box.transform.SetParent(_stockBoxesRoot, false);
                int idx = _stockBoxes.Count;
                box.GetComponent<Renderer>().sharedMaterial = _boxMats[idx % _boxMats.Length];
                _stockBoxes.Add(box);
            }
            while (_stockBoxes.Count > count)
            {
                var last = _stockBoxes[_stockBoxes.Count - 1];
                _stockBoxes.RemoveAt(_stockBoxes.Count - 1);
                if (last != null) Destroy(last);
            }
            for (int i = 0; i < _stockBoxes.Count; i++)
            {
                int col = i % 2, row = i / 2;
                _stockBoxes[i].transform.localPosition = new Vector3(-0.14f + col * 0.28f, 0.075f + row * 0.15f, 0.02f + (i % 2) * 0.04f);
                _stockBoxes[i].transform.localScale = new Vector3(0.20f, 0.14f, 0.20f);
            }
        }

        // ------------------------------------------------------------ boot sequence
        private static string OkTag()
        {
            return "<color=#5cc894>[ OK ]</color>";
        }

        private List<string> BuildBootLines()
        {
            var cpu = State.Get(PartCategory.Cpu);
            var mb = State.Get(PartCategory.Motherboard);
            var cooler = State.Get(PartCategory.Cooler);
            var ram = State.Get(PartCategory.Ram);
            var gpu = State.Get(PartCategory.Gpu);
            var storage = State.Get(PartCategory.Storage);
            var ok = OkTag();
            var lines = new List<string>();
            lines.Add("PC Expert BIOS v2.6 — Power-On Self-Test");
            lines.Add("");
            lines.Add(string.Format("CPU        : {0,-28} {1}", cpu.Name, ok));
            lines.Add(string.Format("Кулер      : {0,-28} {1}", cooler.Name, ok));
            lines.Add(string.Format("Память     : {0,-28} {1}", ram.Name + ", " + ram.RamGb + " ГБ", ok));
            lines.Add(string.Format("Видео      : {0,-28} {1}", gpu.Name + ", " + (gpu.GpuPower) + " Вт", ok));
            lines.Add(string.Format("Накопитель : {0,-28} {1}", storage.Name, ok));
            lines.Add(string.Format("Плата      : {0,-28} {1}", mb.Name, ok));
            lines.Add(string.Format("Питание    : {0,-28} {1}", State.TotalPower + " Вт / БП " + State.PsuWatts + " Вт", ok));
            lines.Add("");
            lines.Add("Проверка линий питания и стабильности... " + ok);
            lines.Add("Инициализация USB, SATA и вентиляторов... " + ok);
            lines.Add("");
            lines.Add("Температура CPU: 38 °C — норма");
            lines.Add("Передача управления загрузчику ОС...");
            return lines;
        }

        private IEnumerator BootRoutine()
        {
            IsBooting = true;
            Powered = false;
            if (_deskPc != null && _deskPc.Rig != null) _deskPc.Rig.AllowSlotClicks = false;
            _ui.Refresh();
            _ui.BeginBoot();
            if (_deskPc != null && _deskPc.Rig != null) _deskPc.Rig.SetBooted(true);
            _ui.SetMonitor("BIOS POST", "Проверка комплектующих…", GameUI.ColAccent, "PC Expert BIOS");
            AudioDirector.Play(Sfx.PowerOn, 0.62f);
            AudioDirector.StartFan();
            yield return new WaitForSeconds(0.16f);
            AudioDirector.Play(Sfx.BootBeep, 0.45f);

            var lines = BuildBootLines();
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Count; i++)
            {
                string line = lines[i];
                string caption = "Проверка оборудования…";
                if (line.StartsWith("CPU")) caption = "Проверка процессора…";
                else if (line.StartsWith("Кулер")) caption = "Проверка системы охлаждения…";
                else if (line.StartsWith("Память")) caption = "Тест оперативной памяти…";
                else if (line.StartsWith("Видео")) caption = "Инициализация видеоядра…";
                else if (line.StartsWith("Накопитель")) caption = "Поиск накопителей…";
                else if (line.StartsWith("Плата")) caption = "Проверка чипсета…";
                else if (line.StartsWith("Питание")) caption = "Контроль напряжений БП…";
                else if (line.StartsWith("Передача")) caption = "Запуск операционной системы…";
                _ui.SetBootCaption(caption);

                int shown = 0;
                while (shown < line.Length)
                {
                    shown = Mathf.Min(line.Length, shown + 5);
                    _ui.SetBootText(sb.ToString() + line.Substring(0, shown));
                    yield return new WaitForSeconds(0.010f);
                }
                sb.Append(line).Append('\n');
                _ui.SetBootText(sb.ToString());
                if (!string.IsNullOrEmpty(line)) AudioDirector.Play(Sfx.Tick, 0.22f, 0.94f + (i % 4) * 0.04f);
                _ui.SetBootProgress((i + 1f) / (lines.Count + 2f));
                if (i == 2) _ui.SetMonitor("BIOS POST", "CPU найден · память проверяется…", GameUI.ColAccent, "PC Expert BIOS");
                else if (i == 5) _ui.SetMonitor("BIOS POST", "Видеокарта инициализирована", GameUI.ColAccent, "PC Expert BIOS");
                else if (i == 7) _ui.SetMonitor("BIOS POST", "Все устройства отвечают", GameUI.ColAccent, "PC Expert BIOS");
                yield return new WaitForSeconds(0.11f);
            }

            _ui.SetBootCaption("Запуск операционной системы…");
            _ui.SetBootProgress(0.96f);
            _ui.SetMonitor("ОС загружена", "Система готова", GameUI.ColPositive, "PC Expert OS");
            yield return new WaitForSeconds(0.75f);
            _ui.SetBootProgress(1f);
            yield return new WaitForSeconds(0.25f);

            _ui.HideBoot();
            IsBooting = false;
            Powered = true;
            if (_deskPc != null && _deskPc.Rig != null) _deskPc.Rig.AllowSlotClicks = true;
            AudioDirector.Play(Sfx.BootReady, 0.62f);
            _ui.ShowOS(true);
            _ui.Refresh();
            _bootRoutine = null;
        }
    }
}
