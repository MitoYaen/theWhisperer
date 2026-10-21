using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class NormalItem : MonoBehaviour
{
    public Sprite[] NormalItemSprites;
    [SerializeField] private Image SelfImage;

    void Start()
    {
        SelfImage = gameObject.GetComponent<Image>();

        if (SelfImage != null)
        {
            int index = Random.Range(0, NormalItemSprites.Length);
            SelfImage.sprite = NormalItemSprites[index];
        }
    }

    void Update()
    {
        
    }
}
