using NUnit.Framework;
using System;

namespace HiveAsteroids.Tests.Core
{
    public class EventBusTests
    {
        private EventBus eventBus;

        [SetUp]
        public void SetUp()
        {
            eventBus = new EventBus();
        }

        [TearDown]
        public void TearDown()
        {
            eventBus.Clear();
        }

        [Test]
        public void EventBus_SubscribeToEvent_ReceivesEventWhenFired()
        {
            // Arrange
            bool callbackFired = false;
            object receivedData = null;

            // Act
            eventBus.Subscribe("TestEvent", (data) =>
            {
                callbackFired = true;
                receivedData = data;
            });
            eventBus.Fire("TestEvent", "test data");

            // Assert
            Assert.IsTrue(callbackFired);
            Assert.AreEqual("test data", receivedData);
        }

        [Test]
        public void EventBus_UnsubscribeFromEvent_NoLongerReceivesEvents()
        {
            // Arrange
            bool callbackFired = false;

            // Act
            var unsubscribe = eventBus.Subscribe("TestEvent", (data) => callbackFired = true);
            unsubscribe();
            eventBus.Fire("TestEvent", null);

            // Assert
            Assert.IsFalse(callbackFired);
        }

        [Test]
        public void EventBus_MultipleSubscribers_AllReceiveEvent()
        {
            // Arrange
            int callback1Count = 0;
            int callback2Count = 0;
            int callback3Count = 0;

            // Act
            eventBus.Subscribe("TestEvent", (data) => callback1Count++);
            eventBus.Subscribe("TestEvent", (data) => callback2Count++);
            eventBus.Subscribe("TestEvent", (data) => callback3Count++);
            eventBus.Fire("TestEvent", null);

            // Assert
            Assert.AreEqual(1, callback1Count);
            Assert.AreEqual(1, callback2Count);
            Assert.AreEqual(1, callback3Count);
        }

        [Test]
        public void EventBus_DifferentEvents_OnlyCorrectCallbacksTriggered()
        {
            // Arrange
            bool event1Fired = false;
            bool event2Fired = false;

            // Act
            eventBus.Subscribe("Event1", (data) => event1Fired = true);
            eventBus.Subscribe("Event2", (data) => event2Fired = true);
            eventBus.Fire("Event1", null);

            // Assert
            Assert.IsTrue(event1Fired);
            Assert.IsFalse(event2Fired);
        }

        [Test]
        public void EventBus_FireNonExistentEvent_DoesNotThrow()
        {
            // Act & Assert
            Assert.DoesNotThrow(() => eventBus.Fire("NonExistent", null));
        }

        [Test]
        public void EventBus_SubscribeWithNullCallback_ThrowsError()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => eventBus.Subscribe("TestEvent", null));
        }

        [Test]
        public void EventBus_SubscribeWithEmptyEventName_ThrowsError()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() => eventBus.Subscribe("", (data) => { }));
            Assert.Throws<ArgumentException>(() => eventBus.Subscribe(null, (data) => { }));
        }

        [Test]
        public void EventBus_UnsubscribeTwice_DoesNotThrow()
        {
            // Arrange
            var unsubscribe = eventBus.Subscribe("TestEvent", (data) => { });

            // Act & Assert
            Assert.DoesNotThrow(() => unsubscribe());
            Assert.DoesNotThrow(() => unsubscribe());
        }

        [Test]
        public void EventBus_Clear_RemovesAllSubscriptions()
        {
            // Arrange
            bool callback1Fired = false;
            bool callback2Fired = false;
            eventBus.Subscribe("Event1", (data) => callback1Fired = true);
            eventBus.Subscribe("Event2", (data) => callback2Fired = true);

            // Act
            eventBus.Clear();
            eventBus.Fire("Event1", null);
            eventBus.Fire("Event2", null);

            // Assert
            Assert.IsFalse(callback1Fired);
            Assert.IsFalse(callback2Fired);
        }

        [Test]
        public void EventBus_SubscribeOnce_OnlyReceivesEventOnce()
        {
            // Arrange
            int callCount = 0;

            // Act
            eventBus.SubscribeOnce("TestEvent", (data) => callCount++);
            eventBus.Fire("TestEvent", null);
            eventBus.Fire("TestEvent", null);

            // Assert
            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void EventBus_GetSubscriberCount_ReturnsCorrectCount()
        {
            // Arrange
            eventBus.Subscribe("Event1", (data) => { });
            eventBus.Subscribe("Event1", (data) => { });
            eventBus.Subscribe("Event2", (data) => { });

            // Act
            int event1Count = eventBus.GetSubscriberCount("Event1");
            int event2Count = eventBus.GetSubscriberCount("Event2");

            // Assert
            Assert.AreEqual(2, event1Count);
            Assert.AreEqual(1, event2Count);
        }

        [Test]
        public void EventBus_GetEventNames_ReturnsCorrectArray()
        {
            // Arrange
            eventBus.Subscribe("PlayerSpawn", (data) => { });
            eventBus.Subscribe("PlayerDeath", (data) => { });

            // Act
            string[] eventNames = eventBus.GetEventNames();

            // Assert
            Assert.AreEqual(2, eventNames.Length);
            Assert.Contains("PlayerSpawn", eventNames);
            Assert.Contains("PlayerDeath", eventNames);
        }

        [Test]
        public void EventBus_HasSubscribers_ReturnsCorrectStatus()
        {
            // Arrange & Act - initial state
            bool hasSubscribersInitially = eventBus.HasSubscribers("TestEvent");

            // Arrange & Act - after subscribing
            var unsubscribe = eventBus.Subscribe("TestEvent", (data) => { });
            bool hasSubscribersAfterSubscribe = eventBus.HasSubscribers("TestEvent");

            // Arrange & Act - after unsubscribing
            unsubscribe();
            bool hasSubscribersAfterUnsubscribe = eventBus.HasSubscribers("TestEvent");

            // Assert
            Assert.IsFalse(hasSubscribersInitially);
            Assert.IsTrue(hasSubscribersAfterSubscribe);
            Assert.IsFalse(hasSubscribersAfterUnsubscribe);
        }

        [Test]
        public void EventBus_UnsubscribeAll_RemovesAllCallbacks()
        {
            // Arrange
            int callback1Count = 0;
            int callback2Count = 0;
            int callback3Count = 0;

            eventBus.Subscribe("TestEvent", (data) => callback1Count++);
            eventBus.Subscribe("TestEvent", (data) => callback2Count++);
            eventBus.Subscribe("TestEvent", (data) => callback3Count++);

            // Act - verify subscribers exist
            bool hasSubscribersBefore = eventBus.HasSubscribers("TestEvent");

            // Act - unsubscribe all
            eventBus.UnsubscribeAll("TestEvent");
            bool hasSubscribersAfter = eventBus.HasSubscribers("TestEvent");

            // Act - fire event after unsubscribing all
            eventBus.Fire("TestEvent", null);

            // Assert
            Assert.IsTrue(hasSubscribersBefore);
            Assert.IsFalse(hasSubscribersAfter);
            Assert.AreEqual(0, callback1Count);
            Assert.AreEqual(0, callback2Count);
            Assert.AreEqual(0, callback3Count);
        }
    }
}
