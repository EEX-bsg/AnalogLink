using System.Collections.Generic;

namespace AnalogLink.Core
{
    /// <summary>Looks up mapper items of vanilla blocks by their save key ("bmt-" prefix excluded).</summary>
    internal static class Mappers
    {
        public static T Find<T>(BlockBehaviour block, string key) where T : MapperType
        {
            List<MapperType> list = block.MapperTypes;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Key == key)
                {
                    T typed = list[i] as T;
                    if (typed != null)
                    {
                        return typed;
                    }
                }
            }
            return null;
        }

        public static MKey Key(BlockBehaviour block, string key)
        {
            List<MKey> keys = block.KeyList;
            for (int i = 0; i < keys.Count; i++)
            {
                if (keys[i].Key == key)
                {
                    return keys[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Sets a toggle on a simulation block only. The simulation block is a throwaway copy, so the
        /// building block and the saved machine keep the player's setting.
        /// </summary>
        public static void ForceToggle(BlockBehaviour block, string key, bool value)
        {
            MToggle toggle = Find<MToggle>(block, key);
            if (toggle != null && toggle.IsActive != value)
            {
                toggle.IsActive = value;
            }
        }

        public static bool IsOn(BlockBehaviour block, string key)
        {
            MToggle toggle = Find<MToggle>(block, key);
            return toggle != null && toggle.IsActive;
        }

        /// <summary>Variable names of a key that uses variables instead of key codes.</summary>
        public static List<string> Variables(MKey key)
        {
            List<string> names = new List<string>();
            if (key == null || !key.useMessage || key.message == null)
            {
                return names;
            }
            for (int i = 0; i < key.message.Length; i++)
            {
                string name = key.message[i];
                if (!string.IsNullOrEmpty(name) && !names.Contains(name))
                {
                    names.Add(name);
                }
            }
            return names;
        }
    }
}
