using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeuroNest.UI
{
    /// <summary>
    /// Controls navigation on the NeuroNest 2D Tablet Activities Hub and provides a safe
    /// ReturnToHub() handler for individual activity scenes.
    /// </summary>
    public class ActivityHubController : MonoBehaviour
    {
        public const string HubSceneName = "ActivityHub";

        [Header("Optional Hub Feedback")]
        [SerializeField] private Text statusText;

        /// <summary>
        /// Loads an activity scene by name if it is registered in Build Settings.
        /// Safely ignores scenes that are not built yet without throwing missing-scene errors.
        /// </summary>
        public void LoadActivityScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                SetStatus("Please select an available activity.");
                return;
            }

            string trimmedName = sceneName.Trim();
            if (!Application.CanStreamedLevelBeLoaded(trimmedName))
            {
                Debug.Log($"[NeuroNest Hub] Activity scene '{trimmedName}' is marked Coming Soon and not yet in Build Settings.");
                SetStatus($"{trimmedName} is coming soon!");
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(trimmedName);
        }

        /// <summary>
        /// Displays a friendly notice for disabled Coming Soon cards if inspected or invoked.
        /// </summary>
        public void ShowComingSoonNotice(string activityTitle)
        {
            string label = string.IsNullOrWhiteSpace(activityTitle) ? "This activity" : activityTitle.Trim();
            SetStatus($"{label} is coming soon!");
        }

        /// <summary>
        /// Safely returns from any activity scene back to ActivityHub.
        /// </summary>
        public void ReturnToHub()
        {
            Time.timeScale = 1f;
            if (!Application.CanStreamedLevelBeLoaded(HubSceneName))
            {
                Debug.LogWarning($"[NeuroNest Hub] Scene '{HubSceneName}' is not registered in Build Settings.");
                return;
            }

            SceneManager.LoadScene(HubSceneName);
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message ?? string.Empty;
            }
        }
    }
}
