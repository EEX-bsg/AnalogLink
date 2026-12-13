using System;
using System.Collections.Generic;
using AnalogLink.Net;
using AnalogLink.Sinks;
using AnalogLink.Sources;

namespace AnalogLink.Core
{
    /// <summary>
    /// Builds the analog bus of a machine when its simulation starts. Runs from
    /// Events.OnMachineSimulationToggle, which Machine.PostSimStart raises after every simulation block
    /// has been created and loaded, and before the first physics step.
    /// </summary>
    internal static class Router
    {
        public static void OnMachineSimulationToggle(Modding.Blocks.PlayerMachine playerMachine, bool simulating)
        {
            if (!simulating || playerMachine == null)
            {
                return;
            }
            try
            {
                Machine machine = playerMachine.InternalObject;
                if (machine == null || machine.SimulationMachine == null)
                {
                    return;
                }
                if (machine.SimPhysics)
                {
                    Build(machine);
                }
                else if (machine.isLocalMachine)
                {
                    // Our own machine simulated by the host: only our view direction is needed there.
                    CursorSender.Attach(machine);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Setting up the machine failed", ex);
            }
        }

        private static void Build(Machine machine)
        {
            List<BlockBehaviour> blocks = machine.SimulationBlocks;

            // 1. Analog sources and their variables.
            List<BlockBehaviour> sourceBlocks = new List<BlockBehaviour>();
            List<List<string>> sourceVariables = new List<List<string>>();
            for (int i = 0; i < blocks.Count; i++)
            {
                BlockBehaviour block = blocks[i];
                if (block == null)
                {
                    continue;
                }
                SourceOptions options = block.GetComponent<SourceOptions>();
                if (options == null || !options.Enabled)
                {
                    continue;
                }
                MKey emulate = SourceKinds.EmulateKey(block);
                List<string> names = Mappers.Variables(emulate);
                if (names.Count == 0)
                {
                    // Analog values only travel through variables, not key codes.
                    continue;
                }
                sourceBlocks.Add(block);
                sourceVariables.Add(names);
            }
            if (sourceBlocks.Count == 0)
            {
                return;
            }

            AnalogBus bus = machine.SimulationMachine.gameObject.AddComponent<AnalogBus>();
            bus.Begin(machine);

            List<AnalogSource> plain = new List<AnalogSource>();
            List<GateSource> gates = new List<GateSource>();
            HashSet<BlockBehaviour> analogSourceBlocks = new HashSet<BlockBehaviour>();
            for (int i = 0; i < sourceBlocks.Count; i++)
            {
                List<string> names = sourceVariables[i];
                int[] outputs = new int[names.Count];
                for (int n = 0; n < names.Count; n++)
                {
                    outputs[n] = bus.Register(names[n]);
                }
                AnalogSource source = SourceKinds.Create(sourceBlocks[i], outputs);
                if (source == null)
                {
                    continue;
                }
                analogSourceBlocks.Add(sourceBlocks[i]);
                // The block keeps running its own logic, but its on/off output must not reach the variables.
                MKey emulate = SourceKinds.EmulateKey(sourceBlocks[i]);
                emulate.message = new string[] { string.Empty };
                GateSource gate = source as GateSource;
                if (gate != null)
                {
                    gates.Add(gate);
                }
                else
                {
                    plain.Add(source);
                }
            }

            // 2. Gates read variables: order them so a gate runs after the gates feeding it.
            for (int i = 0; i < gates.Count; i++)
            {
                gates[i].Prepare(bus);
            }
            List<AnalogSource> ordered = new List<AnalogSource>(plain);
            ordered.AddRange(OrderGates(gates));

            // 3. Sinks: every other block with a key on an analog variable.
            List<AnalogSink> sinks = new List<AnalogSink>();
            for (int i = 0; i < blocks.Count; i++)
            {
                BlockBehaviour block = blocks[i];
                if (block == null || analogSourceBlocks.Contains(block))
                {
                    continue;
                }
                List<MKey> analogKeys = AnalogKeys(block, bus);
                if (analogKeys.Count == 0)
                {
                    continue;
                }
                List<MKey> consumed = new List<MKey>();
                AnalogSink sink = null;
                try
                {
                    sink = SinkKinds.Create(block, bus, consumed);
                }
                catch (Exception ex)
                {
                    Log.Error("Analog control of " + block.name + " failed; using on/off", ex);
                    consumed.Clear();
                }
                if (sink != null)
                {
                    sinks.Add(sink);
                }
                for (int k = 0; k < analogKeys.Count; k++)
                {
                    if (!consumed.Contains(analogKeys[k]))
                    {
                        sinks.Add(new ThresholdSink(block, new KeyChannel(analogKeys[k], bus)));
                    }
                }
            }

            bus.Seal(ordered, sinks);
            Log.Info(string.Format("Machine {0}: {1} variables, {2} sources, {3} driven inputs", machine.PlayerID, bus.VariableCount, ordered.Count, sinks.Count));
        }

        private static List<MKey> AnalogKeys(BlockBehaviour block, AnalogBus bus)
        {
            List<MKey> result = new List<MKey>();
            List<MKey> keys = block.KeyList;
            for (int i = 0; i < keys.Count; i++)
            {
                MKey key = keys[i];
                if (key == null || key.isEmulator || !key.useMessage)
                {
                    continue;
                }
                List<string> names = Mappers.Variables(key);
                for (int n = 0; n < names.Count; n++)
                {
                    if (bus.IndexOf(names[n]) >= 0)
                    {
                        result.Add(key);
                        break;
                    }
                }
            }
            return result;
        }

        /// <summary>Topological order of gates by the variables they read and write. Loops keep insertion order.</summary>
        private static List<AnalogSource> OrderGates(List<GateSource> gates)
        {
            List<AnalogSource> result = new List<AnalogSource>();
            HashSet<GateSource> done = new HashSet<GateSource>();
            HashSet<GateSource> visiting = new HashSet<GateSource>();
            for (int i = 0; i < gates.Count; i++)
            {
                Visit(gates[i], gates, done, visiting, result);
            }
            return result;
        }

        private static void Visit(GateSource gate, List<GateSource> gates, HashSet<GateSource> done, HashSet<GateSource> visiting, List<AnalogSource> result)
        {
            if (done.Contains(gate) || visiting.Contains(gate))
            {
                return;
            }
            visiting.Add(gate);
            int[] inputs = gate.Inputs;
            for (int g = 0; g < gates.Count; g++)
            {
                GateSource other = gates[g];
                if (other == gate)
                {
                    continue;
                }
                int[] outputs = other.Outputs;
                bool feeds = false;
                for (int o = 0; o < outputs.Length && !feeds; o++)
                {
                    for (int n = 0; n < inputs.Length; n++)
                    {
                        if (inputs[n] == outputs[o])
                        {
                            feeds = true;
                            break;
                        }
                    }
                }
                if (feeds)
                {
                    Visit(other, gates, done, visiting, result);
                }
            }
            visiting.Remove(gate);
            done.Add(gate);
            result.Add(gate);
        }
    }
}
