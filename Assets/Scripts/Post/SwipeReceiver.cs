using UnityEngine;

public class SwipeReceiver : MonoBehaviour
{
    public GameObject editPostUI;
    private PostData currentPost;

    public PostingFlowManager flowManager;
    public ScrollingFeed ScrollingManager;

    public void ProcessPost(PostData post)
    {
        currentPost = post;

        if (flowManager != null)
        {
            flowManager.TransitionFromProcessToPlatform();
        }
        else
        {
            // Standalone UI fallback
            OpenEditPostUI();
        }

        EnableSpawnSpecialContent();
        Debug.Log($"Process Post");
    }

    public void SkipPost()
    {
        if (flowManager != null)
        {
            flowManager.JumpToStep(PostingFlowManager.PostingStep.Scrolling);
        }
        Debug.Log($"Skipped Post");
        EnableSpawnSpecialContent();
    }

    public void SavePostForLater(PostData post)
    {
        currentPost = post;
        Debug.Log($"Save Post For Later");

        if (flowManager != null)
        {
            flowManager.JumpToStep(PostingFlowManager.PostingStep.Scrolling);
        }
        EnableSpawnSpecialContent();
    }

    private void EnableSpawnSpecialContent()
    {
        if (ScrollingManager != null)
        {
            ScrollingManager.isSpawningSpecial = false;
        }
    }

    private void OpenEditPostUI()
    {
        if (editPostUI != null)
        {
            editPostUI.SetActive(true);
            EnableSpawnSpecialContent();
        }
    }
}