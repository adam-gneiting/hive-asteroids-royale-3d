using NUnit.Framework;
using UnityEngine;

namespace HiveAsteroids.Tests.Core
{
    public class ServiceLocatorTests
    {
        [SetUp]
        public void SetUp()
        {
            // Clear ServiceLocator before each test
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up after each test
            ServiceLocator.Clear();
        }

        [Test]
        public void ServiceLocator_RegisterService_CanRetrieveService()
        {
            // Arrange
            var testService = new TestService();

            // Act
            ServiceLocator.Register<ITestService>(testService);
            var retrieved = ServiceLocator.Get<ITestService>();

            // Assert
            Assert.IsNotNull(retrieved);
            Assert.AreEqual(testService, retrieved);
        }

        [Test]
        public void ServiceLocator_GetUnregisteredService_ReturnsNull()
        {
            // Act
            var service = ServiceLocator.Get<ITestService>();

            // Assert
            Assert.IsNull(service);
        }

        [Test]
        public void ServiceLocator_RegisterTwice_ReplacesService()
        {
            // Arrange
            var firstService = new TestService();
            var secondService = new TestService();

            // Act
            ServiceLocator.Register<ITestService>(firstService);
            ServiceLocator.Register<ITestService>(secondService);
            var retrieved = ServiceLocator.Get<ITestService>();

            // Assert
            Assert.AreEqual(secondService, retrieved);
            Assert.AreNotEqual(firstService, retrieved);
        }

        [Test]
        public void ServiceLocator_Unregister_RemovesService()
        {
            // Arrange
            var testService = new TestService();
            ServiceLocator.Register<ITestService>(testService);

            // Act
            ServiceLocator.Unregister<ITestService>();
            var retrieved = ServiceLocator.Get<ITestService>();

            // Assert
            Assert.IsNull(retrieved);
        }

        [Test]
        public void ServiceLocator_Has_ReturnsCorrectStatus()
        {
            // Arrange
            var testService = new TestService();

            // Act & Assert - Initially false
            Assert.IsFalse(ServiceLocator.Has<ITestService>());

            // Act & Assert - True after registration
            ServiceLocator.Register<ITestService>(testService);
            Assert.IsTrue(ServiceLocator.Has<ITestService>());

            // Act & Assert - False after unregistration
            ServiceLocator.Unregister<ITestService>();
            Assert.IsFalse(ServiceLocator.Has<ITestService>());
        }

        [Test]
        public void ServiceLocator_Count_ReturnsCorrectValue()
        {
            // Arrange
            var testService1 = new TestService();
            var testService2 = new SecondTestService();

            // Act & Assert - Initially 0
            Assert.AreEqual(0, ServiceLocator.Count);

            // Act & Assert - 1 after first registration
            ServiceLocator.Register<ITestService>(testService1);
            Assert.AreEqual(1, ServiceLocator.Count);

            // Act & Assert - 2 after second registration
            ServiceLocator.Register<ISecondTestService>(testService2);
            Assert.AreEqual(2, ServiceLocator.Count);

            // Act & Assert - 1 after unregistration
            ServiceLocator.Unregister<ITestService>();
            Assert.AreEqual(1, ServiceLocator.Count);
        }

        [Test]
        public void ServiceLocator_RegisterNull_ThrowsException()
        {
            // Act & Assert
            Assert.Throws<System.ArgumentNullException>(() =>
            {
                ServiceLocator.Register<ITestService>(null);
            });
        }

        // Test helper interface and class
        private interface ITestService { }
        private class TestService : ITestService { }

        private interface ISecondTestService { }
        private class SecondTestService : ISecondTestService { }
    }
}
