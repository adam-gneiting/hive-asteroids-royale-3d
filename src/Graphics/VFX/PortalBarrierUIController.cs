using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

namespace HiveAsteroidsRoyale.Graphics.VFX
{
    /// <summary>
    /// UI controller for portal barrier countdown timers and warning indicators
    /// Manages screen-space UI elements that provide feedback about barrier states
    /// </summary>
    public class PortalBarrierUIController : MonoBehaviour
    {
        [Header("UI Prefabs")]
        [SerializeField] private GameObject countdownTimerPrefab;
        [SerializeField] private GameObject warningIndicatorPrefab;
        [SerializeField] private GameObject damageIndicatorPrefab;

        [Header("UI Configuration")]
        [SerializeField] private Canvas uiCanvas;
        [SerializeField] private Camera uiCamera;
        [SerializeField] private float indicatorDistance = 10f;
        [SerializeField] private float indicatorLifetime = 3f;
        [SerializeField] private AnimationCurve fadeOutCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

        [Header("Countdown Timer Settings")]
        [SerializeField] private Color countdownColor = Color.green;
        [SerializeField] private Color warningColor = Color.yellow;
        [SerializeField] private Color criticalColor = Color.red;
        [SerializeField] private float warningThreshold = 10f;
        [SerializeField] private float criticalThreshold = 3f;

        [Header("Warning Effects")]
        [SerializeField] private Image screenWarningOverlay;
        [SerializeField] private AudioSource warningAudioSource;
        [SerializeField] private AudioClip warningBeep;
        [SerializeField] private AudioClip criticalAlarm;

        // Active UI elements tracking
        private Dictionary<int, PortalBarrierUIElement> activeTimers = new Dictionary<int, PortalBarrierUIElement>();
        private Queue<PortalBarrierUIElement> pooledElements = new Queue<PortalBarrierUIElement>();
        private List<DamageIndicator> activeDamageIndicators = new List<DamageIndicator>();

        // Screen effects
        private Coroutine warningFlashCoroutine;
        private Coroutine audioWarningCoroutine;

        private void Start()
        {
            InitializeUISystem();
            SubscribeToEvents();
        }

        private void InitializeUISystem()
        {
            if (uiCanvas == null)
                uiCanvas = FindObjectOfType<Canvas>();

            if (uiCamera == null)
                uiCamera = Camera.main;

            // Pre-populate UI element pool
            for (int i = 0; i < 20; i++)
            {
                var element = CreatePooledUIElement();
                pooledElements.Enqueue(element);
            }

            // Initialize screen warning overlay
            if (screenWarningOverlay != null)
            {
                screenWarningOverlay.gameObject.SetActive(false);
            }
        }

        private void SubscribeToEvents()
        {
            // Subscribe to portal barrier system events
            PortalBarrierVFXSystem.OnBarrierStateChanged += OnBarrierStateChanged;
        }

        private PortalBarrierUIElement CreatePooledUIElement()
        {
            GameObject elementObj = new GameObject("PooledUIElement");
            elementObj.transform.SetParent(uiCanvas.transform, false);
            elementObj.SetActive(false);

            var element = elementObj.AddComponent<PortalBarrierUIElement>();
            element.Initialize(this);

            return element;
        }

        private void OnBarrierStateChanged(int barrierId, BarrierState oldState, BarrierState newState)
        {
            switch (newState)
            {
                case BarrierState.Countdown:
                    ShowCountdownTimer(barrierId);
                    break;

                case BarrierState.Warning:
                    UpdateTimerToWarning(barrierId);
                    TriggerWarningEffects();
                    break;

                case BarrierState.Active:
                    UpdateTimerToActive(barrierId);
                    TriggerActivationEffects();
                    break;

                case BarrierState.Disabled:
                    HideTimer(barrierId);
                    break;
            }
        }

