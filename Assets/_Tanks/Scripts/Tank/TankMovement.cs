using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Users;

namespace Tanks.Complete
{
    //Ensure it run before the TankShooting component as TankShooting grabs the InputUser from this when there are no
    //GameManager set (used during learning experience to test tank in empty scenes)
    [DefaultExecutionOrder(-10)]
    public class TankMovement : MonoBehaviour
    {
        [Tooltip("The player number. Without a tank selection menu, Player 1 is left keyboard control, Player 2 is right keyboard")]
        public int m_PlayerNumber = 1;              // Used to identify which tank belongs to which player.  This is set by this tank's manager.
        [Tooltip("The speed in unity unit/second the tank move at")]
        public float m_Speed = 12f;                 // How fast the tank moves forward and back.
        [Tooltip("The speed in deg/s that tank will rotate at")]
        public float m_TurnSpeed = 180f;            // How fast the tank turns in degrees per second.
        [Tooltip("If set to true, the tank auto orient and move toward the pressed direction instead of rotating on left/right and move forward on up")]
        public bool m_IsDirectControl;
        public AudioSource m_MovementAudio;         // Reference to the audio source used to play engine sounds. NB: different to the shooting audio source.
        public AudioClip m_EngineIdling;            // Audio to play when the tank isn't moving.
        public AudioClip m_EngineDriving;           // Audio to play when the tank is moving.
		public float m_PitchRange = 0.2f;           // The amount by which the pitch of the engine noises can vary.
        [Tooltip("Is set to true this will be controlled by the computer and not a player")]
        public bool m_IsComputerControlled = false; // Is this tank player or computer controlled
        [HideInInspector]
        public TankInputUser m_InputUser;            // The Input User component for that tanks. Contains the Input Actions.
        
        public Rigidbody Rigidbody => m_Rigidbody;
        
        public int ControlIndex { get; set; } = -1; //this define the index of the control 1 = left keyboard or pad, 2 = right keyboard, -1 = no control
        
        private string m_MovementAxisName;          // The name of the input axis for moving forward and back.
        private string m_TurnAxisName;              // The name of the input axis for turning.
        private Rigidbody m_Rigidbody;              // Reference used to move the tank.
        private float m_MovementInputValue;         // The current value of the movement input.
        private float m_TurnInputValue;             // The current value of the turn input.
        private Vector3 m_ExplosionForceValue;      // The current value of the force  applied on the tank from an explosion.
        private float m_OriginalPitch;              // The pitch of the audio source at the start of the scene.
        private ParticleSystem[] m_particleSystems; // References to all the particles systems used by the Tanks

        private Vector3 m_RequestedDirection;       // In Direct Control mode, store the direction the user *wants* to go toward

        private InputAction m_CombinedMoveAction; // Para el Input System moderno (Vector2)
        private InputAction m_MoveAction;         // Fallback viejo
        private InputAction m_TurnAction;         // Fallback viejo
        private bool m_UseVector2Input = false;
        
        
        private void Awake()
        {
            m_Rigidbody = GetComponent<Rigidbody>();

            m_InputUser = GetComponent<TankInputUser>();
            if (m_InputUser == null)
                m_InputUser = gameObject.AddComponent<TankInputUser>();
        }


        private void OnEnable ()
        {
            // Computer controlled tank are kinematic
            m_Rigidbody.isKinematic = false;

            // Also reset the input values and explosion force.
            m_MovementInputValue = 0f;
            m_TurnInputValue = 0f;
            m_ExplosionForceValue = Vector3.zero;
            // We grab all the Particle systems child of that Tank to be able to Stop/Play them on Deactivate/Activate
            // It is needed because we move the Tank when spawning it, and if the Particle System is playing while we do that
            // it "think" it move from (0,0,0) to the spawn point, creating a huge trail of smoke
            m_particleSystems = GetComponentsInChildren<ParticleSystem>();
            for (int i = 0; i < m_particleSystems.Length; ++i)
            {
                m_particleSystems[i].Play();
            }
        }


