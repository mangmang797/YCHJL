using ExampleYCHJL.Scripts;
using LazyCat.Base;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.UI;
using System.Text;

namespace ExampleYCHJL.Dialogue
{
    [AutoSerialize]
    public partial class DialogueManager : YScript
        , IEventHandler<GameEvent>
        , IEventHandler<GetDialogueManagerEvent>
    {

        public DialogueManager(NewObjectContext noc) : base(noc)
        {
            UpdateOnInactive = true;
        }

        private DialogueNode _currentNode;

        // ---------- 打字机相关参数 ----------
        private string _targetText = string.Empty;
        private List<string> _typewriterSteps = new List<string>(); // 缓存富文本打字帧
        private int _currentCharIndex = 0;
        private double _typingTimer = 0f;
        private bool _isTyping = false;
        public double TypingSpeed = 0.06f; // 每个可见字符出现的时间间隔（秒）

        // ---------- 空格保护期相关参数 ----------
        public double SpaceCooldown = 0.3f; // 空格触发保护期时长（秒）
        private double _cooldownTimer = 0f;  // 保护期倒计时

        /// <summary>
        /// 解析富文本并生成打字机每一步完整闭合的文本帧
        /// </summary>
        private static List<string> BuildTypewriterSteps(string text)
        {
            var steps = new List<string>();
            if (string.IsNullOrEmpty(text))
                return steps;

            int length = text.Length;
            int i = 0;
            var openTags = new Stack<string>();
            var currentSb = new StringBuilder();

            while (i < length)
            {
                // 检测标签开始
                if (text[i] == '<')
                {
                    int closeIndex = text.IndexOf('>', i);
                    if (closeIndex != -1)
                    {
                        string tag = text.Substring(i, closeIndex - i + 1);
                        currentSb.Append(tag);

                        // 闭合标签 </tag>
                        if (tag.StartsWith("</"))
                        {
                            if (openTags.Count > 0)
                            {
                                openTags.Pop();
                            }
                        }
                        // 自闭合标签 <tag ... />
                        else if (tag.EndsWith("/>"))
                        {
                            // 自闭合标签不进入栈
                        }
                        else
                        {
                            // 提取标签名，如 <color=blue> 或 <b>
                            int nameStart = 1;
                            int nameEnd = nameStart;
                            while (nameEnd < tag.Length && tag[nameEnd] != ' ' && tag[nameEnd] != '=' && tag[nameEnd] != '>')
                            {
                                nameEnd++;
                            }
                            string tagName = tag.Substring(nameStart, nameEnd - nameStart);

                            // 排除常见无需匹配闭合的单标签（如 sprite、quad 等）
                            if (!string.Equals(tagName, "sprite", StringComparison.OrdinalIgnoreCase) &&
                                !string.Equals(tagName, "quad", StringComparison.OrdinalIgnoreCase))
                            {
                                openTags.Push($"</{tagName}>");
                            }
                        }

                        i = closeIndex + 1;
                        continue;
                    }
                }

                // 普通可见字符
                currentSb.Append(text[i]);
                i++;

                // 构造当前帧：当前内容 + 倒序补全所有尚未闭合的标签
                var frameSb = new StringBuilder(currentSb.ToString());
                foreach (var closingTag in openTags)
                {
                    frameSb.Append(closingTag);
                }
                steps.Add(frameSb.ToString());
            }

            return steps;
        }

        private void PlayNode(string nodeId)
        {
            _currentNode = GetDialogue(nodeId);

            if (_currentNode == null)
            {
                EndDialogue();
                return;
            }

            // 启动打字机效果（预解析富文本）
            _targetText = _currentNode.Text ?? string.Empty;
            _typewriterSteps = BuildTypewriterSteps(_targetText);
            _currentCharIndex = 0;
            _typingTimer = 0f;
            Dialogue.Text = string.Empty;

            // 若没有可见字符，直接完成
            _isTyping = _typewriterSteps.Count > 0;
            if (!_isTyping)
            {
                Dialogue.Text = _targetText;
            }

            // 切换节点时给予保护期，防止上一句连点直接跳过本句
            _cooldownTimer = SpaceCooldown;

            if (!string.IsNullOrEmpty(_currentNode.Text))
            {
                UI.ActiveSelf = true;

                if (!string.IsNullOrEmpty(_currentNode.Portrait))
                {
                    Texture2D portraitSprite = ResourceManager.Instance.Load<Texture2D>($"{CONS.ResDir}/Portraits/{_currentNode.Portrait}.res");

                    if (_currentNode.Position == PortraitPosition.Left)
                    {
                        LeftPortrait.IsEnabled = true;
                        LeftPortrait.Image = portraitSprite;
                        RightPortrait.IsEnabled = false;
                    }
                    else
                    {
                        RightPortrait.IsEnabled = true;
                        RightPortrait.Image = portraitSprite;
                        LeftPortrait.IsEnabled = false;
                    }
                }
                else
                {
                    LeftPortrait.IsEnabled = false;
                    RightPortrait.IsEnabled = false;
                }

                if (!string.IsNullOrEmpty(_currentNode.SpeakerName))
                {
                    if (_currentNode.Position == PortraitPosition.Left)
                    {
                        LSpeakerNameNode.ActiveSelf = true;
                        LSpeakerName.Text = _currentNode.SpeakerName;
                        RSpeakerNameNode.ActiveSelf = false;
                    }
                    else
                    {
                        RSpeakerNameNode.ActiveSelf = true;
                        RSpeakerName.Text = _currentNode.SpeakerName;
                        LSpeakerNameNode.ActiveSelf = false;
                    }
                }
                else
                {
                    LSpeakerNameNode.ActiveSelf = false;
                    RSpeakerNameNode.ActiveSelf = false;
                }

                Playing = true;
            }
            else
            {
                UI.ActiveSelf = false;
            }

            if(_currentNode.EventType!=null)
            {
                Publish(new GameEvent { type = _currentNode.EventType.Value, code = _currentNode.EventCode , scene_id= Node.SceneID ,expara0=_currentNode.EXPara0 });
            }
        }

        public bool Playing
        {
            get => _Playing;

            private set
            {
                _Playing = value;
                GameShared.Dialogue = value;
            }
        }

        bool _Playing;

        /// <summary>
        /// 立即完成当前对话文本显示（跳过打字机）
        /// </summary>
        private void CompleteTyping()
        {
            _isTyping = false;
            _currentCharIndex = _typewriterSteps.Count;
            Dialogue.Text = _targetText;
            // 跳过打字机后开启保护期，避免玩家下意识的下一次按键直接跳走
            _cooldownTimer = SpaceCooldown;
        }

        public void Next()
        {
            if (_currentNode != null)
            {
                if (_currentNode.Choices.Count > 0) return;

                if (string.IsNullOrEmpty(_currentNode.NextId))
                    EndDialogue();
                else
                    PlayNode(_currentNode.NextId);
            }
        }

        private void EndDialogue()
        {
            _isTyping = false;
            _currentNode = null;
            UI.ActiveSelf = false;
            Playing = false;
            SpeakTarget = LCID.Zero;
        }

        Node UI;
        UIImage LeftPortrait;
        UIImage RightPortrait;

        UIText LSpeakerName;

        Node LSpeakerNameNode;
        UIText RSpeakerName;

        Node RSpeakerNameNode;


        UIText Dialogue;

        UIImage NextIcon;

        static void LoadDialogues()
        {
            if (Dialogues == null)
            {
                Dialogues = new Dictionary<string, DialogueNode>();

                foreach (var f in IRIOHandler.Instance.GetFiles($"{CONS.RawFileDir}/dialogue"))
                {
                    var fi = new FileInfo(f);

                    if (fi.Extension == ".csv")
                    {
                        var str = IRIOHandler.Instance.ReadAllText(f);
                        var t = DialogueParser.Parse(str);

                        foreach (var n in t.Nodes)
                        {
                            Dialogues.Add(n.Value.Id, n.Value);
                        }
                    }
                }
            }
        }

        public static DialogueNode GetDialogue(string id)
        {
            if (Dialogues.TryGetValue(id, out var d))
            {
                return d;
            }

            return null;
        }

        static Dictionary<string, DialogueNode> Dialogues;

        private void HandleSpaceInput()
        {
            // 处于保护期内，忽略本次按键
            if (_cooldownTimer > 0f) return;

            if (_isTyping)
            {
                // 若文字正在打印，第一次空格直接展示完整文本
                CompleteTyping();
            }
            else
            {
                // 文字已完全显示，下一次空格进入下一节点
                Next();
            }
        }

        public override void OnUpdate()
        {


            // 若 UI 未显示或当前无节点，不处理逻辑
            if (UI == null || !UI.ActiveSelf || _currentNode == null)
            {
                GameShared.Dialogue = false;
                return;
            }

            GameShared.Dialogue = true;

            // 1. 空格冷却保护计时
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer -= Time.RenderDelta;
            }

            // 2. 处理打字机推进
            if (_isTyping)
            {
                _typingTimer += Time.RenderDelta;
                while (_typingTimer >= TypingSpeed && _currentCharIndex < _typewriterSteps.Count)
                {
                    _typingTimer -= TypingSpeed;
                    Dialogue.Text = _typewriterSteps[_currentCharIndex];
                    _currentCharIndex++;
                }

                if (_currentCharIndex >= _typewriterSteps.Count)
                {
                    _isTyping = false;
                    Dialogue.Text = _targetText;
                }
            }

            NextIcon.IsEnabled = !_isTyping;

            // 3. 按键输入检测
            if (Input.GetKey(Key.Space).keydown)
            {
                HandleSpaceInput();
            }
        }