        public void ShowCountdownTimer(int barrierId, float countdownTime = 30f)
        {
            var barrier = FindObjectOfType<PortalBarrierVFXSystem>()?.GetBarrier(barrierId);
            if (barrier == null) return;

            // Get or create UI element
            if (!activeTimers.TryGetValue(barrierId, out var element))
            {
                element = GetPooledUIElement();
                if (element == null) return;

                activeTimers[barrierId] = element;
            }

            // Setup countdown timer
            element.SetupAsCountdownTimer(barrier.transform.position, countdownTime);
            element.gameObject.SetActive(true);

            StartCoroutine(UpdateTimerPosition(element, barrier.transform));
        }

        public void UpdateTimerToWarning(int barrierId)
        {
            if (activeTimers.TryGetValue(barrierId, out var element))
            {
                element.SetWarningState();
            }
        }

        public void UpdateTimerToActive(int barrierId)
        {
            if (activeTimers.TryGetValue(barrierId, out var element))
            {
                element.SetActiveState();

                // Auto-hide after a short delay
                StartCoroutine(HideTimerDelayed(barrierId, 2f));
            }
        }

        public void HideTimer(int barrierId)
        {
            if (activeTimers.TryGetValue(barrierId, out var element))
            {
                element.Hide();
                ReturnElementToPool(element);
                activeTimers.Remove(barrierId);
            }
        }

        private IEnumerator HideTimerDelayed(int barrierId, float delay)
        {
            yield return new WaitForSeconds(delay);
            HideTimer(barrierId);
        }

        private IEnumerator UpdateTimerPosition(PortalBarrierUIElement element, Transform targetTransform)
        {
            while (element != null && element.gameObject.activeInHierarchy && targetTransform != null)
            {
                Vector3 worldPosition = targetTransform.position + Vector3.up * indicatorDistance;
                Vector3 screenPosition = uiCamera.WorldToScreenPoint(worldPosition);

                // Check if position is in front of camera
                if (screenPosition.z > 0)
                {
                    element.transform.position = screenPosition;
                    element.SetVisible(true);
                }
                else
                {
                    element.SetVisible(false);
                }

                yield return null;
            }
        }

        public void ShowDamageIndicator(Vector3 worldPosition, float damage = 1f)
        {
            var damageIndicator = CreateDamageIndicator();
            if (damageIndicator == null) return;

            Vector3 screenPosition = uiCamera.WorldToScreenPoint(worldPosition);

            if (screenPosition.z > 0)
            {
                damageIndicator.Setup(screenPosition, damage);
                activeDamageIndicators.Add(damageIndicator);

                StartCoroutine(AnimateDamageIndicator(damageIndicator));
            }
            else
            {
                DestroyImmediate(damageIndicator.gameObject);
            }
        }

        private DamageIndicator CreateDamageIndicator()
        {
            if (damageIndicatorPrefab == null) return null;

            GameObject indicatorObj = Instantiate(damageIndicatorPrefab, uiCanvas.transform);
            return indicatorObj.GetComponent<DamageIndicator>() ?? indicatorObj.AddComponent<DamageIndicator>();
        }

        private IEnumerator AnimateDamageIndicator(DamageIndicator indicator)
        {
            float elapsed = 0f;
            Vector3 startPosition = indicator.transform.position;
            Vector3 endPosition = startPosition + Vector3.up * 100f;

            while (elapsed < indicatorLifetime && indicator != null)
            {
                float t = elapsed / indicatorLifetime;

                // Animate position
                indicator.transform.position = Vector3.Lerp(startPosition, endPosition, t);

                // Animate alpha
                float alpha = fadeOutCurve.Evaluate(t);
                indicator.SetAlpha(alpha);

                elapsed += Time.deltaTime;
                yield return null;
            }

            // Clean up
            if (indicator != null)
            {
                activeDamageIndicators.Remove(indicator);
                DestroyImmediate(indicator.gameObject);
            }
        }

