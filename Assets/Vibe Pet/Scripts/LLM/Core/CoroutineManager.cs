using UnityEngine;

namespace Core
{
    /// <summary>
    /// 讓非 MonoBehaviour 的類別（例如 GroqAICore）也能執行 Coroutine。
    /// 首次存取 Instance 時自動建立常駐 GameObject，不需手動掛在場景中。
    /// </summary>
    public class CoroutineManager : MonoBehaviour
    {
        private static CoroutineManager instance;

        public static CoroutineManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject(nameof(CoroutineManager));
                    instance = go.AddComponent<CoroutineManager>();
                }

                return instance;
            }
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }
}
