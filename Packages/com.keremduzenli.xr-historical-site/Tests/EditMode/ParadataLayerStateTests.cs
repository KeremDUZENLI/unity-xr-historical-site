using System;
using KeremDuzenli.XrHistoricalSite.Runtime.Paradata;
using NUnit.Framework;

namespace KeremDuzenli.XrHistoricalSite.Tests
{
    public sealed class ParadataLayerStateTests
    {
        [Test]
        public void Constructor_NegativeLayerCount_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ParadataLayerState(-1));
        }

        [Test]
        public void ToggleOrSelect_IndividualMode_TogglesTargetLayerOnly()
        {
            ParadataLayerState state = new ParadataLayerState(4, allowIndividualToggle: true, defaultVisible: true);

            state.ToggleOrSelect(2);

            Assert.IsTrue(state.IsVisible(0));
            Assert.IsTrue(state.IsVisible(1));
            Assert.IsFalse(state.IsVisible(2));
            Assert.IsTrue(state.IsVisible(3));
        }

        [Test]
        public void ToggleOrSelect_CumulativeMode_EnablesUpToTargetIndex()
        {
            ParadataLayerState state = new ParadataLayerState(4, allowIndividualToggle: false, defaultVisible: true);

            state.ToggleOrSelect(1);

            Assert.IsTrue(state.IsVisible(0));
            Assert.IsTrue(state.IsVisible(1));
            Assert.IsFalse(state.IsVisible(2));
            Assert.IsFalse(state.IsVisible(3));
        }

        [Test]
        public void StepBackward_HidesHighestVisibleUpperLayerAndKeepsBaseVisible()
        {
            ParadataLayerState state = new ParadataLayerState(4, allowIndividualToggle: true, defaultVisible: true);

            Assert.IsTrue(state.StepBackward());
            Assert.IsFalse(state.IsVisible(3));
            Assert.IsTrue(state.StepBackward());
            Assert.IsFalse(state.IsVisible(2));
            Assert.IsTrue(state.StepBackward());
            Assert.IsFalse(state.IsVisible(1));
            Assert.IsTrue(state.IsVisible(0));
            Assert.IsFalse(state.StepBackward());
        }

        [Test]
        public void StepForward_RevealsLowestHiddenLayerSequentially()
        {
            ParadataLayerState state = new ParadataLayerState(4, allowIndividualToggle: true, defaultVisible: false);
            state.SetVisible(0, true);

            Assert.IsTrue(state.StepForward());
            Assert.IsTrue(state.IsVisible(1));
            Assert.IsFalse(state.IsVisible(2));
            Assert.IsTrue(state.StepForward());
            Assert.IsTrue(state.IsVisible(2));
            Assert.IsTrue(state.StepForward());
            Assert.IsTrue(state.IsVisible(3));
            Assert.IsFalse(state.StepForward());
        }
    }
}
