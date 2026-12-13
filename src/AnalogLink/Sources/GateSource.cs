using System.Collections.Generic;
using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sources
{
    /// <summary>
    /// Logic gate in analog mode. Inputs are 0-1 (an analog variable, or 1 while a key is held).
    /// NOT 1-A, AND min, OR max, NAND 1-min, NOR 1-max, XOR |A-B|, XNOR 1-|A-B|.
    /// Random: new random value on A's rising edge. SR latch: set by A, reset by B (0/1).
    /// D latch: follows A while B is on, holds otherwise. Counter: 0, 1/3, 2/3, 1 on A's rising edges, reset by B.
    /// Edge detect: 1 for one step on A's rising edge (falling edge when the gate is inverted).
    /// </summary>
    internal sealed class GateSource : AnalogSource
    {
        private const float On = 0.5f;

        private readonly LogicGate gate;
        private readonly MToggle inverted;
        private readonly MToggle toggleInputs;
        private bool toggledA;
        private bool toggledB;
        private int pulse;
        private KeyChannel a;
        private KeyChannel b;
        private bool lastA;
        private bool lastB;
        private bool latch;
        private int counter;
        private float held;

        public GateSource(LogicGate block, int[] outputs)
            : base(block, outputs)
        {
            gate = block;
            inverted = Mappers.Find<MToggle>(block, "inverted");
            toggleInputs = gate.ToggledInput;
        }

        public override int[] Inputs
        {
            get
            {
                List<int> all = new List<int>();
                if (a != null)
                {
                    all.AddRange(a.Indices);
                }
                if (b != null && UsesB)
                {
                    all.AddRange(b.Indices);
                }
                return all.ToArray();
            }
        }

        private bool UsesB
        {
            get
            {
                LogicGate.GateType t = gate.Type;
                return t != LogicGate.GateType.NOT && t != LogicGate.GateType.Random && t != LogicGate.GateType.EdgeDetect;
            }
        }

        /// <summary>The gate's own keys are read before Bind (for ordering), so channels are made early.</summary>
        public void Prepare(AnalogBus bus)
        {
            if (gate.AKey != null)
            {
                a = new KeyChannel(gate.AKey, bus);
            }
            if (gate.BKey != null)
            {
                b = new KeyChannel(gate.BKey, bus);
            }
        }

        private static bool IsCombinational(LogicGate.GateType type)
        {
            switch (type)
            {
                case LogicGate.GateType.NOT:
                case LogicGate.GateType.AND:
                case LogicGate.GateType.OR:
                case LogicGate.GateType.NAND:
                case LogicGate.GateType.NOR:
                case LogicGate.GateType.XOR:
                case LogicGate.GateType.XNOR:
                    return true;
                default:
                    return false;
            }
        }

        protected override float Evaluate(AnalogBus bus)
        {
            float va = a != null ? a.Value(bus) : 0f;
            float vb = b != null && UsesB ? b.Value(bus) : 0f;
            bool da = va >= On;
            bool db = vb >= On;
            bool riseA = da && !lastA;
            bool fallA = !da && lastA;
            bool riseB = db && !lastB;
            lastA = da;
            lastB = db;

            if (toggleInputs != null && toggleInputs.IsActive && IsCombinational(gate.Type))
            {
                // Vanilla "toggle input": each press flips the input.
                if (riseA)
                {
                    toggledA = !toggledA;
                }
                if (riseB)
                {
                    toggledB = !toggledB;
                }
                va = toggledA ? 1f : 0f;
                vb = toggledB ? 1f : 0f;
            }

            switch (gate.Type)
            {
                case LogicGate.GateType.NOT:
                    return 1f - va;
                case LogicGate.GateType.AND:
                    return Mathf.Min(va, vb);
                case LogicGate.GateType.OR:
                    return Mathf.Max(va, vb);
                case LogicGate.GateType.NAND:
                    return 1f - Mathf.Min(va, vb);
                case LogicGate.GateType.NOR:
                    return 1f - Mathf.Max(va, vb);
                case LogicGate.GateType.XOR:
                    return Mathf.Abs(va - vb);
                case LogicGate.GateType.XNOR:
                    return 1f - Mathf.Abs(va - vb);
                case LogicGate.GateType.Random:
                    if (riseA)
                    {
                        held = Random.value;
                    }
                    return held;
                case LogicGate.GateType.SRLatch:
                    if (da)
                    {
                        latch = true;
                    }
                    if (db)
                    {
                        latch = false;
                    }
                    return latch ? 1f : 0f;
                case LogicGate.GateType.DLatch:
                    if (db)
                    {
                        held = va;
                    }
                    return held;
                case LogicGate.GateType.Counter:
                    if (riseB || db)
                    {
                        counter = 0;
                    }
                    else if (riseA)
                    {
                        counter = (counter + 1) % 4;
                    }
                    return counter / 3f;
                case LogicGate.GateType.EdgeDetect:
                    bool edge = inverted != null && inverted.IsActive ? fallA : riseA;
                    if (edge)
                    {
                        // Blocks read their keys every other physics step: keep the pulse for two steps.
                        pulse = 2;
                    }
                    if (pulse > 0)
                    {
                        pulse--;
                        return 1f;
                    }
                    return 0f;
                default:
                    return 0f;
            }
        }
    }
}
