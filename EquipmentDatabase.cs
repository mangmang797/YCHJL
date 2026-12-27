namespace ExampleYCHJL
{
    public static class EquipmentDatabase
    {

        public static Dictionary<ItemID, Equipment> LoadItemsFromCsv(string csvText)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// 从 CSV 文本加载装备数据库
        /// </summary>
        /// <param name="csvText">CSV 文本内容</param>
        /// <param name="separator">列分隔符，默认逗号 ','</param>
        public static Dictionary<ItemID, Equipment> LoadEquipsFromCsv(string csvText)
        {
            var database = new Dictionary<ItemID, Equipment>();

            foreach (var row in CsvReaderHelper.ReadRowsFromText(csvText))
            {
                // 1. 校验并解析 Id（若 Id 为空或不是有效数字则跳过此行）
                int idVal = row.GetInt("Id", -1);
                if (idVal < 0)
                    continue;

                var equipId = new ItemID(idVal);

                // 2. 组装装备数据实体
                var config = new Equipment
                {
                    Id = equipId,
                    Type= row.GetEnum<FabaoCategory>("Type"),
                    Name = row.GetString("Name"),
                    SlotType = row.GetEnum("SlotType", EquipSlot.Accessory),
                    // 纯粹诸能4项
                    Attack = row.GetFloat("Attack", 0f),
                    Defense = row.GetFloat("Defense", 0f),
                    HitRate = row.GetFloat("HitRate", 0f),
                    Evasion = row.GetFloat("Evasion", 0f),

                    MinLevel = row.GetByte("MinLevel", 1),

                    // UsableCharas 掩码：支持 "CharaA|CharaB" 形式自动位运算累加
                    UsableMask = row.GetFlagsEnum("UsableCharas", '|', CharaCode.None),

                    // 图像代码
                    IconId = row.GetString("IconId"),
                    VisualId = row.GetString("VisualId"),

                    Description = row.GetString("Description")

                    
                };

                database[equipId] = config;
            }

            return database;
        }
    }
}