using ExampleYCHJL.Battle;
using ExampleYCHJL.Dialogue;
using ExampleYCHJL.Scripts;
using ExampleYCHJL.Systems;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.GlobalSystem;
using System.Numerics;
using System.Text;

namespace ExampleYCHJL
{

    public struct SaveData
    {
        public SaveHeaderData Header;

        public LCID scene_id;

        public Vector3 pos;
    }

    public struct SaveGameEvent : IEvent
    {
        public int index;

        public Vector3 pos;
    }

    public struct CallSaveGame : IEvent
    {
        public int index;


        public LCID scene_id;
    }


    public struct LoadGameData : IEvent
    {

        public LCID scene_id;
        public int index;
    }

    /// <summary>
    /// 存档简要头信息
    /// </summary>
    public struct SaveHeaderData
    {
        public bool IsValid;                    // 是否有存档数据
        public int SlotIndex;                   // 全局存档槽位
        public string LocationName;        // 地点名（如："夏侯仪房间"、"西域过境"）
        public int TeamLevel;               // 领队/全队等级

        // 存档记录时间
        public int Year;                   // 年（后两位）
        public int Month;                  // 月
        public int Day;                    // 日
        public int Hour;                   // 时
        public int Minute;                 // 分

        // 在队成员位掩码（控制 Members 下子节点头像显隐）
        public CharaCode ActiveMembers;

        public readonly bool HasMember(CharaCode flag) => (ActiveMembers & flag) != 0;

        public static readonly SaveHeaderData Empty = new()
        {
            IsValid = false
        };
    }

    public class SaveDataHandler
    {

        public static readonly SaveDataHandler Instance = new();

        public const string Dir = "Saves";
        public const int MAX = 32;



        /// <summary>
        /// 确保存档目录存在
        /// </summary>
        private static void EnsureDirectory()
        {
            if (!Directory.Exists(Dir))
            {
                Directory.CreateDirectory(Dir);
            }
        }

        /// <summary>
        /// 获取所有槽位的头信息（用于存档/读档 UI 列表显示）
        /// </summary>
        public List<SaveHeaderData> GetHeaders()
        {
            var headers = new List<SaveHeaderData>(MAX);

            for (int i = 0; i < MAX; i++)
            {
                string filePath = GetSavePath(i);

                if (!File.Exists(filePath))
                {
                    var empty = SaveHeaderData.Empty;
                    empty.SlotIndex = i;
                    headers.Add(empty);
                    continue;
                }

                try
                {
                    // 只读取第一行，避免读取整个存档的庞大数据，极大提升列表加载性能
                    using var reader = new StreamReader(filePath, Encoding.UTF8);
                    string headerJson = reader.ReadLine();

                    if (!string.IsNullOrEmpty(headerJson))
                    {
                        SaveHeaderData header = CEM.DeSerialize<SaveHeaderData>(headerJson);
                        header.SlotIndex = i; // 保证槽位索引与当前槽位一致
                        headers.Add(header);
                    }
                    else
                    {
                        var empty = SaveHeaderData.Empty;
                        empty.SlotIndex = i;
                        headers.Add(empty);
                    }
                }
                catch (Exception ex)
                {
                    // 坏档保护：防止损坏的文件导致 UI 崩溃
                    ILogger.GlobalLogger.Error($"[SaveDataHandler] 读取槽位 {i} 的 Header 失败: {ex.Message}", 8877);
                    var empty = SaveHeaderData.Empty;
                    empty.SlotIndex = i;
                    headers.Add(empty);
                }
            }

            return headers;
        }

        /// <summary>
        /// 读取指定槽位的完整存档
        /// </summary>
        public SaveData Get(int index)
        {
            string filePath = GetSavePath(index);

            if (!File.Exists(filePath))
            {
                return default;
            }

            try
            {
                using var reader = new StreamReader(filePath, Encoding.UTF8);

                // 跳过第 1 行 Header
                reader.ReadLine();

                // 读取第 2 行 SaveData
                string dataJson = reader.ReadLine();
                if (string.IsNullOrEmpty(dataJson))
                {
                    return default;
                }

                return CEM.DeSerialize<SaveData>(dataJson);
            }
            catch (Exception ex)
            {
                ILogger.GlobalLogger.Error($"[SaveDataHandler] 反序列化槽位 {index} 的存档失败: {ex.Message}", 7555);
                return default;
            }
        }

        /// <summary>
        /// 获取存档文件路径（槽位默认 0 到 MAX-1，如果你的习惯是 1 到 MAX 可自行微调）
        /// </summary>
        private static string GetSavePath(int index)
        {
            var full_dir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ApplicationData), "ExampleYCHJL", Dir);

