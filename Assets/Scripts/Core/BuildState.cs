using System;
using System.Collections.Generic;

namespace PCExpert
{
    /// <summary>Current PC build: installed parts, compatibility rules and derived stats.</summary>
    public class BuildState
    {
        private Dictionary<PartCategory, PartDef> _parts = new Dictionary<PartCategory, PartDef>();

        public event Action Changed;

        public PartDef Get(PartCategory c)
        {
            PartDef p;
            return _parts.TryGetValue(c, out p) ? p : null;
        }

        public bool Has(PartCategory c) { return _parts.ContainsKey(c); }

        public IEnumerable<PartDef> InstalledParts { get { return _parts.Values; } }

        public int InstalledCount { get { return _parts.Count; } }

        public int TotalPrice
        {
            get
            {
                int s = 0;
                foreach (var p in _parts.Values) s += p.Price;
                return s;
            }
        }

        public int TotalPerf
        {
            get
            {
                int s = 0;
                foreach (var p in _parts.Values) s += p.Perf;
                return s;
            }
        }

        /// <summary>Estimated power draw: CPU + GPU + 60 W for the rest of the system.</summary>
        public int TotalPower
        {
            get
            {
                var cpu = Get(PartCategory.Cpu);
                var gpu = Get(PartCategory.Gpu);
                if (cpu == null && gpu == null) return 0;
                return 60 + (cpu != null ? cpu.CpuTdp : 0) + (gpu != null ? gpu.GpuPower : 0);
            }
        }

        public int PsuWatts
        {
            get
            {
                var psu = Get(PartCategory.Psu);
                return psu != null ? psu.PsuWatts : 0;
            }
        }

        public bool IsComplete
        {
            get
            {
                for (int i = 0; i < Catalog.Categories.Length; i++)
                    if (!_parts.ContainsKey(Catalog.Categories[i])) return false;
                return true;
            }
        }

        public bool PsuOk
        {
            get
            {
                var psu = Get(PartCategory.Psu);
                return psu != null && psu.PsuWatts >= TotalPower;
            }
        }

        public List<PartCategory> MissingCategories()
        {
            var list = new List<PartCategory>();
            for (int i = 0; i < Catalog.Categories.Length; i++)
                if (!_parts.ContainsKey(Catalog.Categories[i])) list.Add(Catalog.Categories[i]);
            return list;
        }

        public string MissingText()
        {
            var missing = MissingCategories();
            if (missing.Count == 0) return null;
            var names = new List<string>();
            for (int i = 0; i < missing.Count; i++) names.Add(Catalog.CategoryNames[missing[i]]);
            return string.Join(", ", names.ToArray());
        }

        private static void Take(Dictionary<PartCategory, PartDef> st, PartCategory c, List<string> removed)
        {
            PartDef q;
            if (st.TryGetValue(c, out q))
            {
                st.Remove(c);
                if (removed != null) removed.Add(q.Name);
            }
        }

        private static void RemoveCascade(Dictionary<PartCategory, PartDef> st, PartCategory cat, List<string> removed)
        {
            if (!st.ContainsKey(cat)) return;
            switch (cat)
            {
                case PartCategory.Case:
                    Take(st, PartCategory.Motherboard, removed);
                    Take(st, PartCategory.Cpu, removed);
                    Take(st, PartCategory.Cooler, removed);
                    Take(st, PartCategory.Ram, removed);
                    Take(st, PartCategory.Gpu, removed);
                    Take(st, PartCategory.Storage, removed);
                    Take(st, PartCategory.Psu, removed);
                    Take(st, PartCategory.Case, removed);
                    break;
                case PartCategory.Motherboard:
                    Take(st, PartCategory.Cpu, removed);
                    Take(st, PartCategory.Cooler, removed);
                    Take(st, PartCategory.Ram, removed);
                    Take(st, PartCategory.Gpu, removed);
                    PartDef storage;
                    if (st.TryGetValue(PartCategory.Storage, out storage) && storage.StorageKind == StorageKind.M2)
                        Take(st, PartCategory.Storage, removed);
                    Take(st, PartCategory.Motherboard, removed);
                    break;
                case PartCategory.Cpu:
                    Take(st, PartCategory.Cooler, removed);
                    Take(st, PartCategory.Cpu, removed);
                    break;
                default:
                    Take(st, cat, removed);
                    break;
            }
        }

