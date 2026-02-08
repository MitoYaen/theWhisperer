using UnityEngine;

public class SwipeReceiver : MonoBehaviour
{
    public GameObject editPostUI;  // 绑定 EDIT POST UI 界面
    private PostData currentPost;

    // 添加對PostingFlowManager的引用
    public PostingFlowManager flowManager;
    public ScrollingFeed ScrollingManager;

    public void ProcessPost(PostData post)
    {
        currentPost = post;

        // 如果有FlowManager，通知它進入平台選擇步驟
        if (flowManager != null)
        {
            flowManager.TransitionFromProcessToPlatform();
        }
        else
        {
            // 原始的邏輯（保留）
            OpenEditPostUI();
        }

        EnableSpawnSpecialContent();
        Debug.Log($"Process Post");
    }

    public void SkipPost()
    {
        // 回到滾動新聞源
        if (flowManager != null)
        {
            flowManager.JumpToStep(PostingFlowManager.PostingStep.Scrolling);
        }
        Debug.Log($"Skipped Post");
        EnableSpawnSpecialContent();
        //Destroy(gameObject);
    }

    public void SavePostForLater(PostData post)
    {
        currentPost = post;
        // 收藏貼文
        Debug.Log($"Save Post For Later");

        // 保存後回到滾動新聞源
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
            editPostUI.SetActive(true);  // 显示 UI
            //EditPostUIManager.Instance.LoadPost(currentPost);  // 传递 PostData
            EnableSpawnSpecialContent();
        }
    }
}