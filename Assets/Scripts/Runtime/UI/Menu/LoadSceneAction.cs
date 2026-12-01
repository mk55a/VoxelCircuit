using UnityEngine;
using UnityEngine.SceneManagement;

namespace CylinderShooter.Menu
{
    /// <summary>Loads a scene, e.g. a level. The scene must be in the build's scene list.</summary>
    public sealed class LoadSceneAction : MonoBehaviour, IMenuPanelAction
    {
        [Tooltip("Scene name as listed in File > Build Profiles > Scene List, e.g. GameDirector.")]
        [SerializeField] private string _sceneName = "";

        public string SceneName => _sceneName;

        void Awake()
        {
            if (!string.IsNullOrEmpty(_sceneName) && Application.CanStreamedLevelBeLoaded(_sceneName)) return;
            Debug.LogError($"{nameof(LoadSceneAction)} on '{name}' cannot load scene '{_sceneName}': type a scene " +
                           "name that is in File > Build Profiles > Scene List.", this);
            enabled = false;
        }

        public void Run(IMenuNavigator navigator)
        {
            if (enabled) SceneManager.LoadScene(_sceneName);
        }
    }
}