        private void TriggerWarningEffects()
        {
            // Start warning flash effect
            if (warningFlashCoroutine != null)
                StopCoroutine(warningFlashCoroutine);

            warningFlashCoroutine = StartCoroutine(WarningFlashEffect());

            // Play warning audio
            if (audioWarningCoroutine != null)
                StopCoroutine(audioWarningCoroutine);

            audioWarningCoroutine = StartCoroutine(WarningAudioEffect());
        }

        private void TriggerActivationEffects()
        {
            // Stop warning effects
            if (warningFlashCoroutine != null)
            {
                StopCoroutine(warningFlashCoroutine);
                warningFlashCoroutine = null;
            }

            if (audioWarningCoroutine != null)
            {
                StopCoroutine(audioWarningCoroutine);
                audioWarningCoroutine = null;
            }

            // Hide warning overlay
            if (screenWarningOverlay != null)
            {
                screenWarningOverlay.gameObject.SetActive(false);
            }

            // Play activation sound
            if (warningAudioSource != null && criticalAlarm != null)
            {
                warningAudioSource.PlayOneShot(criticalAlarm);
            }
        }

        private IEnumerator WarningFlashEffect()
        {
            if (screenWarningOverlay == null) yield break;

            screenWarningOverlay.gameObject.SetActive(true);

            while (true)
            {
                // Flash red
                screenWarningOverlay.color = new Color(1f, 0f, 0f, 0.3f);
                yield return new WaitForSeconds(0.5f);

                // Fade out
                screenWarningOverlay.color = new Color(1f, 0f, 0f, 0.1f);
                yield return new WaitForSeconds(0.3f);
            }
        }

        private IEnumerator WarningAudioEffect()
        {
            while (true)
            {
                if (warningAudioSource != null && warningBeep != null)
                {
                    warningAudioSource.PlayOneShot(warningBeep);
                }

                yield return new WaitForSeconds(1f);
            }
        }

        private PortalBarrierUIElement GetPooledUIElement()
        {
            if (pooledElements.Count > 0)
            {
                return pooledElements.Dequeue();
            }

            // Create new element if pool is empty
            return CreatePooledUIElement();
        }

        private void ReturnElementToPool(PortalBarrierUIElement element)
        {
            if (element == null) return;

            element.gameObject.SetActive(false);
            element.transform.SetParent(uiCanvas.transform, false);
            pooledElements.Enqueue(element);
        }

        private void Update()
        {
            // Update all active timers
            foreach (var element in activeTimers.Values)
            {
                if (element != null && element.gameObject.activeInHierarchy)
                {
                    element.UpdateElement(Time.deltaTime);
                }
            }

            // Clean up finished damage indicators
            for (int i = activeDamageIndicators.Count - 1; i >= 0; i--)
            {
                if (activeDamageIndicators[i] == null)
                {
                    activeDamageIndicators.RemoveAt(i);
                }
            }
        }

        private void OnDestroy()
        {
            // Clean up all UI elements
            foreach (var element in activeTimers.Values)
            {
                if (element != null)
                {
                    DestroyImmediate(element.gameObject);
                }
            }

            while (pooledElements.Count > 0)
            {
                var element = pooledElements.Dequeue();
                if (element != null)
                {
                    DestroyImmediate(element.gameObject);
                }
            }

            foreach (var indicator in activeDamageIndicators)
            {
                if (indicator != null)
                {
                    DestroyImmediate(indicator.gameObject);
                }
            }

            // Unsubscribe from events
            PortalBarrierVFXSystem.OnBarrierStateChanged -= OnBarrierStateChanged;
        }
    }

    /// <summary>
    /// Individual UI element for portal barrier feedback
    /// </summary>
    public class PortalBarrierUIElement : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image progressRing;
        [SerializeField] private CanvasGroup canvasGroup;

        private PortalBarrierUIController controller;
        private float countdownTime;
        private float remainingTime;
        private BarrierState currentState;

