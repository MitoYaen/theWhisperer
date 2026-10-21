using UnityEngine;
using UnityEngine.EventSystems;

public class SwipeHandlerUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    public PostData postData;
    private SwipeReceiver swipeReceiver;

    private RectTransform rectTransform;
    private Vector2 startPos;
    private Vector2 dragStartPos;
    private Vector2 dragCurrentPos;

    private bool isDragging = false;
    private float swipeThreshold = 100f;
    private float returnSpeed = 5f;

    [Range(0f, 100f)]
    [SerializeField] private float distanceScale = 10f;

    [Header("Debug")]
    public bool debugSwipe = false;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        // Match the overlay resting position
        startPos = new Vector2(0, -400);
        swipeReceiver = FindObjectOfType<SwipeReceiver>();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isDragging = true;
        dragStartPos = eventData.position;
        StopAllCoroutines(); // Interrupt the snap-back when grabbed again
        GameUtils.Log("Pointer Down",debugSwipe);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            Vector2 localPointerPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform.parent as RectTransform, eventData.position, eventData.pressEventCamera, out localPointerPos);
            rectTransform.anchoredPosition = localPointerPos;
            GameUtils.Log("Dragging", debugSwipe);
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isDragging = false;
        dragCurrentPos = eventData.position;
        Vector2 swipeVector = dragCurrentPos - dragStartPos;

        float screenWidth = Screen.width;
        float screenHeight = Screen.height;

        float swipeThresholdX = screenWidth * (distanceScale / 100f);
        float swipeThresholdY = screenHeight * (distanceScale / 100f);

        if (swipeVector.magnitude >= Mathf.Max(swipeThresholdX, swipeThresholdY))
        {
            if (Mathf.Abs(swipeVector.x) > Mathf.Abs(swipeVector.y))
            {
                if (swipeVector.x > swipeThresholdX)
                    OnSwipeRight();
                else if (swipeVector.x < -swipeThresholdX)
                    OnSwipeLeft();
            }
            else
            {
                if (swipeVector.y > swipeThresholdY)
                    OnSwipeUp();
                else if (swipeVector.y < -swipeThresholdY)
                    OnSwipeDown();
            }
        }
        else
        {
            GameUtils.Log("Swipe not detected, returning to original position.", debugSwipe);
            StartCoroutine(ReturnToStart());
        }
    }

    private System.Collections.IEnumerator ReturnToStart()
    {
        while (Vector2.Distance(rectTransform.anchoredPosition, startPos) > 0.1f)
        {
            rectTransform.anchoredPosition = Vector2.Lerp(rectTransform.anchoredPosition, startPos, returnSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private void OnSwipeLeft()
    {
        GameUtils.Log($"Swiped Left.", debugSwipe);
        if (debugSwipe)
        {
            StartCoroutine(ReturnToStart());
        }
        else
        {
            swipeReceiver.SkipPost();
            DestroyObj();
        }
    }

    private void OnSwipeRight()
    {
        GameUtils.Log($"Swiped Right.", debugSwipe);
        if (debugSwipe)
        {
            StartCoroutine(ReturnToStart());
        }
        else
        {
            swipeReceiver.ProcessPost(postData);
            DestroyObj();
        }
        
    }

    private void OnSwipeUp()
    {
        GameUtils.Log($"Swiped Up.", debugSwipe);
        if (debugSwipe)
        {
            StartCoroutine(ReturnToStart());
        }
        else
        {
            StartCoroutine(ReturnToStart());
        }
    }

    private void OnSwipeDown()
    {
        GameUtils.Log($"Swiped Down.", debugSwipe);
        if (debugSwipe)
        {
            StartCoroutine(ReturnToStart());
        }
        else
        {
            swipeReceiver.SavePostForLater(postData);
            DestroyObj();
        }
    }

    private void DestroyObj()
    {
        Destroy(gameObject);
    }
}
