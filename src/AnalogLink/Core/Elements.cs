using System;
using UnityEngine;

namespace AnalogLink.Core
{
    /// <summary>A block that writes one analog value (0-1) to the variables of its emulate key.</summary>
    internal abstract class AnalogSource
    {
        protected readonly BlockBehaviour Block;
        private readonly int[] outputs;

        protected AnalogSource(BlockBehaviour block, int[] outputs)
        {
            Block = block;
            this.outputs = outputs;
        }

        public float Last { get; private set; }

        public BlockBehaviour Owner
        {
            get { return Block; }
        }

        public int[] Outputs
        {
            get { return outputs; }
        }

        /// <summary>Variables this source reads (gates only). Used to order gates.</summary>
        public virtual int[] Inputs
        {
            get { return new int[0]; }
        }

        /// <summary>Called once after the bus has been built, before the first step.</summary>
        public virtual void Bind(AnalogBus bus)
        {
        }

        protected abstract float Evaluate(AnalogBus bus);

        public void Step(AnalogBus bus)
        {
            if (Block == null || !Block.gameObject.activeInHierarchy)
            {
                Last = 0f;
                return;
            }
            float value = Evaluate(bus);
            if (float.IsNaN(value))
            {
                value = 0f;
            }
            Last = Mathf.Clamp01(value);
            for (int i = 0; i < outputs.Length; i++)
            {
                bus.Write(outputs[i], Last);
            }
        }
    }

    /// <summary>A block whose keys follow analog variables.</summary>
    internal abstract class AnalogSink
    {
        protected readonly BlockBehaviour Block;

        protected AnalogSink(BlockBehaviour block)
        {
            Block = block;
        }

        public BlockBehaviour Owner
        {
            get { return Block; }
        }

        public void Step(AnalogBus bus)
        {
            if (Block == null || !Block.gameObject.activeInHierarchy)
            {
                return;
            }
            Apply(bus);
        }

        protected abstract void Apply(AnalogBus bus);

        /// <summary>Gives back every key this sink holds.</summary>
        public virtual void Release()
        {
        }
    }

    /// <summary>Signed command from a positive and a negative key, as used by motors and thrusters.</summary>
    internal static class Command
    {
        /// <summary>
        /// Positive key alone: 0..1. Negative key alone: 0..-1. Both: positive minus negative.
        /// A key that is not analog still counts when something holds it (1).
        /// </summary>
        public static float Differential(KeyChannel positive, KeyChannel negative, AnalogBus bus)
        {
            float p = positive != null ? positive.Value(bus) : 0f;
            float n = negative != null ? negative.Value(bus) : 0f;
            return Mathf.Clamp(p - n, -1f, 1f);
        }

        /// <summary>
        /// Centered command for position servos (steering). One analog key: 0 = full opposite side,
        /// 0.5 = center, 1 = full on its own side. Two analog keys: positive minus negative.
        /// </summary>
        public static float Centered(KeyChannel positive, KeyChannel negative, AnalogBus bus)
        {
            bool pa = positive != null && positive.IsAnalog;
            bool na = negative != null && negative.IsAnalog;
            if (pa && !na)
            {
                float v = positive.Value(bus) * 2f - 1f;
                return negative != null && negative.HeldElsewhere() ? Mathf.Clamp(v - 1f, -1f, 1f) : v;
            }
            if (na && !pa)
            {
                float v = 1f - negative.Value(bus) * 2f;
                return positive != null && positive.HeldElsewhere() ? Mathf.Clamp(v + 1f, -1f, 1f) : v;
            }
            return Differential(positive, negative, bus);
        }
    }

    internal static class Log
    {
        public static void Error(string what, Exception ex)
        {
            Debug.LogError("[AnalogLink] " + what + ": " + ex);
        }

        public static void Info(string message)
        {
            Debug.Log("[AnalogLink] " + message);
        }
    }
}