        private void OnDisable ()
        {
            // When the tank is turned off, set it to kinematic so it stops moving.
            m_Rigidbody.isKinematic = true;

            // Stop all particle system so it "reset" it's position to the actual one instead of thinking we moved when spawning
            for(int i = 0; i < m_particleSystems.Length; ++i)
            {
                m_particleSystems[i].Stop();
            }
        }


        private void Start ()
        {
            if (m_IsComputerControlled)
            {
                //var ai = GetComponent<TankAI>();
                //if (ai == null) gameObject.AddComponent<TankAI>();
            }

            if (ControlIndex == -1 && !m_IsComputerControlled)
            {
                ControlIndex = m_PlayerNumber;
            }
            
            var mobileControl = FindAnyObjectByType<MobileUIControl>();
            
            if (mobileControl != null && ControlIndex == 1)
            {
                m_InputUser.SetNewInputUser(InputUser.PerformPairingWithDevice(mobileControl.Device));
                m_InputUser.ActivateScheme("Gamepad");
            }
            else
            {
                try 
                {
                    Debug.Log("Tanque " + m_PlayerNumber + " ControlIndex = " + ControlIndex);

                    m_InputUser.ActivateScheme(
                        ControlIndex == 1
                            ? "KeyboardLeft"
                            : "KeyboardRight");;
                }
                catch (System.ArgumentException)
                {
                    try
                    {
                        m_InputUser.ActivateScheme("Keyboard&Mouse");
                    }
                    catch (System.ArgumentException)
                    {
                        Debug.LogWarning("[TankMovement] No se pudo emparejar un esquema específico.");
                    }
                }
            }

            // 1. Intentar el nuevo estándar de Unity: buscar una acción compuesta llamada "Move"
            m_CombinedMoveAction = m_InputUser.ActionAsset.FindAction("Move");

            if (m_CombinedMoveAction != null)
            {
                m_UseVector2Input = true;
                m_CombinedMoveAction.Enable();
            }
            else
            {
                // 2. Fallback si usa el mapa antiguo con ejes separados
                m_MovementAxisName = "Vertical";
                m_TurnAxisName = "Horizontal";
                m_MoveAction = m_InputUser.ActionAsset.FindAction(m_MovementAxisName);
                m_TurnAction = m_InputUser.ActionAsset.FindAction(m_TurnAxisName);

                if (m_MoveAction != null && m_TurnAction != null)
                {
                    m_MoveAction.Enable();
                    m_TurnAction.Enable();
                }
                else
                {
                    Debug.LogError("[TankMovement] Error Crítico: No se encontró la acción 'Move' (Vector2) ni los ejes 'Vertical'/'Horizontal' en tu Asset de Inputs.", this);
                }
            }
            
            if(m_MovementAudio)
            {
                m_OriginalPitch = m_MovementAudio.pitch;
            }
        }


        private void Update ()
        {
            if (!m_IsComputerControlled)
            {
                if (m_UseVector2Input && m_CombinedMoveAction != null)
                {
                    Vector2 inputVector = m_CombinedMoveAction.ReadValue<Vector2>();
                    m_MovementInputValue = inputVector.y; // W/S o Flechas Arriba/Abajo
                    m_TurnInputValue = inputVector.x;     // A/D o Flechas Izquierda/Derecha
                }
                else if (m_MoveAction != null && m_TurnAction != null)
                {
                    m_MovementInputValue = m_MoveAction.ReadValue<float>();
                    m_TurnInputValue = m_TurnAction.ReadValue<float>();
                }
            }
            
            if(m_MovementAudio)
            {
                EngineAudio ();
            }
        }


