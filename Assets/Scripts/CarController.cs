using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class CarController : NetworkBehaviour
{
    [SerializeField] private CharacterController carCantroller;
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private GameObject XRRig;
    [Header("Car Settings")]
    [SerializeField] private float maxSpeed = 30f;
    [SerializeField] private float maxRevSpeed = 3f;
    [SerializeField] private float currentSpeed = 0f;
    [SerializeField] private float acceleration = 3f;

    [Header("Braking System")]
    [SerializeField] private AnimationCurve brakeCurve;
    [SerializeField] private float maxBrakeForce = 15f;
    [SerializeField] private bool isBraking = false;

    [Header("Steering System")]
    [SerializeField] private AnimationCurve steerCurve;
    [SerializeField] private float steerAngle = 45f;
    [SerializeField] private float steerSpeed = 30f;

    [Header("Visuals")]
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private List<Transform> frontWheels;
    [SerializeField] private List<Transform> rearWheels;
    [SerializeField] private float wheelRadius = 0.25f;
    private float frontWheelRotation = 0f;
    private float rearWheelRotation = 0f;


    // Inputs
    private float hInput;
    private float vInput;
    private float brakeInput;

    private void Awake()
    {
        if (carCantroller == null) carCantroller = GetComponent<CharacterController>();
        if (playerInput == null) playerInput = GetComponent<PlayerInput>();

        if (playerInput != null) playerInput.enabled = false;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (!IsOwner)
        {
            DisableNonOwnerComponents();
        } else
        {
            EnableOwnerComponents();
        }
    }

    private void DisableNonOwnerComponents()
    {
        // Deshabilitar componentes que no son necesarios para el cliente que no es dueño del auto.
        carCantroller.enabled = false;
        playerInput.enabled = false;
        XRRig.SetActive(false);
    }

    private void EnableOwnerComponents()
    {
        // Habilitar componentes necesarios para el cliente que es dueño del auto.
        carCantroller.enabled = true;
        playerInput.enabled = true;
        XRRig.SetActive(true);
    }

    private void OnEnable()
    {
        transform.position = new Vector3(-65.3096466f, 9.53674316e-07f, 94.1500015f);
    }

    void Start()
    {
        // Esta una curva para el frenado del auto.
        // La curva define la fuerza de frenado en función de la velocidad actual del auto.
        // La idea es "simular" que el auto por la inercia frena mas lento a altas velocidades.
        // Estos son los factores que definen la curva:
        brakeCurve = new AnimationCurve(
            new Keyframe(0f, 1f), // A bajas velocidades, la fuerza de frenado es máxima.
            new Keyframe(maxSpeed, 0.2f) // A altas velocidades, la fuerza de frenado es mínima.
        );
        brakeCurve.preWrapMode = WrapMode.Clamp;
        brakeCurve.postWrapMode = WrapMode.Clamp;

        steerCurve = new AnimationCurve(
            new Keyframe(0f, 0.2f),
            new Keyframe(maxSpeed, 1f)
        );
        steerCurve.preWrapMode = WrapMode.Clamp;
        steerCurve.postWrapMode = WrapMode.Clamp;
    }

    void Update()
    {
        if (!IsOwner) return; // Solo el jugador que controla el auto puede actualizarlo.

        hInput = playerInput.actions["Steer"].ReadValue<float>();
        vInput = playerInput.actions["Throttle"].ReadValue<float>();
        brakeInput = playerInput.actions["Brake"].ReadValue<float>();

        HandleMotor();
        HandleSteer();
    }

    void HandleMotor()
    {
        // 
        isBraking = (Mathf.Sign(vInput) != Mathf.Sign(currentSpeed) && currentSpeed != 0 || vInput < 1 || brakeInput > 0);

        if (isBraking)
        {
            ApplyBrake();
            if (Mathf.Abs(currentSpeed) < 0.1f) { currentSpeed = 0; isBraking = false; }
        }
        else if (vInput > 0)
        {
            currentSpeed += acceleration * Time.deltaTime;
        }
        else if (vInput < 0)
        {
            currentSpeed -= acceleration * Time.deltaTime;
        }

        currentSpeed = Mathf.Clamp(currentSpeed, -maxRevSpeed, maxSpeed);
        Vector3 moveDirection = transform.forward * currentSpeed;
        carCantroller.Move(moveDirection * Time.deltaTime);
    }

    void ApplyBrake()
    {
        // Si el jugador deja de acelerar, el auto desacelera hasta detenerse.
        // El auto desacelera más rápido si el jugador frena manualmente.

        float brakeForce = maxBrakeForce * brakeCurve.Evaluate(Mathf.Abs(currentSpeed));
        //Debug.Log("Effective brake force: " + brakeForce);

        if (vInput < 1 && brakeInput == 0) { currentSpeed = Mathf.Lerp(currentSpeed, 0, acceleration / 10 * Time.deltaTime); }
        else { currentSpeed = Mathf.MoveTowards(currentSpeed, 0, brakeForce * Time.deltaTime); /*Debug.Log("Applying: " + brakeForce);*/ }
    }

    void HandleSteer()
    {
        float effectiveSteerSpeed = steerCurve.Evaluate(Mathf.Abs(currentSpeed)) * steerSpeed;

        // El auto solo puede girar si se está moviendo.
        if (Mathf.Abs(currentSpeed) > 0.1f)
        {
            // dir es 1 si el auto va hacia adelante, -1 si va hacia atrás.
            // Esto es para que el auto gire en la dirección correcta al ir en reversa.
            float dir = Mathf.Sign(currentSpeed);
            Quaternion targetRotation = transform.rotation * Quaternion.Euler(0f, hInput * dir * steerAngle * Time.deltaTime, 0f);
            Quaternion currentRotation = Quaternion.Slerp(transform.rotation, targetRotation, effectiveSteerSpeed);

            transform.rotation = currentRotation;
        }

        // Rotar las ruedas visualmente.
        float rotationPerFrame = currentSpeed * Time.deltaTime;
        float wheelCircumference = 2f * Mathf.PI * wheelRadius;
        float rotationDegrees = (rotationPerFrame / wheelCircumference) * 360f;

        frontWheelRotation += rotationDegrees;
        rearWheelRotation += rotationDegrees;

        if (frontWheelRotation > 360f) frontWheelRotation -= 360f;
        if (rearWheelRotation > 360f) rearWheelRotation -= 360f;

        foreach (Transform wheel in frontWheels)
        {
            wheel.localRotation = Quaternion.Euler(frontWheelRotation, hInput * steerAngle, 0f);
        }

        foreach (Transform wheel in rearWheels)
        {
            wheel.localRotation = Quaternion.Euler(rearWheelRotation, 0f, 0f);
        }

        steeringWheel.localRotation = Quaternion.Euler(23.253f, 0f, -hInput * 130f);

    }
}
