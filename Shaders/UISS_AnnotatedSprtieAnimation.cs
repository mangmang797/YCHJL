using LazyCat.Base;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{

    [GLSLGen]
    public partial class UISS_AnnotatedSprtieAnimation: UIShaderScript
    {
        [varying] public float LAYER; // 传递当前帧对应的纹理数组层级（< 0 表示缺省特殊帧）

        [global, ssbo] public ASIIA[] SPRITE_INFOS;

        [global, ssbo] public ASAF[] ANIMATION_FRAMES;

        [uniform, af] public sampler2DArray ALBEDO_TEX;

        [ssbo] public IASA CURR_ANIMATION;

        [ubo] public float SCALE = 1;

        protected override void vert_main(out vec4 gl_Position)
        {
            ASAF ai = GetCurrentAnimationInfo();

            ASIIA sprite = SPRITE_INFOS[ai.sprite_index];

            vec2 vuv = _V_UV;

            vec3 tex_size = vec3(textureSize(ALBEDO_TEX,0));

            UIEXData ed = UI_EXDATA[gl_InstanceID];

            vec2 final_size = sprite.size * tex_size.xy;

            //忽略ui的尺寸, 自适应为sprite的大小
            final_size /= ed.box_size;

            final_size *= SCALE;

            vec3 local_pos = vec3(vuv * final_size, _V_VERTEX.z);

            // 1. 图集采样 UV：Y 轴自顶向下映射
            UV = vec2(
                  sprite.off_set.x + vuv.x * sprite.size.x,
                sprite.off_set.y+ sprite.size.y * vuv.y
            );

            LAYER = @float(sprite.layer);

            mat4 m4 = MODEL_MATRIX[gl_InstanceID];

            gl_Position = UI_BASIC.pv_matrix * m4 * vec4(local_pos, 1.0f);
        }

        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            if (LAYER < 0.0f)
            {
                FRAG_COLOR = vec4(1.0f, 0.0f, 1.0f, 1.0f);

                return;
            }

            FRAG_COLOR = texture(ALBEDO_TEX, vec3(UV, LAYER));
        }


        [shaderfunction]
        public ASAF GetCurrentAnimationInfo()
        {
            int total_frames = CURR_ANIMATION.frame_count;
            if (total_frames <= 0) total_frames = 1;

            // 计算从动作开始到现在的经过时间（防止负时间）

            float start_time = CURR_ANIMATION.wrap_mode == 1 ? CURR_ANIMATION.start_time : 0;

            float elapsed_time = max(0.0f, UI_BASIC.time - start_time);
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


    }
}
