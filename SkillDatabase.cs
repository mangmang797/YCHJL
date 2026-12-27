using ExampleYCHJL.Battle;
using LazyCat.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL
{

    abstract public class Table<TK, TV>
    {
        Dictionary<TK, TV> dict;

        abstract protected Dictionary<TK, TV> Load();

        public TV this[TK key]
        {
            get
            {
                dict ??= Load();
                return dict[key];
            }
        }
    }

    public class SkillDatabase : Table<string, BattleAction>
    {
        static SkillDatabase db;

        public static BattleAction Get(string code)
        {
            db ??= new SkillDatabase();
            return db[code];
        }

        protected override Dictionary<string, BattleAction> Load()
        {
            var csvText = IRIOHandler.Instance.ReadAllText($"{CONS.RawFileDir}/skills.csv");

            var actionDict = new Dictionary<string, BattleAction>(StringComparer.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(csvText))
            {
                return actionDict;
            }

            foreach (var row in CsvReaderHelper.ReadRowsFromText(csvText))
            {
                string code = row.GetString("Code");
                if (string.IsNullOrEmpty(code))
                {
                    continue; // Code 为空则跳过该行
                }

                var action = new BattleAction
                {
                    Code = code,
                    Name = row.GetString("Name", code),
                    Type = row.GetEnum<BattleActionType>("Type"),
                    NeedsMovement = row.GetBool("NeedsMovement", true),

                    // 动画 Code 与时长
                    WindupAnim = row.GetString("WindupAnim", "Mov"),
                    Windup = row.GetFloat("WindupDuration", 0.3f),

                    RecoveryAnim = row.GetString("RecoveryAnim", "Atk"),
                    Recovery = row.GetFloat("RecoveryDuration", 0.3f),

                    // 数值与表现
                    Power = row.GetFloat("Power", 1.0f),
                    TargetType = row.GetEnum("TargetType", ActionTargetType.SingleEnemy),
                    EffectPrefab = row.GetString("EffectPrefab"),
                    SoundCode = row.GetString("SoundCode"),
                    Description = row.GetString("Description"),
                    Cost = row.GetInt("Cost", 0),
                    CostType = row.GetEnum<CostType>("CostType")
                };

                actionDict[code] = action;
            }

            return actionDict;
        }
    }
}
