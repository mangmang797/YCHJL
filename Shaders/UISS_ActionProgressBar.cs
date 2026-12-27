using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Graphic;

namespace ExampleYCHJL.Shaders
{
    [GLSLGen]
    public partial class UISS_ActionProgressBar : UIShaderScript
    {
        [ColorEP]
        [ubo] public vec4 WINDUP_COLOR = vec4(1.0f, 0.65f, 0.1f, 1.0f);   // 前摇颜色（如橙黄色，位于右侧）

        [ColorEP]
        [ubo] public vec4 RECOVERY_COLOR = vec4(0.2f, 0.6f, 1.0f, 1.0f); // 后摇颜色（如天蓝色，位于左侧）

        [ColorEP]
        [ubo] public vec4 EMPTY_COLOR = vec4(0.1f, 0.1f, 0.1f, 0.5f);     // 已走过/底色（暗底或透明）

        [ColorEP]
        [ubo] public vec4 DIVIDER_COLOR = vec4(1.0f, 1.0f, 1.0f, 0.9f);  // 分界线颜色

        [RangeEP(0.01f, 0.1f)]
        [ubo] public float DIVIDER_WIDTH = 0.02f;                        // 分界线宽度（UV空间，可微调）

        [ColorEP]
        [ubo] public vec4 CURSOR_COLOR = vec4(1.0f, 1.0f, 1.0f, 1.0f);   // 进度游标/指针高光颜色

        [RangeEP]
        [ubo] public float CURSOR_WIDTH = 0.02f;                         // 游标宽度

        [RangeEP]
        [ubo] public float NOISE_RATE = 0.3f;                                        // 质感噪点强度

        [RangeEP]
        [ssbo, instance] public float PROGRESS = 0.0f;

        [RangeEP]
        [ssbo, instance] public float SPLIT_POINT = 0.5f; // 前后摇分界点：后摇时长 / (前摇时长 + 后摇时长)


        // 比如前摇0.3s、后摇0.3s，左边后摇占0.5，填0.5
        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            // 1. 基础分段颜色判定：
            // 从右向左走：右侧 [SPLIT_POINT, 1.0] 是前摇；左侧 [0.0, SPLIT_POINT] 是后摇
            vec4 base_color = (UV.x > SPLIT_POINT) ? WINDUP_COLOR : RECOVERY_COLOR;

            // 2. 叠加噪点质感（可选，保持整体材质感）
            if (NOISE_RATE > 0.0f)
            {
                vec2 screen_uv = gl_FragCoord.xy / UI_BASIC.view_size;
                vec2 noise_uv = UV + screen_uv + vec2(UI_BASIC.time * 0.5f, 0.0f);
                float noise = PerlinNoise2D(noise_uv);
                base_color.rgb *= (1.0f - NOISE_RATE) + (NOISE_RATE * noise);
            }

            // 3. 从右向左推进判定：
            // 进度 PROGRESS 从 0 -> 1，切线从 1.0 -> 0.0
            float current_cutoff = 1.0f - PROGRESS;

            // 已走过的区域（UV.x > current_cutoff）显示为消耗底色，未走过的显示基础色
            vec4 final_color = (UV.x > current_cutoff) ? EMPTY_COLOR : base_color;

            // 4. 绘制分界细线（在 SPLIT_POINT 处）
            float dist_to_split = abs(UV.x - SPLIT_POINT);
            if (dist_to_split < DIVIDER_WIDTH * 0.5f)
            {
                final_color = DIVIDER_COLOR;
            }

            // 5. 绘制当前进度游标线（增强动作时机的视觉反馈）
            float dist_to_cursor = abs(UV.x - current_cutoff);
            if (PROGRESS > 0.0f && PROGRESS < 1.0f && dist_to_cursor < CURSOR_WIDTH * 0.5f)
            {
                final_color = CURSOR_COLOR;
            }

            FRAG_COLOR = final_color;
        }
    }
}
