using ExampleYCHJL;
using LazyCat.Core;
using System.Diagnostics;

namespace ExampleYCHJL.Dialogue
{
    public class DialogueParser
    {
        public static DialogueData Parse(string csvContent)
        {
            var dialogueData = new DialogueData();
            if (string.IsNullOrWhiteSpace(csvContent))
                return dialogueData;

            bool isFirst = true;

            // CsvReaderHelper.ReadRowsFromText 默认分隔符即为 '¦'
            foreach (var row in CsvReaderHelper.ReadRowsFromText(csvContent))
            {
                var id = row.GetString("ID");
                if (string.IsNullOrEmpty(id))
                    continue;

                var node = new DialogueNode();
                node.Id = id;
                node.SpeakerName = row.GetString("SpeakerName");
                node.CharacterId = row.GetString("CharacterId");
                node.Portrait = row.GetString("Portrait");

                // 解析位置（借助 out node.Position 自动推导枚举类型）
                string posStr = row.GetString("Position");
                node.Position = (posStr == "R") ? PortraitPosition.Right : PortraitPosition.Left;

                node.Text = row.GetString("Text").Replace("\\r", System.Environment.NewLine);

                node.Text = $"『{node.Text}』";
                // 优先读取 "Voice"，为空时兼容读取 "VoiceClip"
                node.VoiceClip = row.GetString("Voice", row.GetString("VoiceClip"));

                // 解析 NextID（留空则默认指向下一行 ID + 1）
                string nextId = row.GetString("NextID");
                if (!string.IsNullOrEmpty(nextId))
                {
                    node.NextId = nextId;
                }

                // 解析选项 (格式如: 接受:1003|拒绝:1004)
                string choicesRaw = row.GetString("Choices");
                if (!string.IsNullOrEmpty(choicesRaw))
                {
                    var choiceEntries = choicesRaw.Split('|', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var entry in choiceEntries)
                    {
                        var kv = entry.Split(':');
                        if (kv.Length == 2 && int.TryParse(kv[1].Trim(), out int targetId))
                        {
                            node.Choices.Add(new DialogueChoice
                            {
                                Text = kv[0].Trim(),
                                TargetNodeId = targetId
                            });
                        }
                    }
                }

                string EventType = row.GetString("EventType");

                if(Enum.TryParse<GEType>(EventType, true, out var e))
                {
                    node.EventType= e;
                }

                node.EventCode = row.GetString("EventCode");

                if (isFirst)
                {
                    dialogueData.StartNodeId = node.Id;
                    isFirst = false;
                }

                node.EXPara0 = row.GetString("EXPara0");

                dialogueData.Nodes[node.Id] = node;
            }

            return dialogueData;
        }
    }
}