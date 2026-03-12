using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ParkSeyang
{
    public class UIManager : SingletonBase<UIManager>
    {
        private Dictionary<UIType, BaseUI> uiDictionary = new Dictionary<UIType, BaseUI>();

        public bool IsPopupOpen { get; private set; }
        private bool isUIManagementEnabled = true;

        public void RegisterUI(BaseUI baseUI)
        {
            if (baseUI == null)
            {
                return;
            }

            if (uiDictionary.TryGetValue(baseUI.UIType, out var existingUI) == true)
            {
                if (existingUI != null && existingUI.gameObject.scene.name == "DontDestroyOnLoad")
                {
                    return;
                }
            }

            uiDictionary[baseUI.UIType] = baseUI;
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => OnInitialize();

      //  protected override void OnInitialize()
      //  {
      //      string sceneName = SceneManager.GetActiveScene().name;
      //      bool isTitleScene = sceneName.Contains("Start") == true || sceneName.Contains("Title") == true;
      //      bool isCurrentlyLoading = (GameSceneManager.Instance != null && GameSceneManager.Instance.IsLevelLoading == true);
//
      //      isUIManagementEnabled = (isTitleScene == false && isCurrentlyLoading == false);
//
      //      CleanUpEventSystems();
      //      UpdateCanvasHierarchy();
      //      InitializeUIStates(isTitleScene, isCurrentlyLoading);
//
      //      if (isTitleScene == true)
      //      {
      //          // AR 환경에서도 타이틀에서는 시간을 정상적으로 흐르게 합니다.
      //          Time.timeScale = 1f;
      //      }
      //      else if (isCurrentlyLoading == false)
      //      {
      //          RefreshUIState();
      //      }
      //  }

        private void CleanUpEventSystems()
        {
            var allEventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem primaryES = null;

            foreach (var eventSystem in allEventSystems)
            {
                if (eventSystem.gameObject.scene.name == "DontDestroyOnLoad")
                {
                    if (primaryES == null)
                    {
                        primaryES = eventSystem;
                    }
                    else
                    {
                        DestroyImmediate(eventSystem.gameObject);
                    }
                }
            }

            foreach (var eventSystem in allEventSystems)
            {
                if (eventSystem == null || eventSystem.gameObject.scene.name == "DontDestroyOnLoad")
                {
                    continue;
                }

                if (primaryES == null)
                {
                    primaryES = eventSystem;
                    DontDestroyOnLoad(eventSystem.gameObject);
                }
                else
                {
                    DestroyImmediate(eventSystem.gameObject);
                }
            }

            if (primaryES != null)
            {
                primaryES.gameObject.SetActive(true);
                primaryES.enabled = true;
            }
        }

        private void UpdateCanvasHierarchy()
        {
            BaseUI[] allUIs = Object.FindObjectsByType<BaseUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            uiDictionary.Clear();

            foreach (var uiBase in allUIs)
            {
                if (uiBase == null)
                {
                    continue;
                }

                Transform rootTransform = uiBase.transform;
                while (rootTransform.parent != null)
                {
                    rootTransform = rootTransform.parent;
                }

                if (rootTransform.gameObject.scene.name == "DontDestroyOnLoad")
                {
                    uiDictionary[uiBase.UIType] = uiBase;
                }
            }

            var newRoots = allUIs
                .Where(uiBase => uiBase != null && uiBase.gameObject.scene.name != "DontDestroyOnLoad")
                .Select(uiBase =>
                {
                    Transform currentTransform = uiBase.transform;
                    while (currentTransform.parent != null)
                    {
                        currentTransform = currentTransform.parent;
                    }
                    return currentTransform.gameObject;
                })
                .Distinct()
                .ToList();

            foreach (var rootGameObject in newRoots)
            {
                var componentsInRoot = rootGameObject.GetComponentsInChildren<BaseUI>(true);
                bool isDuplicate = componentsInRoot.Any(uiComponent => uiDictionary.ContainsKey(uiComponent.UIType));

                if (isDuplicate == true)
                {
                    DestroyImmediate(rootGameObject);
                }
                else
                {
                    DontDestroyOnLoad(rootGameObject);
                    foreach (var uiComponent in componentsInRoot)
                    {
                        uiDictionary[uiComponent.UIType] = uiComponent;
                    }
                }
            }
        }

        private void InitializeUIStates(bool isTitleScene, bool isCurrentlyLoading)
        {
            var uiInstanceList = uiDictionary.Values.ToList();
            foreach (var uiInstance in uiInstanceList)
            {
                if (uiInstance == null)
                {
                    continue;
                }

                if (uiInstance.UIType == UIType.Title)
                {
                    if (isTitleScene == true)
                    {
                        uiInstance.Open();
                    }
                    else
                    {
                        uiInstance.Close();
                    }
                }
                else if (uiInstance.UIType == UIType.Loading)
                {
                    if (isCurrentlyLoading == true)
                    {
                        uiInstance.Open();
                    }
                    else
                    {
                        uiInstance.Close();
                    }
                }
                else
                {
                    if (isTitleScene == true)
                    {
                        uiInstance.Close();
                    }
                    else
                    {
                        if (uiInstance.IsPopup == false)
                        {
                            uiInstance.Open();
                        }
                        else
                        {
                            uiInstance.Close();
                        }
                    }
                }
            }
        }

        private void Update()
        {
            if (isUIManagementEnabled == false)
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // ESC 키 또는 안드로이드 뒤로가기 버튼 대응
                if (keyboard.escapeKey.wasPressedThisFrame == true)
                {
                    if (IsPopupOpen == true)
                    {
                        CloseAllPopup();
                    }
                    else
                    {
                        ToggleUI(UIType.Menu);
                    }
                }

#if UNITY_EDITOR
                // 에디터 테스트를 위한 단축키
                if (keyboard.kKey.wasPressedThisFrame == true)
                {
                    ToggleUI(UIType.Skill);
                }

                if (keyboard.iKey.wasPressedThisFrame == true)
                {
                    ToggleUI(UIType.Inventory);
                }
#endif
            }

            UpdateGlobalState();
        }

        private void UpdateGlobalState()
        {
            if (isUIManagementEnabled == false)
            {
                return;
            }

            // ToList() 호출을 제거하여 매 프레임 GC 할당을 방지합니다.
            bool anyActualPopupActive = uiDictionary.Values.Any(uiInstance => uiInstance != null && uiInstance.IsPopup == true && uiInstance.gameObject.activeSelf == true);

            IsPopupOpen = anyActualPopupActive;

            // AR 환경에서는 팝업 시 시간 정지 여부를 신중히 결정해야 합니다.
            // 일단은 샘플의 로직(시간 정지)을 따르되, AR 카메라가 멈추지 않도록 설계되었습니다.
            Time.timeScale = IsPopupOpen ? 0f : 1f;
        }

        public void RefreshUIState() => UpdateGlobalState();

        public void ToggleUI(UIType uiType)
        {
            if (uiDictionary.TryGetValue(uiType, out BaseUI targetUI) == false)
            {
                return;
            }

            if (targetUI.gameObject.activeSelf == true)
            {
                SetUIActive(uiType, false);
            }
            else
            {
                CloseAllPopup();
                SetUIActive(uiType, true);

                if (uiType == UIType.Inventory)
                {
                    SetUIActive(UIType.Equip, true);
                    SetUIActive(UIType.Stat, true);
                }
            }
            RefreshUIState();
        }

        public void CloseAllPopup()
        {
            var activePopups = uiDictionary.Values.ToList()
                .Where(uiInstance => uiInstance != null && uiInstance.IsPopup == true && uiInstance.gameObject.activeSelf == true)
                .ToList();

            foreach (var popupUI in activePopups)
            {
                SetUIActive(popupUI.UIType, false);
            }
            RefreshUIState();
        }

        public void SetUIActive(UIType type, bool isActive)
        {
            if (uiDictionary.TryGetValue(type, out var targetUI) == true)
            {
                if (isActive == true)
                {
                    targetUI.Open();
                }
                else if (targetUI.gameObject.activeSelf == true)
                {
                    targetUI.Close();

                    if (type == UIType.Inventory)
                    {
                        SetUIActive(UIType.Equip, false);
                        SetUIActive(UIType.Stat, false);
                    }
                }
            }
        }

        public void SetAllInGameUIActive(bool isActive)
        {
            isUIManagementEnabled = isActive;

            string sceneName = SceneManager.GetActiveScene().name;
            bool isTitleScene = sceneName.Contains("Start") == true || sceneName.Contains("Title") == true;
           // bool isCurrentlyLoading = (GameSceneManager.Instance != null && GameSceneManager.Instance.IsLevelLoading == true);

            var uiInstanceList = uiDictionary.Values.ToList();

            foreach (var uiInstance in uiInstanceList)
            {
                if (uiInstance == null)
                {
                    continue;
                }

                if (isActive == true)
                {
                    if (uiInstance.UIType == UIType.Title)
                    {
                        uiInstance.Close();
                    }
                    else if (uiInstance.IsPopup == false)
                    {
                        uiInstance.Open();
                    }
                }
                else
                {
                   // bool isLoadingUI = (uiInstance.UIType == UIType.Loading && isCurrentlyLoading == true);
                    bool shouldShowTitle = (isTitleScene == true && uiInstance.UIType == UIType.Title);

                  //  if (shouldShowTitle == true || isLoadingUI == true)
                    {
                        uiInstance.Open();
                    }
                 //   else
                    {
                        uiInstance.Close();
                    }
                }
            }

            if (isActive == true)
            {
                RefreshUIState();
            }
            else
            {
                Time.timeScale = 1f;
            }
        }
    }
}
