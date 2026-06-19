using TMPro;
using UnityEngine;

public class TimerManager : MonoBehaviour
{
    public float tiempo = 240f; // 4 minutos
    public TextMeshProUGUI timerText;

    void Update()
    {
        if (tiempo > 0)
        {
            tiempo -= Time.deltaTime;

            int minutos = Mathf.FloorToInt(tiempo / 60);
            int segundos = Mathf.FloorToInt(tiempo % 60);

            timerText.text = string.Format("{0:00}:{1:00}", minutos, segundos);
        }
        else
        {
            tiempo = 0;
            timerText.text = "00:00";

            // Aquí luego pondremos la pantalla de derrota
            Debug.Log("TIME OVER");
        }
    }
}