using System;
using System.Collections.Generic;
using AnalogLink.Core;
using AnalogLink.Sources;
using Modding;
using UnityEngine;

namespace AnalogLink.Net
{
    /// <summary>
    /// Anglometers in cursor / camera mode follow the view of the machine's owner. In MP global simulation
    /// the host runs the physics, so the owner sends its view direction (per anglometer) to the host.
    /// Message: (Block simulation anglometer, Vector3 direction).
    /// </summary>
    internal static class CursorSync
    {
        private static MessageType direction;

        /// <summary>Must run in OnLoad, in the same order on every game instance.</summary>
        public static void Register()
        {
            direction = ModNetworking.CreateMessageType(DataType.Block, DataType.Vector3);
            ModNetworking.Callbacks[direction] += OnDirection;
        }

        public static void Send(BlockBehaviour anglometer, Vector3 dir)
        {
            if (direction == null)
            {
                return;
            }
            ModNetworking.SendToHost(direction.CreateMessage(Modding.Blocks.Block.From(anglometer), dir));
        }

        private static void OnDirection(Message message)
        {
            try
            {
                if (!StatMaster.isHosting)
                {
                    return;
                }
                Modding.Blocks.Block block = message.GetData(0) as Modding.Blocks.Block;
                if (block == null || block.InternalObject == null || message.Sender == null)
                {
                    return;
                }
                BlockBehaviour behaviour = block.InternalObject;
                Machine machine = behaviour.ParentMachine;
                // Only the machine's own player may steer it.
                if (machine == null || machine.PlayerID != message.Sender.NetworkId || !machine.SimPhysics || machine.SimulationMachine == null)
                {
                    return;
                }
                AnalogBus bus = machine.SimulationMachine.GetComponent<AnalogBus>();
                if (bus == null)
                {
                    return;
                }
                AnglometerSource source = bus.FindSource<AnglometerSource>(behaviour);
                if (source != null)
                {
                    source.SetRemoteDirection((Vector3)message.GetData(1));
                }
            }
            catch (Exception ex)
            {
                Log.Error("Receiving a view direction failed", ex);
            }
        }
    }

    /// <summary>
    /// On a client whose own machine is simulated by the host: sends the view direction of every analog
    /// anglometer in cursor / camera mode. Lives on the simulation root and dies with it.
    /// </summary>
    public sealed class CursorSender : MonoBehaviour
    {
        private const float Interval = 0.05f;

        private readonly List<BlockBehaviour> anglometers = new List<BlockBehaviour>();
        private float next;

        internal static void Attach(Machine machine)
        {
            List<BlockBehaviour> found = new List<BlockBehaviour>();
            List<BlockBehaviour> blocks = machine.SimulationBlocks;
            for (int i = 0; i < blocks.Count; i++)
            {
                AnglometerBlock anglometer = blocks[i] as AnglometerBlock;
                if (anglometer == null)
                {
                    continue;
                }
                SourceOptions options = anglometer.GetComponent<SourceOptions>();
                if (options == null || !options.Enabled || Mappers.Variables(SourceKinds.EmulateKey(anglometer)).Count == 0)
                {
                    continue;
                }
                found.Add(anglometer);
            }
            if (found.Count == 0)
            {
                return;
            }
            CursorSender sender = machine.SimulationMachine.gameObject.AddComponent<CursorSender>();
            sender.anglometers.AddRange(found);
        }

        private void Update()
        {
            if (Time.unscaledTime < next)
            {
                return;
            }
            next = Time.unscaledTime + Interval;
            for (int i = 0; i < anglometers.Count; i++)
            {
                BlockBehaviour block = anglometers[i];
                if (block == null)
                {
                    continue;
                }
                MMenu alignment = Mappers.Find<MMenu>(block, "alignment");
                int mode = alignment != null ? alignment.Value : 0;
                if (!AnglometerSource.UsesView(mode))
                {
                    continue;
                }
                MSlider bias = Mappers.Find<MSlider>(block, "cursor-bias");
                Vector3 dir;
                if (ViewMath.TryDirection(block, mode, bias != null ? bias.Value : 1f, out dir))
                {
                    try
                    {
                        CursorSync.Send(block, dir);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Sending a view direction failed", ex);
                        enabled = false;
                        return;
                    }
                }
            }
        }
    }
}
