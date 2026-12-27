using ExampleYCHJL.Scripts;
using LazyCat.Core;
using LazyCat.Core.Event;
using LazyCat.Core.SceneSystems;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Systems
{
    abstract internal class YSceneSystem : SceneSystemBase
    {
        protected YSceneSystem(SceneBase scene) : base(scene)
        {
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
