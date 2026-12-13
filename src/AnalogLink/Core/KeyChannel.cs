using System.Collections.Generic;
using UnityEngine;

namespace AnalogLink.Core
{
    /// <summary>
    /// One mapper key of a simulation block, seen through the analog bus.
    /// Value = the largest analog value among its variables, or 1 while something else holds the key
    /// (a vanilla emitter, a real key press). The channel can also hold the key itself (emulation counter).
    /// </summary>
    internal sealed class KeyChannel
    {
        public readonly MKey Key;
        private readonly int[] indices;
        private bool holding;

        public KeyChannel(MKey key, AnalogBus bus)
        {
            Key = key;
            List<int> found = new List<int>();
            List<string> names = Mappers.Variables(key);
            for (int i = 0; i < names.Count; i++)
            {
                int index = bus.IndexOf(names[i]);
                if (index >= 0)
                {
                    found.Add(index);
                }
            }
            indices = found.ToArray();
        }

        /// <summary>True when at least one of the key's variables is written by an analog source.</summary>
        public bool IsAnalog
        {
            get { return indices.Length > 0; }
        }

        public int[] Indices
        {
            get { return indices; }
        }

        public float Analog(AnalogBus bus)
        {
            float value = 0f;
            for (int i = 0; i < indices.Length; i++)
            {
                float v = bus.Read(indices[i]);
                if (v > value)
                {
                    value = v;
                }
            }
            return value;
        }

        /// <summary>Whether anything other than this channel holds the key.</summary>
        public bool HeldElsewhere()
        {
            bool emulated;
            if (holding)
            {
                // Take our own count out for a moment: the counter is not read by anyone in between.
                Key.UpdateEmulation(false);
                emulated = Key.Emulating;
                Key.UpdateEmulation(true);
            }
            else
            {
                emulated = Key.Emulating;
            }
            if (emulated)
            {
                return true;
            }
            // Real keyboard keys. A key that uses variables never reports a real press.
            return !Key.useMessage && Key.IsHeld;
        }

        public float Value(AnalogBus bus)
        {
            float analog = Analog(bus);
            if (analog >= 1f)
            {
                return 1f;
            }
            return HeldElsewhere() ? 1f : analog;
        }

        /// <summary>Holds or releases the key through the vanilla emulation counter.</summary>
        public void Hold(bool hold)
        {
            if (hold == holding)
            {
                return;
            }
            Key.UpdateEmulation(hold);
            holding = hold;
        }
    }
}
