using UnityEngine;

public class UIDirectionControl : MonoBehaviour
{
    public bool m_UseRelativeRotation = true;  // Controla si mantiene la rotación original absoluta

    private Quaternion m_RelativeRotation;

    private void Start()
    {
        // Guardamos la rotación inicial del canvas al empezar la partida
        m_RelativeRotation = transform.parent.localRotation;
    }

    private void LateUpdate()
    {
        // En cada frame de renderizado, forzamos al canvas a ignorar la rotación del tanque
        if (m_UseRelativeRotation)
        {
            transform.rotation = m_RelativeRotation;
        }
    }
}