using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInputHandler2D : MonoBehaviour
{
    public float Horizontal { get; private set; }
    public bool JumpPressedThisFrame { get; private set; }
    public bool FlyHeld { get; private set; }
    public bool AttackPressedThisFrame { get; private set; }
    public bool KamePressedThisFrame { get; private set; }
    public bool ChargeHeld { get; private set; }
    public bool ChargePressedThisFrame { get; private set; }
    public bool SenzuPressedThisFrame { get; private set; }
    public bool ApeTransformPressedThisFrame { get; private set; }
    public bool SolarFlarePressedThisFrame { get; private set; }
    public bool RevivePressedThisFrame { get; private set; }

    public void PollInput()
    {
        Horizontal = 0f;
        JumpPressedThisFrame = false;
        FlyHeld = false;
        AttackPressedThisFrame = false;
        KamePressedThisFrame = false;
        ChargeHeld = false;
        ChargePressedThisFrame = false;
        SenzuPressedThisFrame = false;
        ApeTransformPressedThisFrame = false;
        SolarFlarePressedThisFrame = false;
        RevivePressedThisFrame = false;

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        bool left = keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed;
        bool right = keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed;

        Horizontal = (right ? 1f : 0f) - (left ? 1f : 0f);
        JumpPressedThisFrame = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
        FlyHeld = keyboard.spaceKey.isPressed;
        AttackPressedThisFrame = keyboard.jKey.wasPressedThisFrame || keyboard.digit1Key.wasPressedThisFrame;
        KamePressedThisFrame = keyboard.kKey.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame;
        ChargeHeld = keyboard.lKey.isPressed || keyboard.digit3Key.isPressed;
        ChargePressedThisFrame = keyboard.lKey.wasPressedThisFrame || keyboard.digit3Key.wasPressedThisFrame;
        SenzuPressedThisFrame = keyboard.hKey.wasPressedThisFrame || keyboard.digit4Key.wasPressedThisFrame;
        ApeTransformPressedThisFrame = keyboard.tKey.wasPressedThisFrame || keyboard.digit5Key.wasPressedThisFrame;
        SolarFlarePressedThisFrame = keyboard.qKey.wasPressedThisFrame || keyboard.digit6Key.wasPressedThisFrame;
        RevivePressedThisFrame = keyboard.rKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        Horizontal = Input.GetAxisRaw("Horizontal");
        JumpPressedThisFrame = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
        FlyHeld = Input.GetKey(KeyCode.Space);
        AttackPressedThisFrame = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Alpha1);
        KamePressedThisFrame = Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Alpha2);
        ChargeHeld = Input.GetKey(KeyCode.L) || Input.GetKey(KeyCode.Alpha3);
        ChargePressedThisFrame = Input.GetKeyDown(KeyCode.L) || Input.GetKeyDown(KeyCode.Alpha3);
        SenzuPressedThisFrame = Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.Alpha4);
        ApeTransformPressedThisFrame = Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Alpha5);
        SolarFlarePressedThisFrame = Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Alpha6);
        RevivePressedThisFrame = Input.GetKeyDown(KeyCode.R);
#endif
    }
}
