/**
 * ServiceLocator Extended Tests - Coverage Completion
 * Testing has() and getServiceNames() methods
 */

const ServiceLocator = require('../../../../src/Core/Infrastructure/ServiceLocator');

describe('ServiceLocator - Extended Methods', () => {
  let serviceLocator;

  beforeEach(() => {
    serviceLocator = new ServiceLocator();
  });

  describe('Service Existence Checking', () => {
    test('ServiceLocator_Has_ReturnsTrueForRegisteredService', () => {
      const service = { name: 'TestService' };
      serviceLocator.register('TestService', service);

      expect(serviceLocator.has('TestService')).toBe(true);
    });

    test('ServiceLocator_Has_ReturnsFalseForUnregisteredService', () => {
      expect(serviceLocator.has('NonExistent')).toBe(false);
    });

    test('ServiceLocator_Has_ReturnsFalseAfterUnregister', () => {
      const service = { name: 'TestService' };
      serviceLocator.register('TestService', service);
      serviceLocator.unregister('TestService');

      expect(serviceLocator.has('TestService')).toBe(false);
    });
  });

  describe('Service Name Enumeration', () => {
    test('ServiceLocator_GetServiceNames_ReturnsEmptyArrayWhenNoServices', () => {
      const names = serviceLocator.getServiceNames();

      expect(names).toEqual([]);
      expect(names.length).toBe(0);
    });

    test('ServiceLocator_GetServiceNames_ReturnsAllRegisteredNames', () => {
      serviceLocator.register('Service1', { id: 1 });
      serviceLocator.register('Service2', { id: 2 });
      serviceLocator.register('Service3', { id: 3 });

      const names = serviceLocator.getServiceNames();

      expect(names).toContain('Service1');
      expect(names).toContain('Service2');
      expect(names).toContain('Service3');
      expect(names.length).toBe(3);
    });

    test('ServiceLocator_GetServiceNames_UpdatesAfterUnregister', () => {
      serviceLocator.register('Service1', { id: 1 });
      serviceLocator.register('Service2', { id: 2 });

      serviceLocator.unregister('Service1');

      const names = serviceLocator.getServiceNames();

      expect(names).not.toContain('Service1');
      expect(names).toContain('Service2');
      expect(names.length).toBe(1);
    });

    test('ServiceLocator_GetServiceNames_EmptyAfterClear', () => {
      serviceLocator.register('Service1', { id: 1 });
      serviceLocator.register('Service2', { id: 2 });

      serviceLocator.clear();

      const names = serviceLocator.getServiceNames();

      expect(names).toEqual([]);
      expect(names.length).toBe(0);
    });
  });
});
