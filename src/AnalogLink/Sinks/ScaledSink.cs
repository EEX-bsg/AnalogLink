using System;
using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sinks
{
    /// <summary>
    /// Blocks that are on/off by themselves but have a strength setting (thrusters, water cannon, winch...):
    /// the key is held while the command is not zero, and the strength is scaled by the command's size.
    /// </summary>
    internal sealed class ScaledSink : AnalogSink
    {
        private const float OnThreshold = 0.02f;

        private readonly KeyChannel positive;
        private readonly KeyChannel negative;
        private readonly Action<float> scale;
        private float applied = 1f;

        public ScaledSink(BlockBehaviour block, KeyChannel positive, KeyChannel negative, Action<float> scale)
            : base(block)
        {
            this.positive = positive;
            this.negative = negative;
            this.scale = scale;
        }

        /// <summary>Scales a slider between lower (command 0) and its saved value (command 1).</summary>
        public static Action<float> Slider(MSlider slider, bool keepSliderMinimum)
        {
            if (slider == null)
            {
                return null;
            }
            float full = slider.Value;
            float lower = keepSliderMinimum ? Mathf.Min(slider.Min, full) : 0f;
            return f => slider.Value = Mathf.Lerp(lower, full, f);
        }

        protected override void Apply(AnalogBus bus)
        {
            float command = Command.Differential(positive, negative, bus);
            float size = Mathf.Abs(command);
            bool on = size > OnThreshold;
            if (positive != null)
            {
                positive.Hold(on && command > 0f);
            }
            if (negative != null)
            {
                negative.Hold(on && command < 0f);
            }
            SetScale(on ? size : 1f);
        }

        private void SetScale(float f)
        {
            // Sliders raise ValueChanged on every write: only write real changes.
            if (scale == null || Mathf.Abs(f - applied) < 0.002f)
            {
                return;
            }
            applied = f;
            scale(f);
        }

        public override void Release()
        {
            if (positive != null)
            {
                positive.Hold(false);
            }
            if (negative != null)
            {
                negative.Hold(false);
            }
            SetScale(1f);
        }
    }

    /// <summary>Everything else: the key is held while the value is at least 0.5.</summary>
    internal sealed class ThresholdSink : AnalogSink
    {
        private const float OnAt = 0.5f;
        private const float OffBelow = 0.45f;

        private readonly KeyChannel channel;
        private bool on;

        public ThresholdSink(BlockBehaviour block, KeyChannel channel)
            : base(block)
        {
            this.channel = channel;
        }

        protected override void Apply(AnalogBus bus)
        {
            float value = channel.Analog(bus);
            if (on ? value < OffBelow : value >= OnAt)
            {
                on = !on;
            }
            channel.Hold(on);
        }

        public override void Release()
        {
            channel.Hold(false);
            on = false;
        }
    }
}
