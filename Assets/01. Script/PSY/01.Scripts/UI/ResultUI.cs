using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 게임 종료 후 결과(최종 점수)를 보여주고 재시작 또는 로비 이동을 처리하는 UI입니다.
    /// </summary>
    public class ResultUI : BaseUI
    {
        public override UIType UIType => UIType.Result;
        public override bool IsPopup => true;

        [Header("UI Components")]
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button restartButton;

        protected override void Awake()
        {
            base.Awake();
            InitButtonEvents();
        }

        private void InitButtonEvents()
        {
            if (menuButton != null)
                menuButton.onClick.AddListener(OnMenuClick);

            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartClick);
        }

        public override void Open()
        {
            base.Open();
            
            // [데이터 로드] 최종 점수 반영
            if (GameStatusController.Instance != null)
            {
                finalScoreText.text = $"Score : {GameStatusController.Instance.CurrentScore}";
            }
        }

        /// <summary>
        /// 로비로 돌아가기 버튼 클릭 시 호출
        /// </summary>
        private async void OnMenuClick()
        {
            // 중복 클릭 방지
            if (menuButton != null) menuButton.interactable = false;

            // 1. [데이터 저장] ResultState의 저장 로직 호출
            if (InGameSystem.Instance != null && InGameSystem.Instance.CurrentState is ResultState resultState)
            {
                // UI 피드백 (필요 시 "저장 중..." 텍스트 표시 가능)
                if (finalScoreText != null) finalScoreText.text = "Saving Data...";
                
                await resultState.SaveResultAsync();
            }

            if (GameSceneManager.Instance != null)
            {
                // 2. 현재 UI 비활성화
                UIManager.Instance.SetUIActive(UIType.Result, false);
                
                // 3. 로비 씬으로 이동
                GameSceneManager.Instance.ToLobby();
            }
        }

        /// <summary>
        /// 게임 재시작 버튼 클릭 시 호출
        /// </summary>
        private void OnRestartClick()
        {
            // 1. 현재 결과 UI 끄기
            UIManager.Instance.SetUIActive(UIType.Result, false);

            // 2. 인게임 시스템을 초기화(스캔) 상태로 되돌림
            // InitializeState에서 데이터 리셋 및 스캔 활성화를 처리합니다.
            if (InGameSystem.Instance != null)
            {
                InGameSystem.Instance.ChangeState<InitializeState>();
            }

            // 3. 스캔 UI 다시 활성화
            UIManager.Instance.SetUIActive(UIType.ARPlaneScan, true);
            
            Debug.Log("[ResultUI] Game Restarted. Transitioning to InitializeState (Scan Phase).");
        }
    }
}
