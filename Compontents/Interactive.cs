using LazyCat.Base;
using LazyCat.Core;
using Component = LazyCat.Core.Component;

namespace ExampleYCHJL.Compontents
{
    public enum InterMouseCursor
    {

        拾取,
        开门,
        对话,
        指向,
        无法拾取,
        无法对话,
    }

    public enum InteractionType
    {
        鼠标,
        接触,
    }


    [AutoSerialize]
    public partial class Interactive : Component
    {
        public Interactive(NewObjectContext context) : base(context)
        {

        }

        [EnumEP]
        [NeedSerialize]
        public InteractionType IType { get; set; }


        [EnumEP(show_if =nameof(IType),show_if_value = InteractionType.鼠标)]
        [NeedSerialize]
        public InterMouseCursor MouseCursor { get; set; }

        [EnumEP]
        [NeedSerialize]
        public GEType EventType { get; set; }

        [EP]
        [NeedSerialize]
        public string EventCode { get; set; }


        [EP]
        [NeedSerialize]
        public PlotEvent Limit { get; set; }

        [EP]
        [NeedSerialize]
        public byte LimitPlotValue { get; set; }
    }
}
