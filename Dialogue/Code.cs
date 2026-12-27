using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Dialogue
{
    // 肖像出现的位置
    public enum PortraitPosition
    {
        Left,
        Right,
        Center
    }

    // 选项结构（如果有分支剧情）
    [Serializable]
    public class DialogueChoice
    {
        public string Text;       // 选项按钮上显示的文本
        public int TargetNodeId;  // 点击后跳转到的对话ID
    }

    // 单句台词的数据结构
    [Serializable]
    public class DialogueNode
    {
        public string Id;                     // 唯一标识 (方便跳转/追踪)


        public string CharacterId;         // 角色ID (用于匹配配置，如 "Hero", "Alice")
        public string SpeakerName;         // 界面实际显示的名字 (如 "爱丽丝")
        public string Portrait;            // 肖像/表情Key (如 "smile", "angry")
        public PortraitPosition Position;  // 肖像位置 (Left/Right)
        public string Text;                // 台词正文
        public string VoiceClip;           // 配音音频文件名 (可选)

        public string NextId;                 // 下一句的ID (若为 -1 表示对话结束，若为 0 默认下一行)
        public List<DialogueChoice> Choices = new List<DialogueChoice>(); // 选项分支

        public GEType? EventType;

        public string EventCode;

        public string EXPara0;
    }




    public class DialogueData
    {
        // 用 Dictionary 便于根据 Id 快速跳转
        public Dictionary<string, DialogueNode> Nodes = new Dictionary<string, DialogueNode>();
        public string StartNodeId;
    }
}
