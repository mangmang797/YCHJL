using ExampleYCHJL.Compontents;
using LazyCat.Base;
using LazyCat.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.Plot
{
    [AutoSerialize]
    public partial class Scrip_mp101 : YScript
    {
        public Scrip_mp101(NewObjectContext noc) : base(noc) { }


        Node aling;

        protected override void Init()
        {
            aling = Node.Scene.GetNode("阿铃");
        }

        public override void OnUpdate()
        {
            if (GameCore.Instance.GetPlotEvent(PlotEvent.阿铃哭) == 3)
            {
                aling?.GetComponentInTree<Interactive>().EventCode = "101029";
            }
            else if (GameCore.Instance.GetPlotEvent(PlotEvent.阿铃哭) == 4)
            {
                aling?.GetComponentInTree<Interactive>().EventCode = "101032";
                aling?.GetComponent<AnnotatedSprtieProxy>().AnimationName = "mp0101_5";
            }
        }
    }
}
