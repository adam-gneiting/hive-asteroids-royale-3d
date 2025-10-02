/**
 * EventBus Extended Tests - Coverage Completion
 * Testing hasSubscribers() method
 */

const EventBus = require('../../../../src/Core/Infrastructure/EventBus');

describe('EventBus - Extended Methods', () => {
  let eventBus;

  beforeEach(() => {
    eventBus = new EventBus();
  });

  describe('Subscriber Existence Checking', () => {
    test('EventBus_HasSubscribers_ReturnsTrueWhenSubscribersExist', () => {
      eventBus.subscribe('TestEvent', jest.fn());

      expect(eventBus.hasSubscribers('TestEvent')).toBe(true);
    });

    test('EventBus_HasSubscribers_ReturnsFalseWhenNoSubscribers', () => {
      expect(eventBus.hasSubscribers('NonExistent')).toBe(false);
    });

    test('EventBus_HasSubscribers_ReturnsFalseAfterUnsubscribeAll', () => {
      eventBus.subscribe('TestEvent', jest.fn());
      eventBus.unsubscribeAll('TestEvent');

      expect(eventBus.hasSubscribers('TestEvent')).toBe(false);
    });

    test('EventBus_HasSubscribers_ReturnsFalseAfterClear', () => {
      eventBus.subscribe('TestEvent', jest.fn());
      eventBus.clear();

      expect(eventBus.hasSubscribers('TestEvent')).toBe(false);
    });
  });

  describe('Error Logging', () => {
    test('EventBus_CallbackError_LogsToConsole', () => {
      const consoleErrorSpy = jest.spyOn(console, 'error').mockImplementation();
      const errorCallback = jest.fn(() => { throw new Error('Test error'); });
      const normalCallback = jest.fn();

      eventBus.subscribe('TestEvent', errorCallback);
      eventBus.subscribe('TestEvent', normalCallback);

      eventBus.fire('TestEvent', { data: 'test' });

      expect(consoleErrorSpy).toHaveBeenCalled();
      expect(normalCallback).toHaveBeenCalled(); // Other callbacks still execute

      consoleErrorSpy.mockRestore();
    });
  });
});
