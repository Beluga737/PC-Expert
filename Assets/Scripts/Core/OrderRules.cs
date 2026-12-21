using System.Collections.Generic;

namespace PCExpert
{
    /// <summary>Evaluates customer wishes (extra requirements) against the current build.</summary>
    public static class OrderRules
    {
        public static bool IsSatisfied(OrderDef order, BuildState state, OrderReq req, out string actual)
        {
            actual = "";
            var cpu = state.Get(PartCategory.Cpu);
            var cooler = state.Get(PartCategory.Cooler);
            var ram = state.Get(PartCategory.Ram);
            var gpu = state.Get(PartCategory.Gpu);
            var storage = state.Get(PartCategory.Storage);
            var psu = state.Get(PartCategory.Psu);
            var cs = state.Get(PartCategory.Case);

            switch (req.Kind)
            {
                case ReqKind.MinRamGb:
                    actual = ram != null ? ram.RamGb + " ГБ" : "нет";
                    return ram != null && ram.RamGb >= req.Value;

                case ReqKind.MinStorageGb:
                    actual = storage != null ? storage.StorageGb + " ГБ" : "нет";
                    return storage != null && storage.StorageGb >= req.Value;

                case ReqKind.StorageM2Only:
                    actual = storage == null ? "нет" : (storage.StorageKind == StorageKind.M2 ? "M.2" : "SATA");
                    return storage != null && storage.StorageKind == StorageKind.M2;

                case ReqKind.GpuBrandNvidia:
                    actual = gpu != null ? gpu.Brand : "нет";
                    return gpu != null && gpu.Brand == "NVIDIA";

                case ReqKind.GpuBrandAmd:
                    actual = gpu != null ? gpu.Brand : "нет";
                    return gpu != null && gpu.Brand == "AMD";

                case ReqKind.CpuBrandIntel:
                    actual = cpu != null ? cpu.Brand : "нет";
                    return cpu != null && cpu.Brand == "Intel";

                case ReqKind.CpuBrandAmd:
                    actual = cpu != null ? cpu.Brand : "нет";
                    return cpu != null && cpu.Brand == "AMD";

                case ReqKind.QuietCoolerExtra:
                    if (cpu == null || cooler == null) { actual = "нет"; return false; }
                    int margin = cooler.CoolerTdp - cpu.CpuTdp;
                    actual = "запас " + margin + " Вт";
                    return margin >= req.Value;

                case ReqKind.WhiteCase:
                    actual = cs != null ? cs.Name : "нет";
                    return cs != null && cs.Model == "Case_Snow";

                case ReqKind.CompactCaseSlim:
                    actual = cs != null ? cs.Name : "нет";
                    return cs != null && cs.Id == "case_slim";

                case ReqKind.PsuHeadroomPercent:
                    if (psu == null || state.TotalPower <= 0) { actual = "—"; return false; }
                    int percent = psu.PsuWatts * 100 / state.TotalPower - 100;
                    actual = "запас " + percent + "%";
                    return psu.PsuWatts * 100 >= state.TotalPower * (100 + req.Value);
            }
            return true;
        }

        public static bool AllSatisfied(OrderDef order, BuildState state, out List<string> failedLabels)
        {
            failedLabels = new List<string>();
            if (order.Reqs == null) return true;
            for (int i = 0; i < order.Reqs.Count; i++)
            {
                string actual;
                if (!IsSatisfied(order, state, order.Reqs[i], out actual))
                    failedLabels.Add(order.Reqs[i].Label);
            }
            return failedLabels.Count == 0;
        }

        public static int SatisfiedCount(OrderDef order, BuildState state)
        {
            int n = 0;
            if (order.Reqs == null) return 0;
            for (int i = 0; i < order.Reqs.Count; i++)
            {
                string actual;
                if (IsSatisfied(order, state, order.Reqs[i], out actual)) n++;
            }
            return n;
        }
    }
}
