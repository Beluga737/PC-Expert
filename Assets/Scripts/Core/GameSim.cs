using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PCExpert
{
    /// <summary>An incoming customer email with an order offer. Expires after a few days.</summary>
    public class EmailOffer
    {
        public int Uid;
        public OrderDef Def;
        public int CreatedDay;
        public int ExpiresDay;
        public bool Accepted;
        public bool Completed;
        public bool Expired;
    }

    /// <summary>A component ordered for a specific active order. Arrives after a few days.</summary>
    public class OrderedPart
    {
        public PartDef Part;
        public int ArriveDay;
        public bool Delivered;
    }

    /// <summary>An accepted customer order tied to one PC unit.</summary>
    public class ActiveOrder
    {
        public int Uid;
        public int EmailUid;
        public OrderDef Def;
        public int AcceptedDay;
        public int DeadlineDay;
        public int PcId;
        public bool Completed;
        public bool Paid;
        public readonly List<OrderedPart> Parts = new List<OrderedPart>();

        public int Spent
        {
            get
            {
                int s = 0;
                for (int i = 0; i < Parts.Count; i++) s += Parts[i].Part.Price;
                return s;
            }
        }
    }

    /// <summary>A physical PC in the room. Slot 0 is the editing desk; slots 1.. are floor spots.</summary>
    public class PcUnit
    {
        public int Id;
        public int OrderUid;
        public BuildState State = new BuildState();
        public RigView Rig;
        public Transform Root;
        public Text LabelTitle;
        public Text LabelSub;
        public Canvas LabelCanvas;
        public int Slot;
    }

    public class ApartmentTier
    {
        public string Name;
        public string Description;
        public string Perk;
        public int PcCapacity;
        public int OrderCapacity;
        public int UpgradeCost;
    }

    public static class Apartments
    {
        public static readonly ApartmentTier[] Tiers =
        {
            new ApartmentTier
            {
                Name = "Студия", PcCapacity = 2, OrderCapacity = 2, UpgradeCost = 12000,
                Perk = "2 места для ПК · 2 активных заказа",
                Description = "Компактная мастерская: рабочий стол, одно место на полу и уголок для почты."
            },
            new ApartmentTier
            {
                Name = "Мастерская", PcCapacity = 3, OrderCapacity = 3, UpgradeCost = 28000,
                Perk = "3 места для ПК · 3 активных заказа",
                Description = "Второй стеллаж, больше света и ещё одно место для сборки на полу."
            },
            new ApartmentTier
            {
                Name = "Просторная студия", PcCapacity = 4, OrderCapacity = 4, UpgradeCost = 0,
                Perk = "4 места для ПК · 4 активных заказа",
                Description = "Максимальная вместимость квартиры и полный порядок на рабочем месте."
            }
        };
    }
}
