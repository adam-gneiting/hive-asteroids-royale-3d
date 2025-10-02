/**
 * ServiceLocator Tests - Week 1 Day 1
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 90%+
 */

const ServiceLocator = require('../../../../src/Core/Infrastructure/ServiceLocator');

describe('ServiceLocator', () => {
  let serviceLocator;

  beforeEach(() => {
    // Clean slate for each test
    serviceLocator = new ServiceLocator();
  });

  describe('Registration and Retrieval', () => {
    test('ServiceLocator_RegisterService_CanRetrieveService', () => {
      // Arrange
      const mockService = { name: 'TestService', doSomething: jest.fn() };

      // Act
      serviceLocator.register('TestService', mockService);
      const retrieved = serviceLocator.get('TestService');

      // Assert
      expect(retrieved).toBe(mockService);
    });

    test('ServiceLocator_GetUnregisteredService_ReturnsNull', () => {
      // Arrange
      // (no service registered)

      // Act
      const result = serviceLocator.get('NonExistentService');

      // Assert
      expect(result).toBeNull();
    });

    test('ServiceLocator_RegisterTwice_ReplacesService', () => {
      // Arrange
      const firstService = { name: 'First' };
      const secondService = { name: 'Second' };

      // Act
      serviceLocator.register('Service', firstService);
      serviceLocator.register('Service', secondService);
      const retrieved = serviceLocator.get('Service');

      // Assert
      expect(retrieved).toBe(secondService);
      expect(retrieved).not.toBe(firstService);
    });
  });

  describe('Edge Cases', () => {
    test('ServiceLocator_RegisterNull_ThrowsError', () => {
      expect(() => {
        serviceLocator.register('Service', null);
      }).toThrow('Service cannot be null or undefined');
    });

    test('ServiceLocator_RegisterUndefined_ThrowsError', () => {
      expect(() => {
        serviceLocator.register('Service', undefined);
      }).toThrow('Service cannot be null or undefined');
    });

    test('ServiceLocator_RegisterWithEmptyName_ThrowsError', () => {
      expect(() => {
        serviceLocator.register('', { name: 'Service' });
      }).toThrow('Service name cannot be empty');
    });

    test('ServiceLocator_GetWithEmptyName_ReturnsNull', () => {
      const result = serviceLocator.get('');
      expect(result).toBeNull();
    });
  });

  describe('Unregistration', () => {
    test('ServiceLocator_UnregisterService_CannotRetrieve', () => {
      const mockService = { name: 'TestService' };
      serviceLocator.register('TestService', mockService);
      serviceLocator.unregister('TestService');
      const retrieved = serviceLocator.get('TestService');
      expect(retrieved).toBeNull();
    });

    test('ServiceLocator_UnregisterNonExistent_DoesNotThrow', () => {
      expect(() => {
        serviceLocator.unregister('NonExistent');
      }).not.toThrow();
    });
  });

  describe('Multiple Services', () => {
    test('ServiceLocator_RegisterMultipleServices_AllRetrievable', () => {
      const service1 = { name: 'Service1' };
      const service2 = { name: 'Service2' };
      const service3 = { name: 'Service3' };

      serviceLocator.register('S1', service1);
      serviceLocator.register('S2', service2);
      serviceLocator.register('S3', service3);

      expect(serviceLocator.get('S1')).toBe(service1);
      expect(serviceLocator.get('S2')).toBe(service2);
      expect(serviceLocator.get('S3')).toBe(service3);
    });

    test('ServiceLocator_Clear_RemovesAllServices', () => {
      serviceLocator.register('S1', { name: 'Service1' });
      serviceLocator.register('S2', { name: 'Service2' });

      serviceLocator.clear();

      expect(serviceLocator.get('S1')).toBeNull();
      expect(serviceLocator.get('S2')).toBeNull();
    });
  });

  describe('Type Safety', () => {
    test('ServiceLocator_RegisterWithType_RetrievesCorrectType', () => {
      class TestService {
        constructor() {
          this.value = 42;
        }
      }

      const service = new TestService();
      serviceLocator.register('TestService', service);

      const retrieved = serviceLocator.get('TestService');
      expect(retrieved).toBeInstanceOf(TestService);
      expect(retrieved.value).toBe(42);
    });
  });

  describe('Performance', () => {
    test('ServiceLocator_1000Registrations_CompletesFast', () => {
      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        serviceLocator.register(`Service${i}`, { id: i });
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(100); // Should complete in <100ms
    });

    test('ServiceLocator_1000Retrievals_CompletesFast', () => {
      for (let i = 0; i < 1000; i++) {
        serviceLocator.register(`Service${i}`, { id: i });
      }

      const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        serviceLocator.get(`Service${i}`);
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(50); // Should complete in <50ms
    });
  });
});
