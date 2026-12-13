using AnalogLink.Core;
using UnityEngine;

namespace AnalogLink.Sources
{
    /// <summary>
    /// Timer: 0 while stopped, rises 0→1 over the wait time, then 1 for the emulation time.
    /// The vanilla timer's phase is private, so the cycle is kept here with the same rules
    /// (TimerBlock.CheckKeys / EndCycle, 1.9.1-25590). In analog mode this cycle is the timer's output.
    /// </summary>
    internal sealed class TimerSource : AnalogSource
    {
        private enum Phase
        {
            Stopped,
            Waiting,
            Emulating
        }

        private readonly TimerBlock timer;
        private readonly MToggle auto;
        private readonly MToggle holdToActivate;
        private readonly MToggle canStop;
        private readonly MToggle loop;
        private KeyChannel activate;
        private Phase phase = Phase.Stopped;
        private float elapsed;
        private bool lastHeld;
        private bool started;

        public TimerSource(TimerBlock block, int[] outputs)
            : base(block, outputs)
        {
            timer = block;
            auto = timer.Auto;
            holdToActivate = timer.HoldToActivate;
            canStop = timer.CanStop;
            loop = timer.Loop;
        }

        public override void Bind(AnalogBus bus)
        {
            if (timer.ActivateKey != null)
            {
                activate = new KeyChannel(timer.ActivateKey, bus);
            }
        }

        protected override float Evaluate(AnalogBus bus)
        {
            if (auto != null && auto.IsActive)
            {
                if (!started)
                {
                    started = true;
                    StartCycle();
                }
            }
            else if (activate != null)
            {
                bool held = activate.Value(bus) >= 0.5f;
                bool pressed = held && !lastHeld;
                lastHeld = held;
                if (holdToActivate != null && holdToActivate.IsActive)
                {
                    if (!held)
                    {
                        Stop();
                    }
                    else if (pressed && phase == Phase.Stopped)
                    {
                        StartCycle();
                    }
                }
                else if (pressed)
                {
                    if (phase != Phase.Stopped)
                    {
                        if (canStop != null && canStop.IsActive)
                        {
                            Stop();
                        }
                    }
                    else
                    {
                        StartCycle();
                    }
                }
            }

            return Advance(Time.fixedDeltaTime);
        }

        private float Advance(float dt)
        {
            float wait = Mathf.Max(timer.WaitSlider.Value, 0f);
            float hold = Mathf.Max(timer.EmulationSlider.Value, 0f);
            switch (phase)
            {
                case Phase.Waiting:
                    elapsed += dt;
                    if (elapsed >= wait)
                    {
                        phase = Phase.Emulating;
                        elapsed = 0f;
                        return 1f;
                    }
                    return wait > 0f ? elapsed / wait : 1f;
                case Phase.Emulating:
                    elapsed += dt;
                    if (elapsed >= Mathf.Max(hold, dt))
                    {
                        if (loop != null && loop.IsActive)
                        {
                            StartCycle();
                        }
                        else
                        {
                            Stop();
                        }
                    }
                    return 1f;
                default:
                    return 0f;
            }
        }

        private void StartCycle()
        {
            phase = Phase.Waiting;
            elapsed = 0f;
        }

        private void Stop()
        {
            phase = Phase.Stopped;
            elapsed = 0f;
        }
    }
}
