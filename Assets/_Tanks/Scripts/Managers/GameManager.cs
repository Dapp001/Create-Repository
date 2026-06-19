using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace Tanks.Complete
{
    public class GameManager : MonoBehaviour
    {
        public int m_NumRoundsToWin = 5;            
        public float m_StartDelay = 3f;             
        public float m_EndDelay = 3f;               
        public CameraControl m_CameraControl;       
        public TextMeshProUGUI m_MessageText;       
        public TextMeshProUGUI m_TimerText;  
        public GameObject m_TankPrefab;             
        public TankManager[] m_Tanks;          

        private bool m_GameEnded = false;
        private float m_TotalTime = 0f;      

        public float m_MaxTime = 240f; // 4 minutos

        private bool m_TimeOver = false;

        private int m_RoundNumber;                  
        private WaitForSeconds m_StartWait;         
        private WaitForSeconds m_EndWait;           
        private TankManager m_RoundWinner;          
        private TankManager m_GameWinner;           

        private void Start()
        {
            m_StartWait = new WaitForSeconds(m_StartDelay);
            m_EndWait = new WaitForSeconds(m_EndDelay);

            SpawnAllTanks();
            SetCameraTargets();

            StartCoroutine(GameLoop());
        }

        private void Update()
        {
            if (!m_GameEnded)
            {
                m_TotalTime += Time.deltaTime;

                float restante = m_MaxTime - m_TotalTime;

                int minutos = Mathf.FloorToInt(restante / 60);
                int segundos = Mathf.FloorToInt(restante % 60);

                m_TimerText.text = minutos.ToString("00") + ":" + segundos.ToString("00");

                if (restante <= 0)
                {
                    m_TimeOver = true;
                    m_GameEnded = true;

                    DisableTankControl();

                    m_MessageText.text =
                    "<size=50><color=red>TIME OVER</color></size>\n\n" +
                    "<size=30>AMBOS JUGADORES PERDIERON</size>\n\n" +
                    "<size=20>R = Reiniciar\nM = Menu</size>";
                }
            }

            if (m_GameEnded)
            {
                if (Input.GetKeyDown(KeyCode.R))
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

                if (Input.GetKeyDown(KeyCode.M))
                    SceneManager.LoadScene("Menu");
            }
        }

       private void SpawnAllTanks()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                m_Tanks[i].m_Instance =
                    Instantiate(
                        m_TankPrefab,
                        m_Tanks[i].m_SpawnPoint.position,
                        m_Tanks[i].m_SpawnPoint.rotation);

                m_Tanks[i].m_PlayerNumber = i + 1;

                // IMPORTANTE
                m_Tanks[i].ControlIndex = i + 1;

                m_Tanks[i].Setup();
            }
        }

        private void SetCameraTargets()
        {
            Transform[] targets = new Transform[m_Tanks.Length];

            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = m_Tanks[i].m_Instance.transform;
            }

            m_CameraControl.m_Targets = targets;
        }

        private IEnumerator GameLoop()
        {
            yield return StartCoroutine(RoundStarting());
            yield return StartCoroutine(RoundPlaying());
            yield return StartCoroutine(RoundEnding());

            if (m_GameWinner != null)
            {
                yield break;
            }
            else
            {
                StartCoroutine(GameLoop());
            }
        }

        private IEnumerator RoundStarting()
        {
            ResetAllTanks();
            DisableTankControl();

            m_CameraControl.SetStartPositionAndSize();

            m_RoundNumber++;
            m_MessageText.text = "ROUND " + m_RoundNumber;

            yield return m_StartWait;
        }

        private IEnumerator RoundPlaying()
        {
            EnableTankControl();

            m_MessageText.text = string.Empty;

            while (!OneTankLeft())
            {
                yield return null;
            }
        }

        private IEnumerator RoundEnding()
        {
            DisableTankControl();

            m_RoundWinner = null;
            m_RoundWinner = GetRoundWinner();

            if (m_RoundWinner != null)
            {
                m_RoundWinner.m_Wins++;
            }

            m_GameWinner = GetGameWinner();

            string message = EndMessage();
            m_MessageText.text = message;

            yield return m_EndWait;
        }

        private bool OneTankLeft()
        {
            int numTanksLeft = 0;

            for (int i = 0; i < m_Tanks.Length; i++)
            {
                if (m_Tanks[i].m_Instance.activeSelf)
                    numTanksLeft++;
            }

            return numTanksLeft <= 1;
        }

        private TankManager GetRoundWinner()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                if (m_Tanks[i].m_Instance.activeSelf)
                    return m_Tanks[i];
            }

            return null;
        }

        private TankManager GetGameWinner()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                if (m_Tanks[i].m_Wins == m_NumRoundsToWin)
                    return m_Tanks[i];
            }

            return null;
        }

        private string EndMessage()
        {
            string message = "DRAW!";

            if (m_RoundWinner != null)
            {
                message = m_RoundWinner.m_ColoredPlayerText + " WINS THE ROUND!";
            }

            message += "\n\n\n\n";

            for (int i = 0; i < m_Tanks.Length; i++)
            {
                message += m_Tanks[i].m_ColoredPlayerText + ": " + m_Tanks[i].m_Wins + " WINS\n";
            }

            if (m_GameWinner != null)
            {
                m_GameEnded = true;

                int minutos = Mathf.FloorToInt(m_TotalTime / 60);
                int segundos = Mathf.FloorToInt(m_TotalTime % 60);

                message = "<size=50><color=yellow>GAME OVER</color></size>\n\n" +
                "<size=35><color=green>PLAYER " +
                m_GameWinner.m_PlayerNumber +
                " WINS!</color></size>\n\n" +

                "<size=25>Puntaje Final</size>\n" +
                m_Tanks[0].m_Wins + " - " +
                m_Tanks[1].m_Wins +

                "\n\nTiempo:\n" +

                minutos.ToString("00") + ":" +
                segundos.ToString("00") +

                "\n\n<size=20>R = Reiniciar\nM = Menu</size>";
            }

            return message;
        }

        private void ResetAllTanks()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                m_Tanks[i].Reset();
            }
        }

        private void DisableTankControl()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                m_Tanks[i].DisableControl();
            }
        }

        private void EnableTankControl()
        {
            for (int i = 0; i < m_Tanks.Length; i++)
            {
                m_Tanks[i].EnableControl();
            }
        }
    }
}