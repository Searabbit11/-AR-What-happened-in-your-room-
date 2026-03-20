using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace ParkSeyang
{
    /// <summary>
    /// 유저의 데이터를 로컬 환경에 JSON 형태로 저장하고 관리하는 시스템입니다.
    /// Application.persistentDataPath 내에 전용 폴더를 생성하여 관리합니다.
    /// </summary>
    public sealed class UserDataSystem : SingletonBase<UserDataSystem>
    {
        private string SaveDirectory => Path.Combine(Application.persistentDataPath, "SaveData");
        public string SavePath => Path.Combine(SaveDirectory, "UserData.json");

        protected override void OnInitialize()
        {
            // 초기화 시 필요한 폴더가 없다면 미리 생성합니다.
            EnsureDirectoryExists();
        }

        /// <summary>
        /// 전달받은 UserData 객체를 JSON 파일로 저장합니다.
        /// </summary>
        public void SaveUserData(UserData data)
        {
            if (data == null) return;

            try
            {
                EnsureDirectoryExists();

                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(SavePath, json);
                
                Debug.Log($"[UserDataSystem] 데이터 저장 성공: {SavePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[UserDataSystem] 데이터 저장 중 오류 발생: {e.Message}");
            }
        }

        /// <summary>
        /// 로컬에 저장된 JSON 파일을 읽어 UserData 객체로 반환합니다.
        /// </summary>
        public UserData LoadUserData()
        {
            if (File.Exists(SavePath) == false)
            {
                Debug.LogWarning("[UserDataSystem] 저장된 데이터 파일을 찾을 수 없습니다.");
                return null;
            }

            try
            {
                string json = File.ReadAllText(SavePath);
                UserData loadedData = JsonConvert.DeserializeObject<UserData>(json);
                
                Debug.Log("[UserDataSystem] 데이터 로드 성공");
                return loadedData;
            }
            catch (Exception e)
            {
                Debug.LogError($"[UserDataSystem] 데이터 로드 중 오류 발생: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 저장 경로에 폴더가 존재하는지 확인하고, 없다면 새로 생성합니다.
        /// </summary>
        private void EnsureDirectoryExists()
        {
            if (Directory.Exists(SaveDirectory) == false)
            {
                Directory.CreateDirectory(SaveDirectory);
                Debug.Log($"[UserDataSystem] 신규 저장 폴더 생성됨: {SaveDirectory}");
            }
        }
    }
}
