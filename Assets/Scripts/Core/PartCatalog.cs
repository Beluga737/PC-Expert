using System.Collections.Generic;

namespace PCExpert
{
    public enum PartCategory { Case, Motherboard, Cpu, Cooler, Ram, Gpu, Storage, Psu }
    public enum CpuSocket { AM4, LGA1700, AM5 }
    public enum RamType { DDR4, DDR5 }
    public enum StorageKind { M2, Sata35 }

    [System.Serializable]
    public class PartDef
    {
        public string Id;
        public string Model;
        public string Name;
        public string Specs;
        public PartCategory Category;
        public int Price;
        public int Perf;
        public string Accent = "#94a3b8";

        // Case
        public int CaseMaxGpuMm;
        public bool CaseSupportsAtx;
        // Motherboard
        public CpuSocket Socket;
        public RamType MbRamType;
        public bool IsAtx;
        // CPU
        public int CpuTdp;
        // Cooler (max TDP)
        public int CoolerTdp;
        // RAM
        public RamType RamKind;
        public int RamGb;
        // GPU
        public int GpuPower;
        public int GpuLengthMm;
        // PSU
        public int PsuWatts;
        // Storage
        public StorageKind StorageKind;
        public int StorageGb;
    }

    [System.Serializable]
    public class OrderDef
    {
        public string Title;
        public string ShortTitle;
        public string Client;
        public string Brief;
        public int Budget;
        public int MinScore;
    }

    public static class Catalog
    {
        public static readonly PartCategory[] Categories =
        {
            PartCategory.Case, PartCategory.Motherboard, PartCategory.Cpu, PartCategory.Cooler,
            PartCategory.Ram, PartCategory.Gpu, PartCategory.Storage, PartCategory.Psu
        };

        public static readonly Dictionary<PartCategory, string> CategoryNames = new Dictionary<PartCategory, string>
        {
            { PartCategory.Case, "Корпус" },
            { PartCategory.Motherboard, "Мат. плата" },
            { PartCategory.Cpu, "Процессор" },
            { PartCategory.Cooler, "Кулер" },
            { PartCategory.Ram, "ОЗУ" },
            { PartCategory.Gpu, "Видеокарта" },
            { PartCategory.Storage, "Накопитель" },
            { PartCategory.Psu, "Блок питания" },
        };

        public static readonly Dictionary<PartCategory, string> CategoryAccent = new Dictionary<PartCategory, string>
        {
            { PartCategory.Case, "#a78bfa" },
            { PartCategory.Motherboard, "#34d399" },
            { PartCategory.Cpu, "#fb923c" },
            { PartCategory.Cooler, "#38bdf8" },
            { PartCategory.Ram, "#f472b6" },
            { PartCategory.Gpu, "#4ade80" },
            { PartCategory.Storage, "#60a5fa" },
            { PartCategory.Psu, "#facc15" },
        };

        public static readonly List<PartDef> Parts = new List<PartDef>();
        public static readonly List<OrderDef> Orders = new List<OrderDef>();

        static Catalog()
        {
            BuildParts();
            BuildOrders();
        }

        public static PartDef Get(string id)
        {
            for (int i = 0; i < Parts.Count; i++)
                if (Parts[i].Id == id) return Parts[i];
            return null;
        }

        public static List<PartDef> ByCategory(PartCategory cat)
        {
            var result = new List<PartDef>();
            for (int i = 0; i < Parts.Count; i++)
                if (Parts[i].Category == cat) result.Add(Parts[i]);
            return result;
        }

