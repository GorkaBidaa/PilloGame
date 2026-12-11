using UnityEngine;
using Hulan.PilloSDK.DeviceManager;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PilloWindowsBridge : MonoBehaviour
{
#if UNITY_EDITOR_WIN
    [Header("Windows Simulator Settings")]
    [Tooltip("Pressure value for Soft key (1).")]
    public int softKeyPressure = 35;

    [Tooltip("Pressure value for Normal key (2).")]
    public int normalKeyPressure = 60;

    [Tooltip("Pressure value for Hard key (3).")]
    public int hardKeyPressure = 90;

    [Tooltip("Pressure change per frame when holding ramp keys (Z/X).")]
    public int rampSpeed = 3;

    private const string VirtualDeviceId = "Windows-Virtual-Pillo";
    private int currentSimulatedPressure = 0;

    private void Start()
    {
        // Manually trigger the SDK initialization events on Windows Editor
        // so the Pillo Simulator window leaves the "not initialized" state
        PilloDeviceManager.onCentralDidInitialize?.Invoke();
        PilloDeviceManager.onCentralDidStartScanning?.Invoke();
        PilloDeviceManager.onPeripheralDidConnect?.Invoke(VirtualDeviceId);
        Debug.Log("[PilloWindowsBridge] Virtual Pillo Central initialized for Windows Editor.");
        Debug.Log("[PilloWindowsBridge] Controls: 1=Soft, 2=Normal, 3=Hard, Space=Quick Tap, Z= Ramp Up, X=Ramp Down");
    }

    private void Update()
    {
        bool pressureChanged = false;
        int targetPressure = currentSimulatedPressure;

        // Discrete pressure keys
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.isPressed)
                targetPressure = softKeyPressure;
            else if (Keyboard.current.digit2Key.isPressed)
                targetPressure = normalKeyPressure;
            else if (Keyboard.current.digit3Key.isPressed)
                targetPressure = hardKeyPressure;

            // Ramp keys for gradual testing
            if (Keyboard.current.zKey.isPressed)
                targetPressure = Mathf.Min(100, currentSimulatedPressure + rampSpeed);
            else if (Keyboard.current.xKey.isPressed)
                targetPressure = Mathf.Max(0, currentSimulatedPressure - rampSpeed);

            // Quick tap with Space
            if (Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                targetPressure = normalKeyPressure;
                pressureChanged = true;
            }
            else if (Keyboard.current.spaceKey.wasReleasedThisFrame)
            {
                targetPressure = 0;
                pressureChanged = true;
            }
        }
#else
        if (UnityEngine.Input.GetKey(KeyCode.Alpha1))
            targetPressure = softKeyPressure;
        else if (UnityEngine.Input.GetKey(KeyCode.Alpha2))
            targetPressure = normalKeyPressure;
        else if (UnityEngine.Input.GetKey(KeyCode.Alpha3))
            targetPressure = hardKeyPressure;
        
        if (UnityEngine.Input.GetKey(KeyCode.Z))
            targetPressure = Mathf.Min(100, currentSimulatedPressure + rampSpeed);
        else if (UnityEngine.Input.GetKey(KeyCode.X))
            targetPressure = Mathf.Max(0, currentSimulatedPressure - rampSpeed);
        
        if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
        {
            targetPressure = normalKeyPressure;
            pressureChanged = true;
        }
        else if (UnityEngine.Input.GetKeyUp(KeyCode.Space))
        {
            targetPressure = 0;
            pressureChanged = true;
        }
#endif

        // Smooth transition for ramp keys
        if (targetPressure != currentSimulatedPressure)
        {
            currentSimulatedPressure = targetPressure;
            pressureChanged = true;
        }

        // Send pressure to SDK
        if (pressureChanged)
        {
            PilloDeviceManager.onPeripheralPressureDidChange?.Invoke(VirtualDeviceId, currentSimulatedPressure);
        }
    }
#endif
}