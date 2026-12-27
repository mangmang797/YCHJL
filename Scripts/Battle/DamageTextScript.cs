using LazyCat.Base;
using LazyCat.Core;
using System.Numerics;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class DamageTextScript : YScript
    {
        public DamageTextScript(NewObjectContext noc) : base(noc)
        {

        }

        [EP]
        public float Speed { get; set; } = 5f;

        [EP]
        public float Dur { get; set; } = 0.5f;

        double end_time;

        Vector3 end_pos;

        public void Start()
        {
            end_time = Time.RenderBegin + Dur;
            Node.ActiveSelf = true;

            end_pos = Node.Position + Vector3.UnitY * Speed * Dur;
        }

        public override void OnUpdate()
        {
            if (Time.RenderBegin > end_time)
            {
                // Node.ActiveSelf = false;
                Node.Dispose();
                return;
            }

            var det = (float)Time.RenderDelta;

            Node.Position = EM.MoveTowards(Node.Position, end_pos, det * Speed);
        }


        [FunCallEP]
        internal string Test
        {
            get => "Test";

            set
            {
                Start();
                OnUpdate();
            }
        }

    }
}
