/**
 * Zone State Machine
 * Manages finite state transitions for the Enhanced 3D Looping Zone
 */

import { ZoneState } from './Enhanced3DLoopingZone.js';

/**
 * Zone State Machine Controller
 * Handles state transitions and validates state changes
 */
export class ZoneStateMachine {
    constructor(zoneController) {
        this.zoneController = zoneController;
        this.currentState = ZoneState.STABLE;
        this.previousState = null;
        this.stateStartTime = 0;
        this.pendingTransition = null;

        // Define valid state transitions
        this.validTransitions = {
            [ZoneState.STABLE]: [ZoneState.COUNTDOWN],
            [ZoneState.COUNTDOWN]: [ZoneState.SHRINKING, ZoneState.STABLE],
            [ZoneState.SHRINKING]: [ZoneState.TRANSITIONING],
            [ZoneState.TRANSITIONING]: [ZoneState.STABLE]
        };

        // State handlers
        this.stateHandlers = {
            [ZoneState.STABLE]: new StablePhaseHandler(this),
            [ZoneState.COUNTDOWN]: new CountdownPhaseHandler(this),
            [ZoneState.SHRINKING]: new ShrinkingPhaseHandler(this),
            [ZoneState.TRANSITIONING]: new TransitionPhaseHandler(this)
        };

        // Bind event handlers
        this.onStateEnter = null;
        this.onStateExit = null;
        this.onStateUpdate = null;
    }

    /**
     * Initialize the state machine
     * @param {string} initialState - Initial state
     */
    initialize(initialState = ZoneState.STABLE) {
        this.currentState = initialState;
        this.stateStartTime = Date.now();
        this.enterState(initialState);
    }

    /**
     * Update the state machine
     * @param {number} deltaTime - Time since last update
     */
    update(deltaTime) {
        // Process pending transition
        if (this.pendingTransition) {
            this.executeTransition(this.pendingTransition);
            this.pendingTransition = null;
        }

        // Update current state handler
        const handler = this.stateHandlers[this.currentState];
        if (handler) {
            handler.update(deltaTime);
        }

        // Trigger update event
        if (this.onStateUpdate) {
            this.onStateUpdate(this.currentState, deltaTime);
        }
    }

    /**
     * Request a state transition
     * @param {string} newState - Target state
     * @returns {boolean} True if transition is valid
     */
    requestStateTransition(newState) {
        if (this.validateStateTransition(newState)) {
            this.pendingTransition = newState;
            return true;
        }

        console.warn(`Invalid state transition from ${this.currentState} to ${newState}`);
        return false;
    }

    /**
     * Validate if a state transition is allowed
     * @param {string} newState - Target state
     * @returns {boolean} True if transition is valid
     */
    validateStateTransition(newState) {
        const validTargets = this.validTransitions[this.currentState];
        return validTargets && validTargets.includes(newState);
    }

    /**
     * Execute a state transition
     * @param {string} newState - Target state
     */
    executeTransition(newState) {
        if (!this.validateStateTransition(newState)) {
            return false;
        }

        const oldState = this.currentState;

        // Exit current state
        this.exitState(oldState);

        // Update state
        this.previousState = oldState;
        this.currentState = newState;
        this.stateStartTime = Date.now();

        // Enter new state
        this.enterState(newState);

        // Update zone configuration
        this.updateZoneConfiguration();

        // Trigger transition event
        if (this.zoneController.onStateChanged) {
            this.zoneController.onStateChanged(oldState, newState);
        }

        console.log(`Zone state transition: ${oldState} -> ${newState}`);
        return true;
    }

    /**
     * Enter a new state
     * @param {string} state - State to enter
     */
    enterState(state) {
        const handler = this.stateHandlers[state];
        if (handler) {
            handler.onEnter();
        }

        if (this.onStateEnter) {
            this.onStateEnter(state);
        }
    }

    /**
     * Exit current state
     * @param {string} state - State to exit
     */
    exitState(state) {
        const handler = this.stateHandlers[state];
        if (handler) {
            handler.onExit();
        }

        if (this.onStateExit) {
            this.onStateExit(state);
        }
    }

    /**
     * Update zone configuration based on current state
     */
    updateZoneConfiguration() {
        const config = this.zoneController.config;

        switch (this.currentState) {
            case ZoneState.STABLE:
                config.warpEnabled = true;
                break;

            case ZoneState.COUNTDOWN:
                config.warpEnabled = true;
                break;

            case ZoneState.SHRINKING:
                config.warpEnabled = false;
                break;

            case ZoneState.TRANSITIONING:
                config.warpEnabled = false;
                break;
        }

        // Update zone state in config
        config.currentState = this.currentState;
    }

    /**
     * Get time spent in current state
     * @returns {number} Time in milliseconds
     */
    getTimeInCurrentState() {
        return Date.now() - this.stateStartTime;
    }

    /**
     * Get time spent in current state in seconds
     * @returns {number} Time in seconds
     */
    getTimeInCurrentStateSeconds() {
        return this.getTimeInCurrentState() / 1000;
    }

    /**
     * Force a state change (bypasses validation)
     * @param {string} newState - Target state
     */
    forceStateChange(newState) {
        const oldState = this.currentState;
        this.exitState(oldState);

        this.previousState = oldState;
        this.currentState = newState;
        this.stateStartTime = Date.now();

        this.enterState(newState);
        this.updateZoneConfiguration();

        console.warn(`Forced zone state change: ${oldState} -> ${newState}`);
    }

