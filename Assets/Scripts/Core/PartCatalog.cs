using System.Collections.Generic;

namespace PCExpert
{
    public enum PartCategory { Case, Motherboard, Cpu, Cooler, Ram, Gpu, Storage, Psu }
    public enum CpuSocket { AM4, LGA1700, AM5 }
    public enum RamType { DDR4, DDR5 }
    public enum StorageKind { M2, Sata35 }
    public enum ReqKind
    {
        MinRamGb, MinStorageGb, StorageM2Only,
        GpuBrandNvidia, GpuBrandAmd, CpuBrandIntel, CpuBrandAmd,
        QuietCoolerExtra, WhiteCase, CompactCaseSlim, PsuHeadroomPercent
    }

    [System.Serializable]
    public class OrderReq
    {
        public ReqKind Kind;
        public int Value;
        public string Label;

        public OrderReq(ReqKind kind, int value, string label)
        {
            Kind = kind; Value = value; Label = label;
        }
    }

    [System.Serializable]
    public class PartDef
    {
        public string Id;
        public string Model;
        public string Name;
        public string Specs;
        public string Brand = "";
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
        public string Id;
        public string Title;
        public string ShortTitle;
        public string Client;
        public string City;
        public string Brief;
        public string Details;
        public int Budget;
        public int MinScore;
        public int Payment;
        public string Accent = "#38bdf8";
        public string Difficulty = "Новичок";
        public List<OrderReq> Reqs = new List<OrderReq>();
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
            // ---------------- Cases (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "case_office", Model = "Case_Office", Name = "TurboTech Office", Specs = "Mid-Tower • до 300 мм GPU • ATX / mATX",
                Category = PartCategory.Case, Price = 3500, Accent = "#64748b", CaseMaxGpuMm = 300, CaseSupportsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "case_slim", Model = "Case_Slim", Name = "SlimBox mATX", Specs = "Компакт • только mATX • до 260 мм GPU",
                Category = PartCategory.Case, Price = 4500, Accent = "#4ade80", CaseMaxGpuMm = 260, CaseSupportsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "case_titan", Model = "Case_Titan", Name = "Titan Pro", Specs = "Mid-Tower • 2×120 мм ARGB • до 320 мм GPU",
                Category = PartCategory.Case, Price = 6500, Accent = "#f59e0b", CaseMaxGpuMm = 320, CaseSupportsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "case_nebula", Model = "Case_Nebula", Name = "Nebula RGB", Specs = "Mid-Tower • до 350 мм GPU • RGB-подсветка",
                Category = PartCategory.Case, Price = 8500, Accent = "#a78bfa", CaseMaxGpuMm = 350, CaseSupportsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "case_snow", Model = "Case_Snow", Name = "Snow Silent", Specs = "Mid-Tower • белый корпус • до 330 мм GPU",
                Category = PartCategory.Case, Price = 10500, Accent = "#e2e8f0", CaseMaxGpuMm = 330, CaseSupportsAtx = true
            });

            // ---------------- Motherboards (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "mb_b550m", Model = "MB_B550M", Name = "Gigabyte B550M DS3H", Specs = "AM4 • DDR4 • mATX",
                Category = PartCategory.Motherboard, Price = 9000, Accent = "#ef4444",
                Socket = CpuSocket.AM4, MbRamType = RamType.DDR4, IsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b760d4", Model = "MB_B760D4", Name = "ASRock B760M-HDV DDR4", Specs = "LGA1700 • DDR4 • mATX",
                Category = PartCategory.Motherboard, Price = 9500, Accent = "#60a5fa",
                Socket = CpuSocket.LGA1700, MbRamType = RamType.DDR4, IsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b760m", Model = "MB_B760M", Name = "MSI PRO B760M-A WiFi", Specs = "LGA1700 • DDR5 • mATX",
                Category = PartCategory.Motherboard, Price = 13500, Accent = "#2dd4bf",
                Socket = CpuSocket.LGA1700, MbRamType = RamType.DDR5, IsAtx = false
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b550f", Model = "MB_B550F", Name = "ASUS ROG Strix B550-F", Specs = "AM4 • DDR4 • ATX",
                Category = PartCategory.Motherboard, Price = 14000, Accent = "#f472b6",
                Socket = CpuSocket.AM4, MbRamType = RamType.DDR4, IsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "mb_b650", Model = "MB_B650PLUS", Name = "ASUS TUF B650-PLUS", Specs = "AM5 • DDR5 • ATX",
                Category = PartCategory.Motherboard, Price = 18500, Accent = "#fb923c",
                Socket = CpuSocket.AM5, MbRamType = RamType.DDR5, IsAtx = true
            });
            Parts.Add(new PartDef
            {
                Id = "mb_x670e", Model = "MB_X670E", Name = "MSI MPG X670E Carbon", Specs = "AM5 • DDR5 • ATX • топ",
                Category = PartCategory.Motherboard, Price = 32000, Accent = "#22d3ee",
                Socket = CpuSocket.AM5, MbRamType = RamType.DDR5, IsAtx = true
            });

            // ---------------- CPUs (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "cpu_5600", Model = "CPU_5600", Name = "AMD Ryzen 5 5600", Specs = "6 ядер • AM4 • 65 Вт",
                Category = PartCategory.Cpu, Price = 8000, Perf = 60, Accent = "#fb923c",
                Socket = CpuSocket.AM4, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14100f", Model = "CPU_14100F", Name = "Intel Core i3-14100F", Specs = "4 ядра • LGA1700 • 60 Вт",
                Category = PartCategory.Cpu, Price = 9500, Perf = 52, Accent = "#60a5fa",
                Socket = CpuSocket.LGA1700, CpuTdp = 60
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_5700x", Model = "CPU_5700X", Name = "AMD Ryzen 7 5700X", Specs = "8 ядер • AM4 • 65 Вт",
                Category = PartCategory.Cpu, Price = 13500, Perf = 80, Accent = "#f87171",
                Socket = CpuSocket.AM4, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7500f", Model = "CPU_7500F", Name = "AMD Ryzen 5 7500F", Specs = "6 ядер • AM5 • 65 Вт",
                Category = PartCategory.Cpu, Price = 14500, Perf = 95, Accent = "#fb923c",
                Socket = CpuSocket.AM5, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14400f", Model = "CPU_14400F", Name = "Intel Core i5-14400F", Specs = "10 ядер • LGA1700 • 65 Вт",
                Category = PartCategory.Cpu, Price = 16000, Perf = 90, Accent = "#60a5fa",
                Socket = CpuSocket.LGA1700, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7600", Model = "CPU_7600", Name = "AMD Ryzen 5 7600", Specs = "6 ядер • AM5 • 65 Вт",
                Category = PartCategory.Cpu, Price = 19500, Perf = 108, Accent = "#2dd4bf",
                Socket = CpuSocket.AM5, CpuTdp = 65
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14600kf", Model = "CPU_14600KF", Name = "Intel Core i5-14600KF", Specs = "14 ядер • LGA1700 • 125 Вт",
                Category = PartCategory.Cpu, Price = 27000, Perf = 128, Accent = "#2dd4bf",
                Socket = CpuSocket.LGA1700, CpuTdp = 125
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7800x3d", Model = "CPU_7800X3D", Name = "AMD Ryzen 7 7800X3D", Specs = "8 ядер • 3D V-Cache • 120 Вт",
                Category = PartCategory.Cpu, Price = 32000, Perf = 138, Accent = "#f87171",
                Socket = CpuSocket.AM5, CpuTdp = 120
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_14700k", Model = "CPU_14700K", Name = "Intel Core i7-14700K", Specs = "20 ядер • LGA1700 • 125 Вт",
                Category = PartCategory.Cpu, Price = 38000, Perf = 152, Accent = "#c084fc",
                Socket = CpuSocket.LGA1700, CpuTdp = 125
            });
            Parts.Add(new PartDef
            {
                Id = "cpu_7950x", Model = "CPU_7950X", Name = "AMD Ryzen 9 7950X", Specs = "16 ядер • AM5 • 170 Вт",
                Category = PartCategory.Cpu, Price = 58000, Perf = 215, Accent = "#c084fc",
                Socket = CpuSocket.AM5, CpuTdp = 170
            });

            // ---------------- Coolers (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "cooler_box", Model = "Cooler_Box", Name = "Боксовый кулер", Specs = "Низкопрофильный • до 70 Вт",
                Category = PartCategory.Cooler, Price = 1500, Accent = "#94a3b8", CoolerTdp = 70
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_ak400", Model = "Cooler_AK400", Name = "DeepCool AK400", Specs = "Башня 120 мм • до 150 Вт",
                Category = PartCategory.Cooler, Price = 3000, Accent = "#38bdf8", CoolerTdp = 150
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_se214", Model = "Cooler_SE214", Name = "ID-COOLING SE-214-XT", Specs = "Башня 120 мм • 4 трубки • до 180 Вт",
                Category = PartCategory.Cooler, Price = 4000, Accent = "#ef4444", CoolerTdp = 180
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_ak620", Model = "Cooler_AK620", Name = "DeepCool AK620", Specs = "Двухбашенный • 2×120 мм • до 220 Вт",
                Category = PartCategory.Cooler, Price = 6000, Accent = "#2dd4bf", CoolerTdp = 220
            });
            Parts.Add(new PartDef
            {
                Id = "cooler_nhd15", Model = "Cooler_NHD15", Name = "Noctua NH-D15", Specs = "Двухбашенный • 2×140 мм • до 250 Вт",
                Category = PartCategory.Cooler, Price = 11000, Accent = "#b08968", CoolerTdp = 250
            });

            // ---------------- RAM (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "ram_ddr4_16", Model = "RAM_DDR4_16", Name = "Kingston FURY 16 ГБ DDR4", Specs = "2×8 ГБ • DDR4-3200 • CL16",
                Category = PartCategory.Ram, Price = 3500, Perf = 10, Accent = "#ef4444", RamKind = RamType.DDR4, RamGb = 16
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr5_16", Model = "RAM_DDR5_16", Name = "Kingston FURY 16 ГБ DDR5", Specs = "2×8 ГБ • DDR5-6000 • CL36",
                Category = PartCategory.Ram, Price = 5200, Perf = 14, Accent = "#22d3ee", RamKind = RamType.DDR5, RamGb = 16
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr4_32", Model = "RAM_DDR4_32", Name = "Kingston FURY 32 ГБ DDR4", Specs = "2×16 ГБ • DDR4-3600 • CL18",
                Category = PartCategory.Ram, Price = 6500, Perf = 20, Accent = "#60a5fa", RamKind = RamType.DDR4, RamGb = 32
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr5_32", Model = "RAM_DDR5_32", Name = "Kingston FURY 32 ГБ DDR5", Specs = "2×16 ГБ • DDR5-6000 • CL36",
                Category = PartCategory.Ram, Price = 8500, Perf = 25, Accent = "#e2e8f0", RamKind = RamType.DDR5, RamGb = 32
            });
            Parts.Add(new PartDef
            {
                Id = "ram_ddr5_64", Model = "RAM_DDR5_64", Name = "Corsair Vengeance 64 ГБ", Specs = "2×32 ГБ • DDR5-6000 • CL30",
                Category = PartCategory.Ram, Price = 16000, Perf = 40, Accent = "#a78bfa", RamKind = RamType.DDR5, RamGb = 64
            });

            // ---------------- GPUs (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "gpu_1650", Model = "GPU_1650", Name = "GeForce GTX 1650", Specs = "4 ГБ • 75 Вт • длина 230 мм",
                Category = PartCategory.Gpu, Price = 11000, Perf = 30, Accent = "#60a5fa", GpuPower = 75, GpuLengthMm = 230
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_3050", Model = "GPU_3050", Name = "GeForce RTX 3050 8 ГБ", Specs = "8 ГБ • 115 Вт • длина 205 мм",
                Category = PartCategory.Gpu, Price = 18500, Perf = 50, Accent = "#2dd4bf", GpuPower = 115, GpuLengthMm = 205
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_3060", Model = "GPU_3060", Name = "GeForce RTX 3060 12 ГБ", Specs = "12 ГБ • 170 Вт • длина 242 мм",
                Category = PartCategory.Gpu, Price = 23500, Perf = 68, Accent = "#4ade80", GpuPower = 170, GpuLengthMm = 242
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_4060", Model = "GPU_4060", Name = "GeForce RTX 4060", Specs = "8 ГБ • 115 Вт • длина 244 мм",
                Category = PartCategory.Gpu, Price = 29000, Perf = 80, Accent = "#e2e8f0", GpuPower = 115, GpuLengthMm = 244
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_4070", Model = "GPU_4070", Name = "GeForce RTX 4070", Specs = "12 ГБ • 200 Вт • длина 244 мм",
                Category = PartCategory.Gpu, Price = 52000, Perf = 112, Accent = "#4ade80", GpuPower = 200, GpuLengthMm = 244
            });
            Parts.Add(new PartDef
            {
                Id = "gpu_7800xt", Model = "GPU_7800XT", Name = "Radeon RX 7800 XT 16 ГБ", Specs = "16 ГБ • 263 Вт • длина 267 мм",
                Category = PartCategory.Gpu, Price = 58000, Perf = 135, Accent = "#ef4444", GpuPower = 263, GpuLengthMm = 267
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
            Parts.Add(new PartDef
            {
                Id = "gpu_4090", Model = "GPU_4090", Name = "GeForce RTX 4090 24 ГБ", Specs = "24 ГБ • 450 Вт • длина 336 мм",
                Category = PartCategory.Gpu, Price = 190000, Perf = 250, Accent = "#a855f7", GpuPower = 450, GpuLengthMm = 336
            });

            // ---------------- Storage (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "ssd_500", Model = "SSD_500", Name = "Kingston NV2 500 ГБ", Specs = "M.2 NVMe • 500 ГБ • до 3500 МБ/с",
                Category = PartCategory.Storage, Price = 3000, Perf = 5, Accent = "#60a5fa", StorageKind = StorageKind.M2, StorageGb = 500
            });
            Parts.Add(new PartDef
            {
                Id = "hdd_2tb", Model = "HDD_2TB", Name = "Seagate Barracuda 2 ТБ", Specs = "SATA 3.5\" • 2 ТБ • 7200 об/мин",
                Category = PartCategory.Storage, Price = 5500, Perf = 10, Accent = "#4ade80", StorageKind = StorageKind.Sata35, StorageGb = 2000
            });
            Parts.Add(new PartDef
            {
                Id = "ssd_1tb", Model = "SSD_1TB", Name = "Samsung 990 EVO 1 ТБ", Specs = "M.2 NVMe • 1 ТБ • до 5000 МБ/с",
                Category = PartCategory.Storage, Price = 7000, Perf = 12, Accent = "#f87171", StorageKind = StorageKind.M2, StorageGb = 1000
            });
            Parts.Add(new PartDef
            {
                Id = "hdd_4tb", Model = "HDD_4TB", Name = "WD Blue 4 ТБ", Specs = "SATA 3.5\" • 4 ТБ • 5400 об/мин",
                Category = PartCategory.Storage, Price = 9500, Perf = 14, Accent = "#38bdf8", StorageKind = StorageKind.Sata35, StorageGb = 4000
            });
            Parts.Add(new PartDef
            {
                Id = "ssd_2tb", Model = "SSD_2TB", Name = "Samsung 990 PRO 2 ТБ", Specs = "M.2 NVMe PCIe 4.0 • 2 ТБ • до 7450 МБ/с",
                Category = PartCategory.Storage, Price = 16500, Perf = 20, Accent = "#2dd4bf", StorageKind = StorageKind.M2, StorageGb = 2000
            });

            // ---------------- PSUs (sorted by price) ----------------
            Parts.Add(new PartDef
            {
                Id = "psu_500", Model = "PSU_500", Name = "Chieftec 500W", Specs = "500 Вт • 80+ White • 120 мм",
                Category = PartCategory.Psu, Price = 3500, Accent = "#cbd5e1", PsuWatts = 500
            });
            Parts.Add(new PartDef
            {
                Id = "psu_650", Model = "PSU_650", Name = "DeepCool PK650D", Specs = "650 Вт • 80+ Bronze • 120 мм",
                Category = PartCategory.Psu, Price = 4800, Accent = "#2dd4bf", PsuWatts = 650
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
            Parts.Add(new PartDef
            {
                Id = "psu_1200", Model = "PSU_1200", Name = "Corsair HX1200i", Specs = "1200 Вт • 80+ Platinum • модульный",
                Category = PartCategory.Psu, Price = 21000, Accent = "#facc15", PsuWatts = 1200
            });

            // Vendor/brand info used by customer requirements
            for (int i = 0; i < Parts.Count; i++)
            {
                var p = Parts[i];
                if (p.Category == PartCategory.Cpu)
                    p.Brand = (p.Id == "cpu_14100f" || p.Id == "cpu_14400f" || p.Id == "cpu_14600kf" || p.Id == "cpu_14700k") ? "Intel" : "AMD";
                else if (p.Category == PartCategory.Gpu)
                    p.Brand = p.Id == "gpu_7800xt" ? "AMD" : "NVIDIA";
            }
        }

        private static void BuildOrders()
        {
            Orders.Add(new OrderDef
            {
                Id = "office", Title = "Офис для бухгалтерии", ShortTitle = "Офис",
                Client = "Ирина Соколова", City = "Казань",
                Brief = "Тихий ПК для 1С и браузера — надёжно и недорого.",
                Details = "Нужен компьютер для бухгалтерии: 1С, Excel, банк-клиент и браузер с десятком вкладок. Игры не нужны, главное — стабильность и невысокая цена.",
                Budget = 50000, MinScore = 100, Payment = 4000, Accent = "#38bdf8", Difficulty = "Новичок"
            });
            Orders.Add(new OrderDef
            {
                Id = "student", Title = "Домашний ПК для учёбы", ShortTitle = "Учёба",
                Client = "Сергей Климов", City = "Новосибирск",
                Brief = "Учёба, фильмы и немного игр. Накопитель от 1 ТБ.",
                Details = "Собираю первый нормальный компьютер для учёбы и досуга. Хочу поиграть в популярные онлайн-игры и чтобы влезли все учебные проекты — накопитель минимум на 1 ТБ.",
                Budget = 62000, MinScore = 120, Payment = 5000, Accent = "#4ade80", Difficulty = "Новичок",
                Reqs = { new OrderReq(ReqKind.MinStorageGb, 1000, "Накопитель от 1000 ГБ") }
            });
            Orders.Add(new OrderDef
            {
                Id = "streamer", Title = "Игровой ПК для стримов", ShortTitle = "Стрим",
                Client = "Артём Волков", City = "Москва",
                Brief = "Игры в 1440p и стриминг: NVIDIA для NVENC, ОЗУ от 32 ГБ.",
                Details = "Стримлю на Twitch и играю в тяжёлые AAA-тайтлы в 1440p. Нужна видеокарта NVIDIA (NVENC), не меньше 32 ГБ оперативной памяти и запас мощности на пару лет вперёд.",
                Budget = 125000, MinScore = 230, Payment = 9000, Accent = "#a78bfa", Difficulty = "Средний",
                Reqs =
                {
                    new OrderReq(ReqKind.GpuBrandNvidia, 0, "Видеокарта NVIDIA"),
                    new OrderReq(ReqKind.MinRamGb, 32, "ОЗУ от 32 ГБ")
                }
            });
            Orders.Add(new OrderDef
            {
                Id = "designer", Title = "Белая тихая сборка для дизайнера", ShortTitle = "Дизайн",
                Client = "Алина Ветрова", City = "Санкт-Петербург",
                Brief = "Белый корпус, тихий кулер с запасом, ОЗУ ≥ 32 ГБ, M.2 от 1 ТБ.",
                Details = "Работаю в Figma и Photoshop и хочу красивый белый ПК, который не будет шуметь под нагрузкой. Нужен тихий башенный кулер с запасом по TDP, 32 ГБ ОЗУ и быстрый M.2-накопитель от 1 ТБ.",
                Budget = 150000, MinScore = 260, Payment = 12000, Accent = "#f472b6", Difficulty = "Средний",
                Reqs =
                {
                    new OrderReq(ReqKind.WhiteCase, 0, "Белый корпус Snow Silent"),
                    new OrderReq(ReqKind.QuietCoolerExtra, 60, "Кулер с запасом ≥ 60 Вт"),
                    new OrderReq(ReqKind.MinRamGb, 32, "ОЗУ от 32 ГБ"),
                    new OrderReq(ReqKind.StorageM2Only, 0, "Только M.2 SSD"),
                    new OrderReq(ReqKind.MinStorageGb, 1000, "Накопитель от 1000 ГБ")
                }
            });
            Orders.Add(new OrderDef
            {
                Id = "htpc", Title = "Компактный кинотеатр в гостиную", ShortTitle = "Кино",
                Client = "Дмитрий Лебедев", City = "Сочи",
                Brief = "Компактный SlimBox mATX, M.2 от 1 ТБ, недорого.",
                Details = "Хочу аккуратный компактный ПК к телевизору для 4K-фильмов и лёгких игр. Нужен именно компактный корпус SlimBox (mATX), быстрый M.2-накопитель от 1 ТБ и скромный бюджет.",
                Budget = 80000, MinScore = 150, Payment = 6500, Accent = "#2dd4bf", Difficulty = "Средний",
                Reqs =
                {
                    new OrderReq(ReqKind.CompactCaseSlim, 0, "Корпус SlimBox mATX"),
                    new OrderReq(ReqKind.StorageM2Only, 0, "Только M.2 SSD"),
                    new OrderReq(ReqKind.MinStorageGb, 1000, "Накопитель от 1000 ГБ")
                }
            });
            Orders.Add(new OrderDef
            {
                Id = "video", Title = "ПК для монтажа 4K-видео", ShortTitle = "Монтаж",
                Client = "Ольга Миронова", City = "Краснодар",
                Brief = "Монтаж 4K: быстрый M.2 на 2 ТБ, ОЗУ от 32 ГБ.",
                Details = "Монтирую 4K-ролики в Premiere Pro и DaVinci Resolve. Нужен быстрый накопитель M.2 на 2 ТБ под кэш и исходники, 32 ГБ ОЗУ и процессор с хорошей многопоточной производительностью.",
                Budget = 170000, MinScore = 300, Payment = 11000, Accent = "#facc15", Difficulty = "Сложный",
                Reqs =
                {
                    new OrderReq(ReqKind.StorageM2Only, 0, "Только M.2 SSD"),
                    new OrderReq(ReqKind.MinStorageGb, 2000, "M.2 накопитель от 2000 ГБ"),
                    new OrderReq(ReqKind.MinRamGb, 32, "ОЗУ от 32 ГБ")
                }
            });
            Orders.Add(new OrderDef
            {
                Id = "render", Title = "Станция для рендера и ИИ", ShortTitle = "Рендер",
                Client = "Максим Орлов", City = "Екатеринбург",
                Brief = "Рендер и нейросети: 64 ГБ ОЗУ, запас БП ≥ 25%, от 1 ТБ.",
                Details = "Занимаюсь 3D-визуализацией и запускаю локальные нейросети. Нужно максимум производительности: 64 ГБ оперативной памяти, накопитель от 1 ТБ и блок питания с запасом мощности минимум 25%.",
                Budget = 215000, MinScore = 350, Payment = 15000, Accent = "#fb923c", Difficulty = "Сложный",
                Reqs =
                {
                    new OrderReq(ReqKind.MinRamGb, 64, "ОЗУ 64 ГБ"),
                    new OrderReq(ReqKind.MinStorageGb, 1000, "Накопитель от 1000 ГБ"),
                    new OrderReq(ReqKind.PsuHeadroomPercent, 25, "Запас БП ≥ 25%")
                }
            });
            Orders.Add(new OrderDef
            {
                Id = "hardcore", Title = "Хардкорный игровой ПК", ShortTitle = "Хардкор",
                Client = "Виктор Громов", City = "Москва",
                Brief = "4K-гейминг без компромиссов: балл ≥ 420, бюджет до 320 000 ₽.",
                Details = "Собираю топовый игровой ПК для 4K-гейминга. Никаких компромиссов по производительности: нужен максимальный балл (не меньше 420), 32 ГБ ОЗУ и флагманская видеокарта.",
                Budget = 320000, MinScore = 420, Payment = 20000, Accent = "#ef4444", Difficulty = "Эксперт",
                Reqs =
                {
                    new OrderReq(ReqKind.MinRamGb, 32, "ОЗУ от 32 ГБ")
                }
            });
        }
    }
}