        bool ini = false;

        protected override void Init()
        {
            if (ini) return;

            base.Init();

            if (UI == null)
            {
                UI = Node.GetChild("DialogueUI");
            }

            if (UI != null)
            {
                LeftPortrait = UI.GetChild("L").GetComponentInTree<UIImage>();
                RightPortrait = UI.GetChild("R").GetComponentInTree<UIImage>();
                LSpeakerNameNode = UI.GetChild("LName");
                LSpeakerName = LSpeakerNameNode.GetComponentInTree<UIText>();
                RSpeakerNameNode = UI.GetChild("RName");
                RSpeakerName = RSpeakerNameNode.GetComponentInTree<UIText>();

                Dialogue = UI.GetChild("Dialogue").GetComponentInTree<UIText>();

                NextIcon = UI.GetChild("NextIcon").GetComponent<UIImage>();
            }

            if (Dialogues == null)
            {
                LoadDialogues();
            }

            ini = true;
        }

        void IEventHandler<GameEvent>.Handle(GameEvent e)
        {
            if (e.scene_id != Node.SceneID) return;

            if (e.type != GEType.Dialogue) return;

            if (_currentNode != null) return;

            LoadDialogues();

            this.SpeakTarget = e.sender;

            foreach (var t in Dialogues)
            {
                if (t.Value.Id != e.code) continue;

                PlayNode(t.Value.Id);
                return;
            }
        }

        public LCID SpeakTarget
        {
            get => _SpeakTarget;

            set
            {
                _SpeakTarget = value;
                GameShared.DialogueTarget= value;
            }
        }

        LCID _SpeakTarget;

        void IEventHandler<GetDialogueManagerEvent>.Handle(GetDialogueManagerEvent e)
        {
            if (e.scene_id == Node.SceneID)
            {
                e.out_dm = this;
                e.Handled = true;
            }
        }

        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                Init();
                PlayNode("1001");
            }
        }
    }
}