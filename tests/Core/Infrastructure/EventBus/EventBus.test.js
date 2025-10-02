/**
 * EventBus Tests - Week 1 Day 2
 * TDD Red-Green-Refactor Cycle
 *
 * Test Coverage Target: 90%+
 */

const EventBus = require('../../../../src/Core/Infrastructure/EventBus');

describe('EventBus', () => {
  let eventBus;

  beforeEach(() => {
    // Clean slate for each test
    eventBus = new EventBus();
  });

  describe('Subscribe and Fire', () => {
    test('EventBus_SubscribeToEvent_ReceivesEventWhenFired', () => {
    // Arrange
    const callback = jest.fn();

    // Act
    eventBus.subscribe('TestEvent', callback);
    eventBus.fire('TestEvent', { data: 'test' });

    // Assert
    expect(callback).toHaveBeenCalledWith({ data: 'test' });
    expect(callback).toHaveBeenCalledTimes(1);
    });

    test('EventBus_UnsubscribeFromEvent_NoLongerReceivesEvents', () => {
    const callback = jest.fn();
    const unsubscribe = eventBus.subscribe('TestEvent', callback);

    unsubscribe();
    eventBus.fire('TestEvent', { data: 'test' });

    expect(callback).not.toHaveBeenCalled();
    });

    test('EventBus_MultipleSubscribers_AllReceiveEvent', () => {
    const callback1 = jest.fn();
    const callback2 = jest.fn();
    const callback3 = jest.fn();

    eventBus.subscribe('TestEvent', callback1);
    eventBus.subscribe('TestEvent', callback2);
    eventBus.subscribe('TestEvent', callback3);

    eventBus.fire('TestEvent', { value: 42 });

    expect(callback1).toHaveBeenCalledWith({ value: 42 });
    expect(callback2).toHaveBeenCalledWith({ value: 42 });
    expect(callback3).toHaveBeenCalledWith({ value: 42 });
    });
  });

  describe('Multiple Events', () => {
    test('EventBus_DifferentEvents_OnlyCorrectCallbacksTriggered', () => {
    const callback1 = jest.fn();
      const callback2 = jest.fn();

      eventBus.subscribe('Event1', callback1);
      eventBus.subscribe('Event2', callback2);

      eventBus.fire('Event1', { type: 'first' });

      expect(callback1).toHaveBeenCalledWith({ type: 'first' });
      expect(callback2).not.toHaveBeenCalled();
    
    });

    test('EventBus_SameCallbackMultipleEvents_ReceivesBoth', () => {
    const callback = jest.fn();

      eventBus.subscribe('Event1', callback);
      eventBus.subscribe('Event2', callback);

      eventBus.fire('Event1', { id: 1 });
      eventBus.fire('Event2', { id: 2 });

      expect(callback).toHaveBeenCalledTimes(2);
      expect(callback).toHaveBeenNthCalledWith(1, { id: 1 });
      expect(callback).toHaveBeenNthCalledWith(2, { id: 2 });
    
    });
  });

  describe('Edge Cases', () => {
    test('EventBus_FireNonExistentEvent_DoesNotThrow', () => {
    eventBus.fire('NonExistent', { data: 'test' });
    
    });

    test('EventBus_SubscribeWithNullCallback_ThrowsError', () => {
      expect(() => {
        eventBus.subscribe('TestEvent', null);
      }).toThrow('Callback must be a function');
    });

    test('EventBus_SubscribeWithEmptyEventName_ThrowsError', () => {
      expect(() => {
        eventBus.subscribe('', jest.fn());
      }).toThrow('Event name cannot be empty');
    });

    test('EventBus_UnsubscribeTwice_DoesNotThrow', () => {
    const unsubscribe = eventBus.subscribe('TestEvent', jest.fn());
      unsubscribe();
      unsubscribe(); // Second call should be safe
    
    });

    test('EventBus_FireWithNoData_CallbackReceivesUndefined', () => {
    const callback = jest.fn();
      eventBus.subscribe('TestEvent', callback);
      eventBus.fire('TestEvent');

      expect(callback).toHaveBeenCalledWith(undefined);
    
    });
  });

  describe('Unsubscribe Variants', () => {
    test('EventBus_UnsubscribeByEventName_RemovesAllCallbacks', () => {
    const callback1 = jest.fn();
      const callback2 = jest.fn();

      eventBus.subscribe('TestEvent', callback1);
      eventBus.subscribe('TestEvent', callback2);

      eventBus.unsubscribeAll('TestEvent');
      eventBus.fire('TestEvent', { data: 'test' });

      expect(callback1).not.toHaveBeenCalled();
      expect(callback2).not.toHaveBeenCalled();
    
    });

    test('EventBus_Clear_RemovesAllSubscriptions', () => {
    const callback1 = jest.fn();
      const callback2 = jest.fn();

      eventBus.subscribe('Event1', callback1);
      eventBus.subscribe('Event2', callback2);

      eventBus.clear();

      eventBus.fire('Event1', { data: 'test' });
      eventBus.fire('Event2', { data: 'test' });

      expect(callback1).not.toHaveBeenCalled();
      expect(callback2).not.toHaveBeenCalled();
    
    });
  });

  describe('Performance', () => {
    test('EventBus_1000Subscriptions_CompletesFast', () => {
    const start = performance.now();

      for (let i = 0; i < 1000; i++) {
        eventBus.subscribe(`Event${i}`, jest.fn());
      }

      const duration = performance.now() - start;
      expect(duration).toBeLessThan(100); // Should complete in <100ms
    
    });

    test('EventBus_Fire100Subscribers_CompletesFast', () => {
    const callbacks = [];
      for (let i = 0; i < 100; i++) {
        const cb = jest.fn();
        callbacks.push(cb);
        eventBus.subscribe('TestEvent', cb);
      }

      const start = performance.now();
      eventBus.fire('TestEvent', { data: 'test' });
      const duration = performance.now() - start;

      expect(duration).toBeLessThan(50); // Should complete in <50ms
      callbacks.forEach(cb => {
        expect(cb).toHaveBeenCalledTimes(1);
      });
    
    });
  });

  describe('Error Handling', () => {
    test('EventBus_CallbackThrowsError_OtherCallbacksStillExecute', () => {
    const callback1 = jest.fn(() => { throw new Error('Test error'); });
      const callback2 = jest.fn();
      const callback3 = jest.fn();

      eventBus.subscribe('TestEvent', callback1);
      eventBus.subscribe('TestEvent', callback2);
      eventBus.subscribe('TestEvent', callback3);

      eventBus.fire('TestEvent', { data: 'test' });

      expect(callback1).toHaveBeenCalled();
      expect(callback2).toHaveBeenCalled();
      expect(callback3).toHaveBeenCalled();
    
    });
  });

  describe('Once Subscriptions', () => {
    test('EventBus_SubscribeOnce_OnlyReceivesEventOnce', () => {
    const callback = jest.fn();

      eventBus.once('TestEvent', callback);

      eventBus.fire('TestEvent', { count: 1 });
      eventBus.fire('TestEvent', { count: 2 });

      expect(callback).toHaveBeenCalledTimes(1);
      expect(callback).toHaveBeenCalledWith({ count: 1 });
    
    });
  });

  describe('Event Introspection', () => {
    test('EventBus_GetSubscriberCount_ReturnsCorrectCount', () => {
    eventBus.subscribe('TestEvent', jest.fn());
      eventBus.subscribe('TestEvent', jest.fn());
      eventBus.subscribe('TestEvent', jest.fn());

      const count = eventBus.getSubscriberCount('TestEvent');
      expect(count).toBe(3);
    
    });

    test('EventBus_GetEventNames_ReturnsAllEventNames', () => {
    eventBus.subscribe('Event1', jest.fn());
      eventBus.subscribe('Event2', jest.fn());
      eventBus.subscribe('Event3', jest.fn());

      const names = eventBus.getEventNames();
      expect(names).toContain('Event1');
      expect(names).toContain('Event2');
      expect(names).toContain('Event3');
      expect(names.length).toBe(3);
    
    });
  });
});
