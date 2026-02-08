using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class NormalItem : MonoBehaviour
{
    public Sprite[] NormalItemSprites;
    [SerializeField] private Image SelfImage;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        SelfImage = gameObject.GetComponent<Image>();

        if (SelfImage != null)
        {
            int index = Random.Range(0, NormalItemSprites.Length);
            SelfImage.sprite = NormalItemSprites[index];
            //GameUtils.Log(NormalItemSprites.Length.ToString() + " | " + index.ToString()) ;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
