using UnityEngine;
// 1. You must add this namespace at the top
using UnityEngine.InputSystem;

public class GraphCameraController : MonoBehaviour
{
    [Header("Movement Speeds")]
    [SerializeField] private float lookSpeed = 0.05f; 
    [SerializeField] private float scrollSpeed = 1.0f;
    [SerializeField] private float panSpeed = 0.005f;

    private float rotationX = 0.0f;
    private float rotationY = 0.0f;

    void Start()
    {
        Vector3 currentRotation = transform.localRotation.eulerAngles;
        rotationY = currentRotation.y;
        rotationX = currentRotation.x;
    }

    void Update()
    {
        HandleLookAround();
        HandleZoom();
        HandlePanning();
    }

    // 1. Right Click for Head Movement
    private void HandleLookAround()
    {
        // Check if Right Mouse Button is currently held down
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            rotationY += mouseDelta.x * lookSpeed;
            rotationX -= mouseDelta.y * lookSpeed;
            rotationX = Mathf.Clamp(rotationX, -85f, 85f);

            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0);
        }
    }

    // 2. Scroll Wheel Up/Down for Moving Forward/Backward
    private void HandleZoom()
    {
        if (Mouse.current != null)
        {
            // New Input System reads scroll as a Vector2 (usually Y holds the scroll direction value)
            float scrollInput = Mouse.current.scroll.ReadValue().y;

            if (Mathf.Abs(scrollInput) > 0.01f)
            {
                // Normalize the input to avoid hyper-speed scrolling differences across mice
                float normalizedScroll = Mathf.Sign(scrollInput);
                transform.Translate(Vector3.forward * normalizedScroll * scrollSpeed, Space.Self);
            }
        }
    }

    // 3. Pressing Scroll Wheel (Middle Click) for Panning
    private void HandlePanning()
    {
        // Check if Middle Mouse Button / Scroll Wheel is held down
        if (Mouse.current != null && Mouse.current.middleButton.isPressed)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();

            Vector3 panDirection = (-transform.right * mouseDelta.x + -transform.up * mouseDelta.y) * panSpeed;
            transform.position += panDirection;
        }
    }
}