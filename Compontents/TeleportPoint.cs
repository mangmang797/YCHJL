using LazyCat.Base;
using LazyCat.Core;
using System.Numerics;

namespace ExampleYCHJL
{
    [AutoSerialize]
    public partial class TeleportPoint : Component
    {
        public TeleportPoint(NewObjectContext noc) : base(noc)
        {

        }

        [ResourceEP(ResourceType.Scene)]
        [NeedSerialize]
        public LCID Scene { get; set; }

        [EP]
        [NeedSerialize]
        public string TargetNode { get; set; }

        [EP]
        [NeedSerialize]
        public Vector3 Position { get; set; }


        [FunCallEP]
        public string Sync
        {
            get => "Sync";

            set
            {
                var s = ResourceManager.Instance.Load<Scene>(Scene);

                if (s == null)
                {
                    ILogger.GlobalLogger.Warning("scene not found");
                    return;
                }

                if (string.IsNullOrEmpty(TargetNode)) return;

                var node = s.GetNode(TargetNode);

                if(node == null)
                {
                    ILogger.GlobalLogger.Warning("node not found");
                    return;
                }

                Position= node.Position;

                ILogger.GlobalLogger.Info("Sync Success");
            }
        }

       
    }
}