        private void EngineAudio ()
        {
            // If there is no input (the tank is stationary)...
            if (Mathf.Abs (m_MovementInputValue) < 0.1f && Mathf.Abs (m_TurnInputValue) < 0.1f)
            {
                // ... and if the audio source is currently playing the driving clip...
                if (m_MovementAudio.clip == m_EngineDriving)
                {
                    // ... change the clip to idling and play it.
                    m_MovementAudio.clip = m_EngineIdling;
                    m_MovementAudio.pitch = Random.Range (m_OriginalPitch - m_PitchRange, m_OriginalPitch + m_PitchRange);
                    m_MovementAudio.Play ();
                }
            }
            else
            {
                // Otherwise if the tank is moving and if the idling clip is currently playing...
                if (m_MovementAudio.clip == m_EngineIdling)
                {
                    // ... change the clip to driving and play.
                    m_MovementAudio.clip = m_EngineDriving;
                    m_MovementAudio.pitch = Random.Range(m_OriginalPitch - m_PitchRange, m_OriginalPitch + m_PitchRange);
                    m_MovementAudio.Play();
                }
            }
        }


        private void FixedUpdate ()
        {
            // Validación segura del Scheme usando ?. y el operador de coalescencia null
            string schemeName = m_InputUser.InputUser.controlScheme?.name ?? "";

            if (schemeName == "Gamepad" || m_IsDirectControl)
            {
                var camForward = Camera.main.transform.forward;
                camForward.y = 0;

                if (camForward.sqrMagnitude < 0.0001f)
                {
                    camForward = Camera.main.transform.up;
                    camForward.y = 0;
                }

                camForward.Normalize();
                var camRight = Vector3.Cross(Vector3.up, camForward);
                
                m_RequestedDirection = (camForward * m_MovementInputValue + camRight * m_TurnInputValue);
                m_RequestedDirection.Normalize();
            }
            
            Move();
            Turn();
        }

        private void Move ()
        {
            float speedInput = 0.0f;
            string schemeName = m_InputUser.InputUser.controlScheme?.name ?? "";
            
            if (schemeName == "Gamepad" || m_IsDirectControl)
            {
                speedInput = m_RequestedDirection.magnitude;
                speedInput *= 1.0f - Mathf.Clamp01((Vector3.Angle(m_RequestedDirection, transform.forward) - 90) / 90.0f);
            }
            else
            {
                speedInput = m_MovementInputValue;
            }
            
            Vector3 movement = transform.forward * speedInput * m_Speed;
            m_Rigidbody.linearVelocity = movement + m_ExplosionForceValue;
            m_ExplosionForceValue = Vector3.Lerp(m_ExplosionForceValue, Vector3.zero, Time.deltaTime * 3f);
        }

        private void Turn ()
        {
            Quaternion turnRotation;
            string schemeName = m_InputUser.InputUser.controlScheme?.name ?? "";

            if (schemeName == "Gamepad" || m_IsDirectControl)
            {
                float angleTowardTarget = Vector3.SignedAngle(m_RequestedDirection, transform.forward, transform.up);
                var rotatingAngle = Mathf.Sign(angleTowardTarget) * Mathf.Min(Mathf.Abs(angleTowardTarget), m_TurnSpeed * Time.deltaTime);
                turnRotation = Quaternion.AngleAxis(-rotatingAngle, Vector3.up);
            }
            else
            {
                float turn = m_TurnInputValue * m_TurnSpeed * Time.deltaTime;
                turnRotation = Quaternion.Euler (0f, turn, 0f);
            }

            m_Rigidbody.MoveRotation (m_Rigidbody.rotation * turnRotation);
        }

        public void AddExplosionForce(float explosionForce, Vector3 explosionPosition, float explosionRadius, float upwardsModifier = 0f)
        {
            // Direction from the center of the explosion to the rigidbody
            Vector3 explosionDir = transform.position - explosionPosition;
            float explosionDistance = explosionDir.magnitude;

            // Normalize and apply vertical modifier if exists
            if (upwardsModifier != 0)
            {
                explosionDir.y += upwardsModifier;
                explosionDir.Normalize();
            }
            else
            {
                explosionDir = explosionDir.normalized;
            }

            // Attenuation factor according to distance
            float attenuation = 1f - Mathf.Clamp01(explosionDistance / explosionRadius);

            // Resulting speed according to ForceMode
            Vector3 velocityChange = explosionDir * (explosionForce * attenuation);

            m_ExplosionForceValue = velocityChange;
        }
    }
}