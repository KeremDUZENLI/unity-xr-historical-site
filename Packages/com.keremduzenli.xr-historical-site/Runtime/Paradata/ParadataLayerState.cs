using System;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Paradata
{
    public sealed class ParadataLayerState
    {
        private readonly bool[] visibilityFlags;

        public int LayerCount => visibilityFlags.Length;
        public bool AllowIndividualToggle { get; set; }

        public ParadataLayerState(int layerCount, bool allowIndividualToggle = true, bool defaultVisible = true)
        {
            if (layerCount < 0) throw new ArgumentOutOfRangeException(nameof(layerCount));

            visibilityFlags = new bool[layerCount];
            AllowIndividualToggle = allowIndividualToggle;

            for (int i = 0; i < layerCount; i++)
            {
                visibilityFlags[i] = defaultVisible;
            }
        }

        public bool IsVisible(int index)
        {
            return index >= 0 && index < visibilityFlags.Length && visibilityFlags[index];
        }

        public void SetAllVisible(bool visible)
        {
            for (int i = 0; i < visibilityFlags.Length; i++)
            {
                visibilityFlags[i] = visible;
            }
        }

        public void SetVisible(int index, bool visible)
        {
            if (index < 0 || index >= visibilityFlags.Length) return;
            visibilityFlags[index] = visible;
        }

        public void ToggleOrSelect(int index)
        {
            if (index < 0 || index >= visibilityFlags.Length) return;

            if (AllowIndividualToggle)
            {
                visibilityFlags[index] = !visibilityFlags[index];
                return;
            }

            for (int i = 0; i < visibilityFlags.Length; i++)
            {
                visibilityFlags[i] = i <= index;
            }
        }

        public bool StepBackward()
        {
            for (int i = visibilityFlags.Length - 1; i >= 1; i--)
            {
                if (visibilityFlags[i])
                {
                    visibilityFlags[i] = false;
                    visibilityFlags[0] = true;
                    return true;
                }
            }

            return false;
        }

        public bool StepForward()
        {
            for (int i = 0; i < visibilityFlags.Length; i++)
            {
                if (!visibilityFlags[i])
                {
                    visibilityFlags[i] = true;
                    return true;
                }
            }

            return false;
        }
    }
}
