using System.Text;
using AnalogLink.Core;
using AnalogLink.Net;
using Modding;

namespace AnalogLink
{
    public class Mod : ModEntryPoint
    {
        public override void OnLoad()
        {
            CursorSync.Register();
            Events.OnBlockInit += SourceOptions.OnBlockInit;
            Events.OnMachineSimulationToggle += Router.OnMachineSimulationToggle;
            ModConsole.RegisterCommand("analoglink", Dump, "Lists the analog variables of simulating machines.");
        }

        private static void Dump(string[] args)
        {
            if (AnalogBus.Live.Count == 0)
            {
                ModConsole.Log("AnalogLink: no machine with analog variables is simulating here.");
                return;
            }
            for (int b = 0; b < AnalogBus.Live.Count; b++)
            {
                AnalogBus bus = AnalogBus.Live[b];
                StringBuilder text = new StringBuilder();
                text.AppendFormat("AnalogLink machine {0}: {1} sources, {2} driven inputs, {3} view directions received", bus.Machine != null ? bus.Machine.PlayerID.ToString() : "?", bus.SourceCount, bus.SinkCount, bus.RemoteDirectionCount());
                for (int i = 0; i < bus.VariableCount; i++)
                {
                    text.AppendFormat("\n  {0} = {1:0.000}", bus.NameOf(i), bus.Peek(i));
                }
                ModConsole.Log(text.ToString());
            }
        }
    }
}
