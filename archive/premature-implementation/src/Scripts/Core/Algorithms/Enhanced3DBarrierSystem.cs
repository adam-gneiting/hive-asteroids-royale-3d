using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HiveAsteroids.Core.Algorithms
{
    /// <summary>
    /// Enhanced 3D Barrier System Extension for LoopingZoneController
    /// Implements barrier collision detection, physics rebound, and visual feedback
    /// Based on SPARC Pseudocode Specification v3.0.0
    /// </summary>
    public partial class LoopingZoneController
    {
        #region Barrier System Constants

        private const float BARRIER_COUNTDOWN_DURATION = 10.0f;
        private const float BARRIER_DAMAGE_PER_SECOND = 25.0f;
        private const float BARRIER_REBOUND_FORCE = 100.0f;
        private const float MIN_BARRIER_IMPACT_VELOCITY = 2.0f;
        private const float BARRIER_THICKNESS = 2.0f;
        private const float ENERGY_RETENTION_FACTOR = 0.8f;

        #endregion

        #region Barrier State Management

        /// <summary>
        /// Start barrier countdown phase before shrinking
        /// </summary>
        public void StartBarrierCountdownPhase(int phaseIndex)
        {
            if (phaseIndex >= zonePhases.Length)
            {
                Debug.LogWarning($"Invalid phase index: {phaseIndex}");
                return;
            }

            currentPhase = phaseIndex;
            var phase = zonePhases[phaseIndex];

            currentState = ZoneState.Countdown;
            countdownStartTime = Time.time;
            targetRadius = phase.finalRadius;
            targetHeight = phase.finalRadius * 0.5f; // Proportional height
            targetCenter = currentCenter + phase.centerOffset;

            // Start barrier countdown (portals still active)
            for (int i = 0; i < barrierWalls.Length; i++)
            {
                barrierWalls[i].barrierState = BarrierState.Countdown;
                barrierWalls[i].countdownStartTime = countdownStartTime;
                ShowBarrierCountdownEffect(i);
            }

            // Visual and audio warnings
            TriggerBarrierCountdownWarning();

            OnZoneStateChanged?.Invoke(currentState);
            OnBarrierCountdownStarted?.Invoke(BARRIER_COUNTDOWN_DURATION);

            StartCoroutine(ActivateBarriersAfterCountdown(BARRIER_COUNTDOWN_DURATION));
        }

        /// <summary>
        /// Activate barriers and start shrinking phase
        /// </summary>
        private IEnumerator ActivateBarriersAfterCountdown(float delay)
        {
            yield return new WaitForSeconds(delay);
            ActivateBarriersAndStartShrinking();
        }

        private void ActivateBarriersAndStartShrinking()
        {
            currentState = ZoneState.Shrinking;
            shrinkStartTime = Time.time;
            shrinkDuration = zonePhases[currentPhase].duration;

            // Activate all barriers - block portal access
            for (int i = 0; i < barrierWalls.Length; i++)
            {
                barrierWalls[i].barrierState = BarrierState.Active;
                ActivateBarrierCollision(i);
                ShowActiveBarrierEffect(i);
            }

            // Disable warp portals during shrinking
            for (int i = 0; i < warpPortals.Length; i++)
            {
                warpPortals[i].isActive = false;
            }

            TriggerShrinkingWarning();
            OnBarriersActivated?.Invoke();
            OnZoneShrinkStarted?.Invoke(shrinkDuration);

            StartCoroutine(CompleteShrinkingAfterDelay(shrinkDuration));
        }

        /// <summary>
        /// Update barrier states and effects
        /// </summary>
        private void UpdateBarrierStates()
        {
            for (int i = 0; i < barrierWalls.Length; i++)
            {
                switch (barrierWalls[i].barrierState)
                {
                    case BarrierState.Countdown:
                        UpdateBarrierCountdownEffect(i);
                        break;
                    case BarrierState.Active:
                        UpdateActiveBarrierEffect(i);
                        break;
                    case BarrierState.Disabled:
                        // No updates needed for disabled barriers
                        break;
                }
            }
        }

        /// <summary>
        /// Process countdown phase updates
        /// </summary>
        private void ProcessCountdownPhase()
        {
            float currentTime = Time.time;
            float elapsedTime = currentTime - countdownStartTime;
            float remainingTime = BARRIER_COUNTDOWN_DURATION - elapsedTime;

            // Update countdown effects for all barriers
            for (int i = 0; i < barrierWalls.Length; i++)
            {
                UpdateBarrierCountdownEffect(i, remainingTime);
            }

            // Play warning sounds at intervals
            if (ShouldPlayWarningSound(remainingTime))
            {
                PlayBarrierWarningSound(remainingTime);
            }
        }

        #endregion

        #region Barrier Collision Detection

        /// <summary>
        /// Process barrier collisions for all active barriers
        /// </summary>
        private void ProcessBarrierCollisions()
        {
            var allPlayers = FindObjectsOfType<PlayerController>();

            foreach (var player in allPlayers)
            {
                for (int i = 0; i < barrierWalls.Length; i++)
                {
                    if (barrierWalls[i].barrierState == BarrierState.Active)
                    {
                        var collision = CheckBarrierCollision(player, barrierWalls[i]);
                        if (collision.hasCollision)
                        {
                            ResolveBarrierCollision(player, barrierWalls[i], collision);
                            OnBarrierCollision?.Invoke(player, collision);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Check if player is colliding with a barrier
        /// </summary>
        private CollisionData CheckBarrierCollision(PlayerController player, BarrierWall barrier)
        {
            Vector3 playerPosition = player.transform.position;
            Vector3 playerVelocity = player.GetComponent<Rigidbody>()?.velocity ?? Vector3.zero;
            float playerRadius = player.GetColliderRadius();

            // Check if player is intersecting with barrier plane
            float distanceToPlane = CalculateDistanceToPlane(playerPosition, barrier.position, barrier.normal);

            if (Mathf.Abs(distanceToPlane) <= playerRadius)
            {
                // Calculate impact details
                Vector3 impactPoint = ProjectPointOntoPlane(playerPosition, barrier.position, barrier.normal);
                Vector3 impactNormal = barrier.normal;
                float impactVelocity = Vector3.Dot(playerVelocity, barrier.normal);
                float penetrationDepth = playerRadius - Mathf.Abs(distanceToPlane);

                // Only process if moving toward barrier with sufficient velocity
                if (impactVelocity < -MIN_BARRIER_IMPACT_VELOCITY)
                {
                    return new CollisionData
                    {
                        hasCollision = true,
                        impactPoint = impactPoint,
                        impactNormal = impactNormal,
                        impactVelocity = Mathf.Abs(impactVelocity),
                        penetrationDepth = penetrationDepth,
                        collisionTime = Time.time
                    };
                }
            }

            return new CollisionData { hasCollision = false };
        }

        /// <summary>
        /// Resolve barrier collision with physics rebound and damage
        /// </summary>
        private void ResolveBarrierCollision(PlayerController player, BarrierWall barrier, CollisionData collision)
        {
            var rigidbody = player.GetComponent<Rigidbody>();
            if (rigidbody == null) return;

            // Calculate rebound force based on impact velocity
            Vector3 reboundForce = collision.impactNormal * barrier.reboundForce * collision.impactVelocity;

            // Apply physics rebound with energy loss
            Vector3 reflectedVelocity = CalculateReflectedVelocity(rigidbody.velocity, collision.impactNormal);
            rigidbody.velocity = reflectedVelocity + (reboundForce * Time.deltaTime);

            // Push player out of barrier
            Vector3 correctionVector = collision.impactNormal * collision.penetrationDepth;
            player.transform.position += correctionVector;

            // Apply collision damage
            float velocityDamageMultiplier = Mathf.Clamp(collision.impactVelocity / 20.0f, 0.5f, 3.0f);
            float damageAmount = barrier.damagePerSecond * velocityDamageMultiplier * Time.deltaTime;

            var healthSystem = player.GetComponent<HealthSystem>();
            if (healthSystem != null)
            {
                var damageInfo = new DamageInfo
                {
                    damage = damageAmount,
                    source = null, // Barrier collision damage
                    hitPoint = collision.impactPoint,
                    hitDirection = collision.impactNormal,
                    weaponType = WeaponType.Environmental,
                    ignoreArmor = false,
                    shieldPenetration = 1.0f // Barriers penetrate shields
                };

                healthSystem.TakeDamage(damageInfo);
            }

            // Visual and audio feedback
            ShowBarrierCollisionEffect(collision.impactPoint, collision.impactNormal, collision.impactVelocity);
            PlayBarrierCollisionSound(collision.impactPoint, collision.impactVelocity);

            // Track collision history
            RecordBarrierCollision(player.GetPlayerId(), collision);
        }

        /// <summary>
        /// Calculate reflected velocity for elastic collision
        /// </summary>
        private Vector3 CalculateReflectedVelocity(Vector3 velocity, Vector3 surfaceNormal)
        {
            // Perfect elastic collision reflection
            Vector3 normalComponent = Vector3.Dot(velocity, surfaceNormal) * surfaceNormal;
            Vector3 tangentialComponent = velocity - normalComponent;

            // Reflect normal component, preserve tangential
            Vector3 reflectedVelocity = tangentialComponent - normalComponent;

            // Apply energy loss factor for realistic physics
            reflectedVelocity *= ENERGY_RETENTION_FACTOR;

            return reflectedVelocity;
        }

        /// <summary>
        /// Calculate 3D distance from cylindrical safe zone
        /// </summary>
        private float Calculate3DDistanceFromZone(Vector3 position, Vector3 center, float radius, float height)
        {
            // Calculate horizontal distance from center
            Vector2 horizontalOffset = new Vector2(position.x - center.x, position.z - center.z);
            float horizontalDistance = horizontalOffset.magnitude;

            // Calculate vertical distance from center
            float verticalDistance = Mathf.Abs(position.y - center.y);

            // Check if outside cylindrical safe zone
            float horizontalExcess = Mathf.Max(0, horizontalDistance - radius);
            float verticalExcess = Mathf.Max(0, verticalDistance - height);

            // Return 3D distance outside safe zone
            if (horizontalExcess > 0 || verticalExcess > 0)
            {
                return Mathf.Sqrt(horizontalExcess * horizontalExcess + verticalExcess * verticalExcess);
            }
            else
            {
                return 0;
            }
        }

        #endregion

        #region 3D Portal System

        /// <summary>
        /// Check if any barrier is currently active
        /// </summary>
        private bool AnyBarrierIsActive()
        {
            for (int i = 0; i < barrierWalls.Length; i++)
            {
                if (barrierWalls[i].barrierState == BarrierState.Active)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Find closest active 3D portal that isn't blocked by barriers
        /// </summary>
        private (WarpPortal portal, int index)? FindClosest3DActivePortal(Vector3 position)
        {
            float minDistance = float.MaxValue;
            int closestIndex = -1;

            for (int i = 0; i < warpPortals.Length; i++)
            {
                if (warpPortals[i].isActive && !IsPortalBlockedByBarrier(i))
                {
                    float distance = Vector3.Distance(position, warpPortals[i].position);
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closestIndex = i;
                    }
                }
            }

            return closestIndex >= 0 ? (warpPortals[closestIndex], closestIndex) : null;
        }

        /// <summary>
        /// Check if portal is blocked by corresponding barrier
        /// </summary>
        private bool IsPortalBlockedByBarrier(int portalIndex)
        {
            if (portalIndex >= 0 && portalIndex < barrierWalls.Length)
            {
                return barrierWalls[portalIndex].barrierState == BarrierState.Active;
            }
            return false;
        }

        /// <summary>
        /// Execute 3D warp transition with enhanced physics
        /// </summary>
        private void Execute3DWarpTransition(PlayerController player, (WarpPortal portal, int index) sourcePortal)
        {
            string playerId = player.GetPlayerId();
            playersInTransition.Add(playerId);

            // Calculate 3D warp destination with axis-specific logic
            var oppositePortal = warpPortals[sourcePortal.portal.oppositePortalIndex];
            Vector3 warpDirection = oppositePortal.normal * WARP_OFFSET;
            Vector3 destinationPosition = oppositePortal.position + warpDirection;

            // Validate destination
            if (!ValidateWarpDestination(destinationPosition, player))
            {
                playersInTransition.Remove(playerId);
                warpQueue.Enqueue(player);
                return;
            }

            // Preserve and transform momentum in 3D space
            var rigidbody = player.GetComponent<Rigidbody>();
            Vector3 preservedVelocity = Transform3DVelocity(
                rigidbody ? rigidbody.velocity : Vector3.zero,
                sourcePortal.portal.portalType
            );
            Vector3 preservedAngularVelocity = Transform3DAngularVelocity(
                rigidbody ? rigidbody.angularVelocity : Vector3.zero,
                sourcePortal.portal.portalType
            );

            // Calculate orientation transform
            Quaternion newOrientation = Calculate3DOrientationTransform(
                player.transform.rotation,
                sourcePortal.portal.portalType
            );

            // Create enhanced 3D warp data
            var warpData = new PlayerWarpData
            {
                playerId = playerId,
                sourcePosition = player.transform.position,
                destinationPosition = destinationPosition,
                velocity = preservedVelocity,
                angularVelocity = preservedAngularVelocity,
                timestamp = Time.time,
                sequenceNumber = nextSequenceNumber++
            };

            // Store for processing in FixedUpdate
            pendingWarps[playerId] = warpData;

            // Trigger enhanced 3D warp effects
            StartCoroutine(Process3DWarpEffects(sourcePortal.portal.position, destinationPosition, sourcePortal.portal.portalType));

            // Network broadcast with 3D data
            Broadcast3DWarpEvent(warpData, newOrientation);

            // Schedule cleanup
            StartCoroutine(RemoveFromTransitionAfterDelay(playerId, 0.1f));

            OnPlayerWarped?.Invoke(player);
        }

        /// <summary>
        /// Transform velocity for 3D portal transition
        /// </summary>
        private Vector3 Transform3DVelocity(Vector3 velocity, PortalType portalType)
        {
            switch (portalType)
            {
                case PortalType.X_Axis:  // East-West portals
                    return new Vector3(-velocity.x, velocity.y, velocity.z);
                case PortalType.Y_Axis:  // Top-Bottom portals
                    return new Vector3(velocity.x, -velocity.y, velocity.z);
                case PortalType.Z_Axis:  // North-South portals
                    return new Vector3(velocity.x, velocity.y, -velocity.z);
                default:
                    return velocity;
            }
        }

        /// <summary>
        /// Transform angular velocity for 3D portal transition
        /// </summary>
        private Vector3 Transform3DAngularVelocity(Vector3 angularVelocity, PortalType portalType)
        {
            switch (portalType)
            {
                case PortalType.X_Axis:  // East-West portals - flip X rotation
                    return new Vector3(-angularVelocity.x, angularVelocity.y, angularVelocity.z);
                case PortalType.Y_Axis:  // Top-Bottom portals - flip Y rotation
                    return new Vector3(angularVelocity.x, -angularVelocity.y, angularVelocity.z);
                case PortalType.Z_Axis:  // North-South portals - flip Z rotation
                    return new Vector3(angularVelocity.x, angularVelocity.y, -angularVelocity.z);
                default:
                    return angularVelocity;
            }
        }

        /// <summary>
        /// Calculate orientation transform for 3D portal transition
        /// </summary>
        private Quaternion Calculate3DOrientationTransform(Quaternion orientation, PortalType portalType)
        {
            Quaternion rotationAdjustment;

            switch (portalType)
            {
                case PortalType.X_Axis:  // East-West portals - 180° Y rotation
                    rotationAdjustment = Quaternion.AngleAxis(180f, Vector3.up);
                    break;
                case PortalType.Y_Axis:  // Top-Bottom portals - 180° Z rotation
                    rotationAdjustment = Quaternion.AngleAxis(180f, Vector3.forward);
                    break;
                case PortalType.Z_Axis:  // North-South portals - 180° Y rotation
                    rotationAdjustment = Quaternion.AngleAxis(180f, Vector3.up);
                    break;
                default:
                    rotationAdjustment = Quaternion.identity;
                    break;
            }

            return orientation * rotationAdjustment;
        }

        /// <summary>
        /// Calculate barrier size based on portal type
        /// </summary>
        private Vector3 CalculateBarrierSize(PortalType portalType)
        {
            switch (portalType)
            {
                case PortalType.X_Axis:  // East-West barriers
                    return new Vector3(BARRIER_THICKNESS, currentHeight * 2, currentRadius * 2);
                case PortalType.Y_Axis:  // Top-Bottom barriers
                    return new Vector3(currentRadius * 2, BARRIER_THICKNESS, currentRadius * 2);
                case PortalType.Z_Axis:  // North-South barriers
                    return new Vector3(currentRadius * 2, currentHeight * 2, BARRIER_THICKNESS);
                default:
                    return new Vector3(10, 10, 10);
            }
        }

        #endregion

        #region Visual and Audio Effects

        /// <summary>
        /// Show barrier countdown effect
        /// </summary>
        private void ShowBarrierCountdownEffect(int barrierIndex)
        {
            if (barrierWalls[barrierIndex].visualEffect != null)
            {
                var barrier = barrierWalls[barrierIndex];
                barrier.visualEffect.SetActive(true);

                // Set countdown material and color
                var renderer = barrier.visualEffect.GetComponent<Renderer>();
                if (renderer != null && countdownBarrierMaterial != null)
                {
                    renderer.material = countdownBarrierMaterial;
                    renderer.material.color = countdownBarrierColor;
                }
            }
        }

        /// <summary>
        /// Show active barrier effect
        /// </summary>
        private void ShowActiveBarrierEffect(int barrierIndex)
        {
            if (barrierWalls[barrierIndex].visualEffect != null)
            {
                var barrier = barrierWalls[barrierIndex];
                barrier.visualEffect.SetActive(true);

                // Set active material and color
                var renderer = barrier.visualEffect.GetComponent<Renderer>();
                if (renderer != null && activeBarrierMaterial != null)
                {
                    renderer.material = activeBarrierMaterial;
                    renderer.material.color = activeBarrierColor;
                }

                // Play barrier hum sound
                if (barrier.barrierAudio != null && barrierHumSound != null)
                {
                    barrier.barrierAudio.clip = barrierHumSound;
                    barrier.barrierAudio.loop = true;
                    barrier.barrierAudio.Play();
                }
            }
        }

        /// <summary>
        /// Update barrier countdown effect with remaining time
        /// </summary>
        private void UpdateBarrierCountdownEffect(int barrierIndex, float remainingTime = -1)
        {
            if (remainingTime < 0)
            {
                float currentTime = Time.time;
                float elapsedTime = currentTime - barrierWalls[barrierIndex].countdownStartTime;
                remainingTime = BARRIER_COUNTDOWN_DURATION - elapsedTime;
            }

            // Update pulse rate and color intensity
            float countdownProgress = 1.0f - (remainingTime / BARRIER_COUNTDOWN_DURATION);
            float pulseRate = Mathf.Lerp(1.0f, 5.0f, countdownProgress);

            var barrier = barrierWalls[barrierIndex];
            if (barrier.visualEffect != null)
            {
                var renderer = barrier.visualEffect.GetComponent<Renderer>();
                if (renderer != null)
                {
                    // Lerp color from warning to danger
                    Color currentColor = Color.Lerp(countdownBarrierColor, activeBarrierColor, countdownProgress);
                    renderer.material.color = currentColor;

                    // Add pulsing effect
                    float pulse = Mathf.Sin(Time.time * pulseRate) * 0.5f + 0.5f;
                    renderer.material.color = Color.Lerp(currentColor * 0.5f, currentColor, pulse);
                }
            }

            // Flash effect in final seconds
            if (remainingTime <= 3.0f)
            {
                float flashIntensity = Mathf.Sin(Time.time * 10f) * 0.5f + 0.5f;
                // Additional flash effects would be implemented here
            }
        }

        /// <summary>
        /// Update active barrier effects
        /// </summary>
        private void UpdateActiveBarrierEffect(int barrierIndex)
        {
            // Active barriers maintain steady visual/audio effects
            var barrier = barrierWalls[barrierIndex];
            if (barrier.barrierAudio != null && !barrier.barrierAudio.isPlaying)
            {
                barrier.barrierAudio.Play();
            }
        }

        /// <summary>
        /// Activate barrier collision detection
        /// </summary>
        private void ActivateBarrierCollision(int barrierIndex)
        {
            if (barrierWalls[barrierIndex].barrierCollider != null)
            {
                barrierWalls[barrierIndex].barrierCollider.enabled = true;
            }
        }

        /// <summary>
        /// Deactivate barrier collision detection
        /// </summary>
        private void DeactivateBarrierCollision(int barrierIndex)
        {
            if (barrierWalls[barrierIndex].barrierCollider != null)
            {
                barrierWalls[barrierIndex].barrierCollider.enabled = false;
            }
        }

        /// <summary>
        /// Trigger barrier countdown warning
        /// </summary>
        private void TriggerBarrierCountdownWarning()
        {
            if (barrierActivationSound != null)
            {
                AudioSource.PlayClipAtPoint(barrierActivationSound, currentCenter);
            }
        }

        /// <summary>
        /// Show barrier collision effects
        /// </summary>
        private void ShowBarrierCollisionEffect(Vector3 impactPoint, Vector3 impactNormal, float impactVelocity)
        {
            // Impact particles and screen shake would be implemented here
            // This would integrate with the VFX system
        }

        /// <summary>
        /// Play barrier collision sound
        /// </summary>
        private void PlayBarrierCollisionSound(Vector3 impactPoint, float impactVelocity)
        {
            if (barrierCollisionSound != null)
            {
                AudioSource.PlayClipAtPoint(barrierCollisionSound, impactPoint, impactVelocity / 50f);
            }
        }

        /// <summary>
        /// Enhanced 3D zone damage effect
        /// </summary>
        private void Show3DZoneDamageEffect(Vector3 position, float distance3D)
        {
            if (zoneDamageEffectPrefab != null)
            {
                var effect = Instantiate(zoneDamageEffectPrefab, position, Quaternion.identity);

                // Scale effect based on 3D distance
                float scale = Mathf.Clamp(distance3D / 50f, 0.5f, 2.0f);
                effect.transform.localScale = Vector3.one * scale;

                Destroy(effect, 2f);
            }
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Calculate distance from point to plane
        /// </summary>
        private float CalculateDistanceToPlane(Vector3 point, Vector3 planePoint, Vector3 planeNormal)
        {
            return Vector3.Dot(point - planePoint, planeNormal.normalized);
        }

        /// <summary>
        /// Project point onto plane
        /// </summary>
        private Vector3 ProjectPointOntoPlane(Vector3 point, Vector3 planePoint, Vector3 planeNormal)
        {
            float distance = CalculateDistanceToPlane(point, planePoint, planeNormal);
            return point - (planeNormal.normalized * distance);
        }

        /// <summary>
        /// Record barrier collision for analysis
        /// </summary>
        private void RecordBarrierCollision(string playerId, CollisionData collision)
        {
            if (!barrierCollisionHistory.ContainsKey(playerId))
            {
                barrierCollisionHistory[playerId] = new List<CollisionData>();
            }

            barrierCollisionHistory[playerId].Add(collision);

            // Limit history size to prevent memory issues
            if (barrierCollisionHistory[playerId].Count > 100)
            {
                barrierCollisionHistory[playerId].RemoveAt(0);
            }
        }

        /// <summary>
        /// Check if warning sound should be played
        /// </summary>
        private bool ShouldPlayWarningSound(float remainingTime)
        {
            // Play warning sounds at specific intervals
            float[] warningTimes = { 10f, 5f, 3f, 2f, 1f };

            foreach (float warningTime in warningTimes)
            {
                if (Mathf.Abs(remainingTime - warningTime) < 0.1f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Play barrier warning sound
        /// </summary>
        private void PlayBarrierWarningSound(float remainingTime)
        {
            if (barrierActivationSound != null)
            {
                float pitch = Mathf.Lerp(0.8f, 1.5f, 1.0f - (remainingTime / BARRIER_COUNTDOWN_DURATION));
                var audioSource = GetComponent<AudioSource>();
                if (audioSource != null)
                {
                    audioSource.pitch = pitch;
                    audioSource.PlayOneShot(barrierActivationSound);
                    audioSource.pitch = 1.0f; // Reset pitch
                }
            }
        }

        /// <summary>
        /// Process 3D warp effects coroutine
        /// </summary>
        private IEnumerator Process3DWarpEffects(Vector3 sourcePos, Vector3 destPos, PortalType portalType)
        {
            Trigger3DWarpEffects(sourcePos, destPos, portalType);
            yield return new WaitForSeconds(0.5f); // Effect duration
        }

        /// <summary>
        /// Trigger 3D warp effects with axis-specific visuals
        /// </summary>
        private void Trigger3DWarpEffects(Vector3 sourcePos, Vector3 destPos, PortalType portalType)
        {
            // Enhanced 3D warp effects would be implemented here
            // Different colors and effects based on portal axis

            // Audio effects
            if (warpSoundEntry != null)
                AudioSource.PlayClipAtPoint(warpSoundEntry, sourcePos);

            if (warpSoundExit != null)
                AudioSource.PlayClipAtPoint(warpSoundExit, destPos);

            currentMetrics.warpEffectsTriggered++;
        }

        /// <summary>
        /// Broadcast 3D warp event with orientation data
        /// </summary>
        private void Broadcast3DWarpEvent(PlayerWarpData warpData, Quaternion newOrientation)
        {
            // Enhanced network broadcast implementation would go here
            Debug.Log($"3D Warp Event: Player {warpData.playerId} from {warpData.sourcePosition} to {warpData.destinationPosition} with orientation {newOrientation}");
        }

        #endregion
    }
}