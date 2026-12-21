using System;

namespace PCExpert
{
    /// <summary>Results of the PC Expert OS benchmark app, derived from the installed parts.</summary>
    public class PerfMetrics
    {
        public int Score;
        public int Target;
        public int CpuPerf;
        public int GpuPerf;
        public int Fps;
        public string CpuName = "—";
        public string GpuName = "—";
        public bool TargetMet;
    }

    /// <summary>Results of the PC Expert OS stress test, derived from cooling and PSU headroom.</summary>
    public class StabilityMetrics
    {
        public int Stability;
        public int CpuTemp;
        public int PsuLoadPct;
        public int CoolerHeadroomW;
        public int PsuHeadroomW;
        public int TotalPower;
        public int PsuWatts;
        public string Verdict = "—";
        public string Summary = "";
        public bool Ok;
        public string CoolerName = "—";
        public string PsuName = "—";
    }

    /// <summary>Pure calculations for the on-monitor OS apps. No invented parts data: everything comes from BuildState.</summary>
    public static class PcDiagnostics
    {
        public static PerfMetrics MeasurePerf(BuildState state, OrderDef order)
        {
            var cpu = state.Get(PartCategory.Cpu);
            var gpu = state.Get(PartCategory.Gpu);
            var m = new PerfMetrics();
            m.Score = state.TotalPerf;
            m.Target = order != null ? order.MinScore : 0;
            m.TargetMet = m.Score >= m.Target;
            m.CpuPerf = cpu != null ? cpu.Perf : 0;
            m.GpuPerf = gpu != null ? gpu.Perf : 0;
            m.CpuName = cpu != null ? cpu.Name : "—";
            m.GpuName = gpu != null ? gpu.Name : "—";
            m.Fps = gpu != null ? (int)Math.Round(42.0 + gpu.Perf * 0.58, MidpointRounding.AwayFromZero) : 0;
            return m;
        }

        public static StabilityMetrics MeasureStability(BuildState state)
        {
            var cpu = state.Get(PartCategory.Cpu);
            var cooler = state.Get(PartCategory.Cooler);
            var psu = state.Get(PartCategory.Psu);
            var m = new StabilityMetrics();
            int cpuTdp = cpu != null ? cpu.CpuTdp : 0;
            int coolerTdp = cooler != null ? cooler.CoolerTdp : 0;
            int psuWatts = psu != null ? psu.PsuWatts : 0;
            int totalPower = state.TotalPower;

            m.TotalPower = totalPower;
            m.PsuWatts = psuWatts;
            m.CoolerName = cooler != null ? cooler.Name : "—";
            m.PsuName = psu != null ? psu.Name : "—";
            m.CoolerHeadroomW = coolerTdp - cpuTdp;
            m.PsuHeadroomW = psuWatts - totalPower;
            m.PsuLoadPct = psuWatts > 0 ? (int)Math.Round(100.0 * totalPower / psuWatts, MidpointRounding.AwayFromZero) : 100;

            double loadRatio = coolerTdp > 0 ? Math.Min(1.0, (double)cpuTdp / coolerTdp) : 1.0;
            m.CpuTemp = 52 + (int)Math.Round(37.0 * loadRatio, MidpointRounding.AwayFromZero);

            double penalty = Math.Max(0, m.PsuLoadPct - 80) * 0.6 + Math.Max(0, m.CpuTemp - 80) * 1.3;
            int stability = (int)Math.Round(100.0 - penalty, MidpointRounding.AwayFromZero);
            m.Stability = Math.Max(0, Math.Min(100, stability));

            bool hot = m.CpuTemp > 84;
            bool tightPsu = m.PsuLoadPct > 85;
            if (m.Stability >= 94)
            {
                m.Verdict = "Отлично";
                m.Summary = "Запас по охлаждению и питанию достаточный";
                m.Ok = true;
            }
            else if (m.Stability >= 88)
            {
                m.Verdict = "Стабильно";
                m.Ok = true;
                if (hot && tightPsu) m.Summary = "Кулер и блок питания работают близко к пределу";
                else if (hot) m.Summary = "Кулер работает близко к пределу";
                else if (tightPsu) m.Summary = "Блок питания работает близко к пределу";
                else m.Summary = "Температура и питание в норме";
            }
            else
            {
                m.Verdict = "На пределе";
                m.Ok = false;
                m.Summary = tightPsu ? "Блок питания работает на пределе" : "Кулер работает на пределе возможностей";
            }
            return m;
        }
    }
}
