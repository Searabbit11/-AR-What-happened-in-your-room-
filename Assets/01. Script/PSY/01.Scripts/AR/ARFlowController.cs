using System;
using UnityEngine;

namespace _01._Script.PSY._01.Scripts.AR
{
    public class ARFlowController : MonoBehaviour
    {
        [Header("종속성")] 
        [SerializeField] private ARScanProvider scanProvider;
        [SerializeField] private GameObject startButton;

        private bool isScanFinished = false;


            // 이벤트 데이터(float, float)는 받지만 사용하지 않음을 _ 기호로 명시
        private void OnEnable() => scanProvider.OnScanProgressUpdated +=
            CheckGameStartCondition;
        private void OnDisable() => scanProvider.OnScanProgressUpdated -=
            CheckGameStartCondition;
        
        
        private void Start()
        {
            if (startButton != null)
            {
                startButton.SetActive(false);
            }
        }

        private void CheckGameStartCondition(float _, float __)
        {
            if (isScanFinished == true)
            {
                return;
            }

            if (scanProvider.IsScanRequirementMet() == true) 
            {
                UnlockGameStart();
            }


        }

        private void UnlockGameStart()
        {
            isScanFinished = true;

            if (startButton != null)
            {
                startButton.SetActive(true);
            }
            
            Debug.Log("모든 스캔 조건 충족 : 시작버튼 활성화");
        }

        public void StartGame()
        { 
            Debug.Log("게임 플레이 시작!");
        }


    }
}