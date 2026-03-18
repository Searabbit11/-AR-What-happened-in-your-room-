using UnityEngine;
using System;

namespace ParkSeyang
{
    /// <summary>
    /// 유저의 실제 데이터를 담는 클래스입니다.
    /// </summary>
    [Serializable]
    public class UserData
    {
        public string userId;
        public string userName;
        public int level;
        public long gold;
        public long diamond;
        
        // 추가적인 게임 진행 데이터들...
        public int lastClearedStage;
        
        // [추가] 데이터 최신성 확인을 위한 타임스탬프
        public long lastUpdated;

        public UserData()
        {
            // 기본값 설정 (새 유저 시나리오)
            userId = "Guest_" + Guid.NewGuid().ToString().Substring(0, 8);
            userName = "신규 유저";
            level = 1;
            gold = 0;
            diamond = 0;
            lastClearedStage = 0;
            UpdateTimestamp();
        }

        /// <summary>
        /// 데이터 저장 직전에 호출하여 마지막 수정 시간을 기록합니다.
        /// </summary>
        public void UpdateTimestamp() => lastUpdated = DateTime.UtcNow.Ticks;
    }
}