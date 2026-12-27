using LazyCat.Base;
using LazyCat.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.Plot
{
    [AutoSerialize]
    public partial class Scrip_mp2503a : YScript
    {
        public Scrip_mp2503a(NewObjectContext noc) : base(noc) { }

        Node PlotRoot;

        Node aji;
        Node aji2;
        Node xiahouyi;
        Camera PlotCamera;
        Node Player;


        [NeedSerialize]
        [ResourceEP(ResourceType.Path)]
        public PathResource Path1 { get; set; }

        [NeedSerialize]
        [ResourceEP(ResourceType.Path)]
        public PathResource Path2 { get; set; }

        [NeedSerialize]
        [ResourceEP(ResourceType.Path)]
        public PathResource Path3 { get; set; }

        protected override void Init()
        {
            PlotRoot = Node.Scene.GetNode("剧情");
            xiahouyi = PlotRoot.GetChild("夏侯仪");
            aji = PlotRoot.GetChild("阿吉");
            aji2 = PlotRoot.GetChild("阿吉2");

            PlotCamera = PlotRoot.GetChild("剧情相机").GetComponent<Camera>();
            Player = Node.Scene.GetNode("Player");

            BuildPlotSequence();
        }

        public override void OnUpdate()
        {
            // 如果剧情已完成，保持关闭
            if (GameCore.Instance.GetPlotEvent(PlotEvent.mp2503a_1) != 0)
            {
                PlotState(false);
                return;
            }

            // 一行驱动整个剧情队列向前推进
            _sequence.Update((float)Time.RenderDelta);
        }


        private PlotSequence _sequence;
        private void BuildPlotSequence()
        {
            _sequence = new PlotSequence();

            const string ATLAS = "mp2503a";

            _sequence
                .Add(new ActionCmd(() => PlotState(true)))

                .Add(new DialogueCmd("2503002", Node.SceneID, Publish))

                .Add(new PlayAnimCmd(xiahouyi, ATLAS, "mp2503a_1"))
                .Add(new MovePathCmd(xiahouyi, Path1) { Speed = 5 })

                .Add(new DialogueCmd("2503003", Node.SceneID, Publish))

                .Add(new PlayAnimCmd(xiahouyi, ATLAS, "mp2503a_2"))
                .Add(new MovePathCmd(xiahouyi, Path2))

                .Add(new DialogueCmd("2503006", Node.SceneID, Publish))

                .Add(new SetActiveCmd(aji, false))
                .Add(new SetActiveCmd(aji2, true))

                .Add(new PlayAnimCmd(aji2, ATLAS, "mp2503a_5"))
                .Add(new MovePathCmd(aji2, Path3))

                .Add(new SetActiveCmd(aji2, false))

                .Add(new DialogueCmd("2503010", Node.SceneID, Publish))

                .Add(new ActionCmd(() =>
                {
                    GameCore.Instance.SetPlotEvent(PlotEvent.mp2503a_1, 1);
                    PlotState(false);
                    Player.ActiveSelf = true;
                    //Player.Position = new System.Numerics.Vector3(4.5f, 0, -3f);
                    Player.GetComponentInTree<Camera>().IsMainCamera = true;
                }));
        }

        void PlotState(bool v)
        {
            if (!v)
            {
                PlotRoot.ActiveSelf = false;
            }
            else
            {
                Player.ActiveSelf = false;
                PlotRoot.ActiveSelf = true;
                aji.ActiveSelf = true;
                aji2.ActiveSelf = false;
                xiahouyi.ActiveSelf = true;
                PlotCamera.IsMainCamera = true;
            }
        }

        [FunCallEP]
        public string Test
        {
            get => "Replay";

            set
            {
                GameCore.Instance.SetPlotEvent(PlotEvent.mp2503a_1, 0);
                BuildPlotSequence();
            }
        }

    }
}