            return Path.Combine(full_dir, index.ToString());
        }

        /// <summary>
        /// 保存存档
        /// </summary>
        public void Save(SaveData sd, int index)
        {
            EnsureDirectory();

            var fi = new FileInfo(GetSavePath(index));

            if (fi.Directory.Exists == false)
            {
                fi.Directory.Create();
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(CEM.Serialize(sd.Header)); // 第 1 行：Header
            sb.AppendLine(CEM.Serialize(sd));        // 第 2 行：完整 SaveData

            File.WriteAllText(fi.FullName, sb.ToString(), Encoding.UTF8);
        }

        /// <summary>
        /// 删除指定槽位的存档（可选辅助方法）
        /// </summary>
        public bool Delete(int index)
        {
            string filePath = GetSavePath(index);
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                return true;
            }
            return false;
        }
    }

    public enum PlotEvent : uint
    {
        Unknown = 0,
        mp102bWeakup = 1,

        鸡汤 = 2,
        阿铃哭=3,
        
        mp102b_qian,
        mp102b_bupao,

        mp2503a_1=6,

        Save = 10000
    }


    [ManagedSystem]
    internal class GameCore : YGlobalSystem
        , IEventHandler<SaveGameEvent>
        , IEventHandler<LoadGameData>
        , IEventHandler<GameEvent>
    {
        public static GameCore Instance { get; private set; } = new GameCore();

        public byte[] PlotEvents = new byte[10240];

        public byte GetPlotEvent(PlotEvent e) => PlotEvents[(uint)e];

        public void SetPlotEvent(PlotEvent e, byte value) => PlotEvents[(uint)e] = value;

        public const ushort ATK_AREA = (ushort)1u << 4;

        public const ushort INTERACTION_AREA = (ushort)1u << 5;

        public MainMenuState state;

        public MainMenuOption curr_option;

        public CharaCode ui_opeartion_chara = CharaCode.Xiahouyi;

        public EquipSlot ui_opeartion_equip_slot = EquipSlot.Weapon;

        readonly Dictionary<CharaCode, CharacterAttributes> characters = [];

        public readonly List<ItemID> Bag = [];

        public uint Money { get; set; }

        public CharaCode[] slots = new CharaCode[8] {
            CharaCode.Xiahouyi,
            CharaCode.Bingli,
            CharaCode.None,
            CharaCode.None,
            CharaCode.None,
            CharaCode.None,
            CharaCode.None,
            CharaCode.None
        };

        void Test()
        {
            if (false) return;

            Bag.AddRange(new ItemID(1001), new ItemID(2002), new ItemID(2003), new ItemID(2003));


        }

        public override void Update()
        {

        }

        protected override void OnLoaded()
        {

        }

        public GameCore()
        {


            Load();

            Test();
        }

        public void Equip(CharaCode code, ItemID item_id)
        {
            if (characters.TryGetValue(code, out var character))
            {
                bool success = CharacterStatModule.TryEquip(character, code, item_id, Bag);

                if (success)
                {
                    // 派发事件或触发UI更新（如需要）
                    // EventBus.Publish(new OnEquipChangedEvent(code, item_id));
                }
            }
        }

        public void LoadSaveData()
        {
            //if (RunningMode == RunningMode.DevPlay)
            //    Debugger.Launch();

            //test
            SaveData sd;
            {
                sd.scene_id = ResourceManager.Instance.Load(@"res://Resources/mp0102b/mp0102b_5_scene.res").ResID;
                sd.pos = new Vector3(-1, 1, 1.5f);
            }

            Teleport(sd.scene_id, sd.pos);
        }

        void Load()
        {
            //test
            {
                characters[CharaCode.Xiahouyi] = new CharacterAttributes();
                characters[CharaCode.Xiahouyi].HP = new ClampedStat(10000, 10000);
                characters[CharaCode.Xiahouyi].Attack.BaseValue = 50;
                characters[CharaCode.Xiahouyi].Evasion.BaseValue = 76;
                characters[CharaCode.Xiahouyi].Weapon = new ItemID(1001);
                characters[CharaCode.Xiahouyi].Skills = ["skill_lihuoshenjue", "skill_tianshuangxuewu", "skill_bishijiuxu"];
                characters[CharaCode.Xiahouyi].Waifa = new(7);
                characters[CharaCode.Xiahouyi].InTeam = true;
                CharacterStatModule.RefreshEquipmentStats(characters[CharaCode.Xiahouyi]);

                characters[CharaCode.Bingli] = new CharacterAttributes();
                characters[CharaCode.Bingli].InTeam = true;

                characters[CharaCode.Fenglingsheng] = new CharacterAttributes();
                characters[CharaCode.Murongxuanji] = new CharacterAttributes();
                characters[CharaCode.Gulunde] = new CharacterAttributes();

            }

            //enemies
            {
                var csv = IRIOHandler.Instance.ReadAllText($"{CONS.RawFileDir}/enemies.csv");
                EnemyDatabase.LoadFromCsvText(csv);
            }
        }

        public void TestBattle()
        {
            //test

            const string url = $"res://Resources/Battle/Battle.res";

            var s = ResourceManager.Instance.Load(url);

            var battle_scene = Scene.GetScene(s.ResID);
            battle_scene.Active();

            var playerField = new BattleField();
            var enemyField = new BattleField();

            playerField.PlaceUnit(new PlayerBattleUnit(CharaCode.Xiahouyi, characters[CharaCode.Xiahouyi], CharaCode.Xiahouyi.ToString()), 0);

            enemyField.PlaceUnit(EnemyDatabase.Database[UnitCode.Juxie].CreateBattleUnit(), 1);

            BattleManager.Instance.StartBattle(battle_scene, playerField, enemyField);
        }

        public CharacterAttributes GetCharacter(CharaCode code)
        {
            if (characters.TryGetValue(code, out var c))
            {
                return c;
            }

            return null;
        }

        Scene curr_scene;

        public void EndBattle()
        {
            curr_scene?.Active();
        }

        public void Teleport(LCID scene_id, Vector3 pos, bool close_curr = true)
        {
            if (close_curr)
                Scene.ActiveScene?.Close();

            var scene = Scene.GetScene(scene_id);
            scene.Active();

            var player_doll = scene.Nodes.FirstOrDefault(t => t.GetComponentInTree<PlayerControl>() != null);

            if (player_doll != null)
            {
                player_doll.Position = pos;
            }

            curr_scene = scene;
        }

        public override void Dispose()
        {
            GameShared.EventBus?.Clear();

            base.Dispose();
        }

        void IEventHandler<SaveGameEvent>.Handle(SaveGameEvent e)
        {
            SaveData sa;
            sa.pos = e.pos;
            sa.scene_id = curr_scene.SceneID;

            SaveHeaderData header;

            // 自动补齐基础信息
            header.IsValid = true;
            header.SlotIndex = e.index;

            //test
            {
                header.LocationName = "";
                header.TeamLevel = 0;
                header.ActiveMembers = CharaCode.Xiahouyi;
            }

            // 如果保存前未填充时间，可在此自动填充当前时间：
            var now = DateTime.Now;
            header.Year = now.Year % 100;
            header.Month = now.Month;
            header.Day = now.Day;
            header.Hour = now.Hour;
            header.Minute = now.Minute;

            sa.Header = header;

            SaveDataHandler.Instance.Save(sa, e.index);
        }

        void IEventHandler<LoadGameData>.Handle(LoadGameData e)
        {

            Publish(new CloseMainMenuEvent());

            var sd = SaveDataHandler.Instance.Get(e.index);

            if (sd.Header.IsValid)
            {
                Teleport(sd.scene_id, sd.pos);
            }
        }


        public void Handle(GameEvent e)
        {
            if (e.type == GEType.PlotEvent)
            {
                if (Enum.TryParse<PlotEvent>(e.code, out var r))
                {
                    SetPlotEvent(r, (byte)Math.Clamp(GetPlotEvent(r) + 1, 0, 255));
                }
            }
            else if (e.type == GEType.GetItem)
            {
                var item = ItemSystem.Instance.GetItem(e.code);

                if (item != null)
                {
                    GameCore.Instance.Bag.Add(item.Id);
                }
            }
            else if (e.type == GEType.GetMoney)
            {
                if (int.TryParse(e.code, out var v))
                {
                    GameCore.Instance.Money = (uint)Math.Clamp(GameCore.Instance.Money + v, 0, uint.MaxValue);
                }
            }
            else if (e.type == GEType.TP)
            {
                var scene = ResourceManager.Instance.Load<Scene>(e.code);

                if (scene != null)
                {
                    EM.TryParse(e.expara0, out var pos);
                    GameCore.Instance.Teleport(scene.SceneID, pos);
                }
            }
            else if (e.type == GEType.Battle)
            {
                const string url = $"{CONS.ResDir}/Scenes/Battle.res";

                var s = ResourceManager.Instance.Load(url);
                var battle_scene = Scene.GetScene(s.ResID);
                battle_scene.Active();

                var playerField = new BattleField();
                var enemyField = new BattleField();

                for (int i = 0; i < slots.Length && i < BattleField.MAX_SLOTS; i++)
                {
                    if (slots[i] != CharaCode.None)
                    {
                        var unit = new PlayerBattleUnit(slots[i], characters[slots[i]], slots[i].ToString());
                        playerField.PlaceUnit(unit, i);
                    }
                }

                // ---------- 放置敌方单位 ----------
                var eConfigs = SpecialBattle(e.code);
                foreach (var (code, startSlot) in eConfigs)
                {
                    if (EnemyDatabase.Database.TryGetValue(code, out var config))
                    {
                        var enemy = config.CreateBattleUnit();
                        enemyField.PlaceUnit(enemy, startSlot);
                    }
                }

                BattleManager.Instance.StartBattle(battle_scene, playerField, enemyField);
            }
        }

        static (string code, int slot)[] SpecialBattle(string battle_code)
        {
            if (battle_code == "mp2503a_xiezi")
            {
                return [(UnitCode.Juxie, 1)];
            }
            else
            {
                throw new NotImplementedException();
            }
        }

    }
}
