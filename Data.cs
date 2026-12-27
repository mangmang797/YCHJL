using ExampleYCHJL.Battle;
using ExampleYCHJL.Compontents;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace ExampleYCHJL
{

    public enum GEType
    {
        Dialogue,
        Save,
        GetItem,
        PlotEvent,
        GetMoney,
        TP,
        Battle,
    }

    public struct GameEvent : IEvent
    {
        public GEType type;

        public LCID scene_id;

        public string code;

        public LCID sender;

        public string expara0;

        public GameEvent()
        {
            this.type = 0;
            this.code = null;
            this.sender = LCID.Zero;
            this.scene_id = LCID.Zero;
        }

        public GameEvent(Interactive interactive)
        {
            this.type = interactive.EventType;
            this.code = interactive.EventCode;
            this.sender = interactive.ObjectID;
            this.scene_id = interactive.Node.SceneID;
        }
    }

    /// <summary>
    /// AnnotatedSprtieInfoInAtlas
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ASIIA
    {
        public vec2 off_set;
        public vec2 size;

        public int layer;

        [JsonIgnore]
        public int _0;
    }




    /// <summary>
    /// AnnotatedSprtieAnimationFrame
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ASAF
    {
        public vec2 origin;

        public int sprite_index;

        [JsonIgnore]
        public int _0;
    }

    public enum AnimWrapMode : int
    {
        Loop = 0,       // 循环播放（如待机、走、跑）
        HoldLastFrame = 1 // 播放一次并维持在最后一帧（如受击、倒地、普通攻击）
    }


    /// <summary>
    /// IndexedAnnotatedSprtieAnimation
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct IASA
    {
        public int begin;

        public int frame_count;

        public float fps;

        public float start_time;

        public int wrap_mode;     // 0: Loop, 1: HoldLastFrame
    }



    /// <summary>
    /// AnnotatedSprtieAnimation
    /// </summary>
    public struct ASA
    {
        public string atlas_name;

        public string anim_name;

        public float fps;

        public int wrap_mode;     // 0: Loop, 1: HoldLastFrame

        public string[] sprite_name;

        public vec2[] origin;
    }

    /// <summary>
    /// AnnotatedSprtieDescribe
    /// </summary>
    public struct ASD
    {
        public string name;

        public int index;

        public ASIIA sprtie;
    }

    /// <summary>
    /// AnnotatedSprtieAtlasInfo
    /// </summary>
    public struct ASAI
    {
        public string atlas_name;

        public ASD[] dess;
    }

    internal struct ReloadAnimtionEvent : IEvent
    {

    }

    public enum MainMenuState
    {
        Close,
        Open
    }



    public enum MainMenuOption
    {
        Zhuangtai = 0,
        Juexue = 1,
        Fabao = 2,
        Jisheng = 3,
        Wunei = 4,
        Zhenxing = 5,
        Tianshu = 6,
        Jineng = 7
    }

    [Flags]
    public enum CharaCode : uint
    {
        None = 0,
        Xiahouyi = 1 << 0, // 夏侯仪 (1)
        Bingli = 1 << 1, // 冰璃   (2)
        Fenglingsheng = 1 << 2, // 封铃笙 (4)
        Murongxuanji = 1 << 3, // 慕容璇玑 (8)
        Gulunde = 1 << 4, // 古伦德 (16) 
        Geyunyi = 1 << 5,
        Huoyong = 1 << 6,

        // --- 常用预设组合掩码 (CSV中可直接填这些名字) ---
        Male = Xiahouyi | Gulunde | Huoyong,                      // 男性
        Female = Bingli | Fenglingsheng | Murongxuanji | Geyunyi,   // 女性
        All = uint.MaxValue
    }

    /// <summary>
    /// 可消耗/具备上限的资源属性（如：命、气、历练）
    /// </summary>
    public class ClampedStat
    {
        public float Current;
        public float Max;

        /// <summary>
        /// 获取当前百分比（0.0f - 1.0f），方便驱动 UI 进度条
        /// </summary>
        public float Rate => Max > 0 ? (float)Current / Max : 0f;

        public ClampedStat(int current, int max)
        {
            Max = Math.Max(1, max);
            SetCurrent(current);
        }

        public void SetCurrent(float value)
        {
            Current = Math.Clamp(value, 0, Max);
        }

        public void Modify(float delta) => SetCurrent(Current + delta);

        public void Fill() => SetCurrent(Max);

        public static ClampedStat Default() => new ClampedStat(10, 10);
    }

    /// <summary>
    /// 五维独立基础属性（包含基础值、装备/Buff附加值）
    /// </summary>
    public class CoreStat
    {
        public float BaseValue;
        public float ExtraValue; // 装备、五内化神、阵型等加成

        /// <summary>
        /// 最终有效值
        /// </summary>
        public float Total => Math.Max(0, BaseValue + ExtraValue);

        public CoreStat(float baseVal = 50)
        {
            BaseValue = baseVal;
            ExtraValue = 0;
        }
    }


    public record struct ItemID : IEquatable<ItemID>
    {
        public int Value;
        public static readonly ItemID Null = new(0);

        public ItemID() => Value = 0;
        public ItemID(int value) => Value = value;

        public readonly bool IsNull => Value == 0;

        public readonly override string ToString() => Value.ToString();
    }


    public enum FabaoCategory
    {
        Zanzhi,  // 暂置
        Zalei,   // 杂类
        Shiwu,   // 饰物
        Hujia,   // 护甲
        Bingren, // 兵刃
        Yongqi   // 用器
    }


    public class Item
    {

        public ItemID Id;

        public string Name;

        public FabaoCategory Type;

        public string Description;

        public string IconId;
        public string VisualId;


        public ItemCategory Category;
    }

    public enum ItemEffectCode
    { 
       
    }

    public enum ItemCategory
    {
        Unknown,
        Equip,
        Consumable,
        Quest,
        Misc,
    }

    public class ConsumableItem: Item
    {
        public ItemEffectCode Code;

        public float value;    
    }

    public class Equipment: Item
    {
        public EquipSlot SlotType;

        // 诸能4项
        public float Attack;
        public float Defense;
        public float HitRate;
        public float Evasion;

        public byte MinLevel;

        public CharaCode UsableMask; // 位掩码


        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool CanEquip(CharaCode chara, byte level)
        {
            return level >= MinLevel && (UsableMask & chara) != 0;
        }
    }


    public class CharacterAttributes
    {


        #region 1. 等级与历练

        public const byte MAX_LEVEL = 99;

        /// <summary>
        /// 位阶 (Level)
        /// </summary>
        public byte Level = 1;

        /// <summary>
        /// 历练 (经验值)
        /// </summary>
        public ClampedStat Exp = ClampedStat.Default();


        public bool InTeam;

        #endregion

        #region 2. 状态值 (命、气)
        /// <summary>
        /// 命 (HP)
        /// </summary>
        public ClampedStat HP = ClampedStat.Default();

        /// <summary>
        /// 气 (MP / 内力)
        /// </summary>
        public ClampedStat MP = ClampedStat.Default();
        #endregion

        #region 3. 五维核心属性 (下方五根能量条)
        /// <summary>
        /// 膂力 (物攻)
        /// </summary>
        public CoreStat Strength = new();

        /// <summary>
        /// 雳力 (术法威力/内劲)
        /// </summary>
        public CoreStat Power = new();

        /// <summary>
        /// 体魄 (防御与体格)
        /// </summary>
        public CoreStat Physique = new();

        /// <summary>
        /// 迅捷 (身手与行动力)
        /// </summary>
        public CoreStat Agility = new();

        /// <summary>
        /// 机运 (暴击与运气)
        /// </summary>
        public CoreStat Luck = new();

        public ushort Yunhun=20;

        #endregion

        /// <summary>
        /// 焚火抗性 (火系)
        /// </summary>
        public CoreStat Fenghuo = new(50);

        /// <summary>
        /// 冰凛抗性 (冰系)
        /// </summary>
        public CoreStat Binglin = new(50);

        /// <summary>
        /// 雷荧抗性 (雷系)
        /// </summary>
        public CoreStat Leiying = new(50);

        /// <summary>
        /// 晔光抗性 (光/神圣)
        /// </summary>
        public CoreStat Yeguang = new(50);

        /// <summary>
        /// 魔厉抗性 (暗/妖魔)
        /// </summary>
        public CoreStat Moli = new(50);

        /// <summary>
        /// 化相抗性 (肉体状态异变：石化、麻痹、封禁等)
        /// </summary>
        public CoreStat Huaxiang = new(50);

        /// <summary>
        /// 析魂抗性 (神魂/精神异变：眩晕、混乱、失心、死生等)
        /// </summary>
        public CoreStat Xihun = new(50);

        /// <summary>
        /// 外法抗性 (附着/外咒异变：剧毒、封咒、迟缓等)
        /// </summary>
        public CoreStat Waifa = new(50);

        // 英文别名支持（方便需要英文代码调用的模块）
        public CoreStat Fire => Fenghuo;
        public CoreStat Ice => Binglin;
        public CoreStat Thunder => Leiying;
        public CoreStat Light => Yeguang;
        public CoreStat Dark => Moli;
        public CoreStat Morph => Huaxiang;
        public CoreStat Soul => Xihun;
        public CoreStat External => Waifa;

        /// <summary>
        /// skill code
        /// </summary>
        public List<string> Skills = [];

        public ItemID Weapon = ItemID.Null;


        /// <summary>
        /// 护甲 (防具)
        /// </summary>
        public ItemID Armor = ItemID.Null;

        /// <summary>
        /// 饰物 (佩饰/法宝)
        /// </summary>
        public ItemID Accessory = ItemID.Null;


        #region 5. 诸能 (战斗衍生属性)

        // 注：诸能一般支持“五维/装备计算值” + “战斗临时增减益(Buff)”
        // 如果需要简单数值也可以直接用 float，这里推荐使用与五维一致的 CoreStat 方便扩展

        /// <summary>
        /// 诸能 - 攻击 (受膂力与兵刃直接加成)
        /// </summary>
        public CoreStat Attack = new(0);

        /// <summary>
        /// 诸能 - 护御 (受体魄与护甲直接加成)
        /// </summary>
        public CoreStat Defense = new(0);

        /// <summary>
        /// 诸能 - 命中 (受迅捷、机运与兵刃加成)
        /// </summary>
        public CoreStat HitRate = new(0);

        /// <summary>
        /// 诸能 - 闪避 (受迅捷、机运与身法加成)
        /// </summary>
        public CoreStat Evasion = new(0);

        #endregion
    }

    internal struct CloseMainMenuEvent : IEvent
    {
        public LCID scene_id;
    }

    public interface IBattleSlot
    {
        int Slot { get; }

        BattleFaction Faction { get; }
    }


    internal struct SwitchOptionMenuEvent : IEvent
    {
        public LCID scene_id;

        public MainMenuOption option;
    }


    internal struct SwitchAnimationEvent : IEvent
    {
        public LCID scene_id;

        public MainMenuOption option;

        /// <summary>
        /// 0 en 1 out
        /// </summary>
        public byte mode;
    }


    internal struct MenuVisualEvent : IEvent
    {
        public CharaCode code;

        public bool show;

        public LCID scene_id;
    }

    public struct InputSetting
    {
        public Key OpenManuMenu;

        public static readonly InputSetting Default = new InputSetting
        {
            OpenManuMenu = Key.M
        };

    }

    /// <summary>
    /// 装备部位
    /// </summary>
    public enum EquipSlot
    {
        Weapon,     // 兵刃
        Armor,      // 护甲
        Accessory   // 饰物
    }






}
