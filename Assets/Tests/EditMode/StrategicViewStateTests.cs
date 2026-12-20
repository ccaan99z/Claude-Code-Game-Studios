using AirRTS.CameraSystem;
using NUnit.Framework;

namespace AirRTS.Tests
{
    public class StrategicViewStateTests
    {
        [Test]
        public void CrossingEnterHeight_TurnsStrategicOn()
        {
            var state = new StrategicViewState(2800f, 2500f);
            Assert.IsFalse(state.Update(2799f));
            Assert.IsTrue(state.Update(2800f));
            Assert.IsTrue(state.IsStrategic);
        }

        [Test]
        public void BetweenExitAndEnter_KeepsPreviousView()
        {
            var state = new StrategicViewState(2800f, 2500f);
            state.Update(2600f);
            Assert.IsFalse(state.IsStrategic, "Must not enter below the enter height");
            state.Update(3000f);
            state.Update(2600f);
            Assert.IsTrue(state.IsStrategic, "Must not leave above the exit height");
        }

        [Test]
        public void DroppingBelowExitHeight_TurnsStrategicOff_AndRaisesEvent()
        {
            var state = new StrategicViewState(2800f, 2500f);
            int events = 0;
            bool last = false;
            state.Changed += v => { events++; last = v; };
            state.Update(3000f);
            state.Update(2499f);
            Assert.AreEqual(2, events);
            Assert.IsFalse(last);
        }

        [Test]
        public void ExitAboveEnter_IsRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new StrategicViewState(2500f, 2800f));
        }
    }
}
