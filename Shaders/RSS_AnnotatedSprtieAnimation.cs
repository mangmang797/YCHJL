using LazyCat.Base;
using LazyCat.Core.Graphic.Shader.RSS;
using LazyCat.Graphic;
using System.Text.Json.Serialization;

namespace ExampleYCHJL
{

    public struct DissolveData
    {

        /// <summary>
        /// 溶解边缘颜色（燃烧色）
        /// </summary>
        [ColorEP]
        public vec4 DissolveEdgeColor;

        /// <summary>
        /// 溶解总时长（秒）
        /// </summary>
        [EP]
        public float DissolveDuration;

        /// <summary>
        /// 溶解边缘宽度（越大边缘越宽）
        /// </summary>
        [EP]
        public float DissolveEdgeWidth;

        /// <summary>
        /// 溶解边缘发光强度
        /// </summary>
        [EP]
        public float DissolveEdgeIntensity;

        /// <summary>
        /// 噪声缩放（控制溶解纹理大小）
        /// </summary>
        [EP]
        public float DissolveNoiseScale;

        public static DissolveData GetDefault()
        {
            return new DissolveData
            {
                DissolveDuration = 1,
                DissolveEdgeWidth = 0.1f,
                DissolveEdgeColor = new vec4(1.0f, 0.45f, 0.1f, 1.0f),
                DissolveEdgeIntensity = 3,
                DissolveNoiseScale = 100,
            };
        }
    }


    public struct FlipData
    {
        [EP]
        public int x;

        [EP]
        public int y;
    }

    public struct PBREXData
    {
        [ColorEP]
        public vec4 EMISSIVE_COLOR;

        [EP]
        public float EMISSIVE_INTENSITY;

        [RangeEP]
        public float ROUGHNESS_COEFFICIENT;

        [RangeEP]
        public float AO;

        [JsonIgnore]
        public float _0;

        public static PBREXData GetDefault()
        {
            return new PBREXData
            {
                ROUGHNESS_COEFFICIENT = 1,
                AO = 0.9f,
                EMISSIVE_INTENSITY = 0,
                EMISSIVE_COLOR = new vec4(1)
            };
        }
    }

    [GLSLGen]
    public partial class RSS_AnnotatedSprtieAnimation : LitShaderBase
    {
        [vao(0)] public vec3 _V_VERTEX;
        [vao(1)] public vec2 _V_UV;
        [vao(3)] public vec3 _V_NORMAL;

        [varying] public vec3 NORMAL;
        [varying] public vec2 UV;
        [varying] public float LAYER; // 传递当前帧对应的纹理数组层级（< 0 表示缺省特殊帧）
        [varying] public vec3 WORLD_POS;
        [varying] public vec4 CURR_POS;
        [varying] public vec4 LAST_POS;

        // ★ 溶解进度（由顶点着色器计算后传给片段）
        [varying] public float DISSOLVE;

        [global, ssbo] public ASIIA[] SPRITE_INFOS;
        [global, ssbo] public ASAF[] ANIMATION_FRAMES;

        [HideEP]
        [instance, ssbo] public IASA CURR_ANIMATION;

        [uniform, af] public sampler2DArray ALBEDO_TEX;

        [ubo] public float APLHA_CUTOUT = 0.9f;

        [ubo] public float SCALE = 10;

        /// <summary>
        /// 是否启用光照
        /// </summary>
        [ubo] public int Light = 1;

        [ubo] public int BillBoard = 0;

        [SimpleStructEP]

        [ubo] public PBREXData PBREX_DATA = PBREXData.GetDefault();


        [SimpleStructEP]
        [instance, ssbo] public FlipData FLIP;

        // ====================== 溶解相关参数 ======================
        /// <summary>
        /// 溶解开始时间（世界时间）。<= 0 表示未开始溶解
        /// C# 端只需要在死亡时写一次这个值即可
        /// </summary>
        [instance, ssbo] public float DissolveStartTime;

        [SimpleStructEP]
        [ubo] public DissolveData DISSOLVE_DATA = DissolveData.GetDefault();

        // ========================================================

