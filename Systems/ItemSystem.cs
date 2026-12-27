using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.GlobalSystem;
using LazyCat.Core.UI;

namespace ExampleYCHJL.Systems
{



    [ManagedSystem]
    internal class ItemSystem : BasicSystem
    {
        public static ItemSystem Instance { get; } = new ItemSystem();


        public override void Update()
        {
           
        }

        bool ini = false;

        void ReloadData()
        {
            if (ini) return;
            ini = true;

            try
            {
                var csv_str = IRIOHandler.Instance.ReadAllText($"{CONS.RawFileDir}/equips.csv");

                var equips = EquipmentDatabase.LoadEquipsFromCsv(csv_str);

                foreach (var e in equips)
                {
                    items[new ItemID(e.Key.Value)] = e.Value;
                }

                items[ItemID.Null] = new Item
                {
                    Id = ItemID.Null,
                    Name = "??",
                };
            }
            catch(Exception ex)
            {
                ILogger.GlobalLogger.Error(ex,545);
            }
        }

        Dictionary<ItemID, Item> items = [];

        public IEnumerable<Item> Items => items.Values;

        public Item GetItem(ItemID id)
        {
            ReloadData();

            if (items.TryGetValue(id, out var t))
            {
                return t;
            }

            return items[ItemID.Null];
        }

        public Item GetItem(string item_name)
        {
            foreach(var kv in items)
            {
                if(kv.Value.Name== item_name)
                {
                    return kv.Value;
                }
            }

            return null;
        }

        public Equipment GetEquip(ItemID id)
        {
            ReloadData();

            var item = GetItem(id);

            return item as Equipment;
        }

        protected override void OnLoaded()
        {
            ReloadData();
        }
    }

}
