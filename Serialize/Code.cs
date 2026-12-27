using ExampleYCHJL.Scripts;
using LazyCat.Core.Serialize;

namespace ExampleYCHJL.Serialize
{

    public class Serializer_Simple<T> : Serializer<T> where T : struct
    {
        public override T OnClone(T data, object context)
        {
            return data;
        }

        public override T OnDeSerialize(object data, object context)
        {
            if (data is T t)
            {
                return t;
            }

            return default;
        }

        public override object OnSerialize(T obj)
        {
            return obj;
        }
    }


    public class Serializer_NPCAnimPack: Serializer_Simple<NPCAnimPack>
    {

    }

}
