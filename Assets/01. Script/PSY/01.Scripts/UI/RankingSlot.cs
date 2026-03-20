using UnityEngine;
using TMPro;

namespace ParkSeyang
{
    /// <summary>
    /// 리더보드에서 개별 유저의 랭킹 정보를 표시하는 슬롯 클래스입니다.
    /// </summary>
    public sealed class RankingSlot : MonoBehaviour
    {
        [Header("UI Components")]
        [SerializeField] private TMP_Text rankText;
        [SerializeField] private TMP_Text userNameText;
        [SerializeField] private TMP_Text scoreText;

        [Header("Visual Options")]
        [SerializeField] private Color highlightColor = Color.yellow;
        [SerializeField] private Color defaultColor = Color.white;

        /// <summary>
        /// 슬롯에 랭킹 데이터를 주입합니다.
        /// </summary>
        /// <param name="rank">현재 순위 (1부터 시작)</param>
        /// <param name="data">유저 데이터 객체</param>
        /// <param name="isMe">내 정보인지 여부</param>
        public void SetData(int rank, UserData data, bool isMe)
        {
            if (data == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            
            // 텍스트 설정
            if (rankText != null) rankText.text = rank.ToString();
            if (userNameText != null) userNameText.text = data.userName;
            if (scoreText != null) scoreText.text = data.bestScore.ToString("N0");

            // 내 정보라면 하이라이트 적용
            if (userNameText != null) userNameText.color = isMe ? highlightColor : defaultColor;
            if (scoreText != null) scoreText.color = isMe ? highlightColor : defaultColor;
        }

        /// <summary>
        /// 슬롯을 초기화(비활성화)합니다.
        /// </summary>
        public void Clear()
        {
            gameObject.SetActive(false);
        }
    }
}
