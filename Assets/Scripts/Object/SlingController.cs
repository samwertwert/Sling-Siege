using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class SlingController : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private PlayerInput inputActions;
    
    [Header("Sling Settings")]
    [SerializeField] private float slingForceMultiplier = 10f;
    [SerializeField] private float maxDragDistance = 5f;
    [SerializeField] private float maxTravelDistance = 10f;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private bool movePlayerWhileDragging = true;
    
    [Header("Visual Feedback")]
    [SerializeField] private LineRenderer trajectoryLineRenderer;
    [SerializeField] private LineRenderer drawBackLineRenderer;
    [SerializeField] private bool showTrajectory = true;
    [SerializeField] private Transform endpointIndicator;
    [SerializeField] private GameObject endpointIndicatorPrefab;
    [SerializeField] private Vector3 endpointIndicatorScale = Vector3.one;
    [SerializeField, Min(0.01f)] private float trajectoryLengthMultiplier = 1f;
    
    private Camera mainCamera;
    private GameObject selectedPlayer;
    private Rigidbody2D selectedPlayerRb;
    private Vector2 initialPlayerPosition;
    private Vector2 currentDragPosition;
    private Vector2 pressStartPosition;
    private Vector2 predictedEndPoint;
    private bool isDragging = false;
    
    private void SetupLineRenderers()
    {
        ConfigureLineRenderer(trajectoryLineRenderer);
        ConfigureLineRenderer(drawBackLineRenderer);
    }
    
    private void ConfigureLineRenderer(LineRenderer lineRenderer)
    {
        if (lineRenderer == null) return;
        
        lineRenderer.enabled = false;
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
    }
    
    private void SetupEndpointIndicator()
    {
        if (endpointIndicator == null && endpointIndicatorPrefab != null)
        {
            GameObject indicatorInstance = Instantiate(endpointIndicatorPrefab, transform);
            endpointIndicator = indicatorInstance.transform;
        }
        
        if (endpointIndicator != null)
        {
            endpointIndicator.gameObject.SetActive(false);
            if (endpointIndicatorScale != Vector3.zero)
            {
                endpointIndicator.localScale = endpointIndicatorScale;
            }
        }
    }
    
    private void Awake()
    {
        mainCamera = GetComponent<Camera>();
        
        // Initialize input actions if not assigned
        if (inputActions == null)
        {
            inputActions = new PlayerInput();
        }
        
        SetupLineRenderers();
        SetupEndpointIndicator();
    }
    
    private void OnEnable()
    {
        // Enable input actions and register callbacks
        if (inputActions != null)
        {
            inputActions.Sling.Enable();
            
            // Subscribe to Press action callbacks
            inputActions.Sling.Press.started += OnPressStarted;
            inputActions.Sling.Press.canceled += OnPressCanceled;
        }
    }
    
    private void OnDisable()
    {
        // Disable input actions and unregister callbacks
        if (inputActions != null)
        {
            // Unsubscribe from Press action callbacks
            inputActions.Sling.Press.started -= OnPressStarted;
            inputActions.Sling.Press.canceled -= OnPressCanceled;
            
            inputActions.Sling.Disable();
        }
    }
    
    private void Update()
    {
        // Update drag position while dragging
        if (isDragging && inputActions != null)
        {
            Vector2 screenPosition = inputActions.Sling.Position.ReadValue<Vector2>();
            OnDrag(screenPosition);
        }
        
        // Update predicted endpoint and visual feedback
        UpdateVisualFeedback();
    }
    
    // Callback for when Press action starts
    private void OnPressStarted(InputAction.CallbackContext context)
    {
        // Press started - check if we hit a player and start sling action
        if (inputActions != null)
        {
            Vector2 screenPosition = inputActions.Sling.Position.ReadValue<Vector2>();
            OnTouchStarted(screenPosition);
        }
    }
    
    // Callback for when Press action is canceled
    private void OnPressCanceled(InputAction.CallbackContext context)
    {
        // Press canceled - cancel the sling action
        if (isDragging)
        {
            OnTouchEnded();
        }
    }
    
    private void OnTouchStarted(Vector2 screenPosition)
    {
        if (isDragging) return;
        
        // Convert screen position to world position
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f;
        
        // Raycast to check if we hit a player
        RaycastHit2D hit = Physics2D.Raycast(worldPosition, Vector2.zero, 0f, playerLayer);
        
        if (hit.collider != null)
        {
            selectedPlayer = hit.collider.gameObject;
            selectedPlayerRb = selectedPlayer.GetComponent<Rigidbody2D>();
            
            if (selectedPlayerRb != null)
            {
                initialPlayerPosition = selectedPlayer.transform.position;
                pressStartPosition = worldPosition;
                currentDragPosition = worldPosition;
                predictedEndPoint = initialPlayerPosition;
                isDragging = true;
                
                // Stop the player's current velocity while dragging
                //selectedPlayerRb.velocity = Vector2.zero;
                //selectedPlayerRb.angularVelocity = 0f;
                
                UpdateVisualFeedback();
            }
        }
    }
    
    private void OnDrag(Vector2 screenPosition)
    {
        if (!isDragging || selectedPlayer == null) return;
        
        // Convert screen position to world position
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);
        worldPosition.z = 0f;
        
        // Calculate drag vector from press start position
        Vector2 dragVector = (Vector2)worldPosition - pressStartPosition;
        
        // Limit drag distance
        if (dragVector.magnitude > maxDragDistance)
        {
            dragVector = dragVector.normalized * maxDragDistance;
        }
        
        // Update current drag position
        currentDragPosition = pressStartPosition + dragVector;
        
        // Move player to dragged position for feedback
        if (movePlayerWhileDragging)
        {
            selectedPlayer.transform.position = currentDragPosition;
        }
        
        UpdateVisualFeedback();
    }
    
    private void OnTouchEnded()
    {
        if (!isDragging || selectedPlayer == null || selectedPlayerRb == null) return;
        
        // Apply an impulse toward the predicted endpoint instead of teleporting
        Vector2 targetPosition = isDragging ? predictedEndPoint : (Vector2)selectedPlayer.transform.position;
        Vector2 currentPosition = selectedPlayerRb.position;
        Vector2 toTarget = targetPosition - currentPosition;
        
        // Clear existing velocity before launching
        selectedPlayerRb.velocity = Vector2.zero;
        selectedPlayerRb.angularVelocity = 0f;
        
        if (toTarget.sqrMagnitude > Mathf.Epsilon)
        {
            float impulseMagnitude = toTarget.magnitude * slingForceMultiplier;
            Vector2 impulse = toTarget.normalized * impulseMagnitude;
            selectedPlayerRb.AddForce(impulse, ForceMode2D.Impulse);
        }
        
        // Reset state
        selectedPlayer = null;
        selectedPlayerRb = null;
        isDragging = false;
        
        // Hide visual feedback
        UpdateVisualFeedback();
    }
    
    private void UpdateVisualFeedback()
    {
        bool hasLineRenderer = (trajectoryLineRenderer != null || drawBackLineRenderer != null) && showTrajectory;
        
        if (!hasLineRenderer)
        {
            DisableLineRenderer(trajectoryLineRenderer);
            DisableLineRenderer(drawBackLineRenderer);
            ToggleEndpoint(false);
            return;
        }
        
        if (isDragging && selectedPlayer != null)
        {
            predictedEndPoint = CalculatePredictedEndpoint();
            
            if (drawBackLineRenderer != null)
            {
                drawBackLineRenderer.enabled = true;
                drawBackLineRenderer.SetPosition(0, selectedPlayer.transform.position);
                drawBackLineRenderer.SetPosition(1, currentDragPosition);
            }
            
            if (trajectoryLineRenderer != null)
            {
                trajectoryLineRenderer.enabled = true;
                trajectoryLineRenderer.SetPosition(0, selectedPlayer.transform.position);
                trajectoryLineRenderer.SetPosition(1, predictedEndPoint);
            }
            
            ToggleEndpoint(true);
        }
        else
        {
            DisableLineRenderer(trajectoryLineRenderer);
            DisableLineRenderer(drawBackLineRenderer);
            ToggleEndpoint(false);
        }
    }
    
    private void DisableLineRenderer(LineRenderer lineRenderer)
    {
        if (lineRenderer != null)
        {
            lineRenderer.enabled = false;
        }
    }
    
    private void ToggleEndpoint(bool enable)
    {
        if (endpointIndicator == null) return;
        
        endpointIndicator.gameObject.SetActive(enable);
        if (enable)
        {
            endpointIndicator.position = predictedEndPoint;
        }
    }
    
    private Vector2 CalculatePredictedEndpoint()
    {
        Vector2 direction = (Vector2)selectedPlayer.transform.position - currentDragPosition;
        Vector2 normalized = direction.normalized;
        float dragDistance = Vector2.Distance(selectedPlayer.transform.position, currentDragPosition);
        
        if (dragDistance <= Mathf.Epsilon || selectedPlayer == null)
        {
            return selectedPlayer != null ? (Vector2)selectedPlayer.transform.position : pressStartPosition;
        }
        
        float travelDistance = Mathf.Clamp(dragDistance * trajectoryLengthMultiplier, 0f, maxTravelDistance);
        return (Vector2)selectedPlayer.transform.position + normalized * travelDistance;
    }
    
    private void OnDestroy()
    {
        // Clean up input actions
        if (inputActions != null)
        {
            inputActions.Dispose();
        }
    }
}
