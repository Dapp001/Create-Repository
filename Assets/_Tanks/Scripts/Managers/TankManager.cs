using System;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.InputSystem.Users;

namespace Tanks.Complete
{
    [Serializable]
    public class TankManager
    {
        [HideInInspector] public Color m_PlayerColor;           // Color del tanque
        public Transform m_SpawnPoint;                          // Punto de aparición
        [HideInInspector] public int m_PlayerNumber;            // Número de jugador
        [HideInInspector] public string m_ColoredPlayerText;    // Texto formateado con color
        [HideInInspector] public GameObject m_Instance;         // Instancia del objeto en escena
        [HideInInspector] public int m_Wins;                    // Contador de victorias
        
        public int ControlIndex { get; set; } = 1;              // Índice de control (1 o 2)

        private TankMovement m_Movement;                        // Referencia al movimiento
        private TankShooting m_Shooting;                        // Referencia al disparo
        private GameObject m_CanvasGameObject;                  // UI de barra de vida
        private InputUser m_InputUser;                          // Usuario del Input System
        
        public void Setup ()
        {
            m_Movement = m_Instance.GetComponent<TankMovement> ();
            m_Shooting = m_Instance.GetComponent<TankShooting> ();
            m_CanvasGameObject = m_Instance.GetComponentInChildren<Canvas> ().gameObject;

            // Vinculación del usuario de entrada para el nuevo Input System
            var inputUser = m_Instance.GetComponent<TankInputUser>();
            if (inputUser != null)
            {
                inputUser.SetNewInputUser(m_InputUser);
            }

            // Configuración de variables en el movimiento
            m_Movement.m_PlayerNumber = m_PlayerNumber;
            m_Movement.ControlIndex = ControlIndex;
            
            // Texto con color HTML
            m_ColoredPlayerText = "<color=#" + ColorUtility.ToHtmlStringRGB(m_PlayerColor) + ">PLAYER " + m_PlayerNumber + "</color>";

            // Colorear el chasis del tanque
            MeshRenderer[] renderers = m_Instance.GetComponentsInChildren<MeshRenderer> ();
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                for (int j = 0; j < renderer.materials.Length; ++j)
                {
                    if (renderer.materials[j].name.Contains("TankColor"))
                    {
                        renderer.materials[j].color = m_PlayerColor;
                    }
                }
            }
        }

        public void DisableControl ()
        {
            m_Movement.enabled = false;
            m_Shooting.enabled = false;
            m_CanvasGameObject.SetActive (false);
        }

        public void EnableControl ()
        {
            m_Movement.enabled = true;
            m_Shooting.enabled = true;
            m_CanvasGameObject.SetActive (true);
        }

        public void Reset ()
        {
            m_Instance.transform.position = m_SpawnPoint.position;
            m_Instance.transform.rotation = m_SpawnPoint.rotation;

            m_Instance.SetActive (false);
            m_Instance.SetActive (true);
        }
    }
    
}