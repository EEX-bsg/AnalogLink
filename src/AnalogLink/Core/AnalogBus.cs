using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnalogLink.Core
{
    /// <summary>
    /// Analog variables of one simulating machine. Lives on the machine's simulation root, so it is
    /// destroyed together with the simulation copy. Only exists where this game instance runs the
    /// machine's physics (SP, MP host in global simulation, a client's own local simulation).
    ///
    /// Each FixedUpdate: sources are sampled, gates are evaluated in dependency order, then sinks drive
    /// their blocks. A variable read before it is written this step (gate loops) gives last step's value.
    /// </summary>
    public sealed class AnalogBus : MonoBehaviour
    {
        private static readonly List<AnalogBus> live = new List<AnalogBus>();

        private readonly Dictionary<string, int> indexByName = new Dictionary<string, int>();
        private readonly List<string> names = new List<string>();
        private float[] current = new float[0];
        private float[] previous = new float[0];
        private bool[] written = new bool[0];

        private readonly List<AnalogSource> sources = new List<AnalogSource>();
        private readonly List<AnalogSink> sinks = new List<AnalogSink>();
        private readonly HashSet<object> failed = new HashSet<object>();

        internal Machine Machine { get; private set; }

        internal static List<AnalogBus> Live
        {
            get { return live; }
        }

        internal int VariableCount
        {
            get { return names.Count; }
        }

        internal string NameOf(int index)
        {
            return names[index];
        }

        internal int SourceCount
        {
            get { return sources.Count; }
        }

        internal int SinkCount
        {
            get { return sinks.Count; }
        }

        internal void Begin(Machine machine)
        {
            Machine = machine;
        }

        internal int Register(string name)
        {
            int index;
            if (!indexByName.TryGetValue(name, out index))
            {
                index = names.Count;
                names.Add(name);
                indexByName.Add(name, index);
            }
            return index;
        }

        internal int IndexOf(string name)
        {
            int index;
            return indexByName.TryGetValue(name, out index) ? index : -1;
        }

        internal void Seal(List<AnalogSource> orderedSources, List<AnalogSink> newSinks)
        {
            current = new float[names.Count];
            previous = new float[names.Count];
            written = new bool[names.Count];
            sources.AddRange(orderedSources);
            sinks.AddRange(newSinks);
            for (int i = 0; i < sources.Count; i++)
            {
                try
                {
                    sources[i].Bind(this);
                }
                catch (Exception ex)
                {
                    failed.Add(sources[i]);
                    Log.Error("Source setup failed on " + sources[i].Owner, ex);
                }
            }
        }

        internal float Read(int index)
        {
            return written[index] ? current[index] : previous[index];
        }

        /// <summary>Several sources may write one variable: the largest value wins.</summary>
        internal void Write(int index, float value)
        {
            if (!written[index])
            {
                current[index] = value;
                written[index] = true;
            }
            else if (value > current[index])
            {
                current[index] = value;
            }
        }

        /// <summary>Value of a variable as last completed, for display and logs.</summary>
        internal float Peek(int index)
        {
            return previous[index];
        }

        /// <summary>View directions received for this machine's anglometers (MP host).</summary>
        internal int RemoteDirectionCount()
        {
            int count = 0;
            for (int i = 0; i < sources.Count; i++)
            {
                Sources.AnglometerSource anglometer = sources[i] as Sources.AnglometerSource;
                if (anglometer != null)
                {
                    count += anglometer.RemoteCount;
                }
            }
            return count;
        }

        internal T FindSource<T>(BlockBehaviour block) where T : class
        {
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i].Owner == block)
                {
                    return sources[i] as T;
                }
            }
            return null;
        }

        private void OnEnable()
        {
            if (!live.Contains(this))
            {
                live.Add(this);
            }
        }

        private void OnDisable()
        {
            live.Remove(this);
        }

        private void OnDestroy()
        {
            live.Remove(this);
            for (int i = 0; i < sinks.Count; i++)
            {
                try
                {
                    sinks[i].Release();
                }
                catch (Exception)
                {
                    // The blocks are being destroyed with us; nothing left to give back.
                }
            }
        }

        private void FixedUpdate()
        {
            if (Machine == null || !Machine.isSimulating || !Machine.isReady)
            {
                return;
            }

            Array.Clear(written, 0, written.Length);

            for (int i = 0; i < sources.Count; i++)
            {
                AnalogSource source = sources[i];
                if (failed.Contains(source))
                {
                    continue;
                }
                try
                {
                    source.Step(this);
                }
                catch (Exception ex)
                {
                    failed.Add(source);
                    Log.Error("Source stopped on " + source.Owner, ex);
                }
            }

            // Variables nobody wrote this step read as 0 from now on.
            for (int i = 0; i < current.Length; i++)
            {
                if (!written[i])
                {
                    current[i] = 0f;
                    written[i] = true;
                }
            }

            for (int i = 0; i < sinks.Count; i++)
            {
                AnalogSink sink = sinks[i];
                if (failed.Contains(sink))
                {
                    continue;
                }
                try
                {
                    sink.Step(this);
                }
                catch (Exception ex)
                {
                    failed.Add(sink);
                    Log.Error("Sink stopped on " + sink.Owner, ex);
                    try
                    {
                        sink.Release();
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            Array.Copy(current, previous, current.Length);
        }
    }
}
