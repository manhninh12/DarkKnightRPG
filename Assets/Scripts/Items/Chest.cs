using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Chest : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private GameObject visualCue;
    [SerializeField] private Animator animator;

    [Header("Drop Settings")]
    [SerializeField] private GameObject coinPrefab;
    
    private bool playerInRange;
    private bool isOpened;
    private TextMeshPro interactionPrompt;
    private MeshRenderer interactionPromptRenderer;

    private void Awake() 
    {
        playerInRange = false;
        isOpened = false;
        if (visualCue != null)
        {
            visualCue.SetActive(true);
            CreateInteractionPrompt();
            FitInteractionPromptToCue();
            visualCue.SetActive(false);
        }
    }

    private void CreateInteractionPrompt()
    {
        GameObject promptObject = new GameObject("InteractionPrompt", typeof(TextMeshPro));
        promptObject.transform.SetParent(visualCue.transform, false);
        promptObject.transform.localPosition = new Vector3(0f, 0f, -0.01f);

        interactionPrompt = promptObject.GetComponent<TextMeshPro>();
        interactionPrompt.text = "E";
        interactionPrompt.fontSize = 36f;
        interactionPrompt.fontStyle = FontStyles.Bold;
        interactionPrompt.alignment = TextAlignmentOptions.Center;
        interactionPrompt.color = new Color32(255, 165, 0, 255);
        interactionPrompt.outlineWidth = 0.15f;
        interactionPrompt.outlineColor = Color.black;

        SpriteRenderer cueRenderer = visualCue.GetComponent<SpriteRenderer>();
        interactionPromptRenderer = promptObject.GetComponent<MeshRenderer>();
        if (cueRenderer != null && interactionPromptRenderer != null)
        {
            interactionPromptRenderer.sortingLayerID = cueRenderer.sortingLayerID;
            interactionPromptRenderer.sortingOrder = cueRenderer.sortingOrder + 1;
        }
    }

    private void FitInteractionPromptToCue()
    {
        SpriteRenderer cueRenderer = visualCue.GetComponent<SpriteRenderer>();
        if (cueRenderer == null || interactionPromptRenderer == null)
        {
            return;
        }

        interactionPrompt.ForceMeshUpdate();
        Bounds cueBounds = cueRenderer.bounds;
        Bounds textBounds = interactionPromptRenderer.bounds;
        if (textBounds.size.x <= 0f || textBounds.size.y <= 0f)
        {
            return;
        }

        float fitScale = Mathf.Min(
            cueBounds.size.x / textBounds.size.x,
            cueBounds.size.y / textBounds.size.y) * 0.5f;
        interactionPrompt.transform.localScale = Vector3.one * fitScale;
        interactionPrompt.ForceMeshUpdate();

        textBounds = interactionPromptRenderer.bounds;
        Vector3 textPosition = interactionPrompt.transform.position;
        textPosition.x += cueBounds.center.x - textBounds.center.x;
        textPosition.y += cueBounds.max.y + 0.03f - textBounds.min.y;
        interactionPrompt.transform.position = textPosition;
    }

    private void Update() 
    {
        if (playerInRange && !isOpened) 
        {
            if (visualCue != null) visualCue.SetActive(true);

            if (InputManager.GetInstance().GetInteractPressed()) 
            {
                OpenChest();
            }
        }
        else 
        {
            if (visualCue != null) visualCue.SetActive(false);
        }
    }

    private void OpenChest()
    {
        isOpened = true;
        if (visualCue != null) visualCue.SetActive(false);

        if (animator != null)
        {
            animator.SetTrigger("OpenChest"); // Tên Trigger này phải trùng với trong Animator
        }

        StartCoroutine(DropCoinsRoutine());
    }

    private IEnumerator DropCoinsRoutine()
    {
        // Chờ 0.5s để nắp rương mở ra xong
        yield return new WaitForSeconds(0.5f);

        if (coinPrefab != null)
        {
            int dropCount = Random.Range(7, 10); // Rớt từ 7 đến 10 đồng
            for (int i = 0; i < dropCount; i++)
            {
                // Rải đều coin xung quanh
                Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.5f), 0);
                GameObject droppedCoin = Instantiate(coinPrefab, transform.position + randomOffset, Quaternion.identity);
                
                // Thêm lực nảy tạo cảm giác văng ra
                Rigidbody2D coinRb = droppedCoin.GetComponent<Rigidbody2D>();
                if (coinRb != null)
                {
                    coinRb.AddForce(new Vector2(Random.Range(-2f, 2f), Random.Range(3f, 5f)), ForceMode2D.Impulse);
                }
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collider) 
    {
        if (collider.gameObject.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collider) 
    {
        if (collider.gameObject.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
}
