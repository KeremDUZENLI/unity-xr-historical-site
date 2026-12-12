using System;
using KeremDuzenli.XrHistoricalSite.Runtime.Panorama;
using NUnit.Framework;

namespace KeremDuzenli.XrHistoricalSite.Tests
{
    public sealed class PanoramaSequenceStateTests
    {
        [Test]
        public void Constructor_NegativeViewpointCount_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PanoramaSequenceState(-1));
        }

        [Test]
        public void Step_BothFilter_AlternatesEnginesBeforeAdvancingViewpoint()
        {
            PanoramaSequenceState state = new PanoramaSequenceState(5, PanoramaEngineFilter.Both);

            Assert.AreEqual(0, state.CurrentViewpointIndex);
            Assert.IsFalse(state.IsSecondaryActive);

            bool viewpointChangedFirst = state.Step(1);
            Assert.IsFalse(viewpointChangedFirst);
            Assert.AreEqual(0, state.CurrentViewpointIndex);
            Assert.IsTrue(state.IsSecondaryActive);
            Assert.AreEqual(5, state.ActiveHudCellIndex);

            bool viewpointChangedSecond = state.Step(1);
            Assert.IsTrue(viewpointChangedSecond);
            Assert.AreEqual(1, state.CurrentViewpointIndex);
            Assert.IsFalse(state.IsSecondaryActive);
            Assert.AreEqual(1, state.ActiveHudCellIndex);
        }

        [Test]
        public void ToggleEngineFilterLock_PrimaryOnly_SkipsSecondaryAndWrapsCleanly()
        {
            PanoramaSequenceState state = new PanoramaSequenceState(3, PanoramaEngineFilter.Both);
            state.SelectEngine(useSecondary: true);

            PanoramaEngineFilter appliedFilter = state.ToggleEngineFilterLock(PanoramaEngineFilter.PrimaryOnly);

            Assert.AreEqual(PanoramaEngineFilter.PrimaryOnly, appliedFilter);
            Assert.IsFalse(state.IsSecondaryActive);
            Assert.IsTrue(state.IsPrimaryEnabled);
            Assert.IsFalse(state.IsSecondaryEnabled);
            Assert.IsFalse(state.SelectEngine(useSecondary: true));

            Assert.IsTrue(state.Step(-1));
            Assert.AreEqual(2, state.CurrentViewpointIndex);
            Assert.IsFalse(state.IsSecondaryActive);
        }

        [Test]
        public void ToggleEngineFilterLock_SameFilterTwice_RestoresBothMode()
        {
            PanoramaSequenceState state = new PanoramaSequenceState(3, PanoramaEngineFilter.Both);

            state.ToggleEngineFilterLock(PanoramaEngineFilter.SecondaryOnly);
            Assert.AreEqual(PanoramaEngineFilter.SecondaryOnly, state.ActiveFilter);

            state.ToggleEngineFilterLock(PanoramaEngineFilter.SecondaryOnly);
            Assert.AreEqual(PanoramaEngineFilter.Both, state.ActiveFilter);
            Assert.IsTrue(state.IsPrimaryEnabled);
            Assert.IsTrue(state.IsSecondaryEnabled);
        }
    }
}
