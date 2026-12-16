using System;

namespace KeremDuzenli.XrHistoricalSite.Runtime.Panorama
{
    public enum PanoramaEngineFilter
    {
        Both = 0,
        PrimaryOnly = 1,
        SecondaryOnly = 2
    }

    public sealed class PanoramaSequenceState
    {
        public int ViewpointCount { get; }
        public int TotalSteps => ViewpointCount * 2;
        public int SequenceIndex { get; private set; }
        public PanoramaEngineFilter ActiveFilter { get; private set; }

        public int CurrentViewpointIndex => TotalSteps > 0 ? SequenceIndex / 2 : 0;
        public bool IsSecondaryActive => (SequenceIndex % 2) == 1;
        public bool IsPrimaryEnabled => ActiveFilter != PanoramaEngineFilter.SecondaryOnly;
        public bool IsSecondaryEnabled => ActiveFilter != PanoramaEngineFilter.PrimaryOnly;
        public int ActiveHudCellIndex => (IsSecondaryActive ? ViewpointCount : 0) + CurrentViewpointIndex;

        public PanoramaSequenceState(int viewpointCount, PanoramaEngineFilter initialFilter = PanoramaEngineFilter.Both)
        {
            if (viewpointCount < 0) throw new ArgumentOutOfRangeException(nameof(viewpointCount));

            ViewpointCount = viewpointCount;
            ActiveFilter = initialFilter;
            SequenceIndex = initialFilter == PanoramaEngineFilter.SecondaryOnly && TotalSteps > 1 ? 1 : 0;
        }

        public bool IsEngineAllowed(bool useSecondary)
        {
            if (ActiveFilter == PanoramaEngineFilter.PrimaryOnly) return !useSecondary;
            if (ActiveFilter == PanoramaEngineFilter.SecondaryOnly) return useSecondary;
            return true;
        }

        public bool Step(int stepDirection)
        {
            if (TotalSteps == 0) return false;

            int previousViewpoint = CurrentViewpointIndex;
            int direction = stepDirection >= 0 ? 1 : -1;

            for (int offset = 1; offset <= TotalSteps; offset++)
            {
                int candidate = (SequenceIndex + (offset * direction) + (TotalSteps * TotalSteps)) % TotalSteps;
                if (IsEngineAllowed((candidate % 2) == 1))
                {
                    SequenceIndex = candidate;
                    break;
                }
            }

            return CurrentViewpointIndex != previousViewpoint;
        }

        public bool SelectEngine(bool useSecondary)
        {
            if (TotalSteps == 0 || !IsEngineAllowed(useSecondary)) return false;

            int targetIndex = (CurrentViewpointIndex * 2) + (useSecondary ? 1 : 0);
            if (SequenceIndex == targetIndex) return false;

            SequenceIndex = targetIndex;
            return true;
        }

        public bool SelectViewpoint(int viewpointIndex, bool useSecondary)
        {
            if (TotalSteps == 0 || viewpointIndex < 0 || viewpointIndex >= ViewpointCount) return false;
            if (!IsEngineAllowed(useSecondary)) return false;

            int previousViewpoint = CurrentViewpointIndex;
            SequenceIndex = (viewpointIndex * 2) + (useSecondary ? 1 : 0);
            return CurrentViewpointIndex != previousViewpoint;
        }

        public void SetEngineFilter(PanoramaEngineFilter targetFilter)
        {
            if (TotalSteps == 0) return;

            ActiveFilter = targetFilter;
            int viewpointIndex = CurrentViewpointIndex;

            if (ActiveFilter == PanoramaEngineFilter.PrimaryOnly)
            {
                SequenceIndex = viewpointIndex * 2;
            }
            else if (ActiveFilter == PanoramaEngineFilter.SecondaryOnly)
            {
                SequenceIndex = (viewpointIndex * 2) + 1;
            }
        }

        public PanoramaEngineFilter ToggleEngineFilterLock(PanoramaEngineFilter targetFilter)
        {
            if (TotalSteps == 0) return ActiveFilter;

            PanoramaEngineFilter nextFilter = ActiveFilter == targetFilter
                ? PanoramaEngineFilter.Both
                : targetFilter;
            SetEngineFilter(nextFilter);
            return ActiveFilter;
        }
    }
}
