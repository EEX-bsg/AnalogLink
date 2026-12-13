using System;
using UnityEngine;

namespace AnalogLink.Core
{
    /// <summary>
    /// Mapper items AnalogLink adds to vanilla logic blocks that have an emulate key.
    /// Save keys (bmt-al-*) are a public contract: machines saved with them must keep loading.
    /// </summary>
    public sealed class SourceOptions : MonoBehaviour
    {
        public const string AnalogKey = "al-analog";
        public const string MinKey = "al-min";
        public const string MaxKey = "al-max";

        private MToggle analog;
        private MSlider min;
        private MSlider max;
        private bool initialised;

        public bool Enabled
        {
            get { return analog != null && analog.IsActive; }
        }

        /// <summary>Lower end of the measured range (only for blocks that have one).</summary>
        public float Min
        {
            get { return min != null ? min.Value : 0f; }
        }

        public float Max
        {
            get { return max != null ? max.Value : 1f; }
        }

        /// <summary>Events.OnBlockInit: runs for building and simulation blocks, just before OnLoad.</summary>
        public static void OnBlockInit(Modding.Blocks.Block block)
        {
            // Called for every block of every mod: never let an exception reach other subscribers.
            try
            {
                BlockBehaviour behaviour = block.InternalObject;
                if (behaviour == null)
                {
                    return;
                }
                Range range;
                if (!SourceKinds.TryGetRange(behaviour, out range))
                {
                    return;
                }
                // The simulation block is a copy of the building block and may already carry the component.
                SourceOptions options = behaviour.GetComponent<SourceOptions>();
                if (options == null)
                {
                    options = behaviour.gameObject.AddComponent<SourceOptions>();
                }
                options.Initialise(behaviour, range);
            }
            catch (Exception ex)
            {
                Log.Error("Adding analog options failed", ex);
            }
        }

        private void Initialise(BlockBehaviour block, Range range)
        {
            // Not serialized: the simulation copy starts uninitialised and adds its own mapper items.
            if (initialised)
            {
                return;
            }
            initialised = true;

            analog = block.AddToggle("Analog Output", AnalogKey, false);
            if (range.HasRange)
            {
                min = block.AddSliderUnclamped("Analog 0 at", MinKey, range.DefaultMin, range.SliderMin, range.SliderMax, string.Empty, range.Suffix);
                max = block.AddSliderUnclamped("Analog 1 at", MaxKey, range.DefaultMax, range.SliderMin, range.SliderMax, string.Empty, range.Suffix);
                analog.Toggled += OnAnalogToggled;
                UpdateVisibility(false);
            }
        }

        private void Start()
        {
            // OnLoad has run by now.
            UpdateVisibility(Enabled);
        }

        private void OnDestroy()
        {
            if (analog != null)
            {
                analog.Toggled -= OnAnalogToggled;
            }
        }

        private void OnAnalogToggled(bool active)
        {
            UpdateVisibility(active);
        }

        private void UpdateVisibility(bool show)
        {
            if (min != null)
            {
                min.DisplayInMapper = show;
            }
            if (max != null)
            {
                max.DisplayInMapper = show;
            }
        }
    }

    /// <summary>Range sliders a source kind offers. Blocks with a natural 0-1 meaning have none.</summary>
    internal struct Range
    {
        public bool HasRange;
        public float DefaultMin;
        public float DefaultMax;
        public float SliderMin;
        public float SliderMax;
        public string Suffix;

        public static Range None
        {
            get { return new Range(); }
        }

        public static Range Of(float defaultMin, float defaultMax, float sliderMin, float sliderMax, string suffix)
        {
            Range r = new Range();
            r.HasRange = true;
            r.DefaultMin = defaultMin;
            r.DefaultMax = defaultMax;
            r.SliderMin = sliderMin;
            r.SliderMax = sliderMax;
            r.Suffix = suffix;
            return r;
        }
    }
}
