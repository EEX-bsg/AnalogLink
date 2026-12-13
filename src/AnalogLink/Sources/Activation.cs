using AnalogLink.Core;

namespace AnalogLink.Sources
{
    /// <summary>
    /// The "non-automatic" / "hold to activate" behaviour shared by the vanilla sensors, read from the
    /// activate key without calling the key's Emulation* methods (they keep per-frame state that the
    /// block itself depends on).
    /// </summary>
    internal sealed class Activation
    {
        private readonly MToggle nonAuto;
        private readonly MToggle hold;
        private readonly MKey key;
        private KeyChannel channel;
        private bool last;
        private bool toggled;

        public Activation(BlockBehaviour block)
        {
            nonAuto = Mappers.Find<MToggle>(block, "non-automatic");
            hold = Mappers.Find<MToggle>(block, "hold-to-activate");
            key = Mappers.Key(block, "activate");
        }

        public void Bind(AnalogBus bus)
        {
            if (key != null)
            {
                channel = new KeyChannel(key, bus);
            }
        }

        public bool Detecting(AnalogBus bus)
        {
            if (nonAuto == null || !nonAuto.IsActive || channel == null)
            {
                return true;
            }
            bool held = channel.Value(bus) >= 0.5f;
            bool pressed = held && !last;
            last = held;
            if (hold == null || hold.IsActive)
            {
                return held;
            }
            if (pressed)
            {
                toggled = !toggled;
            }
            return toggled;
        }
    }
}
