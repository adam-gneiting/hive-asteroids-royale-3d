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

        // Test helper interface and class
        private interface ITestService { }
        private class TestService : ITestService { }
    }
}