        private static void BuildParts()
        {
            // ---------------- Cases ----------------
            Parts.Add(new PartDef
            {
                Id = "case_office", Model = "Case_Office", Name = "TurboTech Office", Specs = "Mid-Tower • до 300 мм GPU • ATX / mATX",
                Category = PartCategory.Case, Price = 3500, Accent = "#64748b", CaseMaxGpuMm = 300, CaseSupportsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "case_nebula", Model = "Case_Nebula", Name = "Nebula RGB", Specs = "Mid-Tower • до 350 мм GPU • RGB-подсветка",
                Category = PartCategory.Case, Price = 8500, Accent = "#a78bfa", CaseMaxGpuMm = 350, CaseSupportsAtx = true
            });

            // ---------------- Motherboards ----------------
            Parts.Add(new PartDef
            {
                Id = "mb_b550m", Model = "MB_B550M", Name = "Gigabyte B550M DS3H", Specs = "AM4 • DDR4 • mATX",
                Category = PartCategory.Motherboard, Price = 9000, Accent = "#ef4444",
                Socket = CpuSocket.AM4, MbRamType = RamType.DDR4, IsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b760m", Model = "MB_B760M", Name = "MSI PRO B760M-A WiFi", Specs = "LGA1700 • DDR5 • mATX",
                Category = PartCategory.Motherboard, Price = 13500, Accent = "#2dd4bf",
                Socket = CpuSocket.LGA1700, MbRamType = RamType.DDR5, IsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b650", Model = "MB_B650PLUS", Name = "ASUS TUF B650-PLUS", Specs = "AM5 • DDR5 • ATX",
                Category = PartCategory.Motherboard, Price = 18500, Accent = "#fb923c",
                Socket = CpuSocket.AM5, MbRamType = RamType.DDR5, IsAtx = true
            });

            // ---------------- CPUs ----------------
            Parts.Add(new PartDef
            {
                Id = "cpu_5600", Model = "CPU_5600", Name = "AMD Ryzen 5 5600", Specs = "6 ядер • AM4 • 65 Вт",
                Category = PartCategory.Cpu, Price = 8000, Perf = 60, Accent = "#fb923c",
                Socket = CpuSocket.AM4, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14400f", Model = "CPU_14400F", Name = "Intel Core i5-14400F", Specs = "10 ядер • LGA1700 • 65 Вт",
                Category = PartCategory.Cpu, Price = 16000, Perf = 85, Accent = "#60a5fa",
                Socket = CpuSocket.LGA1700, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7500f", Model = "CPU_7500F", Name = "AMD Ryzen 5 7500F", Specs = "6 ядер • AM5 • 65 Вт",
                Category = PartCategory.Cpu, Price = 14500, Perf = 95, Accent = "#fb923c",
                Socket = CpuSocket.AM5, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7800x3d", Model = "CPU_7800X3D", Name = "AMD Ryzen 7 7800X3D", Specs = "8 ядер • 3D V-Cache • 120 Вт",
                Category = PartCategory.Cpu, Price = 32000, Perf = 135, Accent = "#f87171",
                Socket = CpuSocket.AM5, CpuTdp = 120
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14700k", Model = "CPU_14700K", Name = "Intel Core i7-14700K", Specs = "20 ядер • LGA1700 • 125 Вт",
                Category = PartCategory.Cpu, Price = 38000, Perf = 150, Accent = "#c084fc",
                Socket = CpuSocket.LGA1700, CpuTdp = 125
            });

            // ---------------- Coolers ----------------
            Parts.Add(new PartDef
            {
                Id = "cooler_box", Model = "Cooler_Box", Name = "Боксовый кулер", Specs = "Низкопрофильный • до 70 Вт",
                Category = PartCategory.Cooler, Price = 1500, Accent = "#94a3b8", CoolerTdp = 70
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_ak400", Model = "Cooler_AK400", Name = "DeepCool AK400", Specs = "Башня 120 мм • до 150 Вт",
                Category = PartCategory.Cooler, Price = 3500, Accent = "#38bdf8", CoolerTdp = 150
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_nhd15", Model = "Cooler_NHD15", Name = "Noctua NH-D15", Specs = "Двухбашенный • 2×140 мм • до 250 Вт",
                Category = PartCategory.Cooler, Price = 11000, Accent = "#b08968", CoolerTdp = 250
            });

            // ---------------- RAM ----------------
            Parts.Add(new PartDef
            {
                Id = "ram_ddr4_16", Model = "RAM_DDR4_16", Name = "Kingston FURY 16 ГБ DDR4", Specs = "2×8 ГБ • DDR4-3200 • CL16",
                Category = PartCategory.Ram, Price = 3500, Perf = 10, Accent = "#ef4444", RamKind = RamType.DDR4, RamGb = 16
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr5_32", Model = "RAM_DDR5_32", Name = "Kingston FURY 32 ГБ DDR5", Specs = "2×16 ГБ • DDR5-6000 • CL36",
                Category = PartCategory.Ram, Price = 8500, Perf = 25, Accent = "#e2e8f0", RamKind = RamType.DDR5, RamGb = 32
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr5_64", Model = "RAM_DDR5_64", Name = "Corsair Vengeance 64 ГБ DDR5", Specs = "2×32 ГБ • DDR5-6000 • CL30",
                Category = PartCategory.Ram, Price = 16000, Perf = 40, Accent = "#a78bfa", RamKind = RamType.DDR5, RamGb = 64
            });

            // ---------------- GPUs ----------------
            Parts.Add(new PartDef
            {
                Id = "gpu_1650", Model = "GPU_1650", Name = "GeForce GTX 1650", Specs = "4 ГБ • 75 Вт • длина 230 мм",
                Category = PartCategory.Gpu, Price = 11000, Perf = 30, Accent = "#60a5fa", GpuPower = 75, GpuLengthMm = 230
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_4060", Model = "GPU_4060", Name = "GeForce RTX 4060", Specs = "8 ГБ • 115 Вт • длина 244 мм",
                Category = PartCategory.Gpu, Price = 29000, Perf = 80, Accent = "#e2e8f0", GpuPower = 115, GpuLengthMm = 244
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_4070s", Model = "GPU_4070S", Name = "GeForce RTX 4070 Super", Specs = "12 ГБ • 220 Вт • длина 300 мм",
                Category = PartCategory.Gpu, Price = 62000, Perf = 130, Accent = "#4ade80", GpuPower = 220, GpuLengthMm = 300
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_4080s", Model = "GPU_4080S", Name = "GeForce RTX 4080 Super", Specs = "16 ГБ • 320 Вт • длина 336 мм",
                Category = PartCategory.Gpu, Price = 105000, Perf = 190, Accent = "#22d3ee", GpuPower = 320, GpuLengthMm = 336
            });

            // ---------------- Storage ----------------
            Parts.Add(new PartDef
            {
                Id = "ssd_500", Model = "SSD_500", Name = "Kingston NV2 500 ГБ", Specs = "M.2 NVMe • 500 ГБ • до 3500 МБ/с",
                Category = PartCategory.Storage, Price = 3000, Perf = 5, Accent = "#60a5fa", StorageKind = StorageKind.M2, StorageGb = 500
            });
            Parts.Add(new PartDef
            {
                Id = "ssd_1tb", Model = "SSD_1TB", Name = "Samsung 990 EVO 1 ТБ", Specs = "M.2 NVMe • 1 ТБ • до 5000 МБ/с",
                Category = PartCategory.Storage, Price = 7000, Perf = 12, Accent = "#f87171", StorageKind = StorageKind.M2, StorageGb = 1000
            });
            Parts.Add(new PartDef
            {
                Id = "hdd_2tb", Model = "HDD_2TB", Name = "Seagate Barracuda 2 ТБ", Specs = "SATA 3.5\" • 2 ТБ • 7200 об/мин",
                Category = PartCategory.Storage, Price = 5500, Perf = 10, Accent = "#4ade80", StorageKind = StorageKind.Sata35, StorageGb = 2000
            });

            // ---------------- PSUs ----------------
            Parts.Add(new PartDef
            {
                Id = "psu_500", Model = "PSU_500", Name = "Chieftec 500W", Specs = "500 Вт • 80+ White • 120 мм",
                Category = PartCategory.Psu, Price = 3500, Accent = "#cbd5e1", PsuWatts = 500
            });
            Parts.Add(new PartDef
            {
                Id = "psu_750", Model = "PSU_750", Name = "DeepCool PF750", Specs = "750 Вт • 80+ Bronze • 120 мм",
                Category = PartCategory.Psu, Price = 6000, Accent = "#fb923c", PsuWatts = 750
            });
            Parts.Add(new PartDef
            {
                Id = "psu_1000", Model = "PSU_1000", Name = "be quiet! Pure Power 12 M", Specs = "1000 Вт • 80+ Gold • модульный",
                Category = PartCategory.Psu, Price = 13500, Accent = "#facc15", PsuWatts = 1000
            });
        }

        private static void BuildOrders()
        {
            Orders.Add(new OrderDef
            {
                Title = "Офис для бухгалтерии", ShortTitle = "Офис",
                Client = "Ирина, бухгалтер",
                Brief = "Тихий ПК для 1С и браузера. Без игр — надёжно и недорого.",
                Budget = 50000, MinScore = 100
            });
            Orders.Add(new OrderDef
            {
                Title = "Игровой ПК для стримов", ShortTitle = "Игры",
                Client = "Артём, стример",
                Brief = "Игры в 1440p и стриминг: уверенный FPS за разумные деньги.",
                Budget = 125000, MinScore = 230
            });
            Orders.Add(new OrderDef
            {
                Title = "Станция для рендера и ИИ", ShortTitle = "Рендер",
                Client = "Максим, 3D-художник",
                Brief = "Рендер и локальные нейросети: максимум мощности и памяти.",
                Budget = 215000, MinScore = 350
            });
        }
    }
}