    /**
     * Get current state information
     * @returns {Object} State information
     */
    getStateInfo() {
        return {
            currentState: this.currentState,
            previousState: this.previousState,
            timeInState: this.getTimeInCurrentState(),
            timeInStateSeconds: this.getTimeInCurrentStateSeconds(),
            validTransitions: this.validTransitions[this.currentState] || []
        };
    }

    /**
     * Cleanup and destroy the state machine
     */
    destroy() {
        for (const handler of Object.values(this.stateHandlers)) {
            if (handler.destroy) {
                handler.destroy();
            }
        }

        this.stateHandlers = {};
        this.zoneController = null;
    }
}

/**
 * Base class for state handlers
 */
class BaseStateHandler {
    constructor(stateMachine) {
        this.stateMachine = stateMachine;
        this.zoneController = stateMachine.zoneController;
    }

    onEnter() {
        // Override in subclasses
    }

    onExit() {
        // Override in subclasses
    }

    update(deltaTime) {
        // Override in subclasses
    }

    destroy() {
        // Override in subclasses
    }
}

/**
 * Stable Phase Handler
 * Handles the stable zone state where portals are active
 */
class StablePhaseHandler extends BaseStateHandler {
    onEnter() {
        // Enable all portal systems
        this.zoneController.portalManager.setPortalsEnabled(true);

        // Disable all barriers
        this.zoneController.barrierManager.setBarriersState('DISABLED');

        // Start stable phase visual effects
        this.zoneController.visualManager.showStablePhaseEffects();
    }

    onExit() {
        // Clean up stable phase effects
        this.zoneController.visualManager.hideStablePhaseEffects();
    }

    update(deltaTime) {
        // Monitor for countdown triggers
        // This would be handled by external game logic
    }
}

/**
 * Countdown Phase Handler
 * Handles the warning phase before zone shrinking
 */
class CountdownPhaseHandler extends BaseStateHandler {
    onEnter() {
        // Keep portals enabled but show warnings
        this.zoneController.portalManager.setPortalsEnabled(true);

        // Set barriers to countdown state (visible but passable)
        this.zoneController.barrierManager.setBarriersState('COUNTDOWN');

        // Start countdown visual and audio effects
        this.zoneController.visualManager.showCountdownEffects(
            this.zoneController.config.countdownDuration
        );
    }

    onExit() {
        // Clean up countdown effects
        this.zoneController.visualManager.hideCountdownEffects();
    }

    update(deltaTime) {
        const timeInState = this.stateMachine.getTimeInCurrentStateSeconds();
        const countdownDuration = this.zoneController.config.countdownDuration;

        // Check if countdown has expired
        if (timeInState >= countdownDuration) {
            this.stateMachine.requestStateTransition(ZoneState.SHRINKING);
        }

        // Update countdown timer display
        const remainingTime = Math.max(0, countdownDuration - timeInState);
        this.zoneController.visualManager.updateCountdownTimer(remainingTime);
    }
}

/**
 * Shrinking Phase Handler
 * Handles the zone contraction phase with active barriers
 */
class ShrinkingPhaseHandler extends BaseStateHandler {
    onEnter() {
        // Disable all portals
        this.zoneController.portalManager.setPortalsEnabled(false);

        // Activate all barriers
        this.zoneController.barrierManager.setBarriersState('ACTIVE');

        // Start shrinking visual effects
        this.zoneController.visualManager.showShrinkingEffects();
    }

    onExit() {
        // Clean up shrinking effects
        this.zoneController.visualManager.hideShrinkingEffects();
    }

    update(deltaTime) {
        // Zone shrinking is handled in the main zone controller
        // This handler focuses on visual and audio feedback

        // Update shrinking progress visual effects
        const progress = this.calculateShrinkingProgress();
        this.zoneController.visualManager.updateShrinkingProgress(progress);
    }

    calculateShrinkingProgress() {
        const config = this.zoneController.config;
        const radiusProgress = 1 - (config.currentRadius - config.targetRadius) /
                             (config.currentRadius - config.targetRadius);
        const heightProgress = 1 - (config.currentHeight - config.targetHeight) /
                             (config.currentHeight - config.targetHeight);

        return Math.max(radiusProgress, heightProgress);
    }
}

/**
 * Transition Phase Handler
 * Handles brief transition period between shrinking and next stable phase
 */
class TransitionPhaseHandler extends BaseStateHandler {
    constructor(stateMachine) {
        super(stateMachine);
        this.transitionDuration = 2.0; // 2 seconds
    }

    onEnter() {
        // Disable portals and barriers during transition
        this.zoneController.portalManager.setPortalsEnabled(false);
        this.zoneController.barrierManager.setBarriersState('DISABLED');

        // Show transition effects
        this.zoneController.visualManager.showTransitionEffects();
    }

    onExit() {
        // Clean up transition effects
        this.zoneController.visualManager.hideTransitionEffects();
    }

    update(deltaTime) {
        const timeInState = this.stateMachine.getTimeInCurrentStateSeconds();

        // Auto-transition to stable after duration
        if (timeInState >= this.transitionDuration) {
            this.stateMachine.requestStateTransition(ZoneState.STABLE);
        }

        // Update transition progress
        const progress = timeInState / this.transitionDuration;
        this.zoneController.visualManager.updateTransitionProgress(progress);
    }
}