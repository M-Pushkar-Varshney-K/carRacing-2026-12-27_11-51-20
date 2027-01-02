
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class carMovement : MonoBehaviour
{
    // Platform detection
    bool isMobile;

    // Wheel Colliders
    public WheelCollider frontRightColider;
    public WheelCollider frontLeftColider;
    public WheelCollider backRightColider;
    public WheelCollider backLeftColider;

    // Visual Wheel Meshes
    public Transform frontRightwheel;
    public Transform frontLeftwheel;
    public Transform backRightwheel;
    public Transform backLeftwheel;

    // Car Settings
    public float motorPower = 1500f;
    public float maxSteerAngle = 30f;
    public float brakeForce = 3000f;

    // Mobile Settings
    [Header("Mobile Controls")]
    public float swipeThreshold = 80f;
    public float swipeDuration = 0.5f;
    public float gyroSensitivity = 2f;
    public float maxGyroAngle = 30f;

    float vInput, hInput;
    bool isBraking;

    Rigidbody rb;

    // Mobile input variables
    float mobileThrottle;
    float throttleTimer;
    bool mobileBrake;

    bool touchActive;
    bool touchIsSwipe;

    int activeTouchId = -1;
    Vector2 touchStartPosition;

    float gyroAngle;

    void OnEnable()
    {
        isMobile = Application.isMobilePlatform;

        if (isMobile)
            EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        if (isMobile)
            EnhancedTouchSupport.Disable();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("Rigidbody is missing!");
            enabled = false;
            return;
        }

        rb.centerOfMass = new Vector3(0f, -0.5f, 0f);

        if (isMobile && UnityEngine.InputSystem.Gyroscope.current != null)
        {
            InputSystem.EnableDevice(UnityEngine.InputSystem.Gyroscope.current);
        }

        Debug.Log(isMobile ? "Mobile Controls Enabled" :
                             "Desktop Controls Enabled");
    }

    void Update()
    {
        if (isMobile)
        {
            GetMobileInput();
        }
        else
        {
            GetDesktopInput();
        }
    }

    void FixedUpdate()
    {
        UpdateSpeed();
        UpdateSteering();
        UpdateBrakes();
        RotateWheels();
    }

    // ---------------- MOBILE INPUT ----------------

    void GetMobileInput()
    {
        // Swipe duration
        if (throttleTimer > 0f)
        {
            throttleTimer -= Time.deltaTime;

            if (throttleTimer <= 0f)
                mobileThrottle = 0f;
        }

        var touches = Touch.activeTouches;

        // Reset touch state when no finger is touching
        if (touches.Count == 0)
        {
            touchActive = false;
            touchIsSwipe = false;
            activeTouchId = -1;
            mobileBrake = false;
        }

        foreach (var touch in touches)
        {
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                if (!touchActive)
                {
                    touchActive = true;
                    touchIsSwipe = false;
                    activeTouchId = touch.touchId;
                    touchStartPosition = touch.screenPosition;
                }
            }

            if (touch.touchId != activeTouchId)
                continue;

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
            {
                float deltaY =
                    touch.screenPosition.y - touchStartPosition.y;

                if (!touchIsSwipe &&
                    Mathf.Abs(deltaY) >= swipeThreshold)
                {
                    touchIsSwipe = true;

                    // Swipe up = accelerate
                    // Swipe down = reverse
                    mobileThrottle = deltaY > 0f ? 1f : -1f;

                    throttleTimer = swipeDuration;
                    mobileBrake = false;
                }
            }

            // Hold screen = brake
            if (!touchIsSwipe)
                mobileBrake = true;

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                touchActive = false;
                touchIsSwipe = false;
                activeTouchId = -1;
                mobileBrake = false;
            }
        }

        // Gyroscope steering
        if (UnityEngine.InputSystem.Gyroscope.current != null)
        {
            Vector3 gyro =
                UnityEngine.InputSystem.Gyroscope.current.angularVelocity.ReadValue();

            gyroAngle += gyro.z * Mathf.Rad2Deg *
                         gyroSensitivity * Time.deltaTime;

            gyroAngle = Mathf.Clamp(
                gyroAngle,
                -maxGyroAngle,
                maxGyroAngle
            );

            hInput = Mathf.Clamp(
                gyroAngle / maxGyroAngle,
                -1f,
                1f
            );
        }
        else
        {
            hInput = 0f;
        }

        vInput = mobileThrottle;
        isBraking = mobileBrake;
    }

    // ---------------- DESKTOP INPUT ----------------

    void GetDesktopInput()
    {
        if (Keyboard.current == null)
        {
            vInput = 0f;
            hInput = 0f;
            isBraking = false;
            return;
        }

        vInput = 0f;

        if (Keyboard.current.wKey.isPressed ||
            Keyboard.current.upArrowKey.isPressed)
            vInput += 1f;

        if (Keyboard.current.sKey.isPressed ||
            Keyboard.current.downArrowKey.isPressed)
            vInput -= 1f;

        hInput = 0f;

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
            hInput += 1f;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
            hInput -= 1f;

        isBraking = Keyboard.current.spaceKey.isPressed;
    }

    // ---------------- CAR PHYSICS ----------------

    void UpdateSpeed()
    {
        if (vInput != 0f)
            rb.WakeUp();

        float torque = motorPower * vInput;

        frontRightColider.motorTorque = torque;
        frontLeftColider.motorTorque = torque;
        backRightColider.motorTorque = torque;
        backLeftColider.motorTorque = torque;
    }

    void UpdateSteering()
    {
        float speed = rb.linearVelocity.magnitude * 3.6f;

        float steerLimit = Mathf.Lerp(
            maxSteerAngle,
            10f,
            Mathf.Clamp01(speed / 150f)
        );

        float steerAngle = steerLimit * hInput;

        frontRightColider.steerAngle = steerAngle;
        frontLeftColider.steerAngle = steerAngle;
    }

    void UpdateBrakes()
    {
        float brake = isBraking ? brakeForce : 0f;

        frontRightColider.brakeTorque = brake;
        frontLeftColider.brakeTorque = brake;
        backRightColider.brakeTorque = brake;
        backLeftColider.brakeTorque = brake;
    }

    // ---------------- WHEEL VISUALS ----------------

    void RotateWheels()
    {
        RotateWheel(frontRightwheel, frontRightColider);
        RotateWheel(frontLeftwheel, frontLeftColider);
        RotateWheel(backRightwheel, backRightColider);
        RotateWheel(backLeftwheel, backLeftColider);
    }

    void RotateWheel(Transform wheel, WheelCollider wheelCollider)
    {
        if (wheel == null || wheelCollider == null)
            return;

        wheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);

        wheel.position = pos;
        wheel.rotation = rot;
    }

    // Reset mobile steering calibration
    public void CalibrateGyroscope()
    {
        gyroAngle = 0f;
    }
}
