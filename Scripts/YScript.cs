using ExampleYCHJL.Scripts;
using LazyCat.Core;
using LazyCat.Core.Event;
using System.Diagnostics;

namespace ExampleYCHJL
{
    abstract public partial class YScript : Script
    {

        protected YScript(NewObjectContext noc) : base(noc)
        {

        }

        bool reged = false;


        protected override void Reg()
        {
            if (reged) return;
            reged = true;

            base.Reg();

            if (this is IEventHandler e)
            {
                GameShared.EventBus.Reg(e);
            }
        }

        public override void Dispose()
        {
            if (this is IEventHandler e)
            {
                GameShared.EventBus.UnReg(e);
            }

            base.Dispose();
        }

        static protected void Publish<T>(T t) where T : IEvent
        {
            GameShared.EventBus.Publish(t);
        }
    }


}