        public void Initialize(PortalBarrierUIController uiController)
        {
            controller = uiController;

            // Auto-find components if not assigned
            if (countdownText == null)
                countdownText = GetComponentInChildren<TextMeshProUGUI>();

            if (backgroundImage == null)
                backgroundImage = GetComponent<Image>();

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (progressRing == null)
            {
                // Find or create progress ring
                var progressObj = transform.Find("ProgressRing");
                if (progressObj != null)
                    progressRing = progressObj.GetComponent<Image>();
            }
        }

        public void SetupAsCountdownTimer(Vector3 worldPosition, float countdown)
        {
            countdownTime = countdown;
            remainingTime = countdown;
            currentState = BarrierState.Countdown;

            UpdateVisuals();
        }

        public void SetWarningState()
        {
            currentState = BarrierState.Warning;
            UpdateVisuals();
        }

        public void SetActiveState()
        {
            currentState = BarrierState.Active;
            UpdateVisuals();
        }

        public void UpdateElement(float deltaTime)
        {
            if (currentState == BarrierState.Countdown || currentState == BarrierState.Warning)
            {
                remainingTime -= deltaTime;
                remainingTime = Mathf.Max(0f, remainingTime);

                UpdateVisuals();

                if (remainingTime <= 0f)
                {
                    // Auto-transition to active state
                    SetActiveState();
                }
            }
        }

        private void UpdateVisuals()
        {
            if (countdownText != null)
            {
                if (currentState == BarrierState.Active)
                {
                    countdownText.text = "ACTIVE";
                }
                else
                {
                    countdownText.text = Mathf.Ceil(remainingTime).ToString("F0");
                }
            }

            // Update colors based on state and remaining time
            Color backgroundColor = GetBackgroundColor();
            Color textColor = GetTextColor();

            if (backgroundImage != null)
                backgroundImage.color = backgroundColor;

            if (countdownText != null)
                countdownText.color = textColor;

            // Update progress ring
            if (progressRing != null)
            {
                float progress = 1f - (remainingTime / countdownTime);
                progressRing.fillAmount = progress;
                progressRing.color = textColor;
            }

            // Pulsing effect for warning/critical states
            if (currentState == BarrierState.Warning)
            {
                float pulse = Mathf.Sin(Time.time * 5f) * 0.3f + 0.7f;
                if (canvasGroup != null)
                    canvasGroup.alpha = pulse;
            }
            else if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        private Color GetBackgroundColor()
        {
            return currentState switch
            {
                BarrierState.Countdown => remainingTime > 10f ? Color.green : Color.yellow,
                BarrierState.Warning => Color.red,
                BarrierState.Active => Color.red,
                _ => Color.white
            };
        }

        private Color GetTextColor()
        {
            return currentState switch
            {
                BarrierState.Countdown => Color.white,
                BarrierState.Warning => Color.white,
                BarrierState.Active => Color.white,
                _ => Color.black
            };
        }

        public void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        public void Hide()
        {
            StartCoroutine(FadeOut());
        }

        private IEnumerator FadeOut()
        {
            if (canvasGroup == null)
            {
                gameObject.SetActive(false);
                yield break;
            }

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            float fadeTime = 0.5f;

            while (elapsed < fadeTime)
            {
                float t = elapsed / fadeTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);

                elapsed += Time.deltaTime;
                yield return null;
            }

            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Damage indicator UI element for collision feedback
    /// </summary>
    public class DamageIndicator : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private CanvasGroup canvasGroup;

        public void Setup(Vector3 screenPosition, float damage)
        {
            transform.position = screenPosition;

            if (damageText == null)
                damageText = GetComponentInChildren<TextMeshProUGUI>();

            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();

            if (damageText != null)
            {
                damageText.text = damage.ToString("F0");
                damageText.color = Color.red;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }
        }

        public void SetAlpha(float alpha)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = alpha;
            }
        }
    }
}