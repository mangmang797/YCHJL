using LazyCat.Base;
using LazyCat.Core;
using System;
using System.Collections.Generic;
using System.Text;

namespace ExampleYCHJL.Scripts.Battle
{
    [AutoSerialize]
    public partial class TestBatlle : YScript
    {
        public TestBatlle(NewObjectContext noc) : base(noc)
        {
        }


        public override void OnUpdate()
        {
           
        }



        [FunCallEP]
        internal string Test
        {
            get => "Test";
            set
            {
                GameCore.Instance.TestBattle();
            }
        }
    }
}
