using UnityEngine;
using TMPro;
using System;
using Assets.Scripts;

public class ComboManager : MonoBehaviour
{

    [Header("UI References")]
    [SerializeField] private TMP_Text multiplierText;
    [SerializeField] private TMP_Text counterText;

    [Header("References")]
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private SqueezeAnimation pillowSqueeze;

    [Header("Values")]
    public int counterValue = 0;
    public int multiplierValue = 1;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        multiplierText.text = $"x{multiplierValue}";
        counterText.text = counterValue.ToString();

        if (counterValue >= 5)
        {
            SetMultiplier(2);
        }
        else if (counterValue >= 60)
        {
            SetMultiplier(3);
        }
        else if (counterValue >= 100)
        {
            SetMultiplier(4);
        }
        else
        {
            SetMultiplier(1);
        }

    }

    public void OnHit()
    {
        pillowSqueeze.Play();
        counterValue++;

    }

    public void OnMiss()
    {
        ResetCombo();
    }

    private void ResetCombo()
    {
        multiplierValue = 1;
        counterValue = 0;
    }

    private void SetMultiplier(int value)
    {

        multiplierValue = value;

    }
}
;