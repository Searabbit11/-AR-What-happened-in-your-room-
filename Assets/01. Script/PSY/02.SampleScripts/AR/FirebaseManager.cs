using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;
using System.Threading.Tasks;
using System.Linq;

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    private FirebaseAuth auth;
    private FirebaseFirestore db;
    private FirebaseUser currentUser;

    [SerializeField] private List<string> monsterInventory = new List<string>();
    public List<string> MonsterInventory => monsterInventory;
    public bool IsLoggedIn => currentUser != null;
    public string UserEmail => currentUser != null ? currentUser.Email : "Not Logged In";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        InitializeFirebase();
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(
            task => 
        {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                auth = FirebaseAuth.DefaultInstance;
                db = FirebaseFirestore.DefaultInstance;
                
                if (auth.CurrentUser != null)
                {
                    currentUser = auth.CurrentUser;
                    LoadUserInventory();
                }
            }
        });
    }

    #region Auth Functions

    public Task<bool> SignUp(string email, string password)
    {
        return auth.CreateUserWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => {
            if (task.IsFaulted || task.IsCanceled) return false;

            currentUser = task.Result.User;
            
            db.Collection("users").Document(currentUser.UserId).SetAsync(new Dictionary<string, object>
            {
                { "email", email },
                { "inventory", new List<string>() }
            });

            return true;
        });
    }

    public Task<bool> SignIn(string email, string password)
    {
        return auth.SignInWithEmailAndPasswordAsync(email, password).ContinueWithOnMainThread(task => {
            if (task.IsFaulted || task.IsCanceled) return false;

            currentUser = task.Result.User;
            LoadUserInventory();

            return true;
        });
    }

    public void SignOut()
    {
        if (auth != null)
        {
            auth.SignOut();
            currentUser = null;
            monsterInventory.Clear();
        }
    }

    #endregion

    #region Firestore Functions

    public Task LoadUserInventory()
    {
        if (currentUser == null) return Task.CompletedTask;

        return db.Collection("users").Document(currentUser.UserId).GetSnapshotAsync().ContinueWithOnMainThread(task => {
            if (task.IsFaulted || task.IsCanceled) return;

            DocumentSnapshot snapshot = task.Result;
            if (snapshot.Exists)
            {
                var data = snapshot.ToDictionary();
                if (data.ContainsKey("inventory") && data["inventory"] is List<object> list)
                {
                    monsterInventory = list.Select(x => x.ToString()).ToList();
                }
            }
        });
    }

    public void AddMonsterToInventory(string monsterId)
    {
        if (currentUser == null) return;

        monsterInventory.Add(monsterId);

        db.Collection("users").Document(currentUser.UserId)
            .UpdateAsync("inventory", monsterInventory)
            .ContinueWithOnMainThread(task => {
                if (task.IsFaulted) Debug.LogError("Update Failed");
            });
    }

    #endregion
}