        protected override void vert_main(out vec4 gl_Position)
        {
            ASAF ai = GetCurrentAnimationInfo();
            ASIIA sprite = SPRITE_INFOS[ai.sprite_index];

            vec2 vuv = _V_UV;

            LAYER = @float(sprite.layer);

            // 几何顶点：_V_UV (0,0)为脚底，(0.5, 0.0) 对齐原点 (0,0)
            vec3 local_pos = vec3((vuv - ai.origin) * sprite.size * SCALE, _V_VERTEX.z);

            vec2 sample_uv = vuv;
            if (FLIP.x == 1) sample_uv.x = 1.0f - sample_uv.x;
            if (FLIP.y == 1) sample_uv.y = 1.0f - sample_uv.y;

            UV = vec2(
                sprite.off_set.x + sample_uv.x * sprite.size.x,
                sprite.off_set.y + sprite.size.y * (1.0f - sample_uv.y)
            );

            // ★ 自动计算溶解进度（只需要写一次 DissolveStartTime）
            float dissolveProgress = 0.0f;
            if (DissolveStartTime > 0.0f)
            {
                float elapsed = max(0.0f, BASIC.time - DissolveStartTime);
                dissolveProgress = clamp(elapsed / max(0.001f, DISSOLVE_DATA.DissolveDuration), 0.0f, 1.0f);
            }
            DISSOLVE = dissolveProgress;

            mat4 m4 = MODEL_MATRIX[gl_InstanceID];

            if (BillBoard == 1)
            {
                Billboard(local_pos, m4, BASIC.camera_v_matrix, out WORLD_POS, out NORMAL);
            }
            else if (BillBoard == 2)
            {
                BillboardYAxis(local_pos, m4, BASIC.camera_pos, out WORLD_POS, out NORMAL);
            }
            else
            {
                NORMAL = normalize((m4 * vec4(_V_NORMAL, 0.0f)).xyz);
                WORLD_POS = (m4 * vec4(local_pos, 1.0f)).xyz;
            }

            MotionPos(ref LAST_POS, ref CURR_POS, local_pos, gl_InstanceID);
            gl_Position = BASIC.pv_matrix * vec4(WORLD_POS, 1.0f);
        }



        [shaderfunction]
        protected float ValueNoise(vec2 p)
        {
            vec2 i = floor(p);
            vec2 f = fract(p);
            f = f * f * (3.0f - 2.0f * f);          // smoothstep

            float a = Hash21(i);
            float b = Hash21(i + vec2(1.0f, 0.0f));
            float c = Hash21(i + vec2(0.0f, 1.0f));
            float d = Hash21(i + vec2(1.0f, 1.0f));

            return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
        }

        /// <summary>
        /// 返回溶解噪声值 [0,1]
        /// </summary>
        [shaderfunction]
        protected float GetDissolveNoise(vec2 uv)
        {
            return ValueNoise(uv * DISSOLVE_DATA.DissolveNoiseScale);
        }
        // -----------------------------------------------------------

        protected override void frag_zprepass(out vec4 G_NORMAL, out vec4 RENDER_ID)
        {
            // 如果不是特殊值并且非不透明，才进行贴图透明度裁剪
            if (MODE != OPAQUE)
            {
                if (LAYER >= 0.0f)
                {
                    vec4 base_color = texture(ALBEDO_TEX, vec3(UV, LAYER));
                    if (base_color.a < APLHA_CUTOUT) discard();
                }
            }

            // ★ 溶解裁剪（ZPrepass 也要裁，否则深度错误）
            if (DISSOLVE > 0.001f)
            {
                float noise = GetDissolveNoise(UV);
                if (noise < DISSOLVE)
                    discard();
            }

            G_NORMAL = GetNormal();
            RENDER_ID = PickRenderID();
        }

        [shaderfunction]
        public ASAF GetCurrentAnimationInfo()
        {
            int total_frames = CURR_ANIMATION.frame_count;
            if (total_frames <= 0) total_frames = 1;

            // 计算从动作开始到现在的经过时间（防止负时间）
            float start_time = CURR_ANIMATION.wrap_mode == 1 ? CURR_ANIMATION.start_time : 0;

            float elapsed_time = max(0.0f, BASIC.time - start_time);
            int current_frame = @int(elapsed_time * CURR_ANIMATION.fps);

            int frame_index = 0;

            // 0 = Loop, 1 = HoldLastFrame (尾帧维持)
            if (CURR_ANIMATION.wrap_mode == 1)
            {
                // 尾帧维持：帧号最多停在 total_frames - 1
                frame_index = clamp(current_frame, 0, total_frames - 1);
            }
            else
            {
                // 循环播放
                frame_index = current_frame % total_frames;
                if (frame_index < 0)
                {
                    frame_index += total_frames;
                }
            }

            int final_index = CURR_ANIMATION.begin + frame_index;
            if (final_index < 0) final_index = 0; // 安全兜底

            return ANIMATION_FRAMES[final_index];
        }

