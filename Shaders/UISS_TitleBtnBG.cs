using LazyCat.Base;
using LazyCat.Graphic;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Shaders
{
    [GLSLGen]
    public partial class UISS_TitleBtnBG : UIShaderScript
    {
        [ColorEP]
        [ubo] public vec4 BASE_COLOR = vec4(0.85f, 0.45f, 0.1f, 0.85f);    // 呼吸暗部基色（如深暖橙色）

        [ColorEP]
        [ubo] public vec4 GLOW_COLOR = vec4(1.0f, 0.85f, 0.5f, 1.0f);      // 呼吸高光颜色（如亮金/白金色）

        [RangeEP(0.1f, 10.0f)]
        [ubo] public float BREATH_SPEED = 2.5f;                             // 呼吸灯速度频率

        [RangeEP(0.0f, 1.0f)]
        [ubo] public float MIN_WIDTH = 0.65f;                              // 呼吸收缩时的最小宽度比例 (0~1)

        [RangeEP(0.0f, 1.0f)]
        [ubo] public float MAX_WIDTH = 0.95f;                              // 呼吸展开时的最大宽度比例 (0~1)

        [RangeEP(0.01f, 0.5f)]
        [ubo] public float EDGE_FEATHER = 0.25f;                           // 两侧羽化软化过渡范围（对应图片两端淡出感）

        [RangeEP(0.0f, 1.0f)]
        [ubo] public float SELECT_WEIGHT = 1.0f;                // 选中权重（外部支持0~1平滑淡入淡出）

        protected override void frag_main(out vec4 FRAG_COLOR)
        {
            // 1. 计算呼吸灯周期 (0.0 ~ 1.0 的平滑正弦呼吸波)
            float breath = 0.5f + 0.5f * sin(UI_BASIC.time * BREATH_SPEED);
            // 让波形呼吸更有起伏节奏感（柔化峰值）
            breath = smoothstep(0.0f, 1.0f, breath);

            // 2. 动态宽度变化：根据呼吸值在 MIN_WIDTH 与 MAX_WIDTH 之间线性插值
            float current_width = mix(MIN_WIDTH, MAX_WIDTH, breath);

            // 3. 计算水平方向淡出遮罩（从中心 0.5 向两侧对称发散）
            float dist_x = abs(UV.x - 0.5f) * 2.0f; // 归一化中心距离：中心为 0.0，最外侧为 1.0

            // 映射到当前的动态有效宽度内
            float half_width = current_width;
            float feather = max(EDGE_FEATHER, 0.001f);

            // 两侧边缘做 smoothstep 衰减（图片两端的羽化渐隐）
            float horizontal_mask = 1.0f - smoothstep(half_width - feather, half_width, dist_x);

            // 4. 上下边缘轻微柔化（防止上下边缘过于生硬，保持胶囊/条带质感）
            float dist_y = abs(UV.y - 0.5f) * 2.0f;
            float vertical_mask = 1.0f - smoothstep(0.85f, 1.0f, dist_y);

            float shape_mask = horizontal_mask * vertical_mask;

            // 5. 颜色呼吸变化：
            // - 呼吸底色与高光色的双色平滑融合
            // - 越靠近条带中心 (dist_x 接近 0)，核心亮斑越明显
            float center_bright = 1.0f - smoothstep(0.0f, half_width, dist_x);
            float color_t = clamp(breath * 0.7f + center_bright * 0.3f, 0.0f, 1.0f);
            vec4 dynamic_color = mix(BASE_COLOR, GLOW_COLOR, color_t);

            // 6. 最终颜色输出（结合遮罩与选中权重，支持平滑淡入）
            dynamic_color.a *= shape_mask * SELECT_WEIGHT;

            FRAG_COLOR = dynamic_color;
        }
    }

}
