using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerCaught : MonoBehaviour
{
    public bool hasBeenCaught;

    private Animator playerAnimator;
    private string currentScene;
    private const string MAIN_LEVEL = "DarkLevel";

    void Start()
    {
        playerAnimator = GetComponent<Animator>();
        hasBeenCaught = false; 
    } 

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            if (hasBeenCaught) return;

            hasBeenCaught = true;
            playerAnimator.SetTrigger("Death");

            currentScene = SceneManager.GetActiveScene().name;
            if (currentScene == "Tutorial")
            {
                TutorialManager.Instance.GameLost();
            }
            else if (currentScene == MAIN_LEVEL)
            {
                GameManager.Instance.GameLost();
            }
        }
    }

    /// <summary>
    /// Called by Animation Event on the last frame of the death animation.
    /// Displays game over UI or offers a rewarded ad to continue playing.
    /// </summary>
    public void OnDeathAnimationEnd()
    {
        if (currentScene == "Tutorial")
        {
            TutorialManager.Instance.DisplayGameLostUI();
        }
        else if (currentScene == MAIN_LEVEL)
        {   
            // Check for internet connection and ads availability
            if (Application.internetReachability != NetworkReachability.NotReachable && AdsManager.Instance.withAds)
            {
                GameManager.Instance.watchAdUI.gameObject.SetActive(true);
            }
            else
            {
                GameManager.Instance.DisplayGameLostUI();
            } 
        }
    }
}