        [shaderfunction]
        protected override vec4 GetNormal()
        {
            return ComputeGNormal(NORMAL);
        }

        protected override void frag_shadowpass()
        {
            // 特殊值不执行 discard，保留完整阴影投影
            if (LAYER < 0.0f) return;

            if (MODE == CUTOUT)
            {
                vec4 base_color = texture(ALBEDO_TEX, vec3(UV, LAYER));
                if (base_color.a < APLHA_CUTOUT) discard();
            }

            if (MODE == TRAN)
            {
                vec4 base_color = texture(ALBEDO_TEX, vec3(UV, LAYER));
                float threshold = InterleavedGradientNoise(gl_FragCoord.xy * 2);
                if (base_color.a < threshold) discard();
            }

            // ★ 阴影也要溶解
            if (DISSOLVE > 0.001f)
            {
                float noise = GetDissolveNoise(UV);
                if (noise < DISSOLVE)
                    discard();
            }
        }

        [shaderfunction]
        protected override vec4 FragColor(FragData fragData)
        {
            // 检测到 0 号特殊值（LAYER < 0）：直接输出显眼的品红（Magenta）丢失提示色
            if (LAYER < 0.0f)
            {
                return vec4(1.0f, 0.0f, 1.0f, 1.0f);
            }

            vec4 base_color = texture(ALBEDO_TEX, vec3(UV, LAYER));

            if (MODE == CUTOUT)
            {
                if (base_color.a < APLHA_CUTOUT) discard();
            }

            // ====================== 溶解核心逻辑 ======================
            float edgeFactor = 0.0f;
            if (DISSOLVE > 0.001f)
            {
                float noise = GetDissolveNoise(UV);

                // 完全溶解的部分直接丢弃
                if (noise < DISSOLVE)
                    discard();

                // 计算边缘强度（噪声刚好在溶解阈值附近时发光）
                float edge = smoothstep(DISSOLVE, DISSOLVE + DISSOLVE_DATA.DissolveEdgeWidth, noise);
                edgeFactor = 1.0f - edge;          // 越靠近溶解边界，edgeFactor 越大
            }
            // ========================================================

            if (Light == 0)
            {
                // 无光照时也要加边缘色
                vec3 finalRgb = mix(base_color.rgb, DISSOLVE_DATA.DissolveEdgeColor.rgb, edgeFactor);
                return vec4(finalRgb, base_color.a);
            }

            vec3 albedo = base_color.rgb;

            // 材质参数设置
            float roughness = PBREX_DATA.ROUGHNESS_COEFFICIENT;
            float metallic = 0;
            float ao = PBREX_DATA.AO;

            vec3 N = normalize(NORMAL);
            if (!fragData.FrontFacing)
            {
                N = -N;
            }

            // 原有自发光 + 溶解边缘发光
            vec3 emission = PBREX_DATA.EMISSIVE_COLOR.rgb * PBREX_DATA.EMISSIVE_INTENSITY;
            emission += DISSOLVE_DATA.DissolveEdgeColor.rgb * edgeFactor * DISSOLVE_DATA.DissolveEdgeIntensity;

            // 调用基类统一的 PBR 光照与阴影计算
            vec3 pbrColor = PBR(WORLD_POS, BASIC.camera_pos, N, albedo, roughness, metallic, ao, emission);

            return vec4(pbrColor, base_color.a);
        }

        [shaderfunction]
        protected override vec4 GetMotion()
        {
            return ComputeMotion(CURR_POS, LAST_POS);
        }

        [shaderfunction]
        protected override float GetRoughness()
        {
            return PBREX_DATA.ROUGHNESS_COEFFICIENT;
        }
    }
}