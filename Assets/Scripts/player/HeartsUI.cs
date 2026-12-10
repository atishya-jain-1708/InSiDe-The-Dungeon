using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HeartsUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health playerHealth;   // the player's Health component
    [SerializeField] private Image heartPrefab;     // a UI Image prefab, one per heart

    [Header("Sprites")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite halfHeart;
    [SerializeField] private Sprite emptyHeart;

    [Header("Settings")]
    [SerializeField] private int healthPerHeart = 2;   // 2 = one hit of 1 damage removes half a heart

    private readonly List<Image> hearts = new List<Image>();

    // Redraw whenever Health says its value changed
    void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.onHealthChanged.AddListener(Refresh);
    }

    void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.onHealthChanged.RemoveListener(Refresh);
    }

    // Health sets its starting value in Awake, so by Start it's safe to read
    void Start()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (playerHealth == null) return;

        // How many hearts are needed for the max health (6 health / 2 per heart = 3 hearts)
        int heartCount = Mathf.CeilToInt(playerHealth.MaxHealth / (float)healthPerHeart);

        while (hearts.Count < heartCount)
            hearts.Add(Instantiate(heartPrefab, transform));

        while (hearts.Count > heartCount)
        {
            int last = hearts.Count - 1;
            Destroy(hearts[last].gameObject);
            hearts.RemoveAt(last);
        }

        // Each heart covers its own slice of health, from left to right
        for (int i = 0; i < hearts.Count; i++)
        {
            int remaining = playerHealth.CurrentHealth - i * healthPerHeart;

            if (remaining >= healthPerHeart)
                hearts[i].sprite = fullHeart;
            else if (remaining > 0)
                hearts[i].sprite = halfHeart;
            else
                hearts[i].sprite = emptyHeart;
        }
    }
}