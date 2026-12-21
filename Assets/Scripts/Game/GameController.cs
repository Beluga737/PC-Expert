using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PCExpert
{
    /// <summary>Entry point of the PC Expert prototype: ties build state, rig view, UI and boot sequence together.</summary>
    public class GameController : MonoBehaviour
    {
        public BuildState State { get; private set; }
        public int OrderIndex { get; private set; }
        public OrderDef Order { get { return Catalog.Orders[OrderIndex]; } }
        public PartCategory Category { get; private set; }
        public PartDef SelectedPart { get; private set; }
        public bool IsBooting { get; private set; }
        public bool Powered { get; private set; }

        private WorkshopContext _ctx;
        private RigView _rig;
        private GameUI _ui;
        private Coroutine _bootRoutine;
        private readonly bool[] _completed = new bool[Catalog.Orders.Count];

        public int Earned { get; private set; }

        public bool IsCompleted(int index)
        {
            return index >= 0 && index < _completed.Length && _completed[index];
        }

        public int CompletedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _completed.Length; i++) if (_completed[i]) n++;
                return n;
            }
        }

        private void Start()
        {
            Palette.Init();
            Palette.SetLedPower(0.08f);
            State = new BuildState();
            OrderIndex = 0;
            Category = PartCategory.Case;

            _ctx = WorkshopBuilder.Build();

            _rig = new GameObject("RigView").AddComponent<RigView>();
            _rig.Init(_ctx.RigRoot);
            _rig.OnSlotClicked = OnSlotClicked3D;

            _ui = new GameObject("GameUI").AddComponent<GameUI>();
            _ui.Build(this, _ctx);

            var orbit = _ctx.Cam.GetComponent<OrbitCamera>();
            if (orbit != null) orbit.OnTap += OnScreenTap;

            SelectCategory(PartCategory.Case);
        }

        private void OnScreenTap(Vector2 pos)
        {
            if (IsBooting || _ui.IsResultOpen) return;
            if (UiHit.IsOverUI(pos)) return;
            _rig.TryClickAt(pos);
        }

        // ------------------------------------------------------------ selection
        public void SelectCategory(PartCategory cat)
        {
            Category = cat;
            SelectedPart = null;
            var list = Catalog.ByCategory(cat);
            if (list.Count > 0)
            {
                var installed = State.Get(cat);
                if (installed != null) SelectedPart = installed;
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
            RefreshAll();
        }

        public void SelectPart(PartDef p)
        {
            if (p == null) return;
            SelectedPart = p;
            _ui.Refresh();
        }

        public void SelectOrder(int index)
        {
            OrderIndex = Mathf.Clamp(index, 0, Catalog.Orders.Count - 1);
            RefreshAll();
        }

        public void StepOrder(int delta)
        {
            if (IsBooting) return;
            int n = Catalog.Orders.Count;
            OrderIndex = ((OrderIndex + delta) % n + n) % n;
            if (_ui != null && _ui.IsResultOpen) _ui.HideResult();
            RefreshAll();
        }

        /// <summary>Next order (cyclic) that hasn't been completed yet, or -1 if all are done.</summary>
        public int NextUncompletedOrderIndex()
        {
            int n = Catalog.Orders.Count;
            for (int k = 1; k <= n; k++)
            {
                int idx = (OrderIndex + k) % n;
                if (!_completed[idx]) return idx;
            }
            return -1;
        }

        public void ResultPrimaryAction()
        {
            if (!_ui.IsResultOpen) return;
            int next = NextUncompletedOrderIndex();
            if (next >= 0)
            {
                OrderIndex = next;
                RestartBuild();
                _ui.ShowToast("Новый заказ: " + Order.Title + " • " + Order.Client, 0);
            }
            else
            {
                ContinueAfterResult();
            }
        }

        private void OnSlotClicked3D(PartCategory cat)
        {
            if (IsBooting || _ui.IsResultOpen) return;
            SelectCategory(cat);
        }

        // ------------------------------------------------------------ install / remove
        public void InstallSelected()
        {
            if (IsBooting || SelectedPart == null) return;
            if (Powered) PowerOffInternal();

            var part = SelectedPart;
            var cat = part.Category;
            var oldPart = State.Get(cat);
            bool wasInstalled = oldPart != null;
            string oldName = oldPart != null ? oldPart.Name : null;

            string err;
            List<string> removed;
            if (State.TryInstall(part, out err, out removed))
            {
                SyncRig(true);
                var cascade = new List<string>();
                for (int i = 0; i < removed.Count; i++) if (removed[i] != oldName) cascade.Add(removed[i]);
                string msg = wasInstalled ? "Заменено: " + part.Name : "Установлено: " + part.Name;
                if (cascade.Count > 0) msg += " • также снято: " + string.Join(", ", cascade.ToArray());
                _ui.ShowToast(msg, 2);

                if (!wasInstalled && !State.IsComplete)
                {
                    int start = System.Array.IndexOf(Catalog.Categories, cat);
                    for (int k = 1; k <= Catalog.Categories.Length; k++)
                    {
                        var c = Catalog.Categories[(start + k) % Catalog.Categories.Length];
                        if (!State.Has(c)) { SelectCategory(c); return; }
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
            if (Powered) PowerOffInternal();
            List<string> removed;
            if (State.Remove(Category, out removed))
            {
                SyncRig(true);
                _ui.ShowToast(removed.Count > 1 ? "Снято: " + string.Join(", ", removed.ToArray()) : "Снято: " + removed[0], 0);
                RefreshAll();
            }
            else
            {
                _ui.ShowToast("В этой категории ничего не установлено", 0);
            }
        }

        private void SyncRig(bool animate)
        {
            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                var cat = Catalog.Categories[i];
                var desired = State.Get(cat);
                var shown = _rig.ShownPart(cat);
                if (shown != null && shown != desired) _rig.RemovePart(cat, animate);
            }
            for (int i = 0; i < Catalog.Categories.Length; i++)
            {
                var cat = Catalog.Categories[i];
                var desired = State.Get(cat);
                var shown = _rig.ShownPart(cat);
                if (desired != null && shown != desired) _rig.ShowPart(desired, animate);
            }
        }

        // ------------------------------------------------------------ power
        public void PowerButtonPressed()
        {
            if (IsBooting) return;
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
            if (_bootRoutine != null) { StopCoroutine(_bootRoutine); _bootRoutine = null; }
            IsBooting = false;
            Powered = false;
            _rig.SetBooted(false);
            _rig.AllowSlotClicks = true;
            _ui.HideBoot();
            _ui.HideResult();
            RefreshIdleMonitor();
        }

        public void ContinueAfterResult()
        {
            if (!_ui.IsResultOpen) return;
            _ui.HideResult();
            _rig.AllowSlotClicks = true;
            RefreshAll();
        }

        public void RestartBuild()
        {
            PowerOffInternal();
            State.Clear();
            for (int i = 0; i < Catalog.Categories.Length; i++) _rig.RemovePart(Catalog.Categories[i], false);
            _rig.ClearAll();
            SelectedPart = null;
            Category = PartCategory.Case;
            SelectCategory(PartCategory.Case);
            _ui.ShowToast("Сборка сброшена — выберите комплектующие", 0);
        }

        private void RefreshAll()
        {
            RefreshIdleMonitor();
            _ui.Refresh();
        }

        private void RefreshIdleMonitor()
        {
            if (IsBooting || Powered) return;
            if (State.IsComplete)
                _ui.SetMonitor("ГОТОВ К СТАРТУ", "Нажмите «Включить ПК»", GameUI.Hex("#4ade80"), "PC EXPERT OS");
            else
                _ui.SetMonitor(State.InstalledCount + " / 8", "Установлено деталей • " + Order.ShortTitle, Color.white, "PC EXPERT OS");
        }

        // ------------------------------------------------------------ boot sequence
        private static string OkTag()
        {
            return "<color=#4ade80>[ OK ]</color>";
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
            lines.Add("PC EXPERT BIOS v2.6 — Power-On Self-Test");
            lines.Add("");
            lines.Add(string.Format("CPU        : {0,-28} {1}", cpu.Name, ok));
            lines.Add(string.Format("Кулер      : {0,-28} {1}", cooler.Name, ok));
            lines.Add(string.Format("Память     : {0,-28} {1}", ram.Name + ", " + ram.RamGb + " ГБ", ok));
            lines.Add(string.Format("Видео      : {0,-28} {1}", gpu.Name + ", " + (gpu.GpuPower) + " Вт", ok));
            lines.Add(string.Format("Накопитель : {0,-28} {1}", storage.Name, ok));
            lines.Add(string.Format("Плата      : {0,-28} {1}", mb.Name, ok));
            lines.Add(string.Format("Питание    : {0,-28} {1}", State.TotalPower + " Вт / БП " + State.PsuWatts + " Вт", ok));
            lines.Add("");
            lines.Add("Проверка линий питания и стабильности... <color=#4ade80>[ OK ]</color>");
            lines.Add("Инициализация USB, SATA и вентиляторов... <color=#4ade80>[ OK ]</color>");
            lines.Add("");
            lines.Add("Температура CPU: 38 °C — норма");
            lines.Add("Передача управления загрузчику ОС...");
            return lines;
        }

        private IEnumerator BootRoutine()
        {
            IsBooting = true;
            Powered = false;
            _rig.AllowSlotClicks = false;
            _ui.Refresh();
            _ui.BeginBoot();
            _rig.SetBooted(true);
            _ui.SetMonitor("BIOS POST", "Проверка комплектующих…", GameUI.Hex("#22d3ee"), "PC EXPERT BIOS");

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
                _ui.SetBootProgress((i + 1f) / (lines.Count + 2f));
                if (i == 2) _ui.SetMonitor("BIOS POST", "CPU найден • память проверяется…", GameUI.Hex("#22d3ee"), "PC EXPERT BIOS");
                else if (i == 5) _ui.SetMonitor("BIOS POST", "Видеокарта инициализирована", GameUI.Hex("#22d3ee"), "PC EXPERT BIOS");
                else if (i == 7) _ui.SetMonitor("BIOS POST", "Все устройства отвечают", GameUI.Hex("#22d3ee"), "PC EXPERT BIOS");
                yield return new WaitForSeconds(0.11f);
            }

            _ui.SetBootCaption("Запуск операционной системы…");
            _ui.SetBootProgress(0.96f);
            _ui.SetMonitor("ОС ЗАГРУЖЕНА", "Добро пожаловать!", GameUI.Hex("#4ade80"), "PC EXPERT OS");
            yield return new WaitForSeconds(0.75f);
            _ui.SetBootProgress(1f);
            yield return new WaitForSeconds(0.25f);

            _ui.HideBoot();
            IsBooting = false;
            Powered = true;
            _rig.AllowSlotClicks = true;

            bool budgetOk, scoreOk;
            State.CheckOrder(Order, out budgetOk, out scoreOk);
            List<string> failedReqs;
            bool reqsOk = OrderRules.AllSatisfied(Order, State, out failedReqs);
            bool allOk = budgetOk && scoreOk && reqsOk;

            bool paidNow = false, alreadyDone = false;
            if (allOk)
            {
                if (!_completed[OrderIndex])
                {
                    _completed[OrderIndex] = true;
                    Earned += Order.Payment;
                    paidNow = true;
                }
                else
                {
                    alreadyDone = true;
                }
            }

            _ui.ShowResult(Order, State, budgetOk, scoreOk, paidNow, alreadyDone, NextUncompletedOrderIndex() >= 0);
            _ui.SetMonitor(allOk ? "ЗАКАЗ ВЫПОЛНЕН" : "ЕСТЬ ЗАМЕЧАНИЯ", "Балл: " + State.TotalPerf + "  •  " + GameUI.Fmt(State.TotalPrice) + " ₽", allOk ? GameUI.Hex("#4ade80") : GameUI.Hex("#fbbf24"), "PC EXPERT OS");
            _ui.Refresh();
            _bootRoutine = null;
        }
    }
}
