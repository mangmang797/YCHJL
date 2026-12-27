namespace ExampleYCHJL
{


    public static class EnemyDatabase
    {
        public static readonly Dictionary<string, EnemyConfig> Database = new();

        /// <summary>
        /// 从 CSV 字符串内容解析加载
        /// </summary>
        /// <param name="csvText">CSV 文本</param>
        /// <param name="separator">列分隔符，默认逗号，可传 '\t'、';' 等</param>
        public static void LoadFromCsvText(string csvText)
        {
            Database.Clear();

            foreach (var row in CsvReaderHelper.ReadRowsFromText(csvText))
            {
                var config = new EnemyConfig
                {
                    Code = row.GetString("Code"),
                    Name = row.GetString("Name"),
                    SlotUse = Enum.TryParse(row.GetString("SlotUse"), true, out SlotUse su) ? su : SlotUse.S1x1,
                    DropExp = row.GetInt("Exp"),
                    DropMoney = row.GetInt("Money"),
                    AttackType = (byte)row.GetInt("AttackType"),
                    BulletName = row.GetString("BulletName")
                };

                var attr = config.Attributes;
                attr.Level = row.GetByte("Level", 1);

                // 命、气
                int hp = row.GetInt("HP", 100);
                int mp = row.GetInt("MP", 0);
                attr.HP = new ClampedStat(hp, hp);
                attr.MP = new ClampedStat(mp, mp);

                // 五维核心
                attr.Strength.BaseValue = row.GetFloat("Strength", 50);
                attr.Power.BaseValue = row.GetFloat("Power", 50);
                attr.Physique.BaseValue = row.GetFloat("Physique", 50);
                attr.Agility.BaseValue = row.GetFloat("Agility", 50);
                attr.Luck.BaseValue = row.GetFloat("Luck", 50);

                // 八大抗性
                attr.Fenghuo.BaseValue = row.GetFloat("Fenghuo", 50);
                attr.Binglin.BaseValue = row.GetFloat("Binglin", 50);
                attr.Leiying.BaseValue = row.GetFloat("Leiying", 50);
                attr.Yeguang.BaseValue = row.GetFloat("Yeguang", 50);
                attr.Moli.BaseValue = row.GetFloat("Moli", 50);
                attr.Huaxiang.BaseValue = row.GetFloat("Huaxiang", 50);
                attr.Xihun.BaseValue = row.GetFloat("Xihun", 50);
                attr.Waifa.BaseValue = row.GetFloat("Waifa", 50);

                // 诸能衍生
                attr.Attack.BaseValue = row.GetFloat("Attack", 0);
                attr.Defense.BaseValue = row.GetFloat("Defense", 0);
                attr.HitRate.BaseValue = row.GetFloat("HitRate", 0);
                attr.Evasion.BaseValue = row.GetFloat("Evasion", 0);

                Database[config.Code] = config;
            }
        }
    }
}