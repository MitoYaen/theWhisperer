using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIM_PostDataLoader : MonoBehaviour
{
    [Header("Post Data Template")]
    public PostData postDataTemplate;
    [HideInInspector] public PostData postDataInstance; // <-- 可被外部讀取與修改的實例

    [Header("Auto Instantiate")]
    public bool callInstantiatePostDataAtStart = false;

    [Header("UI Managers")]
    [SerializeField] private UIM_Platform UIM_Platform;
    [SerializeField] private UIM_TagCaption UIM_Tag;
    [SerializeField] private UIM_TagCaption UIM_Caption;

    // 添加對PostingFlowManager的引用
    [SerializeField] private PostingFlowManager flowManager;

    [Header("TextColorSelct")]
    [SerializeField] private Color ChangedTagColor = new Color(0.7f, 0.7f, 1.0f);

    [Header("PlayerView")]
    [SerializeField] private TextMeshProUGUI PosterName;
    [SerializeField] private TextMeshProUGUI PostingTime;
    [SerializeField] private TextMeshProUGUI Description;
    [SerializeField] private TextMeshProUGUI Caption;
    [SerializeField] private TextMeshProUGUI tag1;
    [SerializeField] private TextMeshProUGUI tag2;
    [SerializeField] private TextMeshProUGUI tag3;
    [SerializeField] private TextMeshProUGUI GenreText;
    [SerializeField] private Image GenreSprite;
    [SerializeField] private Image Platform;
    [SerializeField] private Image PostImage;
    [SerializeField] private Image PostImageFrame;

    [Header("PlatformSpriteSelect")]
    [SerializeField] private Sprite TikTokSprite;
    [SerializeField] private Sprite YouTubeSprite;
    [SerializeField] private Sprite TelegramSprite;
    [SerializeField] private Sprite InstagramSprite;
    [SerializeField] private Sprite TwitterSprite;


    [Header("GenreSpriteSelect")]
    [SerializeField] private Sprite imageSprite; 
    [SerializeField] private Sprite videoSprite;
    [SerializeField] private Sprite articleSprite;
    [SerializeField] private Sprite UserPostSprite;
    [SerializeField] private Sprite NewsSprite;



    [Header("Debug View")]
    [SerializeField] private TextMeshProUGUI contentDirectionText;
    [SerializeField] private TextMeshProUGUI PlatformText;
    [SerializeField] private TextMeshProUGUI PosterText;
    [SerializeField] private TextMeshProUGUI tag1Text;
    [SerializeField] private TextMeshProUGUI tag2Text;
    [SerializeField] private TextMeshProUGUI tag3Text;
    [SerializeField] private TextMeshProUGUI captionText;
    [SerializeField] private TextMeshProUGUI isRealSourceText;
    [SerializeField] private TextMeshProUGUI engagementText;
    [SerializeField] private TextMeshProUGUI riskLevelText;

    //Internal
    [HideInInspector] public bool HasInit = false;

    void Start()
    {
        // 如果沒有指定flowManager，則在場景中查找
        if (flowManager == null)
        {
            flowManager = FindObjectOfType<PostingFlowManager>();
        }

        if (callInstantiatePostDataAtStart && postDataTemplate != null)
        {
            InstantiatePostData(postDataTemplate);
        }
    }

    /// <summary>
    /// Instantiate a new runtime copy from the template.
    /// </summary>
    public void InstantiatePostData(PostData source)
    {

        if (source == null)
        {
            Debug.LogWarning("PostData template is null.");
            return;
        }

        // 先清除现有的实例
        ClearPostDataInstance();

        // 创建新实例
        postDataInstance = Instantiate(source); // 深拷贝
        Debug.Log("New PostData instance created from template: " + source.name);

        // 初始化所有 UI 管理器，确保它们引用的是新实例
        InitializeUIMs();
    }

    void Update()
    {
        if (postDataInstance != null)
        {
            UpdatePostView(postDataInstance);
            UpdateDebugView(postDataInstance);
        }
    }

    private void UpdatePostView(PostData postData)
    {


        //Text
        if (PosterName != null)
            PosterName.text = postData.PosterName;
        if (PostingTime != null)
            PostingTime.text = postData.postTime.ToString();
        if (Description != null)
            Description.text = postData.BriefDescriptionText;
        if (Caption != null)
            Caption.text = "\"" + postData.QuoteFromTheSource + "\"";

        if (tag1 != null)
        {
            if (postData.Tag1 != null && postData.Tag1 != "")
            {
                tag1.text = "#" + postData.Tag1;
                if (postData.IsTag1Changed)
                {
                    tag1.color = ChangedTagColor;
                }
                else
                {
                    tag1.color = Color.black;
                }
            }
            else if (postData.Tag1 == "")
            {
                tag1.text = "";
            }
        }

        if (tag2 != null)
        {
            if (postData.Tag2 != null && postData.Tag2 != "")
            {
                tag2.text = " #" + postData.Tag2;
                if (postData.IsTag2Changed)
                {
                    tag2.color = ChangedTagColor;
                }
                else
                {
                    tag2.color = Color.black;
                }
            }
            else if (postData.Tag2 == "")
            {
                tag2.text = "";
            }
        }

        if (tag3 != null)
        {
            if (postData.Tag3 != null && postData.Tag3 != "")
            {
                tag3.text = " #" + postData.Tag3;
                if (postData.IsTag3Changed)
                {
                    tag3.color = ChangedTagColor;
                }
                else
                {
                    tag3.color = Color.black;
                }
            }
            else if (postData.Tag3 == "")
            {
                tag3.text = "";
            }
        }

        //Sprite

        if (PostImage != null)
            PostImage.sprite = postData.postImage;

        if (PostImageFrame != null)
        {
            //WIP
        }

        if (GenreSprite != null && GenreText != null)
        {
            switch (postData.SourceGenre)
            {
                case (PostData.Genre.image):
                    GenreSprite.sprite = imageSprite;
                    GenreText.text = "Image";
                    break;
                case (PostData.Genre.article):
                    GenreSprite.sprite = articleSprite;
                    GenreText.text = "Article";
                    break;
                case (PostData.Genre.news):
                    GenreSprite.sprite = NewsSprite;
                    GenreText.text = "News";
                    break;
                case (PostData.Genre.UserPosts):
                    GenreSprite.sprite = UserPostSprite;
                    GenreText.text = "User Post";
                    break;
                case (PostData.Genre.video):
                    GenreSprite.sprite = videoSprite;
                    GenreText.text = "Video";
                    break;


                default:
                    break;
            }
        }

        if (Platform != null)
        {

            switch (postData.SourcePlatform)
            {
                case (PostData.Platforms.instagram):
                    Platform.sprite = InstagramSprite;
                    break;
                case (PostData.Platforms.telegram):
                    Platform.sprite = TelegramSprite;
                    break;
                case (PostData.Platforms.tiktok):
                    Platform.sprite = TikTokSprite;
                    break;
                case (PostData.Platforms.twitter):
                    Platform.sprite = TwitterSprite;
                    break;
                case (PostData.Platforms.news):
                    Platform.sprite = NewsSprite;
                    break;
                case (PostData.Platforms.youtube):
                    Platform.sprite = YouTubeSprite;
                    break;
                case (PostData.Platforms.none):
                    Platform.sprite = null;
                    break;
            }
        }


    }

    private void UpdateDebugView(PostData postData)
    {
        if (contentDirectionText != null)
            contentDirectionText.text = postData.contentDirection.ToString();

        if (PosterText != null)
            PosterText.text = postData.PosterName;

        if (PlatformText != null)
            PlatformText.text = postData.SourcePlatform.ToString();

        if (tag1Text != null)
            tag1Text.text = postData.Tag1;

        if (tag2Text != null)
            tag2Text.text = postData.Tag2;

        if (tag3Text != null)
            tag3Text.text = postData.Tag3;

        if (captionText != null)
            captionText.text = postData.QuoteFromTheSource;

        if (isRealSourceText != null)
            isRealSourceText.text = postData.isRealSource ? "Real" : "Fake";

        if (engagementText != null)
            engagementText.text = postData.initialEngagement.ToString();

        if (riskLevelText != null)
            riskLevelText.text = postData.riskLevel.ToString("F2");
    }

    public void InitializeUIMs()
    {

        // 确保所有 UI 管理器都先重置再初始化
        ResetUIMs();

        if (UIM_Platform != null)
        {
            // 传递 postDataLoader 引用给平台 UI 管理器
            UIM_Platform.postDataLoader = this;
            UIM_Platform.Init();
            Debug.Log("UIM_Platform initialized with current postDataLoader.");
        }

        if (UIM_Tag != null)
        {
            UIM_Tag.Reset(); // 先重置
            UIM_Tag.Invoke(this); // 然后传递 this 作为 postDataLoader
            Debug.Log("UIM_Tag reset and invoked.");
        }

        if (UIM_Caption != null)
        {
            UIM_Caption.Reset(); // 先重置
            UIM_Caption.Invoke(this); // 然后传递 this 作为 postDataLoader
            Debug.Log("UIM_Caption reset and invoked.");
        }

        HasInit = true;
        Debug.Log("All UI managers initialized.");
    }

    public void Reset()
    {
        // 先清理实例
        ClearPostDataInstance();
        // 再重置UI管理器
        ResetUIMs();
        HasInit = false;
    }

    private void ResetUIMs()
    {
        if (UIM_Platform != null)
        {
            UIM_Platform.Reset();
        }
        if (UIM_Tag != null)
        {
            UIM_Tag.Reset();
        }
        if (UIM_Caption != null)
        {
            UIM_Caption.Reset();
        }
    }

    /// <summary>
    /// 清除當前的PostData實例
    /// </summary>
    public void ClearPostDataInstance()
    {
        if (postDataInstance != null)
        {
            Destroy(postDataInstance);
            postDataInstance = null;
            Debug.Log("PostData instance cleared.");
        }
    }
}