using UnityEngine;
using Hulan.PilloSDK.DeviceManager;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PilloWindowsBridge : MonoBehaviour
{
#if UNITY_EDITOR_WIN
    [Header("Windows Simulator Settings")]
    [Tooltip("Pressure value for Soft key (1). Simulates a 15 tap.")]
    public int softKeyPressure = 15;

    [Tooltip("Pressure value for Normal key (2 or Space). Simulates a 50 tap.")]
    public int normalKeyPressure = 50;

    [Tooltip("Pressure value for Hard key (3). Simulates an 85 tap.")]
    public int hardKeyPressure = 85;

    [Header("Ramp Settings")]
    [Tooltip("Pressure change per SECOND when holding ramp keys (Z/X). E.g., 60 means +1 per frame at 60fps.")]
    public float rampSpeed = 60f;

    private const string VirtualDeviceId = "Windows-Virtual-Pillo";

    // Internal float for smooth, frame-rate independent ramping
    private float currentSimulatedPressureFloat = 0f;
    private int lastSentPressure = 0;

    private void Start()
    {
        // Manually trigger the SDK initialization events on Windows Editor
        PilloDeviceManager.onCentralDidInitialize?.Invoke();
        PilloDeviceManager.onCentralDidStartScanning?.Invoke();
        PilloDeviceManager.onPeripheralDidConnect?.Invoke(VirtualDeviceId);

        Debug.Log("[PilloWindowsBridge] Virtual Pillo Central initialized for Windows Editor.");
        Debug.Log("[PilloWindowsBridge] Controls: 1=Soft(15), 2/Space=Normal(50), 3=Hard(85) [Quick Tap], Z=Ramp Up, X=Ramp Down");
    }

    private void Update()
    {
        float targetPressureFloat = currentSimulatedPressureFloat;
        bool tapKeyActive = false;
        int tapTarget = 0;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            var k = Keyboard.current;

            // Evaluate Quick Tap keys (1, 2, 3, Space)
            // Priority: 3 > 2/Space > 1
            if (k.digit3Key.isPressed)
            {
                tapTarget = hardKeyPressure;
                tapKeyActive = true;
            }
            else if (k.digit2Key.isPressed || k.spaceKey.isPressed)
            {
                tapTarget = normalKeyPressure;
                tapKeyActive = true;
            }
            else if (k.digit1Key.isPressed)
            {
                tapTarget = softKeyPressure;
                tapKeyActive = true;
            }

            if (tapKeyActive)
            {
                targetPressureFloat = tapTarget;
            }
            else
            {
                // If no tap key is held, check if one was just released to force drop to 0
                if (k.digit1Key.wasReleasedThisFrame || k.digit2Key.wasReleasedThisFrame ||
                    k.digit3Key.wasReleasedThisFrame || k.spaceKey.wasReleasedThisFrame)
                {
                    targetPressureFloat = 0f;
                }
                //Evaluate Ramp keys (Z, X) using deltaTime if no tap key is active
                else
                {
                    if (k.zKey.isPressed)
                        targetPressureFloat = Mathf.Min(100f, currentSimulatedPressureFloat + rampSpeed * Time.deltaTime);
                    else if (k.xKey.isPressed)
                        targetPressureFloat = Mathf.Max(0f, currentSimulatedPressureFloat - rampSpeed * Time.deltaTime);
                }
            }
        }
#else
        // Legacy Input System fallback
        // 1. Evaluate Quick Tap keys
        if (UnityEngine.Input.GetKey(KeyCode.Alpha3))
        {
            tapTarget = hardKeyPressure;
            tapKeyActive = true;
        }
        else if (UnityEngine.Input.GetKey(KeyCode.Alpha2) || UnityEngine.Input.GetKey(KeyCode.Space))
        {
            tapTarget = normalKeyPressure;
            tapKeyActive = true;
        }
        else if (UnityEngine.Input.GetKey(KeyCode.Alpha1))
        {
            tapTarget = softKeyPressure;
            tapKeyActive = true;
        }

        if (tapKeyActive)
        {
            targetPressureFloat = tapTarget;
        }
        else
        {
            // Check for release to force 0
            if (UnityEngine.Input.GetKeyUp(KeyCode.Alpha1) || UnityEngine.Input.GetKeyUp(KeyCode.Alpha2) || 
                UnityEngine.Input.GetKeyUp(KeyCode.Alpha3) || UnityEngine.Input.GetKeyUp(KeyCode.Space))
            {
                targetPressureFloat = 0f;
            }
            // 2. Evaluate Ramp keys using deltaTime
            else
            {
                if (UnityEngine.Input.GetKey(KeyCode.Z))
                    targetPressureFloat = Mathf.Min(100f, currentSimulatedPressureFloat + rampSpeed * Time.deltaTime);
                else if (UnityEngine.Input.GetKey(KeyCode.X))
                    targetPressureFloat = Mathf.Max(0f, currentSimulatedPressureFloat - rampSpeed * Time.deltaTime);
            }
        }
#endif

        // Update internal float state
        currentSimulatedPressureFloat = targetPressureFloat;

        // Convert to int for SDK
        int intPressure = Mathf.RoundToInt(currentSimulatedPressureFloat);

        // Send pressure to SDK only if the integer value changed
        if (intPressure != lastSentPressure)
        {
            lastSentPressure = intPressure;
            PilloDeviceManager.onPeripheralPressureDidChange?.Invoke(VirtualDeviceId, intPressure);
        }
    }
#endif
}