        /// <summary>State as it would be if the currently installed part of <paramref name="cat"/> were removed first.</summary>
        public Dictionary<PartCategory, PartDef> PreviewState(PartCategory cat)
        {
            var st = new Dictionary<PartCategory, PartDef>(_parts);
            RemoveCascade(st, cat, null);
            return st;
        }

        /// <summary>Checks whether <paramref name="p"/> can be installed (treating current part of the same category as replaced).</summary>
        public bool CheckCompatibility(PartDef p, out string reason)
        {
            var st = PreviewState(p.Category);
            return Validate(p, st, out reason);
        }

        public static bool Validate(PartDef p, Dictionary<PartCategory, PartDef> st, out string reason)
        {
            reason = null;
            PartDef caseDef, mb, cpu;
            st.TryGetValue(PartCategory.Case, out caseDef);
            st.TryGetValue(PartCategory.Motherboard, out mb);
            st.TryGetValue(PartCategory.Cpu, out cpu);

            if (p.Category == PartCategory.Case) return true;

            if (caseDef == null)
            {
                reason = "Сначала установите корпус";
                return false;
            }

            switch (p.Category)
            {
                case PartCategory.Motherboard:
                    if (p.IsAtx && !caseDef.CaseSupportsAtx)
                    {
                        reason = "Корпус не поддерживает платы ATX";
                        return false;
                    }
                    return true;

                case PartCategory.Cpu:
                    if (mb == null) { reason = "Сначала установите материнскую плату"; return false; }
                    if (p.Socket != mb.Socket)
                    {
                        reason = string.Format("Сокет {0} не подходит к плате ({1})", p.Socket, mb.Socket);
                        return false;
                    }
                    return true;

                case PartCategory.Cooler:
                    if (mb == null) { reason = "Сначала установите материнскую плату"; return false; }
                    if (cpu == null) { reason = "Сначала установите процессор"; return false; }
                    if (p.CoolerTdp < cpu.CpuTdp)
                    {
                        reason = string.Format("Не справится: {0} Вт < {1} Вт у {2}", p.CoolerTdp, cpu.CpuTdp, cpu.Name);
                        return false;
                    }
                    return true;

                case PartCategory.Ram:
                    if (mb == null) { reason = "Сначала установите материнскую плату"; return false; }
                    if (p.RamKind != mb.MbRamType)
                    {
                        reason = string.Format("Плата поддерживает только {0}", mb.MbRamType);
                        return false;
                    }
                    return true;

                case PartCategory.Gpu:
                    if (mb == null) { reason = "Сначала установите материнскую плату"; return false; }
                    if (p.GpuLengthMm > caseDef.CaseMaxGpuMm)
                    {
                        reason = string.Format("Не влезет в корпус: {0} мм > {1} мм", p.GpuLengthMm, caseDef.CaseMaxGpuMm);
                        return false;
                    }
                    return true;

                case PartCategory.Storage:
                    if (p.StorageKind == StorageKind.M2 && mb == null)
                    {
                        reason = "Для M.2 нужна материнская плата";
                        return false;
                    }
                    return true;

                case PartCategory.Psu:
                    return true;
            }
            return true;
        }

        public bool TryInstall(PartDef p, out string error, out List<string> removed)
        {
            error = null;
            removed = new List<string>();
            var st = new Dictionary<PartCategory, PartDef>(_parts);
            if (st.ContainsKey(p.Category)) RemoveCascade(st, p.Category, removed);
            if (!Validate(p, st, out error))
            {
                removed.Clear();
                return false;
            }
            st[p.Category] = p;
            _parts = st;
            if (Changed != null) Changed();
            return true;
        }

        public bool Remove(PartCategory cat, out List<string> removed)
        {
            removed = new List<string>();
            if (!_parts.ContainsKey(cat)) return false;
            var st = new Dictionary<PartCategory, PartDef>(_parts);
            RemoveCascade(st, cat, removed);
            _parts = st;
            if (Changed != null) Changed();
            return true;
        }

        public void Clear()
        {
            _parts.Clear();
            if (Changed != null) Changed();
        }

        public void CheckOrder(OrderDef order, out bool budgetOk, out bool scoreOk)
        {
            budgetOk = TotalPrice <= order.Budget;
            scoreOk = TotalPerf >= order.MinScore;
        }
    }
}
