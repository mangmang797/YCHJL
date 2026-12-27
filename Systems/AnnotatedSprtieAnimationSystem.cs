using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.GlobalSystem;
using LazyCat.Graphic;
using System.Globalization;

namespace ExampleYCHJL
{
    [ManagedSystem(work = RunningMode.All)]
    internal class AnnotatedSprtieAnimationSystem : BasicSystem
    {
        public static AnnotatedSprtieAnimationSystem Instance { get; } = new AnnotatedSprtieAnimationSystem();

        readonly Dictionary<string, Dictionary<string, IASA>> datas = [];

        public override void Update()
        {
    
        }

        protected override void OnLoaded()
        {
            ReloadData();

            
        }

        public bool Exist(string AtlasName, string AnimationName)
        {
            if (!string.IsNullOrEmpty(AtlasName) && !string.IsNullOrEmpty(AnimationName))
            {
                if (datas.TryGetValue(AtlasName, out var d))
                {
                    if (d.TryGetValue(AnimationName, out var a))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public IASA Get(string AtlasName, string AnimationName)
        {
            ReloadData();

            if (!string.IsNullOrEmpty(AtlasName) && !string.IsNullOrEmpty(AnimationName))
            {
                if (datas.TryGetValue(AtlasName, out var d))
                {
                    if (d.TryGetValue(AnimationName, out var a))
                    {
                        return a;
                    }
                }
            }

            ILogger.GlobalLogger.Warning($"{AtlasName} {AnimationName} not exist");

            // 找不到动画时，默认返回 0 号特殊动画（第 0 帧，长度 1）
            return new IASA { begin = 0, frame_count = 1, fps = 1f };
        }

        bool ini = false;

       internal void ReloadData(bool force=false)
        {
            if(!force)
            {
                if (ini) return;
                ini = true;
            }
    
            var setJsons = ReadAnnotatedSprtieSets();
            var aniFiles = ReadAnimations();

            datas.Clear();

            List<ASAF> ANIMATION_FRAMES = [];
            List<ASIIA> SPRITE_INFOS = [];

            // -------------------------------------------------------------
            // 0 号位保留为特殊 Fallback 数据
            // -------------------------------------------------------------
            SPRITE_INFOS.Add(new ASIIA
            {
                off_set = new vec2(0f, 0f),
                size = new vec2(1f, 1f),
                layer = -1, // 特殊标记：layer = -1 表示材质缺失/无效
                _0 = 0
            });

            ANIMATION_FRAMES.Add(new ASAF
            {
                origin = new vec2(0.5f, 0.5f), // 默认居中锚点
                sprite_index = 0,               // 指向 0 号特殊 Sprite
                _0 = 0
            });

            Dictionary<(string atlas, string sprite), int> spriteIndexMap = new();

            // 1. 解析所有图集 JSON 并填充 SPRITE_INFOS（从索引 1 开始追加）
            foreach (var json in setJsons)
            {
                if (string.IsNullOrWhiteSpace(json)) continue;

                ASAI set = Json2SprtieSet(json);
                if (set.dess == null) continue;

                foreach (var desc in set.dess)
                {
                    int globalIndex = SPRITE_INFOS.Count;
                    SPRITE_INFOS.Add(desc.sprtie);

                    var key = (set.atlas_name, desc.name);
                    if (!spriteIndexMap.ContainsKey(key))
                    {
                        spriteIndexMap.Add(key, globalIndex);
                    }
                }
            }

            // 2. 解析所有动画 CSV 并填充 ANIMATION_FRAMES 与 datas
            foreach (var csv in aniFiles)
            {
                if (string.IsNullOrWhiteSpace(csv)) continue;

                ASA seq = CSV2AnimationSeq(csv);
                if (seq.sprite_name == null || seq.sprite_name.Length == 0) continue;

                int beginIndex = ANIMATION_FRAMES.Count;
                int frameCount = seq.sprite_name.Length;

                var animName = seq.anim_name;

                for (int i = 0; i < frameCount; i++)
                {
                    string sName = seq.sprite_name[i];
                    vec2 origin = (seq.origin != null && i < seq.origin.Length) ? seq.origin[i] : new vec2(0.5f, 0.0f);

                    // 找不到 Sprite 时，自动 fallback 到 0 号特殊 Sprite
                    int spriteIndex = 0;
                    if (!spriteIndexMap.TryGetValue((seq.atlas_name, sName), out spriteIndex))
                    {
                        ILogger.GlobalLogger.Warning($"Sprite '{sName}' not found in atlas '{seq.atlas_name}' for animation '{animName}'");
                        spriteIndex = 0;
                    }

                    ANIMATION_FRAMES.Add(new ASAF
                    {
                        origin = origin,
                        sprite_index = spriteIndex,
                        _0 = 0
                    });
                }

                IASA animData = new IASA
                {
                    begin = beginIndex,
                    frame_count = frameCount,
                    fps = seq.fps > 0 ? seq.fps : 12f,
                    wrap_mode = seq.wrap_mode
                };

                if (!datas.TryGetValue(seq.atlas_name, out var animMap))
                {
                    animMap = new Dictionary<string, IASA>();
                    datas[seq.atlas_name] = animMap;
                }

                animMap[animName] = animData;
            }

            // 3. 上传数据到 GPU 全局 Storage Buffer

            if(Material.ExistGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.ANIMATION_FRAMES))==false)
            {
                Material.NewGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.ANIMATION_FRAMES), BufferType.SSBO, ANIMATION_FRAMES.ToArray());
            }
            Material.SetGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.ANIMATION_FRAMES), ANIMATION_FRAMES.AsSpan());

            if (Material.ExistGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.SPRITE_INFOS)) == false)
            {
                Material.NewGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.SPRITE_INFOS), BufferType.SSBO, SPRITE_INFOS.ToArray());
            }
            Material.SetGlobalPara(nameof(RSS_AnnotatedSprtieAnimation.SPRITE_INFOS), SPRITE_INFOS.AsSpan());


            ILogger.GlobalLogger.Info("reload suceess");
        }


        static ASAI Json2SprtieSet(string json)
        {
            return CEM.DeSerialize<ASAI>(json);
        }

        static ASA CSV2AnimationSeq(string csv)
        {
            ASA seq = default;

            var lines = csv.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0) return seq;

            // 第一行格式: atlas_name,anim_name,fps
            var header = lines[0].Split(',');
            if (header.Length >= 1) seq.atlas_name = header[0].Trim();
            if (header.Length >= 2) seq.anim_name = header[1].Trim();
            if (header.Length >= 3 && float.TryParse(header[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float fps))
            {
                seq.fps = fps;
            }
            else
            {
                seq.fps = 12f;
            }

            if (header.Length >= 4)
            {
                string modeStr = header[3].Trim().ToLower();
                if (modeStr is "hold" or "clamp" or "once" or "1")
                {
                    seq.wrap_mode = 1;
                }
            }

            List<string> spriteNames = new();
            List<vec2> origins = new();

            // 后面每行格式: sprite_name,origin.x,origin.y
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                var parts = line.Split(',');
                if (parts.Length < 1) continue;

                string spriteName = parts[0].Trim();
                float ox = 0.5f, oy = 0.0f;

                if (parts.Length >= 2 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedOx))
                {
                    ox = parsedOx;
                }

                if (parts.Length >= 3 && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedOy))
                {
                    oy = parsedOy;
                }

                spriteNames.Add(spriteName);
                origins.Add(new vec2(ox, oy));
            }

            seq.sprite_name = spriteNames.ToArray();
            seq.origin = origins.ToArray();

            return seq;
        }

        static IEnumerable<string> ReadAnnotatedSprtieSets()
        {
            foreach (var f in IRIOHandler.Instance.GetFiles($"{CONS.RawFileDir}/altas"))
            {
                if (f.EndsWith(".json"))
                {
                    yield return ResourceManager.LoadRowFile(f).AsUTF8String();
                }
            }
        }

        static IEnumerable<string> ReadAnimations()
        {
            foreach (var f in IRIOHandler.Instance.GetFiles($"{CONS.RawFileDir}/anim"))
            {
                if (f.EndsWith(".csv"))
                {
                    yield return ResourceManager.LoadRowFile(f).AsUTF8String();
                }
            }
        }
    }

}
