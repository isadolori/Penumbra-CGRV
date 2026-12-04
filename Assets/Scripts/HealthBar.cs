using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HealthBar : MonoBehaviour
{
    public GameObject heartPrefab;
    public PlayerHealth playerHealth;
    List<HealthHeart> hearts = new List<HealthHeart>();

    private void OnEnable()
    {
        PlayerHealth.OnPlayerDemaged += DrawHearts;
        //PlayerHealth.OnPlayerDeath += DrawHearts;
    }

    private void OnDisable()
    {
        PlayerHealth.OnPlayerDemaged -= DrawHearts;
        //PlayerHealth.OnPlayerDeath -= DrawHearts;
    }

    public void Start()
    {
        DrawHearts();
    }

    public void DrawHearts()
    {
        ClearHearts();

        // determina maximo de coracoes baseado na vida
        float maxHealthRemainder = playerHealth.maxHealth % 2;
        int heartsToMake = (int) ((playerHealth.maxHealth / 2) + (maxHealthRemainder));
        for (int i = 0; i < heartsToMake; i++)
        {
            CreateEmptyHeart();
        }

        for (int i = 0; i < hearts.Count; i++)
        {
            int heartStatusRemainder = (int)Mathf.Clamp(playerHealth.health - (i * 2), 0, 2);
            hearts[i].SetHeartImage((HeartStatus)heartStatusRemainder);
        }
    }

    public void CreateEmptyHeart()
    {
        GameObject newHeart = Instantiate(heartPrefab);
        newHeart.transform.SetParent(transform);

        HealthHeart heartContainer = newHeart.GetComponent<HealthHeart>();
        heartContainer.SetHeartImage(HeartStatus.Empty);
        hearts.Add(heartContainer);
    }

    public void ClearHearts()
    {
        foreach (Transform t in transform)
        {
            Destroy(t.gameObject);
        }
        hearts = new List<HealthHeart>();
    }
}
